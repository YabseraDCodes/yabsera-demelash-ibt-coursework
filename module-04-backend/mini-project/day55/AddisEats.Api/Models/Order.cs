namespace AddisEats.Api.Models;

public class Order
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public int RestaurantId { get; set; }
    public int? CourierId { get; set; }
    public string Area { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public List<OrderItem> Items { get; set; } = new List<OrderItem>();
    public decimal SubtotalEtb { get; set; }
    public decimal DeliveryFeeEtb { get; set; }
    public decimal TotalEtb { get; set; }
    public bool IsScheduled { get; set; }
    public DateTime? ScheduledFor { get; set; }
    public DateTime PlacedOnUtc { get; set; } = DateTime.UtcNow;
    public OrderStatus Status { get; set; } = OrderStatus.Placed;
    public string? ConfirmationPhotoStoredName { get; set; }
    public string? ConfirmationPhotoOriginalName { get; set; }
    public string? ConfirmationPhotoContentType { get; set; }
}

public enum OrderStatus
{
    Placed,
    Preparing,
    Ready,
    Delivered,
    Cancelled
}
