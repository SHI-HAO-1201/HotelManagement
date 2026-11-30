using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HotelManagement.Models;

[Table("KhachLuuTru")]
public class StayGuest
{
    public int Id { get; set; }

    public int StayId { get; set; }

    [Required, StringLength(120)]
    public string FullName { get; set; } = "";

    [Required, StringLength(30)]
    public string IdentityNumber { get; set; } = "";

    [Phone, StringLength(20)]
    public string? Phone { get; set; }

    [DataType(DataType.Date)]
    public DateTime? DateOfBirth { get; set; }

    [StringLength(60)]
    public string? Relationship { get; set; }

    public bool IsPrimaryGuest { get; set; }

    [StringLength(250)]
    public string? Note { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
