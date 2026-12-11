using System.ComponentModel.DataAnnotations;

namespace InventoryMvcApp.Models;

public class Equipment : IValidatableObject
{
    [Key]
    public int Id { get; set; }

    [Required]
    [StringLength(20)]
    [Display(Name = "Asset Tag")]
    public string AssetTag { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    [Display(Name = "Item Name")]
    public string ItemName { get; set; } = string.Empty;

    [Required]
    [StringLength(60)]
    public string Brand { get; set; } = string.Empty;

    [Display(Name = "Category")]
    public int CategoryId { get; set; }

    [Range(0.0, 500000.0)]
    [Display(Name = "Unit Cost")]
    public decimal UnitCost { get; set; }

    [Range(1, 500)]
    [Display(Name = "Total Quantity")]
    public int TotalQuantity { get; set; }

    [Range(0, 500)]
    [Display(Name = "Available Stock")]
    public int AvailableStock { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Date Acquired")]
    public DateTime DateAcquired { get; set; } = DateTime.Today;

    [Display(Name = "Operational")]
    public bool IsOperational { get; set; }

    // Navigation properties (relationships, not extra columns)
    public Category? Category { get; set; }
    public List<BorrowRecord> BorrowRecords { get; set; } = new();

    // Rule that compares two fields
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (AvailableStock > TotalQuantity)
        {
            yield return new ValidationResult(
                "Available Stock cannot be greater than Total Quantity.",
                new[] { nameof(AvailableStock) });
        }
    }
}