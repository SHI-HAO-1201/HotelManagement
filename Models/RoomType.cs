using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HotelManagement.Models;

[Table("LoaiPhong")]
public class RoomType
{
    public int Id { get; set; }

    [Required, StringLength(30)]
    public string Code { get; set; } = "";

    [Required, StringLength(60)]
    public string Badge { get; set; } = "";

    [Required, StringLength(120)]
    public string Name { get; set; } = "";

    [Required, StringLength(120)]
    public string VietnameseTitle { get; set; } = "";

    [Required, StringLength(40)]
    public string FloorRange { get; set; } = "";

    public int DisplayOrder { get; set; }
    public int DefaultAreaSqm { get; set; }
    public int MaxGuests { get; set; }

    [Required, StringLength(80)]
    public string CapacityText { get; set; } = "";

    [Required, StringLength(180)]
    public string BedConfig { get; set; } = "";

    [Required, StringLength(300)]
    public string ViewDescription { get; set; } = "";

    [Column(TypeName = "decimal(18,2)")]
    public decimal BasePricePerNight { get; set; }

    [Required, StringLength(80)]
    public string PriceRangeText { get; set; } = "";

    [Required]
    public string HighlightsText { get; set; } = "";

    public int TotalRooms { get; set; }
    public bool IsActive { get; set; } = true;
    public ICollection<Room> Rooms { get; set; } = new List<Room>();
    public ICollection<RoomTypeAmenity> RoomTypeAmenities { get; set; } = new List<RoomTypeAmenity>();
}
