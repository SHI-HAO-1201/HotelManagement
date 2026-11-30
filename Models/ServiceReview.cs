using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HotelManagement.Models;

[Table("DanhGia")]
public class ServiceReview
{
    public int Id { get; set; }

    public int? StayId { get; set; }

    [StringLength(24)]
    public string StayCode { get; set; } = "";

    [Required, StringLength(120)]
    public string CustomerName { get; set; } = "";

    [StringLength(20)]
    public string? CustomerPhone { get; set; }

    public int? RoomNumber { get; set; }

    [Range(1, 5)]
    public int RoomRating { get; set; } = 5;

    [Range(1, 5)]
    public int ServiceRating { get; set; } = 5;

    [Range(1, 5)]
    public int OverallRating { get; set; } = 5;

    [Required, StringLength(1000)]
    public string Comment { get; set; } = "";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [StringLength(500)]
    public string? AdminReply { get; set; }

    public DateTime? RepliedAt { get; set; }

    public Stay? Stay { get; set; }
}
