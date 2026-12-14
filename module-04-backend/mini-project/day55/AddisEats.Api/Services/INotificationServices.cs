using AddisEats.Api.Common;
using AddisEats.Api.Models;

namespace AddisEats.Api.Services;

public interface IEmailSender
{
    Task<Result<string>> SendAsync(EmailMessage message, CancellationToken cancellationToken);
}

public interface ISmsSender
{
    Task<Result<string>> SendAsync(SmsMessage message, CancellationToken cancellationToken);
}

public interface INotificationChannel
{
    string Name { get; }
    bool CanHandle(NotificationDelivery delivery);
    Task<Result<string>> SendAsync(NotificationDelivery delivery, CancellationToken cancellationToken);
}

public interface IOrderEventHandler
{
    Task HandleAsync(OrderNotificationEvent notificationEvent, CancellationToken cancellationToken);
}

public interface IOrderEventPublisher
{
    Task PublishAsync(OrderNotificationEvent notificationEvent, CancellationToken cancellationToken = default);
}

public interface INotificationPreferenceStore
{
    NotificationPreference GetForUser(int userId);
}

public interface INotificationDispatcher
{
    Task DispatchAsync(NotificationDelivery delivery, CancellationToken cancellationToken);
}
