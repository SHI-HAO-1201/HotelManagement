using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace HotelManagement.Models;

[Table("Quyen")]
public class Permission
{
    public int Id { get; set; }

    [Required, StringLength(60)]
    public string Code { get; set; } = "";

    [Required, StringLength(120)]
    public string Name { get; set; } = "";

    [Required, StringLength(60)]
    public string Module { get; set; } = "Hệ thống";

    [StringLength(300)]
    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;

    [JsonIgnore]
    public List<RolePermission> RolePermissions { get; set; } = new();
}
