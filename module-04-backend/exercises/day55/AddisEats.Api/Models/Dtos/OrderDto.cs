using AddisEats.Api.Models;
using AddisEats.Api.Validation;
using System.ComponentModel.DataAnnotations;

namespace AddisEats.Api.Models.Dtos;

public record OrderItemDto(int MenuItemId, string Name, int Qty, decimal PriceEtb);

public record OrderDto(
    int Id, int RestaurantId, string Area, string Phone,
    List<OrderItemDto> Items, decimal SubtotalEtb, decimal DeliveryFeeEtb,
    decimal TotalEtb, bool IsScheduled, DateTime? ScheduledFor, OrderStatus Status);

public class CreateOrderRequest : IValidatableObject
{
    [Range(1, int.MaxValue, ErrorMessage = "RestaurantId must be a positive number.")]
    public int RestaurantId { get; set; }

    [Required(ErrorMessage = "Area is required.")]
    [StringLength(40, MinimumLength = 2, ErrorMessage = "Area must be between 2 and 40 characters.")]
    public string? Area { get; set; }

    [Required(ErrorMessage = "Phone is required.")]
    [EthiopianMobile]
    public string? Phone { get; set; }

    [Required(ErrorMessage = "Add at least one menu item.")]
    [MinLength(1, ErrorMessage = "Add at least one menu item.")]
    public List<CreateOrderItemRequest>? Items { get; set; }

    public bool IsScheduled { get; set; }

    public DateTime? ScheduledFor { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (IsScheduled && ScheduledFor == null)
        {
            yield return new ValidationResult(
                "ScheduledFor is required for a scheduled order.", new[] { nameof(ScheduledFor) });
        }
    }
}

public class CreateOrderItemRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "MenuItemId must be a positive number.")]
    public int MenuItemId { get; set; }

    [Range(1, 50, ErrorMessage = "Each item quantity must be between 1 and 50.")]
    public int Qty { get; set; }
}

public class UpdateOrderStatusRequest
{
    [EnumDataType(typeof(OrderStatus), ErrorMessage = "Choose a valid order status.")]
    public OrderStatus Status { get; set; }
}

public static class OrderMapping
{
    public static OrderDto ToDto(this Order order)
    {
        var items = order.Items.Select(item => new OrderItemDto(
            item.MenuItemId, item.Name, item.Qty, item.PriceEtb)).ToList();

        return new OrderDto(order.Id, order.RestaurantId, order.Area, order.Phone,
            items, order.SubtotalEtb, order.DeliveryFeeEtb, order.TotalEtb,
            order.IsScheduled, order.ScheduledFor, order.Status);
    }
}
