using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HotelManagement.Models;

[Table("HoaDon")]
public class Invoice
{
    public int Id { get; set; }

    [Required, StringLength(24)]
    public string InvoiceCode { get; set; } = "";

    public int StayId { get; set; }

    [NotMapped]
    public int? BookingId { get; set; }

    [NotMapped]
    public int? PersistentId { get; set; }

    [StringLength(24)]
    public string StayCode { get; set; } = "";

    [Required, StringLength(120)]
    public string CustomerName { get; set; } = "";

    [Required, StringLength(20)]
    public string CustomerPhone { get; set; } = "";

    public int RoomNumber { get; set; }

    [StringLength(40)]
    public string RoomType { get; set; } = "";

    public int Nights { get; set; } = 1;

    [Column(TypeName = "decimal(18,2)")]
    public decimal RoomCharge { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal ServiceCharge { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal Discount { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal Tax { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal TotalAmount { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal PaidAmount { get; set; }

    [NotMapped]
    public decimal RemainingAmount => Math.Max(0m, TotalAmount - PaidAmount);

    /// <summary>Unpaid | Partial | Paid</summary>
    [Required, StringLength(20)]
    public string Status { get; set; } = "Unpaid";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? PaidAt { get; set; }

    [StringLength(500)]
    public string? Note { get; set; }

    public Stay? Stay { get; set; }
    public InvoiceDetail? Detail { get; set; }

    public List<Payment> Payments { get; set; } = new();
}
