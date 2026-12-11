namespace AddisEats.Api.Models;

public class OrderItem
{
    public int MenuItemId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Qty { get; set; }
    public decimal PriceEtb { get; set; }
}
