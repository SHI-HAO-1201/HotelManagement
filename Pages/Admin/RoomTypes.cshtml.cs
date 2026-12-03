using System.Globalization;
using HotelManagement.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace HotelManagement.Pages.Admin;

public class RoomTypesModel(HotelDbContext db, BookingStore bookingStore, RoomMaintenanceStore maintenanceStore, StayServiceStore stayStore) : PageModel
{
    public List<RoomTypeRecord> RoomTypes { get; set; } = new();

    [TempData]
    public string? StatusMessage { get; set; }

    public int TotalConfiguredRooms => RoomTypes.Sum(x => x.TotalRooms);
    public int TotalAvailableRooms => RoomTypes.Sum(x => x.AvailableRooms);

    public async Task OnGetAsync()
    {
        var configuredTypes = await db.RoomTypes.AsNoTracking().Where(type => type.IsActive).ToDictionaryAsync(type => type.Code);
        var today = DateTime.Today;
        var rates = await db.RoomPrices.AsNoTracking().Include(price => price.Room)
            .Where(price => price.IsSeasonal && price.IsActive && price.EffectiveFrom <= today
                && (price.EffectiveTo == null || price.EffectiveTo >= today))
            .ToListAsync();
        var unavailableRooms = bookingStore.GetUnavailableRoomNumbers(DateTime.Today, DateTime.Today.AddDays(1));
        unavailableRooms.UnionWith(stayStore.GetOccupiedRoomNumbers());
        unavailableRooms.UnionWith(stayStore.GetCleaningRoomNumbers());
        unavailableRooms.UnionWith(maintenanceStore.GetRoomNumbers());
        unavailableRooms.UnionWith(bookingStore.GetRoomNumbersUnderMaintenance());
        var rooms = HotelRoomCatalog.GetIndividualHotelRooms();
        RoomPricing.ApplySeasonalRates(rooms, rates, today);
        RoomTypes = BuildDefaultRoomTypes(unavailableRooms, rooms).Where(type => configuredTypes.ContainsKey(type.Code)).ToList();
        foreach (var type in RoomTypes)
        {
            var configured = configuredTypes[type.Code];
            type.Name = configured.Name;
            type.VietnameseTitle = configured.VietnameseTitle;
            type.ViewDescription = configured.ViewDescription;
            type.MaxGuests = configured.MaxGuests;
            type.CapacityText = configured.CapacityText;
            type.BedConfig = configured.BedConfig;
            type.Highlights = configured.HighlightsText.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
        }
    }

