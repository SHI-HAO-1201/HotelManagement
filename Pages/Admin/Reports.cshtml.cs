using HotelManagement.Data;
using HotelManagement.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HotelManagement.Pages.Admin;

public class ReportsModel(BookingStore store) : PageModel
{
    [BindProperty(SupportsGet = true)] public DateTime From { get; set; } = DateTime.Today.AddMonths(-1);
    [BindProperty(SupportsGet = true)] public DateTime To { get; set; } = DateTime.Today.AddDays(1);
    public List<Booking> Rows { get; private set; } = new();
    public int Total => Rows.Count;
    public int Pending => Rows.Count(b => b.Status == "Pending");
    public int Confirmed => Rows.Count(b => b.Status == "Confirmed");
    public int Cancelled => Rows.Count(b => b.Status == "Cancelled");
    public int RoomNights => Rows.Where(b => b.Status != "Cancelled").Sum(b => b.Details.Count * Math.Max(0, (b.CheckOut.Date - b.CheckIn.Date).Days));
    public void OnGet()
    {
        if (From > To) (From, To) = (To, From);
        Rows = store.Bookings.Where(b => b.CreatedAt.Date >= From.Date && b.CreatedAt.Date <= To.Date)
            .OrderByDescending(b => b.CreatedAt).ToList();
    }
}
