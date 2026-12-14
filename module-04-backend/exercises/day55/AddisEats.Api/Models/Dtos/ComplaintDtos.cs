using System.ComponentModel.DataAnnotations;
using AddisEats.Api.Models;

namespace AddisEats.Api.Models.Dtos;

public class CreateComplaintRequest
{
    [Required]
    [StringLength(2000, MinimumLength = 5)]
    public string Text { get; set; } = string.Empty;
}

public record ComplaintDto(
    int Id,
    int OrderId,
    string Text,
    ComplaintCategory Category,
    double Confidence,
    DateTime CreatedOnUtc);
