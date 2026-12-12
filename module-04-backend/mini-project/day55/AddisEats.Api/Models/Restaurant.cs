namespace AddisEats.Api.Models;

public class Restaurant
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Area { get; set; } = string.Empty;
    public decimal DeliveryFeeEtb { get; set; }
    public bool IsActive { get; set; } = true;
    public bool IsOpen { get; set; } = true;
    public string OwnerPhone { get; set; } = string.Empty;
    public int? OwnerUserId { get; set; }
    public decimal CommissionRate { get; set; }
    public List<MenuItem> Menu { get; set; } = new List<MenuItem>();
}
