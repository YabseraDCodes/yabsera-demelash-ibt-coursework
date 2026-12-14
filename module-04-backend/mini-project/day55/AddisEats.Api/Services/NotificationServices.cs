using AddisEats.Api.Common;
using AddisEats.Api.Data;
using AddisEats.Api.Models;
using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Net.Mail;
using System.Text;

namespace AddisEats.Api.Services;

public class FileEmailSender : IEmailSender
{
    private readonly string _outboxPath;
    private readonly ILogger<FileEmailSender> _logger;
    private int _simulatedTimeouts;

    public FileEmailSender(
        IWebHostEnvironment environment,
        IConfiguration configuration,
        ILogger<FileEmailSender> logger)
    {
        _outboxPath = Path.Combine(environment.ContentRootPath, "outbox");
        _logger = logger;
        _simulatedTimeouts = configuration.GetValue<int>("Notifications:SimulateEmailTimeouts");
    }

    public async Task<Result<string>> SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        if (!MailAddress.TryCreate(message.To, out _))
        {
            return Result<string>.Fail("EMAIL_ADDRESS_INVALID", "The email address is not valid.", 400);
        }

        var fileName = SafeFileName(message.IdempotencyKey) + ".eml";
        var filePath = Path.Combine(_outboxPath, fileName);
        if (File.Exists(filePath))
        {
            return Result<string>.Ok(Path.GetFileNameWithoutExtension(fileName));
        }

        if (UseSimulatedTimeout())
        {
            _logger.LogInformation("Simulating a temporary email timeout for notification {NotificationKey}",
                message.IdempotencyKey);
            return Result<string>.Fail("EMAIL_TIMEOUT", "The email sender timed out.", 503);
        }

        var boundary = $"addiseats-{Guid.NewGuid():N}";
        var content = new StringBuilder();
        content.AppendLine("From: notifications@addiseats.example");
        content.AppendLine($"To: {message.To}");
        content.AppendLine("Reply-To: support@addiseats.example");
        content.AppendLine($"Subject: {CleanHeader(message.Subject)}");
        content.AppendLine("MIME-Version: 1.0");
        content.AppendLine($"Content-Type: multipart/alternative; boundary=\"{boundary}\"");
        content.AppendLine();
        AddPart(content, boundary, "text/plain", message.TextBody);
        AddPart(content, boundary, "text/html", message.HtmlBody);
        content.AppendLine($"--{boundary}--");

        Directory.CreateDirectory(_outboxPath);
        await File.WriteAllTextAsync(filePath, content.ToString(), Encoding.ASCII, cancellationToken);
        return Result<string>.Ok(Path.GetFileNameWithoutExtension(fileName));
    }

    private bool UseSimulatedTimeout()
    {
        while (_simulatedTimeouts > 0)
        {
            var current = Volatile.Read(ref _simulatedTimeouts);
            if (current <= 0)
            {
                return false;
            }

            if (Interlocked.CompareExchange(ref _simulatedTimeouts, current - 1, current) == current)
            {
                return true;
            }
        }

        return false;
    }

    private static void AddPart(StringBuilder content, string boundary, string mediaType, string body)
    {
        content.AppendLine($"--{boundary}");
        content.AppendLine($"Content-Type: {mediaType}; charset=utf-8");
        content.AppendLine("Content-Transfer-Encoding: base64");
        content.AppendLine();

        var encoded = Convert.ToBase64String(Encoding.UTF8.GetBytes(body));
        for (var index = 0; index < encoded.Length; index += 76)
        {
            content.AppendLine(encoded.Substring(index, Math.Min(76, encoded.Length - index)));
        }
    }

    private static string CleanHeader(string value)
        => value.Replace("\r", string.Empty).Replace("\n", string.Empty);

    private static string SafeFileName(string value)
        => string.Concat(value.Select(character =>
            char.IsLetterOrDigit(character) || character is '-' or '_' ? character : '-'));
}

public class FileSmsSender : ISmsSender
{
    private readonly string _outboxPath;

    public FileSmsSender(IWebHostEnvironment environment)
    {
        _outboxPath = Path.Combine(environment.ContentRootPath, "outbox");
    }

    public async Task<Result<string>> SendAsync(SmsMessage message, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(message.To))
        {
            return Result<string>.Fail("PHONE_NUMBER_INVALID", "The phone number is not valid.", 400);
        }

