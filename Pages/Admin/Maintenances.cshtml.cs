using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using HotelManagement.Pages.User;

namespace HotelManagement.Pages.Admin;

public class MaintenancesModel : PageModel
{
    [BindProperty(SupportsGet = true)]
    public string? RoomNumber { get; set; }

    public List<RoomCategoryItem> Rooms { get; private set; } = new();
    public RoomCategoryItem? SelectedRoom { get; private set; }

    public void OnGet()
    {
        Rooms = HotelManagement.Pages.User.RoomsModel.GetIndividualHotelRooms();
        SelectedRoom = Rooms.FirstOrDefault(room => room.RoomNumber == RoomNumber);
    }
}
