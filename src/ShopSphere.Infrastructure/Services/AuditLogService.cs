using System.Text.Json;
using ShopSphere.Application.Common.Interfaces;
using ShopSphere.Domain.Entities.Auditing;
using ShopSphere.Infrastructure.Persistence;

namespace ShopSphere.Infrastructure.Services;

public sealed class AuditLogService(
    ShopSphereDbContext dbContext,
    ICurrentUserService currentUserService,
    IDateTimeProvider dateTimeProvider) : IAuditLogService
{
    public async Task LogAsync(
        string action,
        string entityName,
        string? entityId = null,
        object? metadata = null,
        string? ipAddress = null,
        CancellationToken cancellationToken = default)
    {
        dbContext.AuditLogs.Add(new AuditLog
        {
            UserId = currentUserService.UserId,
            UserEmail = currentUserService.Email,
            Action = action,
            EntityName = entityName,
            EntityId = entityId,
            IpAddress = ipAddress,
            MetadataJson = metadata is null ? null : JsonSerializer.Serialize(metadata),
            Timestamp = dateTimeProvider.UtcNow
        });

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}

