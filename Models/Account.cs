using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace HotelManagement.Models;

[Table("TaiKhoan")]
public class Account
{
    public int Id { get; set; }

    [Required, StringLength(50)]
    public string Username { get; set; } = "";

    [JsonIgnore]
    [Required, StringLength(256)]
    public string PasswordHash { get; set; } = "";

    [Required, StringLength(120)]
    public string DisplayName { get; set; } = "";

    [EmailAddress, StringLength(160)]
    public string? Email { get; set; }

    public int RoleId { get; set; }

    public int? EmployeeId { get; set; }

    public int? CustomerId { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime? LastLoginAt { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Role? Role { get; set; }

    public Employee? Employee { get; set; }

    public Customer? Customer { get; set; }
}
