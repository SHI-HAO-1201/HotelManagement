using HotelManagement.Models;

namespace HotelManagement.Data;

public static class RoomPricing
{
    public static void ApplySeasonalRates(IEnumerable<RoomCategoryItem> rooms, IEnumerable<RoomPrice> rates, DateTime checkIn)
    {
        var byRoom = rates
            .Where(rate => rate.IsSeasonal && rate.IsActive && rate.Room is not null
                && rate.EffectiveFrom.Date <= checkIn.Date
                && (rate.EffectiveTo == null || rate.EffectiveTo.Value.Date >= checkIn.Date))
            .GroupBy(rate => rate.Room!.RoomNumber, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.OrderByDescending(rate => rate.EffectiveFrom).First(), StringComparer.OrdinalIgnoreCase);

        foreach (var room in rooms)
        {
            if (!byRoom.TryGetValue(room.RoomNumber, out var rate)) continue;
            room.PricePerNight = rate.PricePerNight;
            room.PriceAdjustmentReason = rate.RateName;
            room.PriceIncreasePercent = rate.IncreasePercent;
        }
    }
}
