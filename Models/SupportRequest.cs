using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HotelManagement.Models;

[Table("YeuCauHoTro")]
public class SupportRequest
{
    public int Id { get; set; }

    public int AccountId { get; set; }

    public int BookingId { get; set; }

    [Required, StringLength(24)]
    public string BookingCode { get; set; } = "";

    [Required, StringLength(120)]
    public string CustomerName { get; set; } = "";

    [Required, StringLength(20)]
    public string CustomerPhone { get; set; } = "";

    [DataType(DataType.Date)]
    public DateTime CurrentCheckIn { get; set; }

    [DataType(DataType.Date)]
    public DateTime CurrentCheckOut { get; set; }

    [DataType(DataType.Date)]
    public DateTime? RequestedCheckIn { get; set; }

    [DataType(DataType.Date)]
    public DateTime? RequestedCheckOut { get; set; }

    [Required, StringLength(1000)]
    public string Message { get; set; } = "";

    [Required, StringLength(20)]
    public string Status { get; set; } = "Pending";

    [StringLength(1000)]
    public string? StaffReply { get; set; }

    [StringLength(120)]
    public string? HandledBy { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }

    public Account? Account { get; set; }

    public Booking? Booking { get; set; }
}
