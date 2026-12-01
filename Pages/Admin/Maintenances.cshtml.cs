using HotelManagement.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace HotelManagement.Pages.Admin;

public class MaintenancesModel(RoomMaintenanceStore maintenanceStore, HotelDbContext db) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public string? RoomNumber { get; set; }

    public List<RoomCategoryItem> Rooms { get; private set; } = new();
    public RoomCategoryItem? SelectedRoom { get; private set; }
    public bool CanUpdateMaintenance => User.IsInRole("HOUSEKEEPING");
    public int ItemsNeedingMaintenance => SelectedRoom?.InventoryItems.Count(IsItemUnderMaintenance) ?? 0;

    public async Task OnGetAsync()
    {
        Rooms = HotelRoomCatalog.GetIndividualHotelRooms();
        var roomNumbers = await db.Rooms.AsNoTracking().Include(room => room.InventoryItems)
            .ToDictionaryAsync(room => room.RoomNumber);
        foreach (var room in Rooms)
        {
            if (roomNumbers.TryGetValue(room.RoomNumber, out var saved))
                room.InventoryItems = saved.InventoryItems.Select(item => new RoomInventoryItem(item.Category, item.Name, item.Quantity, item.Unit, item.IsEssential)).ToList();
        }
        SelectedRoom = Rooms.FirstOrDefault(room => room.RoomNumber == RoomNumber);
    }

    public bool IsItemUnderMaintenance(RoomInventoryItem item) =>
        int.TryParse(RoomNumber, out var roomNumber)
        && maintenanceStore.IsInventoryItemUnderMaintenance(roomNumber, item.Category, item.Name);

    public async Task<IActionResult> OnPostSetItemMaintenanceAsync(string roomNumber, string category, string itemName, bool needsMaintenance)
    {
        if (!User.IsInRole("HOUSEKEEPING")) return Forbid();
        if (!int.TryParse(roomNumber, out var roomCode)) return NotFound();
        var exists = await db.Rooms.AnyAsync(room => room.RoomNumber == roomNumber
            && room.InventoryItems.Any(item => item.Category == category && item.Name == itemName));
        if (!exists) return NotFound();
        maintenanceStore.SetInventoryItemUnderMaintenance(roomCode, category, itemName, needsMaintenance);
        return RedirectToPage(new { RoomNumber = roomNumber });
    }
}
