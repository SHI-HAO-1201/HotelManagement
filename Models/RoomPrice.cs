using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HotelManagement.Models;

[Table("GiaPhong")]
public class RoomPrice
{
    public int Id { get; set; }
    public int RoomId { get; set; }

    [Required, StringLength(80)]
    public string RateName { get; set; } = "Giá cơ bản";

    public bool IsSeasonal { get; set; }
    public bool IsActive { get; set; } = true;

    [Column(TypeName = "decimal(5,2)")]
    public decimal IncreasePercent { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal PricePerNight { get; set; }

    [Required, StringLength(80)]
    public string PriceRangeText { get; set; } = "";

    public DateTime EffectiveFrom { get; set; }
    public DateTime? EffectiveTo { get; set; }
    public Room? Room { get; set; }
}
