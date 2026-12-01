using HotelManagement.Data;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace HotelManagement.Pages.User;

public class IndexModel(HotelDbContext db) : PageModel
{
    public DateTime CheckIn { get; set; } = DateTime.Today;
    public DateTime CheckOut { get; set; } = DateTime.Today.AddDays(1);
    public List<HomeRoomTypeSummary> RoomTypes { get; private set; } = new();
    public int TotalRoomCount => RoomTypes.Sum(roomType => roomType.RoomCount);
    public async Task OnGetAsync()
    {
        CheckIn = DateTime.Today;
        CheckOut = DateTime.Today.AddDays(1);
        var activeTypeCodes = await db.RoomTypes.AsNoTracking().Where(type => type.IsActive).Select(type => type.Code).ToHashSetAsync();
        var categories = HotelRoomCatalog.GetHotelRooms().Where(type => activeTypeCodes.Contains(type.Code)).ToList();
        var rooms = HotelRoomCatalog.GetIndividualHotelRooms().Where(room => activeTypeCodes.Contains(room.Code)).ToList();
        var seasonalRates = await db.RoomPrices.AsNoTracking().Include(price => price.Room)
            .Where(price => price.IsSeasonal && price.IsActive && price.EffectiveFrom <= CheckIn.Date
                && (price.EffectiveTo == null || price.EffectiveTo >= CheckIn.Date))
            .ToListAsync();
        RoomPricing.ApplySeasonalRates(rooms, seasonalRates, CheckIn);
        RoomTypes = categories.Select(category =>
        {
            var categoryRooms = rooms.Where(room => room.Code == category.Code).ToList();
            return new HomeRoomTypeSummary
            {
                Code = category.Code, Badge = category.Badge, Name = category.Name, FloorRange = category.FloorRange,
                RoomCount = categoryRooms.Count, MinArea = categoryRooms.Min(room => room.AreaSqm),
                MaxArea = categoryRooms.Max(room => room.AreaSqm), MaxGuests = categoryRooms.Max(room => room.MaxGuests),
                StartingPrice = categoryRooms.Min(room => room.PricePerNight), ViewDescription = category.ViewDescription,
                VisualTheme = category.VisualTheme, IconClass = category.IconClass, Highlights = category.Highlights
            };
        }).ToList();
    }
}

public class HomeRoomTypeSummary
{
    public string Code { get; set; } = "";
    public string Badge { get; set; } = "";
    public string Name { get; set; } = "";
    public string FloorRange { get; set; } = "";
    public int RoomCount { get; set; }
    public int MinArea { get; set; }
    public int MaxArea { get; set; }
    public int MaxGuests { get; set; }
    public decimal StartingPrice { get; set; }
    public string ViewDescription { get; set; } = "";
    public string VisualTheme { get; set; } = "suite-visual-1";
    public string IconClass { get; set; } = "bi-door-open";
    public List<string> Highlights { get; set; } = new();
}
