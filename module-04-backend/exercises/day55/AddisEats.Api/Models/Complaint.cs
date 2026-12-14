namespace AddisEats.Api.Models;

public enum ComplaintCategory
{
    Late,
    MissingItem,
    FoodQuality,
    Payment,
    Courier,
    Other
}

public class Complaint
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public int CustomerId { get; set; }
    public string Text { get; set; } = string.Empty;
    public string CorrelationId { get; set; } = string.Empty;
    public ComplaintCategory Category { get; set; } = ComplaintCategory.Other;
    public double Confidence { get; set; }
    public DateTime CreatedOnUtc { get; set; } = DateTime.UtcNow;
}

public record Classification(ComplaintCategory Category, double Confidence);

public record ComplaintRaised(int ComplaintId);
