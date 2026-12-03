using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HotelManagement.Models;

[Table("VatDungPhong")]
public class RoomInventoryAsset
{
    public int Id { get; set; }
    public int RoomId { get; set; }

    [Required, StringLength(80)]
    public string Category { get; set; } = "";

    [Required, StringLength(160)]
    public string Name { get; set; } = "";

    public int Quantity { get; set; }

    public bool IsEssential { get; set; }

    [Required, StringLength(30)]
    public string Status { get; set; } = RoomInventoryStatus.Installed;

    [Required, StringLength(30)]
    public string Unit { get; set; } = "";

    public bool NeedsMaintenance { get; set; }
    public Room? Room { get; set; }
}

public static class RoomInventoryStatus
{
    public const string Installed = "Đã trang bị";
    public const string NeedsAddition = "Cần bổ sung";
}