        var fileName = SafeFileName(message.IdempotencyKey) + ".sms";
        var filePath = Path.Combine(_outboxPath, fileName);
        if (File.Exists(filePath))
        {
            return Result<string>.Ok(Path.GetFileNameWithoutExtension(fileName));
        }

        Directory.CreateDirectory(_outboxPath);
        await File.WriteAllTextAsync(filePath,
            $"To: {message.To}{Environment.NewLine}Characters: {message.Body.Length}{Environment.NewLine}{message.Body}",
            cancellationToken);
        return Result<string>.Ok(Path.GetFileNameWithoutExtension(fileName));
    }

    private static string SafeFileName(string value)
        => string.Concat(value.Select(character =>
            char.IsLetterOrDigit(character) || character is '-' or '_' ? character : '-'));
}

public class NotificationPreferenceStore : INotificationPreferenceStore
{
    private readonly ConcurrentDictionary<int, NotificationPreference> _preferences = new();

    public NotificationPreference GetForUser(int userId)
    {
        return _preferences.GetOrAdd(userId, id => new NotificationPreference { UserId = id });
    }

    public void Save(NotificationPreference preference)
    {
        _preferences[preference.UserId] = preference;
    }
}

public class OrderEventDispatcher : IOrderEventPublisher
{
    private readonly IEnumerable<IOrderEventHandler> _handlers;

    public OrderEventDispatcher(IEnumerable<IOrderEventHandler> handlers)
    {
        _handlers = handlers;
    }

    public async Task PublishAsync(
        OrderNotificationEvent notificationEvent, CancellationToken cancellationToken = default)
    {
        foreach (var handler in _handlers)
        {
            await handler.HandleAsync(notificationEvent, cancellationToken);
        }
    }
}

public class OrderNotificationHandler : IOrderEventHandler
{
    private readonly INotificationDispatcher _dispatcher;

    public OrderNotificationHandler(INotificationDispatcher dispatcher)
    {
        _dispatcher = dispatcher;
    }

    public async Task HandleAsync(
        OrderNotificationEvent notificationEvent, CancellationToken cancellationToken)
    {
        foreach (var delivery in GetDeliveries(notificationEvent))
        {
            await _dispatcher.DispatchAsync(delivery, cancellationToken);
        }
    }

    private static List<NotificationDelivery> GetDeliveries(OrderNotificationEvent notificationEvent)
    {
        var order = notificationEvent.Order;
        var recipients = new List<User>();
        var customer = UserData.FindById(order.CustomerId);
        var restaurant = RestaurantData.Restaurants.FirstOrDefault(item => item.Id == order.RestaurantId);
        var restaurantOwner = restaurant?.OwnerUserId is int ownerId
            ? UserData.FindById(ownerId)
            : null;

        if (notificationEvent.Name is "OrderPlaced" or "OrderCancelled")
        {
            if (customer != null) recipients.Add(customer);
            if (restaurantOwner != null) recipients.Add(restaurantOwner);
        }
        else if (notificationEvent.Name == OrderEventNames.StatusChanged &&
                 order.Status == OrderStatus.Preparing && customer != null)
        {
            recipients.Add(customer);
        }

        if (notificationEvent.Name == "OrderCancelled" && order.CourierId is int courierId)
        {
            var courier = UserData.FindById(courierId);
            if (courier != null) recipients.Add(courier);
        }

        return recipients.Select(recipient => new NotificationDelivery(
            notificationEvent.Name,
            order,
            recipient,
            $"{notificationEvent.Name}-order-{order.Id}-user-{recipient.Id}")).ToList();
    }
}

public class NotificationDispatcher : INotificationDispatcher
{
    private const int MaximumAttempts = 5;
    private readonly IEnumerable<INotificationChannel> _channels;
    private readonly INotificationPreferenceStore _preferences;
    private readonly ILogger<NotificationDispatcher> _logger;
    private readonly ConcurrentDictionary<string, byte> _sent = new();
    private readonly ConcurrentDictionary<string, SemaphoreSlim> _sendLocks = new();
    private readonly ConcurrentQueue<DeadLetterNotification> _deadLetters = new();

    public NotificationDispatcher(
        IEnumerable<INotificationChannel> channels,
        INotificationPreferenceStore preferences,
        ILogger<NotificationDispatcher> logger)
    {
        _channels = channels;
        _preferences = preferences;
        _logger = logger;
    }

