using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace HotelManagement.Models;

[Table("NhanVien")]
public class Employee
{
    public int Id { get; set; }

    [Required, StringLength(20)]
    public string EmployeeCode { get; set; } = "";

    [Required, StringLength(120)]
    public string FullName { get; set; } = "";

    [Required, StringLength(15)]
    public string Gender { get; set; } = "Nam";

    [DataType(DataType.Date)]
    public DateTime? DateOfBirth { get; set; }

    [Required, Phone, StringLength(20)]
    public string Phone { get; set; } = "";

    [EmailAddress, StringLength(160)]
    public string? Email { get; set; }

    [StringLength(20)]
    public string? IdentityNumber { get; set; }

    [Required, StringLength(80)]
    public string Department { get; set; } = "Lễ tân";

    [Required, StringLength(80)]
    public string Position { get; set; } = "Nhân viên";

    [DataType(DataType.Date)]
    public DateTime HireDate { get; set; } = DateTime.Today;

    [Required, StringLength(20)]
    public string Status { get; set; } = "Active";

    [StringLength(250)]
    public string? Address { get; set; }

    [StringLength(400)]
    public string? Note { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [JsonIgnore]
    public Account? Account { get; set; }
}
