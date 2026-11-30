using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HotelManagement.Models;

[Table("DatPhong")]
public class Booking
{
    public int Id { get; set; }
    public string BookingCode { get; set; } = "";
    public int CustomerId { get; set; }
    public Customer Customer { get; set; } = new();
    [DataType(DataType.Date)] public DateTime CheckIn { get; set; }
    [DataType(DataType.Date)] public DateTime CheckOut { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    [StringLength(20)] public string Status { get; set; } = "Pending";
    public string? Note { get; set; }
    public List<BookingDetail> Details { get; set; } = new();
}
