using System.Security.Claims;
using HotelManagement.Data;
using HotelManagement.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace HotelManagement.Pages.Admin;

public class BookingsModel(BookingStore store, HotelDbContext db) : PageModel
{
    public List<Booking> Bookings { get; private set; } = new();
    public List<SupportRequest> SupportRequests { get; private set; } = new();

    public async Task OnGetAsync() => await LoadAsync();

    public IActionResult OnPostStatus(int id, string status)
    {
        if (status is not ("Pending" or "Confirmed" or "Cancelled")) return BadRequest();
        TempData["Message"] = store.SetStatus(id, status) ? "Đã cập nhật trạng thái đặt phòng." : "Không tìm thấy đặt phòng.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostReplySupportAsync(int requestId, string status, string? staffReply)
    {
        if (status is not ("Pending" or "InProgress" or "Approved" or "Rejected"))
            return BadRequest();

        var req = await db.SupportRequests
            .Include(r => r.Booking!)
                .ThenInclude(b => b.Details)
            .FirstOrDefaultAsync(r => r.Id == requestId);

        if (req == null)
        {
            TempData["Error"] = "Không tìm thấy yêu cầu hỗ trợ.";
            return RedirectToPage();
        }

        if (status == "Approved" && req.Booking != null &&
            req.RequestedCheckIn.HasValue && req.RequestedCheckOut.HasValue)
        {
            var newIn = req.RequestedCheckIn.Value.Date;
            var newOut = req.RequestedCheckOut.Value.Date;
            var roomNumbers = req.Booking.Details.Select(d => d.RoomNumber).ToList();

            var hasConflict = await db.BookingDetails.AnyAsync(d =>
                roomNumbers.Contains(d.RoomNumber) &&
                d.BookingId != req.BookingId &&
                db.Bookings.Any(b =>
                    b.Id == d.BookingId &&
                    b.Status != "Cancelled" &&
                    b.CheckIn < newOut &&
                    newIn < b.CheckOut));

            if (hasConflict)
            {
                TempData["Error"] = $"Không thể duyệt đổi lịch cho đơn {req.BookingCode} vì phòng đã có khách đặt trong khoảng ngày {newIn:dd/MM/yyyy} – {newOut:dd/MM/yyyy}.";
                return RedirectToPage();
            }

            req.Booking.CheckIn = newIn;
            req.Booking.CheckOut = newOut;
        }

        req.Status = status;
        req.StaffReply = string.IsNullOrWhiteSpace(staffReply) ? req.StaffReply : staffReply.Trim();
        req.HandledBy = User.FindFirstValue("display_name") ?? User.Identity?.Name ?? "CSKH";
        req.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync();
        TempData["Message"] = $"Đã cập nhật phản hồi CSKH cho đơn {req.BookingCode}.";
        return RedirectToPage();
    }

    private async Task LoadAsync()
    {
        Bookings = store.Bookings.OrderByDescending(b => b.CreatedAt).ToList();
        SupportRequests = await db.SupportRequests
            .AsNoTracking()
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();
    }
}
