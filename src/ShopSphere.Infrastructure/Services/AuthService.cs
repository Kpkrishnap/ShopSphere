using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using ShopSphere.Application.Common.Exceptions;
using ShopSphere.Application.Common.Interfaces;
using ShopSphere.Application.Features.Auth;
using ShopSphere.Domain.Constants;
using ShopSphere.Domain.Entities.Customers;
using ShopSphere.Domain.Entities.Identity;
using ShopSphere.Infrastructure.Options;
using ShopSphere.Infrastructure.Persistence;

namespace ShopSphere.Infrastructure.Services;

public sealed class AuthService(
    ShopSphereDbContext dbContext,
    ITokenService tokenService,
    IPasswordHasherService passwordHasher,
    IDateTimeProvider dateTimeProvider,
    IEmailService emailService,
    IAuditLogService auditLogService,
    IOptions<JwtOptions> jwtOptions,
    IHostEnvironment environment) : IAuthService
{
    private const int MaxFailedAttempts = 5;
    private static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);
    private readonly JwtOptions _jwtOptions = jwtOptions.Value;

    public async Task<AuthResponse> RegisterAsync(
        RegisterRequest request,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = request.Email.Trim().ToUpperInvariant();
        var exists = await dbContext.Users.AnyAsync(u => u.NormalizedEmail == normalizedEmail, cancellationToken);
        if (exists)
        {
            throw new ConflictException("An account with this email address already exists.");
        }

        var customerRole = await dbContext.Roles
            .FirstOrDefaultAsync(r => r.NormalizedName == RoleNames.Customer.ToUpperInvariant(), cancellationToken)
            ?? throw new InvalidOperationException("Customer role is not seeded.");

        var user = new User
        {
            Email = request.Email.Trim().ToLowerInvariant(),
            NormalizedEmail = normalizedEmail,
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            PhoneNumber = request.PhoneNumber?.Trim(),
            IsActive = true,
            EmailConfirmed = false,
            CustomerProfile = new CustomerProfile
            {
                PreferredLanguage = "en",
                PreferredCurrency = "INR"
            }
        };
        user.PasswordHash = passwordHasher.HashPassword(user, request.Password);
        user.UserRoles.Add(new UserRole { User = user, RoleId = customerRole.Id });

        dbContext.Users.Add(user);
        var response = await IssueTokensAsync(user, [RoleNames.Customer], ipAddress, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogService.LogAsync("UserRegistered", "User", user.Id.ToString(), new { user.Email }, ipAddress, cancellationToken);
        await TrySendWelcomeEmailAsync(user, cancellationToken);

        return response;
    }

    public async Task<AuthResponse> LoginAsync(
        LoginRequest request,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = request.Email.Trim().ToUpperInvariant();
        var user = await dbContext.Users
            .Include(u => u.UserRoles)
            .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.NormalizedEmail == normalizedEmail, cancellationToken);

        if (user is null || !user.IsActive)
        {
            throw new UnauthorizedException("Invalid email or password.");
        }

        var now = dateTimeProvider.UtcNow;
        if (user.LockoutEnd.HasValue && user.LockoutEnd.Value > now)
        {
            throw new ForbiddenException("Account is temporarily locked due to multiple failed login attempts. Try again later.");
        }

        if (!passwordHasher.VerifyPassword(user, user.PasswordHash, request.Password))
        {
            user.FailedLoginAttempts++;
            if (user.FailedLoginAttempts >= MaxFailedAttempts)
            {
                user.LockoutEnd = now.Add(LockoutDuration);
                user.FailedLoginAttempts = 0;
            }
            await dbContext.SaveChangesAsync(cancellationToken);
            throw new UnauthorizedException("Invalid email or password.");
        }

        user.FailedLoginAttempts = 0;
        user.LockoutEnd = null;
        user.LastLoginAt = now;

        var roles = user.UserRoles.Select(ur => ur.Role.Name).Distinct().ToList();
        var response = await IssueTokensAsync(user, roles, ipAddress, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogService.LogAsync("UserLoggedIn", "User", user.Id.ToString(), new { user.Email }, ipAddress, cancellationToken);
        return response;
    }

    public async Task<AuthResponse> RefreshTokenAsync(
        string rawRefreshToken,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(rawRefreshToken))
        {
            throw new UnauthorizedException("Refresh token is required.");
        }

        var hash = tokenService.HashToken(rawRefreshToken);
        var existingToken = await dbContext.RefreshTokens
            .Include(rt => rt.User)
            .ThenInclude(u => u.UserRoles)
            .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(rt => rt.TokenHash == hash, cancellationToken);

        if (existingToken is null)
        {
            throw new UnauthorizedException("Invalid refresh token.");
        }

        // Reuse detection: if a revoked token is presented again, revoke all active tokens for that user.
        if (existingToken.IsRevoked)
        {
            var activeTokens = await dbContext.RefreshTokens
                .Where(rt => rt.UserId == existingToken.UserId && rt.RevokedAt == null)
                .ToListAsync(cancellationToken);

            foreach (var token in activeTokens)
            {
                token.RevokedAt = dateTimeProvider.UtcNow;
                token.RevokedByIp = ipAddress;
                token.ReasonRevoked = "Attempted reuse of revoked refresh token";
            }

            await dbContext.SaveChangesAsync(cancellationToken);
            throw new UnauthorizedException("Refresh token has been revoked. Please sign in again.");
        }

        if (existingToken.IsExpired || !existingToken.User.IsActive)
        {
            throw new UnauthorizedException("Refresh token has expired. Please sign in again.");
        }

        var roles = existingToken.User.UserRoles.Select(ur => ur.Role.Name).Distinct().ToList();
        var (newRawRefresh, newRefreshEntity) = CreateRefreshToken(existingToken.UserId, ipAddress);

        existingToken.RevokedAt = dateTimeProvider.UtcNow;
        existingToken.RevokedByIp = ipAddress;
        existingToken.ReplacedByTokenHash = newRefreshEntity.TokenHash;
        existingToken.ReasonRevoked = "Rotated";

        dbContext.RefreshTokens.Add(newRefreshEntity);
        var (accessToken, accessExpiresAt) = tokenService.GenerateAccessToken(existingToken.User, roles);

        await dbContext.SaveChangesAsync(cancellationToken);

        return new AuthResponse(
            accessToken,
            accessExpiresAt,
            newRawRefresh,
            newRefreshEntity.ExpiresAt,
            MapUser(existingToken.User, roles));
    }

    public async Task LogoutAsync(
        string? rawRefreshToken,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(rawRefreshToken))
        {
            return;
        }

        var hash = tokenService.HashToken(rawRefreshToken);
        var token = await dbContext.RefreshTokens.FirstOrDefaultAsync(rt => rt.TokenHash == hash, cancellationToken);
        if (token is not null && !token.IsRevoked)
        {
            token.RevokedAt = dateTimeProvider.UtcNow;
            token.RevokedByIp = ipAddress;
            token.ReasonRevoked = "User logout";
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task<ForgotPasswordResponse> ForgotPasswordAsync(
        ForgotPasswordRequest request,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = request.Email.Trim().ToUpperInvariant();
        var user = await dbContext.Users.FirstOrDefaultAsync(u => u.NormalizedEmail == normalizedEmail, cancellationToken);

        // Always return generic message to avoid account enumeration.
        const string genericMessage = "If an account with that email exists, a password reset link has been sent.";
        if (user is null || !user.IsActive)
        {
            return new ForgotPasswordResponse(genericMessage);
        }

        var rawResetToken = tokenService.GenerateRefreshToken();
        user.PasswordResetTokenHash = tokenService.HashToken(rawResetToken);
        user.PasswordResetExpiresAt = dateTimeProvider.UtcNow.AddHours(1);
        await dbContext.SaveChangesAsync(cancellationToken);

        var body = $"<p>Hello {user.FirstName},</p><p>Use this token to reset your ShopSphere password (valid for 1 hour):</p><p><code>{rawResetToken}</code></p>";
        try
        {
            await emailService.SendEmailAsync(user.Email, "Reset your ShopSphere password", body, cancellationToken);
        }
        catch
        {
            // Do not leak email transport errors on public reset endpoint.
        }

        return new ForgotPasswordResponse(
            genericMessage,
            environment.IsDevelopment() ? rawResetToken : null);
    }

    public async Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken = default)
    {
        var normalizedEmail = request.Email.Trim().ToUpperInvariant();
        var user = await dbContext.Users.FirstOrDefaultAsync(u => u.NormalizedEmail == normalizedEmail, cancellationToken)
            ?? throw new BadRequestException("Invalid or expired password reset token.");

        var tokenHash = tokenService.HashToken(request.Token);
        if (user.PasswordResetTokenHash != tokenHash ||
            !user.PasswordResetExpiresAt.HasValue ||
            user.PasswordResetExpiresAt.Value < dateTimeProvider.UtcNow)
        {
            throw new BadRequestException("Invalid or expired password reset token.");
        }

        user.PasswordHash = passwordHasher.HashPassword(user, request.NewPassword);
        user.PasswordResetTokenHash = null;
        user.PasswordResetExpiresAt = null;
        user.FailedLoginAttempts = 0;
        user.LockoutEnd = null;

        // Revoke all refresh tokens after password reset
        var activeTokens = await dbContext.RefreshTokens
            .Where(rt => rt.UserId == user.Id && rt.RevokedAt == null)
            .ToListAsync(cancellationToken);
        foreach (var rt in activeTokens)
        {
            rt.RevokedAt = dateTimeProvider.UtcNow;
            rt.ReasonRevoked = "Password reset";
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogService.LogAsync("PasswordReset", "User", user.Id.ToString(), cancellationToken: cancellationToken);
    }

    public async Task ChangePasswordAsync(Guid userId, ChangePasswordRequest request, CancellationToken cancellationToken = default)
    {
        var user = await dbContext.Users.FindAsync([userId], cancellationToken)
            ?? throw new NotFoundException("User", userId);

        if (!passwordHasher.VerifyPassword(user, user.PasswordHash, request.CurrentPassword))
        {
            throw new BadRequestException("Current password is incorrect.");
        }

        user.PasswordHash = passwordHasher.HashPassword(user, request.NewPassword);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogService.LogAsync("PasswordChanged", "User", user.Id.ToString(), cancellationToken: cancellationToken);
    }

    public async Task<AuthUserDto> GetCurrentUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await dbContext.Users
            .AsNoTracking()
            .Include(u => u.UserRoles)
            .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw new NotFoundException("User", userId);

        var roles = user.UserRoles.Select(ur => ur.Role.Name).Distinct().ToList();
        return MapUser(user, roles);
    }

    private Task<AuthResponse> IssueTokensAsync(
        User user,
        IReadOnlyList<string> roles,
        string? ipAddress,
        CancellationToken cancellationToken)
    {
        var (accessToken, accessExpiresAt) = tokenService.GenerateAccessToken(user, roles);
        var (rawRefresh, refreshEntity) = CreateRefreshToken(user.Id, ipAddress);
        dbContext.RefreshTokens.Add(refreshEntity);

        return Task.FromResult(new AuthResponse(
            accessToken,
            accessExpiresAt,
            rawRefresh,
            refreshEntity.ExpiresAt,
            MapUser(user, roles)));
    }

    private (string RawToken, RefreshToken Entity) CreateRefreshToken(Guid userId, string? ipAddress)
    {
        var raw = tokenService.GenerateRefreshToken();
        var entity = new RefreshToken
        {
            UserId = userId,
            TokenHash = tokenService.HashToken(raw),
            ExpiresAt = dateTimeProvider.UtcNow.AddDays(_jwtOptions.RefreshTokenDays),
            CreatedAt = dateTimeProvider.UtcNow,
            CreatedByIp = ipAddress
        };
        return (raw, entity);
    }

    private static AuthUserDto MapUser(User user, IReadOnlyList<string> roles)
        => new(user.Id, user.Email, user.FirstName, user.LastName, user.PhoneNumber, roles);

    private async Task TrySendWelcomeEmailAsync(User user, CancellationToken ct)
    {
        try
        {
            await emailService.SendEmailAsync(
                user.Email,
                "Welcome to ShopSphere!",
                $"<p>Hi {user.FirstName},</p><p>Welcome to ShopSphere. Explore thousands of products and enjoy fast delivery.</p>",
                ct);
        }
        catch
        {
            // Registration must succeed even if SMTP is temporarily offline.
        }
    }
}

