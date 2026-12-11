namespace AddisEats.Api.Models;

public class Order
{
    public int Id { get; set; }
    public int RestaurantId { get; set; }
    public string Area { get; set; } = string.Empty;
    public int Qty { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.Placed;
}

public enum OrderStatus
{
    Placed,
    Preparing,
    Ready,
    Delivered,
    Cancelled
}
