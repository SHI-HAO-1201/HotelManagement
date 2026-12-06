using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HotelManagement.Models;

[Table("LuuTru")]
public class Stay
{
    public int Id { get; set; }

    [Required, StringLength(24)]
    public string StayCode { get; set; } = "";

    public int? BookingId { get; set; }

    [StringLength(24)]
    public string? BookingCode { get; set; }

    public int? CustomerId { get; set; }

    [Required, StringLength(120)]
    public string PrimaryGuestName { get; set; } = "";

    [Required, Phone, StringLength(20)]
    public string PrimaryGuestPhone { get; set; } = "";

    [EmailAddress, StringLength(160)]
    public string? PrimaryGuestEmail { get; set; }

    public int RoomNumber { get; set; }

    [StringLength(40)]
    public string RoomType { get; set; } = "";

    [Column(TypeName = "decimal(18,2)")]
    public decimal PricePerNight { get; set; }

    public DateTime ActualCheckIn { get; set; } = DateTime.UtcNow;

    [DataType(DataType.Date)]
    public DateTime ExpectedCheckOut { get; set; } = DateTime.Today.AddDays(1);

    public DateTime? ActualCheckOut { get; set; }

    public DateTime? CleaningUntil { get; set; }

    [Required, StringLength(20)]
    public string Status { get; set; } = "CheckedIn";

    [StringLength(500)]
    public string? Note { get; set; }

    public Booking? Booking { get; set; }
    public Customer? Customer { get; set; }
    public InvoiceDetail? InvoiceDetail { get; set; }
    public List<StayGuest> Guests { get; set; } = new();
    public List<ServiceUsage> ServiceUsages { get; set; } = new();
}
