using Microsoft.Extensions.Logging;
using ShopSphere.Application.Common.Interfaces;

namespace ShopSphere.Infrastructure.Notifications;

public sealed record NotificationMessage(string Recipient, string Subject, string Body);

/// <summary>
/// Abstract base class for multi-channel notifications using the Template Method pattern.
/// Provides fault isolation and structured logging across all delivery channels.
/// </summary>
public abstract class NotificationChannelBase(ILogger logger)
{
    public abstract string ChannelName { get; }

    public async Task<bool> DispatchAsync(NotificationMessage message, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(message.Recipient))
            return false;

        try
        {
            await SendCoreAsync(message, ct);
            logger.LogInformation("Notification sent via {Channel} to {Recipient}: {Subject}",
                ChannelName, message.Recipient, message.Subject);
            return true;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Notification failed via {Channel} to {Recipient}: {Subject}",
                ChannelName, message.Recipient, message.Subject);
            return false;
        }
    }

    protected abstract Task SendCoreAsync(NotificationMessage message, CancellationToken ct);
}

public sealed class EmailNotificationChannel(
    IEmailService emailService,
    ILogger<EmailNotificationChannel> logger) : NotificationChannelBase(logger)
{
    public override string ChannelName => "Email";

    protected override Task SendCoreAsync(NotificationMessage message, CancellationToken ct)
        => emailService.SendEmailAsync(message.Recipient, message.Subject, message.Body, ct);
}

