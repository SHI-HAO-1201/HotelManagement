using HotelManagement.Data;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HotelManagement.Pages.Admin;

public class IndexModel : PageModel
{
    public int TotalRooms { get; set; }
    public int AvailableRooms { get; set; }
    public int OccupiedRooms { get; set; }
    public int CleaningRooms { get; set; }
    public int RoomTypeCount { get; set; } = 5;

    public string[] MonthlyLabels { get; set; } =
        { "T1", "T2", "T3", "T4", "T5", "T6", "T7", "T8", "T9", "T10", "T11", "T12" };

    public decimal[] MonthlyRevenue { get; set; } = new decimal[12];

    public string[] WeeklyLabels { get; set; } =
        { "T2", "T3", "T4", "T5", "T6", "T7", "CN" };

    public decimal[] WeeklyRevenue { get; set; } = new decimal[7];

    public void OnGet()
    {
        var all60Rooms = HotelRoomCatalog.GetIndividualHotelRooms();
        TotalRooms = all60Rooms.Count;
        AvailableRooms = all60Rooms.Count(room => room.IsAvailable);
        OccupiedRooms = all60Rooms.Count(room => !room.IsAvailable);
        CleaningRooms = 0;
        RoomTypeCount = all60Rooms.Select(room => room.Code).Distinct().Count();
    }
}