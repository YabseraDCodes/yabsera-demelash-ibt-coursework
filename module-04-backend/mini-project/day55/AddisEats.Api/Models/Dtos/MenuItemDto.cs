namespace AddisEats.Api.Models.Dtos;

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
}
