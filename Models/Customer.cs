using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HotelManagement.Models;

[Table("KhachHang")]
public class Customer
{
    public int Id { get; set; }
    [Required, StringLength(120)] public string FullName { get; set; } = "";
    [Required, Phone, StringLength(20)] public string Phone { get; set; } = "";
    [EmailAddress, StringLength(160)] public string? Email { get; set; }
    [StringLength(20)] public string? IdentityNumber { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
