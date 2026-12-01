using System.ComponentModel.DataAnnotations;
using HotelManagement.Data;
using HotelManagement.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace HotelManagement.Pages.Admin;

public class RoomPricesModel(HotelDbContext db) : PageModel
{
    [BindProperty(SupportsGet = true)] public string? Type { get; set; }
    [BindProperty] public SeasonalPriceInput Seasonal { get; set; } = new();
    public List<RoomCategoryItem> Rooms { get; private set; } = new();
    public List<string> Types { get; private set; } = new();
    public List<SeasonalPriceSchedule> Schedules { get; private set; } = new();
    public string? Message { get; private set; }
    public string? Error { get; private set; }
    public decimal LowestPrice => Rooms.Count == 0 ? 0 : Rooms.Min(room => room.PricePerNight);
    public decimal HighestPrice => Rooms.Count == 0 ? 0 : Rooms.Max(room => room.PricePerNight);

    public async Task OnGetAsync() => await LoadPageAsync();

    public async Task<IActionResult> OnPostApplySeasonalAsync()
    {
        if (Seasonal.StartDate == default || Seasonal.EndDate.Date < Seasonal.StartDate.Date)
            ModelState.AddModelError("Seasonal.EndDate", "Ngày kết thúc phải từ ngày bắt đầu trở đi.");
        if (Seasonal.IncreasePercent is < 1 or > 300)
            ModelState.AddModelError("Seasonal.IncreasePercent", "Mức tăng phải từ 1% đến 300%.");
        if (string.IsNullOrWhiteSpace(Seasonal.Reason))
            ModelState.AddModelError("Seasonal.Reason", "Vui lòng nhập lý do áp dụng giá.");

        if (!ModelState.IsValid)
        {
            Error = "Thông tin chưa hợp lệ. Vui lòng kiểm tra lại.";
            await LoadPageAsync();
            return Page();
        }

        var start = Seasonal.StartDate.Date;
        var end = Seasonal.EndDate.Date;
        var reason = Seasonal.Reason.Trim();
        var overlaps = await db.RoomPrices.AnyAsync(price => price.IsSeasonal && price.IsActive
            && price.EffectiveFrom <= end
            && (price.EffectiveTo == null || price.EffectiveTo >= start));
        if (overlaps)
        {
            Error = "Khoảng ngày này trùng với một đợt giá đã áp dụng. Hãy chọn khoảng ngày khác.";
            await LoadPageAsync();
            return Page();
        }

        var catalogPrices = HotelRoomCatalog.GetIndividualHotelRooms()
            .ToDictionary(room => room.RoomNumber, room => room.PricePerNight, StringComparer.OrdinalIgnoreCase);
        var rooms = await db.Rooms.Include(room => room.Prices).ToListAsync();
        if (rooms.Count == 0)
        {
            Error = "Chưa có dữ liệu phòng trong cơ sở dữ liệu để áp dụng giá.";
            await LoadPageAsync();
            return Page();
        }

        foreach (var room in rooms)
        {
            var basePrice = room.Prices
                .Where(price => !price.IsSeasonal && price.EffectiveFrom.Date <= start)
                .OrderByDescending(price => price.EffectiveFrom)
                .Select(price => (decimal?)price.PricePerNight)
                .FirstOrDefault();
            if (basePrice is null && catalogPrices.TryGetValue(room.RoomNumber, out var catalogPrice))
                basePrice = catalogPrice;
            if (basePrice is null) continue;

            var adjustedPrice = decimal.Round(basePrice.Value * (1 + Seasonal.IncreasePercent / 100m), 0, MidpointRounding.AwayFromZero);
            room.Prices.Add(new RoomPrice
            {
                RateName = reason,
                IsSeasonal = true,
                IncreasePercent = Seasonal.IncreasePercent,
                PricePerNight = adjustedPrice,
                PriceRangeText = $"{adjustedPrice:N0}đ",
                EffectiveFrom = start,
                EffectiveTo = end
            });
        }

        await db.SaveChangesAsync();
        Message = $"Đã áp dụng tăng {Seasonal.IncreasePercent:N0}% cho {rooms.Count} phòng từ {start:dd/MM/yyyy} đến {end:dd/MM/yyyy}.";
        Seasonal = new SeasonalPriceInput { StartDate = DateTime.Today, EndDate = DateTime.Today.AddDays(1) };
        await LoadPageAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostRestoreSeasonalAsync(DateTime startDate, DateTime? endDate, decimal increasePercent, string reason)
    {
        var matches = db.RoomPrices.Where(price => price.IsSeasonal && price.IsActive
            && price.EffectiveFrom == startDate.Date
            && price.EffectiveTo == endDate
            && price.IncreasePercent == increasePercent
            && price.RateName == reason);
        var rates = await matches.ToListAsync();
        if (rates.Count == 0)
        {
            Error = "Đợt giá không còn hiệu lực hoặc không tìm thấy.";
        }
        else
        {
            foreach (var rate in rates) rate.IsActive = false;
            await db.SaveChangesAsync();
            Message = $"Đã ngừng đợt giá ‘{reason}’; giá phòng đã trở về mức gốc.";
        }

        await LoadPageAsync();
        return Page();
    }
    private async Task LoadPageAsync()
    {
        var allRooms = HotelRoomCatalog.GetIndividualHotelRooms();
        Types = allRooms.Select(room => room.Name).Distinct().Order().ToList();
        var today = DateTime.Today;
        var activeRates = await db.RoomPrices.AsNoTracking().Include(price => price.Room)
            .Where(price => price.IsSeasonal && price.IsActive && price.EffectiveFrom <= today
                && (price.EffectiveTo == null || price.EffectiveTo >= today))
            .ToListAsync();
        RoomPricing.ApplySeasonalRates(allRooms, activeRates, today);
        Rooms = string.IsNullOrWhiteSpace(Type) ? allRooms : allRooms.Where(room => room.Name == Type).ToList();
        Rooms = Rooms.OrderBy(room => room.Name).ThenBy(room => room.PricePerNight).ThenBy(room => room.RoomNumber).ToList();

        Schedules = await db.RoomPrices.AsNoTracking()
            .Where(price => price.IsSeasonal)
            .GroupBy(price => new { price.RateName, price.IncreasePercent, price.EffectiveFrom, price.EffectiveTo, price.IsActive })
            .Select(group => new SeasonalPriceSchedule
            {
                Reason = group.Key.RateName,
                IncreasePercent = group.Key.IncreasePercent,
                StartDate = group.Key.EffectiveFrom,
                EndDate = group.Key.EffectiveTo,
                RoomCount = group.Count(),
                IsActive = group.Key.IsActive
            })
            .OrderByDescending(schedule => schedule.StartDate)
            .ToListAsync();
    }
}

public class SeasonalPriceInput
{
    [DataType(DataType.Date)] public DateTime StartDate { get; set; } = DateTime.Today;
    [DataType(DataType.Date)] public DateTime EndDate { get; set; } = DateTime.Today.AddDays(1);
    [Range(1, 300)] public decimal IncreasePercent { get; set; } = 10;
    [Required, StringLength(80)] public string Reason { get; set; } = "";
}

public class SeasonalPriceSchedule
{
    public string Reason { get; set; } = "";
    public decimal IncreasePercent { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public int RoomCount { get; set; }
    public bool IsActive { get; set; }
}
