namespace AddisEats.Api.Models.Dtos;

using System.ComponentModel.DataAnnotations;

/// <summary>Restaurant details that are safe to show to an API client.</summary>
public class RestaurantDto
{
    /// <summary>The restaurant identifier.</summary>
    /// <example>1</example>
    public int Id { get; set; }

    /// <summary>The restaurant name.</summary>
    /// <example>Kategna</example>
    public string Name { get; set; } = string.Empty;

    /// <summary>The Addis Ababa area served by the restaurant.</summary>
    /// <example>Bole</example>
    public string Area { get; set; } = string.Empty;

    /// <summary>The delivery fee in Ethiopian birr.</summary>
    /// <example>35</example>
    public decimal DeliveryFeeEtb { get; set; }
}

/// <summary>A page of restaurants returned by a search.</summary>
public class RestaurantSearchResponse
{
    /// <summary>The restaurants on this page.</summary>
    /// <example>[{ "id": 1, "name": "Kategna", "area": "Bole", "deliveryFeeEtb": 35 }]</example>
    [MaxLength(100)]
    public List<RestaurantDto> Data { get; set; } = new();

    /// <summary>The current page number.</summary>
    /// <example>1</example>
    public int Page { get; set; }

    /// <summary>The maximum number of restaurants on a page.</summary>
    /// <example>20</example>
    public int PageSize { get; set; }
}
