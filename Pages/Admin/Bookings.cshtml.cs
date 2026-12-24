using HotelManagement.Data;
using HotelManagement.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HotelManagement.Pages.Admin;

public class BookingsModel(BookingStore store) : PageModel
{
    public List<Booking> Bookings { get; private set; } = new();
    public void OnGet() => Load();
    public IActionResult OnPostStatus(int id, string status)
    {
        if (status is not ("Pending" or "Confirmed" or "Cancelled")) return BadRequest();
        if (store.SetStatus(id, status, out var error))
            TempData["Message"] = "Đã cập nhật trạng thái đặt phòng.";
        else
            TempData["Error"] = error ?? "Không tìm thấy đặt phòng.";
        return RedirectToPage();
    }
    private void Load() => Bookings = store.Bookings.OrderByDescending(b => b.CreatedAt).ToList();
}
