using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HotelManagement.Models;

[Table("Phong")]
public class Room
{
    public int Id { get; set; }

    [Required, StringLength(8)]
    public string RoomNumber { get; set; } = "";

    public int Floor { get; set; }
    public int RoomTypeId { get; set; }
    public bool IsFamilyRoom { get; set; }
    public int AreaSqm { get; set; }

    [Required, StringLength(80)]
    public string CapacityText { get; set; } = "";

    public int MaxGuests { get; set; }
    public int BedroomCount { get; set; } = 1;
    public int BedCount { get; set; }
    public int BathroomCount { get; set; } = 1;
    public bool HasKitchen { get; set; }
    public bool HasTV { get; set; }
    public bool HasWashingMachine { get; set; }
    public bool HasRangeHood { get; set; }

    [Required, StringLength(180)]
    public string BedConfig { get; set; } = "";

    [Required, StringLength(300)]
    public string ViewDescription { get; set; } = "";

    [Required, StringLength(40)]
    public string VisualTheme { get; set; } = "suite-visual-1";

    [Required, StringLength(40)]
    public string IconClass { get; set; } = "bi-door-open";

    public bool IsActive { get; set; } = true;
    public RoomType? RoomType { get; set; }
    public ICollection<RoomPrice> Prices { get; set; } = new List<RoomPrice>();
    public ICollection<RoomInventoryAsset> InventoryItems { get; set; } = new List<RoomInventoryAsset>();
    public ICollection<RoomGalleryImage> GalleryImages { get; set; } = new List<RoomGalleryImage>();
}
