using Microsoft.AspNetCore.Mvc.RazorPages;
using HotelManagement.Pages.User;

namespace HotelManagement.Pages.Admin;

public class RoomStatusModel : PageModel
{
    public List<RoomCategoryItem> Rooms { get; private set; } = new();
    public int AvailableCount => Rooms.Count(room => room.IsAvailable);

    public void OnGet()
    {
        Rooms = HotelManagement.Pages.User.RoomsModel.GetIndividualHotelRooms();
    }
}