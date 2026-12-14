namespace AddisEats.Api.Models;

public static class OrderEventNames
{
    public const string StatusChanged = "OrderStatusChanged";
}

public record EmailMessage(
    string To,
    string Subject,
    string HtmlBody,
    string TextBody,
    string IdempotencyKey);

public record SmsMessage(string To, string Body, string IdempotencyKey);

public record OrderNotificationEvent(string Name, Order Order);

public record NotificationDelivery(
    string EventName,
    Order Order,
    User Recipient,
    string IdempotencyKey,
    bool IsTransactional = true);

public class NotificationPreference
{
    public int UserId { get; set; }
    public bool Email { get; set; } = true;
    public bool Sms { get; set; } = true;
}

public record DeadLetterNotification(
    string IdempotencyKey,
    string EventName,
    string Channel,
    int RecipientUserId,
    string Error);
