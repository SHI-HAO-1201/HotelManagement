using HotelManagement.Data;
using HotelManagement.Models;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace HotelManagement.Pages.Admin;

public class MaintenancesModel(HotelDbContext db) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public string? RoomNumber { get; set; }

    public List<RoomCategoryItem> Rooms { get; private set; } = new();
    public RoomCategoryItem? SelectedRoom { get; private set; }
    public bool CanUpdateMaintenance => User.IsInRole("HOUSEKEEPING") ||
        User.Claims.Any(claim => claim.Type == ClaimTypes.Role &&
            string.Equals(claim.Value.Trim(), "HOUSEKEEPING", StringComparison.OrdinalIgnoreCase));
    public int ItemsNeedingMaintenance => SelectedRoom?.InventoryItems.Count(IsItemUnderMaintenance) ?? 0;

    public async Task OnGetAsync()
    {
        Rooms = HotelRoomCatalog.GetIndividualHotelRooms();
        var roomNumbers = await db.Rooms.AsNoTracking()
            .Include(room => room.InventoryItems.Where(item => item.Status == RoomInventoryStatus.Installed))
            .ToDictionaryAsync(room => room.RoomNumber);
        foreach (var room in Rooms)
        {
            if (roomNumbers.TryGetValue(room.RoomNumber, out var saved))
                room.InventoryItems = saved.InventoryItems.Select(item => new RoomInventoryItem(item.Category, item.Name, item.Quantity, item.Unit, item.IsEssential, item.NeedsMaintenance, item.Id)).ToList();
        }
        SelectedRoom = Rooms.FirstOrDefault(room => room.RoomNumber == RoomNumber);
    }

    public bool IsItemUnderMaintenance(RoomInventoryItem item) => item.NeedsMaintenance;

    public async Task<IActionResult> OnPostSetItemMaintenanceAsync(
        string roomNumber, int assetId, string category, string itemName)
    {
        if (!CanUpdateMaintenance) return Forbid();
        if (!int.TryParse(roomNumber, out _)) return NotFound();

        var room = await db.Rooms.Include(x => x.InventoryItems)
            .FirstOrDefaultAsync(x => x.RoomNumber == roomNumber);
        if (room is null) return NotFound();

        var asset = assetId > 0
            ? room.InventoryItems.FirstOrDefault(item => item.Id == assetId)
            : room.InventoryItems.FirstOrDefault(item => item.Category == category && item.Name == itemName);

        // Catalog fallback: older databases can have a room row without all of its
        // inventory assets. Create the missing row from the known room catalog once.
        if (asset is null && assetId <= 0)
        {
            var catalogItem = HotelRoomCatalog.GetIndividualHotelRooms()
                .FirstOrDefault(item => item.RoomNumber == roomNumber)?
                .InventoryItems.FirstOrDefault(item => item.Category == category && item.Name == itemName);
            if (catalogItem is null) return NotFound();

            asset = new RoomInventoryAsset
            {
                RoomId = room.Id,
                Category = catalogItem.Category,
                Name = catalogItem.Name,
                Quantity = catalogItem.Quantity,
                Unit = catalogItem.Unit,
                IsEssential = catalogItem.IsEssential
            };
            room.InventoryItems.Add(asset);
        }

        if (asset is null) return NotFound();

        asset.NeedsMaintenance = !asset.NeedsMaintenance;
        var openMaintenance = await db.RoomMaintenances
            .Where(item => item.RoomId == room.Id && item.MaintenanceType == "Asset"
                && item.Description == asset.Name && item.Status == "Open")
            .OrderByDescending(item => item.StartedAt)
            .FirstOrDefaultAsync();
        if (asset.NeedsMaintenance && openMaintenance is null)
        {
            db.RoomMaintenances.Add(new RoomMaintenance
            {
                RoomId = room.Id,
                MaintenanceType = "Asset",
                StartedAt = DateTime.UtcNow,
                Description = asset.Name,
                Status = "Open"
            });
        }
        else if (!asset.NeedsMaintenance && openMaintenance is not null)
        {
            openMaintenance.EndedAt = DateTime.UtcNow;
            openMaintenance.Status = "Completed";
        }
        await db.SaveChangesAsync();
        return RedirectToPage(new { RoomNumber = roomNumber });
    }
}
