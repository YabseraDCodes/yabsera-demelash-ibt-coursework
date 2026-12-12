namespace AddisEats.Api.Models.Dtos;

using AddisEats.Api.Validation;
using System.ComponentModel.DataAnnotations;

/// <summary>A menu item and its current restaurant price.</summary>
public class MenuItemDto
{
    /// <summary>The menu item identifier.</summary>
    /// <example>11</example>
    public int Id { get; set; }

    /// <summary>The menu item name.</summary>
    /// <example>Doro wot</example>
    public string Name { get; set; } = string.Empty;

    /// <summary>The menu category.</summary>
    /// <example>Main</example>
    public string Category { get; set; } = string.Empty;

    /// <summary>The price in Ethiopian birr.</summary>
    /// <example>420</example>
    public decimal PriceEtb { get; set; }

    /// <summary>The public photo endpoint, when this item has a photo.</summary>
    public string? PhotoUrl { get; set; }
}

public class MenuItemRequest
{
    [Required]
    [StringLength(80, MinimumLength = 2)]
    public string? Name { get; set; }

    [Required]
    [StringLength(40, MinimumLength = 2)]
    public string? Category { get; set; }

    [EtbAmount]
    public decimal PriceEtb { get; set; }
}
