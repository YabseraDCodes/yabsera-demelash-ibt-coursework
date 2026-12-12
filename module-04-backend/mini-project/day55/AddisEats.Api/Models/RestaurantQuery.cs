namespace AddisEats.Api.Models;

using System.ComponentModel.DataAnnotations;

/// <summary>Filters and paging options for restaurant searches.</summary>
public class RestaurantQuery
{
    /// <summary>Limit results to one Addis Ababa area.</summary>
    /// <example>Bole</example>
    public string? Area { get; set; }

    /// <summary>Limit results to one or more Addis Ababa areas.</summary>
    /// <example>Bole,Piassa</example>
    [MaxLength(20, ErrorMessage = "Choose at most 20 areas.")]
    public List<string> Areas { get; set; } = new();

    /// <summary>Only return restaurants with a delivery fee at or below this amount.</summary>
    /// <example>35</example>
    public decimal? MaxFeeEtb { get; set; }

    /// <summary>The page number to return, starting at 1.</summary>
    /// <example>1</example>
    public int Page { get; set; } = 1;

    /// <summary>The maximum number of restaurants to return in one page.</summary>
    /// <example>20</example>
    public int Limit { get; set; } = 20;
}