    public IReadOnlyCollection<DeadLetterNotification> DeadLetterNotifications => _deadLetters.ToArray();

    public async Task DispatchAsync(NotificationDelivery delivery, CancellationToken cancellationToken)
    {
        foreach (var channel in _channels)
        {
            if (!channel.CanHandle(delivery) || !CanSendByPreference(channel, delivery))
            {
                continue;
            }

            var idempotencyKey = $"{delivery.IdempotencyKey}-{channel.Name}";
            var sendLock = _sendLocks.GetOrAdd(idempotencyKey, _ => new SemaphoreSlim(1, 1));
            await sendLock.WaitAsync(cancellationToken);
            try
            {
                if (_sent.ContainsKey(idempotencyKey))
                {
                    continue;
                }

                await SendWithRetryAsync(channel, delivery with { IdempotencyKey = idempotencyKey }, cancellationToken);
            }
            finally
            {
                sendLock.Release();
            }
        }
    }

    private bool CanSendByPreference(INotificationChannel channel, NotificationDelivery delivery)
    {
        if (delivery.IsTransactional)
        {
            return true;
        }

        var preference = _preferences.GetForUser(delivery.Recipient.Id);
        return channel.Name == "email" ? preference.Email : preference.Sms;
    }

    private async Task SendWithRetryAsync(
        INotificationChannel channel,
        NotificationDelivery delivery,
        CancellationToken cancellationToken)
    {
        Result<string>? result = null;
        for (var attempt = 1; attempt <= MaximumAttempts; attempt++)
        {
            try
            {
                result = await channel.SendAsync(delivery, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception)
            {
                result = Result<string>.Fail("NOTIFICATION_SEND_FAILED", "The notification sender failed.", 503);
            }
            if (result.IsSuccess)
            {
                _sent.TryAdd(delivery.IdempotencyKey, 0);
                _logger.LogInformation(
                    "Notification {EventName} for order {OrderId} via {Channel} sent on attempt {Attempt}",
                    delivery.EventName, delivery.Order.Id, channel.Name, attempt);
                return;
            }

            var status = result.Error!.Status;
            var canRetry = status is 408 or 429 or 503;
            _logger.LogWarning(
                "Notification {EventName} for order {OrderId} via {Channel} failed on attempt {Attempt} with {ErrorCode}",
                delivery.EventName, delivery.Order.Id, channel.Name, attempt, result.Error.Code);

            if (!canRetry || attempt == MaximumAttempts)
            {
                break;
            }

            var delay = TimeSpan.FromSeconds(Math.Pow(2, attempt - 1));
            await Task.Delay(delay, cancellationToken);
        }

        var errorMessage = result?.Error?.Message ?? "The notification could not be sent.";
        _deadLetters.Enqueue(new DeadLetterNotification(
            delivery.IdempotencyKey, delivery.EventName, channel.Name, delivery.Recipient.Id, errorMessage));
        _logger.LogError(
            "Notification {EventName} for order {OrderId} via {Channel} was added to the dead-letter list",
            delivery.EventName, delivery.Order.Id, channel.Name);
    }
}

public class EmailNotificationChannel : INotificationChannel
{
    private readonly IEmailSender _emailSender;
    private readonly EmailTemplateRenderer _templates;

    public EmailNotificationChannel(IEmailSender emailSender, EmailTemplateRenderer templates)
    {
        _emailSender = emailSender;
        _templates = templates;
    }

    public string Name => "email";

    public bool CanHandle(NotificationDelivery delivery)
    {
        return delivery.Recipient.EmailAddress.Contains('@') &&
               delivery.EventName is "OrderPlaced" or "OrderCancelled";
    }

    public Task<Result<string>> SendAsync(NotificationDelivery delivery, CancellationToken cancellationToken)
    {
        var message = _templates.Render(delivery);
        return _emailSender.SendAsync(message, cancellationToken);
    }
}

public class SmsNotificationChannel : INotificationChannel
{
    private readonly ISmsSender _smsSender;

    public SmsNotificationChannel(ISmsSender smsSender)
    {
        _smsSender = smsSender;
    }

    public string Name => "sms";

    public bool CanHandle(NotificationDelivery delivery)
    {
        if (string.IsNullOrWhiteSpace(delivery.Recipient.Phone)) return false;

        return delivery.EventName switch
        {
            "OrderPlaced" => delivery.Recipient.Role == "Customer",
            OrderEventNames.StatusChanged => delivery.Recipient.Role == "Customer" &&
                                     delivery.Order.Status == OrderStatus.Preparing,
            "OrderCancelled" => delivery.Recipient.Role == "Courier",
            _ => false
        };
    }

