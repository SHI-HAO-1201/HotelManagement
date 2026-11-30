using System.ComponentModel.DataAnnotations.Schema;

namespace HotelManagement.Models;

[Table("ChiTietDatPhong")]
public class BookingDetail
{
    public int Id { get; set; }
    public int BookingId { get; set; }
    public int RoomNumber { get; set; }
    public string RoomType { get; set; } = "";
    public decimal PricePerNight { get; set; }
}
