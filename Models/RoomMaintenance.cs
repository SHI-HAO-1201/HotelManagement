using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HotelManagement.Models;

[Table("BaoTriPhong")]
public class RoomMaintenance
{
    public int Id { get; set; }
    public int RoomId { get; set; }
    public int? EmployeeId { get; set; }

    [Required, StringLength(50)]
    public string MaintenanceType { get; set; } = "Room";

    public DateTime StartedAt { get; set; } = DateTime.UtcNow;
    public DateTime? EndedAt { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal? Cost { get; set; }

    [StringLength(500)]
    public string? Description { get; set; }

    [Required, StringLength(30)]
    public string Status { get; set; } = "Open";

    public Room? Room { get; set; }
    public Employee? Employee { get; set; }
}
