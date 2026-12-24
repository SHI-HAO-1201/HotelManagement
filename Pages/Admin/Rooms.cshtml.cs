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
    public int CleaningCount { get; private set; }
    public int MaintenanceCount { get; private set; }
    public bool CanManageMaintenance => User.IsInRole("HOUSEKEEPING");
    private HashSet<int> OccupiedRoomNumbers { get; set; } = new();
    private HashSet<int> ReservedRoomNumbers { get; set; } = new();
    private HashSet<int> CleaningRoomNumbers { get; set; } = new();
    private HashSet<int> MaintenanceRoomNumbers { get; set; } = new();

    public async Task OnGetAsync()
    {
        var allRooms = HotelRoomCatalog.GetIndividualHotelRooms();
        var roomTypes = await db.RoomTypes.AsNoTracking().Where(type => type.IsActive).ToDictionaryAsync(type => type.Code);
        foreach (var room in allRooms)
        {
            if (!roomTypes.TryGetValue(room.Code, out var roomType)) continue;
            room.Name = roomType.Name;
            room.VietnameseTitle = roomType.VietnameseTitle;
            room.ViewDescription = roomType.ViewDescription;
        }
        var today = DateTime.Today;
        var activeRates = await db.RoomPrices.AsNoTracking().Include(price => price.Room)
            .Where(price => price.IsSeasonal && price.IsActive && price.EffectiveFrom <= today
                && (price.EffectiveTo == null || price.EffectiveTo >= today))
            .ToListAsync();
        RoomPricing.ApplySeasonalRates(allRooms, activeRates, today);
        OccupiedRoomNumbers = stayServiceStore.GetOccupiedRoomNumbers();
        CleaningRoomNumbers = stayServiceStore.GetCleaningRoomNumbers();
        ReservedRoomNumbers = bookingStore.GetBookedRoomNumbers(DateTime.Today, DateTime.Today.AddDays(1));
        MaintenanceRoomNumbers = maintenanceStore.GetRoomNumbers();
        MaintenanceRoomNumbers.UnionWith(bookingStore.GetRoomNumbersUnderMaintenance());
        var persistedRoomNumbers = await db.RoomMaintenances.AsNoTracking()
            .Where(item => item.MaintenanceType == "Room" && item.Status == "Open")
            .Select(item => item.Room!.RoomNumber)
            .ToListAsync();
        foreach (var roomNumber in persistedRoomNumbers)
        {
            if (int.TryParse(roomNumber, out var parsedRoomNumber))
                MaintenanceRoomNumbers.Add(parsedRoomNumber);
        }
        TotalRooms = allRooms.Count;
        MaintenanceCount = allRooms.Count(IsUnderMaintenance);
        OccupiedCount = allRooms.Count(room => !IsUnderMaintenance(room) && IsOccupied(room));
        CleaningCount = allRooms.Count(room => !IsUnderMaintenance(room) && !IsOccupied(room) && IsCleaning(room));
        var reservedCount = allRooms.Count(room => !IsUnderMaintenance(room) && !IsOccupied(room) && !IsCleaning(room) && IsReserved(room));
        AvailableCount = TotalRooms - MaintenanceCount - OccupiedCount - CleaningCount - reservedCount;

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

    public bool IsCleaning(RoomCategoryItem room) =>
        int.TryParse(room.RoomNumber, out var roomNumber) && CleaningRoomNumbers.Contains(roomNumber);

    public string GetStatusLabel(RoomCategoryItem room) => IsUnderMaintenance(room)
        ? "Đang bảo trì"
        : IsOccupied(room) ? "Đang sử dụng" : IsCleaning(room) ? "Đang dọn dẹp" : IsReserved(room) ? "Đã đặt" : "Còn trống";

    public string GetStatusClass(RoomCategoryItem room) => IsUnderMaintenance(room)
        ? "bg-warning-subtle text-warning-emphasis"
        : IsOccupied(room) ? "bg-danger-subtle text-danger"
        : IsCleaning(room) ? "bg-info-subtle text-info-emphasis"
        : IsReserved(room) ? "bg-warning-subtle text-warning-emphasis" : "bg-success-subtle text-success";

    public async Task<IActionResult> OnPostSetMaintenanceAsync(int roomNumber, bool underMaintenance)
    {
        if (!CanManageMaintenance) return Forbid();

        var validRoom = HotelRoomCatalog.GetIndividualHotelRooms().Any(room => room.RoomNumber == roomNumber.ToString());
        if (!validRoom) return NotFound();

        var room = await db.Rooms.SingleOrDefaultAsync(item => item.RoomNumber == roomNumber.ToString());
        if (room is null) return NotFound();

        var openRecords = await db.RoomMaintenances
            .Where(item => item.RoomId == room.Id && item.MaintenanceType == "Room" && item.Status == "Open")
            .OrderByDescending(item => item.StartedAt)
            .ToListAsync();

        if (underMaintenance && openRecords.Count == 0)
        {
            db.RoomMaintenances.Add(new HotelManagement.Models.RoomMaintenance
            {
                RoomId = room.Id,
                MaintenanceType = "Room",
                StartedAt = DateTime.UtcNow,
                Description = "Room marked for maintenance from the room dashboard.",
                Status = "Open"
            });
        }
        else if (!underMaintenance)
        {
            foreach (var record in openRecords)
            {
                record.EndedAt = DateTime.UtcNow;
                record.Status = "Completed";
            }
        }

        await db.SaveChangesAsync();
        maintenanceStore.SetMaintenance(roomNumber, underMaintenance);
        return RedirectToPage(new { Floor, Category });
    }
}
