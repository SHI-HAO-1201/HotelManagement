using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HotelManagement.Models;

[Table("AnhPhong")]
public class RoomGalleryImage
{
    public int Id { get; set; }

    public int RoomId { get; set; }

    [Required, StringLength(600)]
    public string ImageUrl { get; set; } = "";

    [Required, StringLength(160)]
    public string AltText { get; set; } = "";

    public int SortOrder { get; set; }

    public Room? Room { get; set; }
}
