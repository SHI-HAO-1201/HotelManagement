using HotelManagement.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HotelManagement.Pages.Admin;

public class RoomsModel(HotelDbContext db, StayServiceStore stayServiceStore, BookingStore bookingStore, RoomMaintenanceStore maintenanceStore) : PageModel
{
    [BindProperty(SupportsGet = true)] public int Floor { get; set; }
    [BindProperty(SupportsGet = true)] public string? Category { get; set; }
    public List<RoomCategoryItem> Rooms { get; private set; } = new();
    public int TotalRooms { get; private set; }
    public int AvailableCount { get; private set; }
    public int OccupiedCount { get; private set; }
    public int MaintenanceCount { get; private set; }
    public bool CanManageMaintenance => User.IsInRole("HOUSEKEEPING");
    private HashSet<int> OccupiedRoomNumbers { get; set; } = new();
    private HashSet<int> ReservedRoomNumbers { get; set; } = new();
    private HashSet<int> MaintenanceRoomNumbers { get; set; } = new();

    public async Task OnGetAsync()
    {
        var allRooms = HotelRoomCatalog.GetIndividualHotelRooms();
        var today = DateTime.Today;
        var activeRates = await db.RoomPrices.AsNoTracking().Include(price => price.Room)
            .Where(price => price.IsSeasonal && price.IsActive && price.EffectiveFrom <= today
                && (price.EffectiveTo == null || price.EffectiveTo >= today))
            .ToListAsync();
        RoomPricing.ApplySeasonalRates(allRooms, activeRates, today);
        OccupiedRoomNumbers = stayServiceStore.GetOccupiedRoomNumbers();
        ReservedRoomNumbers = bookingStore.GetBookedRoomNumbers(DateTime.Today, DateTime.Today.AddDays(1));
        MaintenanceRoomNumbers = maintenanceStore.GetRoomNumbers();
        MaintenanceRoomNumbers.UnionWith(bookingStore.GetRoomNumbersUnderMaintenance());
        TotalRooms = allRooms.Count;
        MaintenanceCount = allRooms.Count(IsUnderMaintenance);
        OccupiedCount = allRooms.Count(room => !IsUnderMaintenance(room) && (IsOccupied(room) || IsReserved(room)));
        AvailableCount = TotalRooms - MaintenanceCount - OccupiedCount;

        IEnumerable<RoomCategoryItem> query = allRooms;
        if (Floor is >= 3 and <= 7) query = query.Where(room => room.Floor == Floor);
        if (!string.IsNullOrWhiteSpace(Category) && Category != "ALL")
            query = query.Where(room => room.Code.Equals(Category, StringComparison.OrdinalIgnoreCase));
        Rooms = query.OrderBy(room => room.Floor).ThenBy(room => room.RoomNumber).ToList();
    }

    public bool IsUnderMaintenance(RoomCategoryItem room) =>
        int.TryParse(room.RoomNumber, out var roomNumber) && MaintenanceRoomNumbers.Contains(roomNumber);

    public bool IsOccupied(RoomCategoryItem room) =>
        int.TryParse(room.RoomNumber, out var roomNumber) && OccupiedRoomNumbers.Contains(roomNumber);

    public bool IsReserved(RoomCategoryItem room) =>
        int.TryParse(room.RoomNumber, out var roomNumber) && ReservedRoomNumbers.Contains(roomNumber);

    public string GetStatusLabel(RoomCategoryItem room) => IsUnderMaintenance(room)
        ? "Đang bảo trì"
        : IsOccupied(room) ? "Đang sử dụng" : IsReserved(room) ? "Đã đặt" : "Còn trống";

    public string GetStatusClass(RoomCategoryItem room) => IsUnderMaintenance(room)
        ? "bg-warning-subtle text-warning-emphasis"
        : IsOccupied(room) || IsReserved(room) ? "bg-danger-subtle text-danger" : "bg-success-subtle text-success";

    public IActionResult OnPostSetMaintenance(int roomNumber, bool underMaintenance)
    {
        var validRoom = HotelRoomCatalog.GetIndividualHotelRooms().Any(room => room.RoomNumber == roomNumber.ToString());
        if (validRoom) maintenanceStore.SetMaintenance(roomNumber, underMaintenance);
        return RedirectToPage(new { Floor, Category });
    }
}
