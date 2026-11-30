using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HotelManagement.Models;

[Table("SuDungDichVu")]
public class ServiceUsage
{
    public int Id { get; set; }

    public int StayId { get; set; }

    public int ServiceItemId { get; set; }

    [StringLength(120)]
    public string ServiceName { get; set; } = "";

    [StringLength(40)]
    public string Unit { get; set; } = "";

    [Range(1, 100)]
    public int Quantity { get; set; } = 1;

    [Column(TypeName = "decimal(18,2)")]
    public decimal UnitPrice { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal TotalPrice { get; set; }

    public DateTime UsedAt { get; set; } = DateTime.UtcNow;

    [Required, StringLength(20)]
    public string Status { get; set; } = "Completed";

    [StringLength(300)]
    public string? Note { get; set; }

    public ServiceItem? ServiceItem { get; set; }
}
