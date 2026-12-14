using AddisEats.Api.Models;
using AddisEats.Api.Validation;
using System.ComponentModel.DataAnnotations;

namespace AddisEats.Api.Models.Dtos;

/// <summary>One item in a placed order.</summary>
public class OrderItemDto
{
    /// <summary>The menu item identifier.</summary>
    /// <example>11</example>
    public int MenuItemId { get; set; }

    /// <summary>The name of the menu item at the time of ordering.</summary>
    /// <example>Doro wot</example>
    public string Name { get; set; } = string.Empty;

    /// <summary>The number of this item ordered.</summary>
    /// <example>1</example>
    public int Qty { get; set; }

    /// <summary>The menu price per item in Ethiopian birr.</summary>
    /// <example>420</example>
    public decimal? PriceEtb { get; set; }
}

/// <summary>Order details, including prices calculated by the API.</summary>
public class OrderDto
{
    /// <summary>The order identifier.</summary>
    /// <example>1</example>
    public int Id { get; set; }

    /// <summary>The restaurant identifier.</summary>
    /// <example>1</example>
    public int RestaurantId { get; set; }

    /// <summary>The delivery area in Addis Ababa.</summary>
    /// <example>Bole</example>
    public string Area { get; set; } = string.Empty;

    /// <summary>The customer's Ethiopian mobile number.</summary>
    /// <example>0911234567</example>
    public string Phone { get; set; } = string.Empty;

    /// <summary>The menu items included in the order.</summary>
    /// <example>[{ "menuItemId": 11, "name": "Doro wot", "qty": 1, "priceEtb": 420 }]</example>
    [MaxLength(50)]
    public List<OrderItemDto> Items { get; set; } = new();

    /// <summary>The sum of item prices before delivery.</summary>
    /// <example>420</example>
    public decimal? SubtotalEtb { get; set; }

    /// <summary>The restaurant delivery fee.</summary>
    /// <example>35</example>
    public decimal? DeliveryFeeEtb { get; set; }

    /// <summary>The server-calculated order amount including delivery.</summary>
    /// <example>455</example>
    public decimal? TotalEtb { get; set; }

    /// <summary>Whether the order is scheduled for a later time.</summary>
    /// <example>false</example>
    public bool IsScheduled { get; set; }

    /// <summary>The requested delivery time for a scheduled order.</summary>
    /// <example>2026-12-13T18:30:00</example>
    public DateTime? ScheduledFor { get; set; }

    /// <summary>The current order status.</summary>
    /// <example>Placed</example>
    public OrderStatus Status { get; set; }

    /// <summary>The private delivery confirmation photo endpoint, when uploaded.</summary>
    public string? ConfirmationPhotoUrl { get; set; }
}

/// <summary>Information required to place an order.</summary>
public class CreateOrderRequest : IValidatableObject
{
    /// <summary>The restaurant to order from.</summary>
    /// <example>1</example>
    [Range(1, int.MaxValue, ErrorMessage = "RestaurantId must be a positive number.")]
    public int RestaurantId { get; set; }

    /// <summary>The delivery area in Addis Ababa.</summary>
    /// <example>Bole</example>
    [Required(ErrorMessage = "Area is required.")]
    [StringLength(40, MinimumLength = 2, ErrorMessage = "Area must be between 2 and 40 characters.")]
    public string? Area { get; set; }

    /// <summary>The customer's Ethiopian mobile number.</summary>
    /// <example>0911234567</example>
    [Required(ErrorMessage = "Phone is required.")]
    [EthiopianMobile]
    public string? Phone { get; set; }

    /// <summary>The menu items and quantities to order.</summary>
    /// <example>[{ "menuItemId": 11, "qty": 1 }]</example>
    [Required(ErrorMessage = "Add at least one menu item.")]
    [MinLength(1, ErrorMessage = "Add at least one menu item.")]
    [MaxLength(50, ErrorMessage = "An order can have at most 50 menu items.")]
    public List<CreateOrderItemRequest>? Items { get; set; }

    /// <summary>Whether this order should be delivered later.</summary>
    /// <example>false</example>
    public bool IsScheduled { get; set; }

    /// <summary>The delivery time, required when the order is scheduled.</summary>
    /// <example>2026-12-13T18:30:00</example>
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

/// <summary>A menu item and quantity requested for an order.</summary>
public class CreateOrderItemRequest
{
    /// <summary>The menu item identifier from the selected restaurant.</summary>
    /// <example>11</example>
    [Range(1, int.MaxValue, ErrorMessage = "MenuItemId must be a positive number.")]
    public int MenuItemId { get; set; }

    /// <summary>The number of this item to order, from 1 to 50.</summary>
    /// <example>1</example>
    [Range(1, 50, ErrorMessage = "Each item quantity must be between 1 and 50.")]
    public int Qty { get; set; }
}

/// <summary>The status to set on an order.</summary>
public class UpdateOrderStatusRequest
{
    /// <summary>The new order status.</summary>
    /// <example>Preparing</example>
    [EnumDataType(typeof(OrderStatus), ErrorMessage = "Choose a valid order status.")]
    public OrderStatus Status { get; set; }
}

public static class OrderMapping
{
    public static OrderDto ToDto(this Order order, bool includePayment = true)
    {
        var items = order.Items.Select(item => new OrderItemDto
        {
            MenuItemId = item.MenuItemId,
            Name = item.Name,
            Qty = item.Qty,
            PriceEtb = includePayment ? item.PriceEtb : null
        }).ToList();

        return new OrderDto
        {
            Id = order.Id,
            RestaurantId = order.RestaurantId,
            Area = order.Area,
            Phone = order.Phone,
            Items = items,
            SubtotalEtb = includePayment ? order.SubtotalEtb : null,
            DeliveryFeeEtb = includePayment ? order.DeliveryFeeEtb : null,
            TotalEtb = includePayment ? order.TotalEtb : null,
            IsScheduled = order.IsScheduled,
            ScheduledFor = order.ScheduledFor,
            Status = order.Status,
            ConfirmationPhotoUrl = order.ConfirmationPhotoStoredName == null
                ? null
                : $"/api/v1/orders/{order.Id}/confirmation-photo"
        };
    }
}
