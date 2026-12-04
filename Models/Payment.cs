using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace HotelManagement.Models;

[Table("ThanhToan")]
public class Payment
{
    public int Id { get; set; }

    [Required, StringLength(24)]
    public string PaymentCode { get; set; } = "";

    public int InvoiceId { get; set; }

    [Range(1, 1000000000)]
    [Column(TypeName = "decimal(18,2)")]
    public decimal Amount { get; set; }

    /// <summary>Cash | Card | Transfer | QR</summary>
    [Required, StringLength(30)]
    public string Method { get; set; } = "Cash";

    [Required, StringLength(20)]
    public string Status { get; set; } = "Completed";

    public DateTime PaidAt { get; set; } = DateTime.UtcNow;

    [StringLength(100)]
    public string? TransactionRef { get; set; }

    [StringLength(300)]
    public string? Note { get; set; }

    [JsonIgnore]
    public Invoice? Invoice { get; set; }
}
