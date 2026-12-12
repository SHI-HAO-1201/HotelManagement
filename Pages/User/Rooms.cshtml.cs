using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using HotelManagement.Data;
using HotelManagement.Models;
using Microsoft.EntityFrameworkCore;

namespace HotelManagement.Pages.User;

public class RoomsModel(BookingStore bookingStore, HotelDbContext db, RoomMaintenanceStore maintenanceStore) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public DateTime CheckIn { get; set; } = DateTime.Today;

    [BindProperty(SupportsGet = true)]
    public DateTime CheckOut { get; set; } = DateTime.Today.AddDays(1);

    [BindProperty(SupportsGet = true)]
    public int Guests { get; set; }

    [BindProperty(SupportsGet = true)]
    public int Floor { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Category { get; set; } = "ALL";

    [BindProperty(SupportsGet = true)]
    public string? SortBy { get; set; }

    public List<RoomCategoryItem> Rooms { get; set; } = new();
    public Dictionary<string, List<RoomGalleryImage>> GalleryByRoom { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public async Task OnGetAsync()
    {
        if (CheckIn < DateTime.Today) CheckIn = DateTime.Today;
        if (CheckOut <= CheckIn) CheckOut = CheckIn.AddDays(1);
        if (Floor is < 3 or > 7) Floor = 0;
        if (Guests is < 0 or > 5) Guests = 0;

        Category = Category?.Trim().ToUpperInvariant();
        if (Category is not ("ALL" or "STANDARD" or "SUPERIOR" or "DELUXE" or "PREMIER" or "SUITE"))
        {
            Category = "ALL";
        }

        if (SortBy is not (null or "" or "price_asc" or "price_desc" or "area_desc"))
        {
            SortBy = null;
        }

var bookedRoomNumbers = bookingStore.GetUnavailableRoomNumbers(CheckIn, CheckOut);
        var maintenanceRoomNumbers = maintenanceStore.GetRoomNumbers();
        maintenanceRoomNumbers.UnionWith(bookingStore.GetRoomNumbersUnderMaintenance());
        var activeTypeCodes = await db.RoomTypes.AsNoTracking().Where(type => type.IsActive).Select(type => type.Code).ToHashSetAsync();
        var allRooms = HotelRoomCatalog.GetIndividualHotelRooms().Where(room => activeTypeCodes.Contains(room.Code)).ToList();
        var seasonalRates = await db.RoomPrices.AsNoTracking().Include(price => price.Room)
            .Where(price => price.IsSeasonal && price.IsActive && price.EffectiveFrom <= CheckIn.Date
                && (price.EffectiveTo == null || price.EffectiveTo >= CheckIn.Date))
            .ToListAsync();
        RoomPricing.ApplySeasonalRates(allRooms, seasonalRates, CheckIn);
        var storedRooms = await db.Rooms.AsNoTracking().Include(room => room.InventoryItems.Where(item => item.Status == RoomInventoryStatus.Installed)).ToDictionaryAsync(room => room.RoomNumber);
        var galleryByRoom = (await db.RoomGalleryImages.AsNoTracking()
                .Include(image => image.Room)
                .OrderBy(image => image.SortOrder)
                .ToListAsync())
            .Where(image => image.Room is not null)
            .GroupBy(image => image.Room!.RoomNumber, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.ToList(), StringComparer.OrdinalIgnoreCase);
        GalleryByRoom = galleryByRoom;
        foreach (var room in allRooms)
        {
            var roomNumber = int.Parse(room.RoomNumber);
            room.IsUnderMaintenance = maintenanceRoomNumbers.Contains(roomNumber);
            room.IsAvailable = !bookedRoomNumbers.Contains(roomNumber) && !maintenanceRoomNumbers.Contains(roomNumber);
            if (storedRooms.TryGetValue(room.RoomNumber, out var storedRoom))
            {
                room.InventoryItems = storedRoom.InventoryItems.Select(item => new RoomInventoryItem(item.Category, item.Name, item.Quantity, item.Unit, item.IsEssential)).ToList();
                room.Highlights = room.InventoryItems.Take(4).Select(item => item.Name).ToList();
            }
        }

        var query = allRooms.AsEnumerable();

        if (Guests > 0)
        {
            query = Guests == 5
                ? query.Where(r => r.IsFamilyRoom)
                : query.Where(r => r.MaxGuests == Guests);
        }

        if (Floor != 0)
        {
            query = query.Where(r => r.Floor == Floor);
        }

        if (!string.IsNullOrWhiteSpace(Category) && Category != "ALL")
        {
            query = query.Where(r => r.Code.Equals(Category, StringComparison.OrdinalIgnoreCase));
        }

        query = SortBy switch
        {
            "price_asc" => query.OrderBy(r => r.PricePerNight),
            "price_desc" => query.OrderByDescending(r => r.PricePerNight),
            "area_desc" => query.OrderByDescending(r => r.AreaSqm),
            _ => query.OrderBy(r => r.Floor).ThenBy(r => int.Parse(r.RoomNumber))
        };

        Rooms = query.ToList();
    }
}
