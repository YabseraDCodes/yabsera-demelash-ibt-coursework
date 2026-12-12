namespace AddisEats.Api.Models;

public class MenuItem
{
    public int Id { get; set; }
    public int RestaurantId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public decimal PriceEtb { get; set; }
    public string? PhotoStoredName { get; set; }
    public string? PhotoOriginalName { get; set; }
    public string? PhotoContentType { get; set; }
}
