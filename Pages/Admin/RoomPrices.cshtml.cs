using HotelManagement.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HotelManagement.Pages.Admin;

public class RoomPricesModel : PageModel
{
    [BindProperty(SupportsGet = true)] public string? Type { get; set; }
    public List<RoomCategoryItem> Rooms { get; private set; } = new();
    public List<string> Types { get; private set; } = new();
    public decimal LowestPrice => Rooms.Count == 0 ? 0 : Rooms.Min(room => room.PricePerNight);
    public decimal HighestPrice => Rooms.Count == 0 ? 0 : Rooms.Max(room => room.PricePerNight);
    public void OnGet()
    {
        var allRooms = HotelRoomCatalog.GetIndividualHotelRooms();
        Types = allRooms.Select(room => room.Name).Distinct().Order().ToList();
        Rooms = string.IsNullOrWhiteSpace(Type) ? allRooms : allRooms.Where(room => room.Name == Type).ToList();
        Rooms = Rooms.OrderBy(room => room.Name).ThenBy(room => room.PricePerNight).ThenBy(room => room.RoomNumber).ToList();
    }
}
