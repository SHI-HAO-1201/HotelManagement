using System.ComponentModel.DataAnnotations;
using HotelManagement.Data;
using HotelManagement.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HotelManagement.Pages.User;

public class BookRoomModel(BookingStore store) : PageModel
{
    [BindProperty] public BookingInput Input { get; set; } = new() { CheckIn = DateTime.Today.AddDays(1), CheckOut = DateTime.Today.AddDays(2) };
    public List<RoomCategoryItem> Rooms { get; private set; } = new();
    public string? SuccessMessage { get; private set; }

    public void OnGet() => LoadRooms();
    public IActionResult OnPost()
    {
        LoadRooms();
        if (!ModelState.IsValid) return Page();
        var booking = store.CreateBooking(Input.FullName, Input.Phone, Input.Email, Input.CheckIn,
            Input.CheckOut, Input.RoomNumbers, Input.Note, out var error);
        if (booking == null) { ModelState.AddModelError(string.Empty, error!); return Page(); }
        SuccessMessage = $"Yêu cầu đã được gửi. Mã đặt phòng: {booking.BookingCode}. Khách sạn sẽ liên hệ xác nhận.";
        ModelState.Clear();
        Input = new BookingInput { CheckIn = DateTime.Today.AddDays(1), CheckOut = DateTime.Today.AddDays(2) };
        return Page();
    }
    private void LoadRooms()
    {
        var active = store.Bookings.Where(b => b.Status != "Cancelled" && b.CheckIn.Date < Input.CheckOut.Date && Input.CheckIn.Date < b.CheckOut.Date)
            .SelectMany(b => b.Details).Select(d => d.RoomNumber).ToHashSet();
        Rooms = RoomsModel.GetIndividualHotelRooms().Where(r => int.TryParse(r.RoomNumber, out var id) && !active.Contains(id)).OrderBy(r => r.RoomNumber).ToList();
    }
}

public class BookingInput
{
    [Required(ErrorMessage = "Vui lòng nhập họ tên.")]
    [StringLength(120)] public string FullName { get; set; } = "";
    [Required(ErrorMessage = "Vui lòng nhập số điện thoại.")]
    [Phone(ErrorMessage = "Số điện thoại không hợp lệ.")] public string Phone { get; set; } = "";
    [EmailAddress(ErrorMessage = "Email không hợp lệ.")] public string? Email { get; set; }
    [DataType(DataType.Date)] public DateTime CheckIn { get; set; }
    [DataType(DataType.Date)] public DateTime CheckOut { get; set; }
    [MinLength(1, ErrorMessage = "Vui lòng chọn ít nhất một phòng.")] public List<int> RoomNumbers { get; set; } = new();
    [StringLength(1000)] public string? Note { get; set; }
}