    public Task<Result<string>> SendAsync(NotificationDelivery delivery, CancellationToken cancellationToken)
    {
        var order = delivery.Order;
        var reference = NotificationFormatting.OrderReference(order);
        var total = NotificationFormatting.FormatEtb(order.TotalEtb);
        var body = delivery.EventName switch
        {
            OrderEventNames.StatusChanged => $"Addis Eats: order {reference} was accepted.",
            "OrderCancelled" => $"Addis Eats: order {reference} was cancelled.",
            _ => $"Addis Eats: order {reference} confirmed. Total {total}. Delivery to {order.Area}."
        };

        var message = new SmsMessage(
            NotificationFormatting.NormalizeEthiopianNumber(delivery.Recipient.Phone),
            body,
            delivery.IdempotencyKey);
        return _smsSender.SendAsync(message, cancellationToken);
    }
}

public class EmailTemplateRenderer
{
    private readonly string _templateFolder;

    public EmailTemplateRenderer(IWebHostEnvironment environment)
    {
        var contentRootTemplates = Path.Combine(environment.ContentRootPath, "Templates");
        _templateFolder = Directory.Exists(contentRootTemplates)
            ? contentRootTemplates
            : Path.Combine(AppContext.BaseDirectory, "Templates");
    }

    public EmailMessage Render(NotificationDelivery delivery)
    {
        var customer = UserData.FindById(delivery.Order.CustomerId);
        var customerName = customer?.FullName ?? "Addis Eats customer";
        var values = new Dictionary<string, string>
        {
            ["CustomerName"] = customerName,
            ["OrderMessage"] = delivery.EventName == "OrderCancelled"
                ? "was cancelled."
                : "is confirmed.",
            ["OrderReference"] = NotificationFormatting.OrderReference(delivery.Order),
            ["TotalEtb"] = NotificationFormatting.FormatEtb(delivery.Order.TotalEtb),
            ["PlacedAtLocal"] = NotificationFormatting.FormatAddisTime(delivery.Order.PlacedOnUtc)
        };

        var htmlTemplate = File.ReadAllText(Path.Combine(_templateFolder, "order-confirmed.en.html"));
        var textTemplate = File.ReadAllText(Path.Combine(_templateFolder, "order-confirmed.en.txt"));
        var htmlBody = ReplaceValues(htmlTemplate, values, encodeHtml: true);
        var textBody = ReplaceValues(textTemplate, values, encodeHtml: false);
        var subject = "Addis Eats order update";

        return new EmailMessage(delivery.Recipient.EmailAddress, subject, htmlBody, textBody,
            delivery.IdempotencyKey);
    }

    private static string ReplaceValues(string template, Dictionary<string, string> values, bool encodeHtml)
    {
        foreach (var value in values)
        {
            var replacement = encodeHtml ? WebUtility.HtmlEncode(value.Value) : value.Value;
            template = template.Replace("{{" + value.Key + "}}", replacement, StringComparison.Ordinal);
        }

        return template;
    }
}

public static class NotificationFormatting
{
    public static string FormatEtb(decimal amount)
        => $"{amount.ToString("N2", CultureInfo.InvariantCulture)} ETB";

    public static string OrderReference(Order order)
        => $"AE-{order.PlacedOnUtc:yyyy}-{order.Id:D4}";

    public static string FormatAddisTime(DateTime utcTime)
    {
        TimeZoneInfo timeZone;
        try
        {
            timeZone = TimeZoneInfo.FindSystemTimeZoneById("Africa/Addis_Ababa");
        }
        catch (TimeZoneNotFoundException)
        {
            timeZone = TimeZoneInfo.FindSystemTimeZoneById("E. Africa Standard Time");
        }

        var localTime = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utcTime, DateTimeKind.Utc), timeZone);
        return localTime.ToString("HH:mm, d MMMM yyyy", CultureInfo.InvariantCulture);
    }

    public static string NormalizeEthiopianNumber(string phone)
    {
        var digits = string.Concat(phone.Where(char.IsDigit));
        if (digits.StartsWith("251", StringComparison.Ordinal)) return digits;
        if (digits.StartsWith("0", StringComparison.Ordinal)) return "251" + digits[1..];
        return digits;
    }
}
