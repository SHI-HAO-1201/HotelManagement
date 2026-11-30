using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HotelManagement.Models;

[Table("DichVu")]
public class ServiceItem
{
    public int Id { get; set; }

    public int CategoryId { get; set; }

    public ServiceCategory? Category { get; set; }

    [Required, StringLength(120)]
    public string Name { get; set; } = "";

    [Range(0, 100000000)]
    [Column(TypeName = "decimal(18,2)")]
    public decimal UnitPrice { get; set; }

    [Required, StringLength(40)]
    public string Unit { get; set; } = "Lượt";

    [StringLength(400)]
    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;
}