    public IActionResult OnPostSave(
        string code,
        string name,
        string vietnameseTitle,
        int areaSqm,
        int maxGuests,
        string capacityText,
        string bedConfig,
        string viewDescription,
        decimal basePrice,
        string priceRangeText,
        int totalRooms,
        string highlightsText)
    {
        var unavailableRooms = bookingStore.GetUnavailableRoomNumbers(DateTime.Today, DateTime.Today.AddDays(1));
        unavailableRooms.UnionWith(stayStore.GetOccupiedRoomNumbers());
        unavailableRooms.UnionWith(stayStore.GetCleaningRoomNumbers());
        unavailableRooms.UnionWith(maintenanceStore.GetRoomNumbers());
        unavailableRooms.UnionWith(bookingStore.GetRoomNumbersUnderMaintenance());
        var list = BuildDefaultRoomTypes(unavailableRooms);
        var existing = list.FirstOrDefault(x => x.Code.Equals(code, StringComparison.OrdinalIgnoreCase));

        var parsedHighlights = (highlightsText ?? "")
            .Split(new[] { '\n', ';' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(s => s.Trim())
            .Where(s => !string.IsNullOrEmpty(s))
            .ToList();

        if (existing != null)
        {
            existing.Name = name.Trim();
            existing.VietnameseTitle = vietnameseTitle.Trim();
            existing.AreaSqm = Math.Max(15, areaSqm);
            existing.MaxGuests = Math.Max(1, maxGuests);
            existing.CapacityText = capacityText.Trim();
            existing.BedConfig = bedConfig.Trim();
            existing.ViewDescription = viewDescription.Trim();
            existing.BasePricePerNight = Math.Max(100_000, basePrice);
            existing.PriceRangeText = priceRangeText.Trim();
            existing.TotalRooms = Math.Max(1, totalRooms);
            if (parsedHighlights.Any())
            {
                existing.Highlights = parsedHighlights;
            }
            StatusMessage = $"Đã cập nhật thông tin loại phòng \"{existing.Name}\" ({existing.Code}).";
        }
        else
        {
            var newCode = string.IsNullOrWhiteSpace(code)
                ? $"TYPE_{list.Count + 1}"
                : code.Trim().ToUpperInvariant();

            list.Add(new RoomTypeRecord
            {
                Code = newCode,
                Name = name.Trim(),
                VietnameseTitle = vietnameseTitle.Trim(),
                AreaSqm = Math.Max(15, areaSqm),
                MaxGuests = Math.Max(1, maxGuests),
                CapacityText = capacityText.Trim(),
                BedConfig = bedConfig.Trim(),
                ViewDescription = viewDescription.Trim(),
                BasePricePerNight = Math.Max(100_000, basePrice),
                PriceRangeText = priceRangeText.Trim(),
                TotalRooms = Math.Max(1, totalRooms),
                AvailableRooms = Math.Max(1, totalRooms),
                Highlights = parsedHighlights.Any() ? parsedHighlights : new() { "Điều hòa 2 chiều", "Smart TV", "Wi-Fi riêng từng tầng" }
            });
            StatusMessage = $"Đã thêm loại phòng mới \"{name.Trim()}\" ({newCode}).";
        }

        var savedCode = existing?.Code ?? (string.IsNullOrWhiteSpace(code) ? $"TYPE_{list.Count}" : code.Trim().ToUpperInvariant());
        var savedType = db.RoomTypes.FirstOrDefault(type => type.Code == savedCode);
        if (savedType != null)
        {
            savedType.Name = name.Trim();
            savedType.VietnameseTitle = vietnameseTitle.Trim();
            savedType.DefaultAreaSqm = Math.Max(15, areaSqm);
            savedType.MaxGuests = Math.Max(1, maxGuests);
            savedType.CapacityText = capacityText.Trim();
            savedType.BedConfig = bedConfig.Trim();
            savedType.ViewDescription = viewDescription.Trim();
            savedType.BasePricePerNight = Math.Max(100_000, basePrice);
            savedType.PriceRangeText = priceRangeText.Trim();
            savedType.TotalRooms = Math.Max(1, totalRooms);
            if (parsedHighlights.Any()) savedType.HighlightsText = string.Join(';', parsedHighlights);
            db.SaveChanges();
        }

        RoomTypes = list;
        return Page();
    }

    public async Task<IActionResult> OnPostDeleteAsync(string code)
    {
        var roomType = await db.RoomTypes.FirstOrDefaultAsync(type => type.Code == code && type.IsActive);
        if (roomType is null) return NotFound();

        roomType.IsActive = false;
        await db.SaveChangesAsync();
        StatusMessage = $"Đã ẩn hạng phòng {roomType.Name}. Các phòng và vật dụng liên quan vẫn được giữ nguyên.";
        return RedirectToPage();
    }
    public static List<RoomTypeRecord> BuildDefaultRoomTypes(HashSet<int>? unavailableRoomNumbers = null, List<RoomCategoryItem>? individualRooms = null)
    {
        var categories = HotelRoomCatalog.GetHotelRooms();
        var allRooms = individualRooms ?? HotelRoomCatalog.GetIndividualHotelRooms();

        return categories.Select(category =>
        {
            var rooms = allRooms.Where(room => room.Code == category.Code).ToList();
            if (unavailableRoomNumbers is not null)
            {
                foreach (var room in rooms)
                    room.IsAvailable = !unavailableRoomNumbers.Contains(int.Parse(room.RoomNumber));
            }
            var configurations = rooms
                .GroupBy(room => new { room.CapacityText, room.MaxGuests, room.BedConfig })
                .Select(group =>
                {
                    var groupRooms = group.ToList();
                    return new RoomConfigurationRecord
                    {
                        CapacityText = group.Key.CapacityText,
                        MaxGuests = group.Key.MaxGuests,
                        BedConfig = group.Key.BedConfig,
                        MinAreaSqm = groupRooms.Min(room => room.AreaSqm),
                        MaxAreaSqm = groupRooms.Max(room => room.AreaSqm),
                        RoomCount = groupRooms.Count,
                        AvailableCount = groupRooms.Count(room => room.IsAvailable),
                        MinPrice = groupRooms.Min(room => room.PricePerNight),
                        MaxPrice = groupRooms.Max(room => room.PricePerNight)
                    };
                })
                .OrderBy(configuration => configuration.MaxGuests)
                .ThenBy(configuration => configuration.BedConfig)
                .ToList();

            var minPrice = rooms.Min(room => room.PricePerNight);
            var maxPrice = rooms.Max(room => room.PricePerNight);
            return new RoomTypeRecord
            {
                Code = category.Code,
                Badge = category.Badge,
                Name = category.Name,
                VietnameseTitle = category.VietnameseTitle,
                AreaSqm = rooms.Min(room => room.AreaSqm),
                MaxGuests = rooms.Max(room => room.MaxGuests),
                CapacityText = string.Join(", ", configurations.Select(item => item.CapacityText).Distinct()),
                BedConfig = string.Join("; ", configurations.Select(item => item.BedConfig).Distinct()),
                ViewDescription = category.ViewDescription,
                BasePricePerNight = minPrice,
                PriceRangeText = FormatPriceRange(minPrice, maxPrice),
                TotalRooms = rooms.Count,
                AvailableRooms = rooms.Count(room => room.IsAvailable),
                Highlights = category.Highlights,
                Configurations = configurations
            };
        }).ToList();
    }

    private static string FormatPriceRange(decimal min, decimal max)
    {
        var culture = CultureInfo.GetCultureInfo("vi-VN");
        var minText = min.ToString("N0", culture);
        return min == max ? $"{minText}đ" : $"{minText}đ – {max.ToString("N0", culture)}đ";
    }
}

public class RoomTypeRecord
{
    public string Code { get; set; } = "";
    public string Badge { get; set; } = "";
    public string Name { get; set; } = "";
    public string VietnameseTitle { get; set; } = "";
    public int AreaSqm { get; set; }
    public int MaxGuests { get; set; }
    public string CapacityText { get; set; } = "";
    public string BedConfig { get; set; } = "";
    public string ViewDescription { get; set; } = "";
    public decimal BasePricePerNight { get; set; }
    public string PriceRangeText { get; set; } = "";
    public int TotalRooms { get; set; }
    public int AvailableRooms { get; set; }
    public List<string> Highlights { get; set; } = new();
    public List<RoomConfigurationRecord> Configurations { get; set; } = new();
}
public class RoomConfigurationRecord
{
    public string CapacityText { get; set; } = "";
    public int MaxGuests { get; set; }
    public string BedConfig { get; set; } = "";
    public int MinAreaSqm { get; set; }
    public int MaxAreaSqm { get; set; }
    public int RoomCount { get; set; }
    public int AvailableCount { get; set; }
    public decimal MinPrice { get; set; }
    public decimal MaxPrice { get; set; }
}
