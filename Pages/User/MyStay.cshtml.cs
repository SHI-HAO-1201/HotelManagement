using HotelManagement.Data;
using HotelManagement.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HotelManagement.Pages.User;

public class MyStayModel(StayServiceStore stayStore, BookingStore bookingStore) : PageModel
{
    [BindProperty(SupportsGet = true)] public string? Lookup { get; set; }
    [BindProperty(SupportsGet = true)] public string? Phone { get; set; }

    public List<Stay> MatchedStays { get; private set; } = new();
    public List<Booking> MatchedBookings { get; private set; } = new();
    public List<ServiceItem> ActiveServices { get; private set; } = new();

    [BindProperty] public int RequestStayId { get; set; }
    [BindProperty] public int RequestServiceId { get; set; }
    [BindProperty] public int RequestQuantity { get; set; } = 1;
    [BindProperty] public string? RequestNote { get; set; }

    public void OnGet() => Load();

    public IActionResult OnPostRequestService()
    {
        if (!CanAccessStay(RequestStayId)) return Forbid();

        var created = stayStore.AddUsage(RequestStayId, RequestServiceId, RequestQuantity, RequestNote, "Pending", out var error);
        if (created == null)
            TempData["Error"] = error ?? "Không thể gửi yêu cầu dịch vụ.";
        else
            TempData["Message"] = $"Đã gửi yêu cầu dịch vụ \"{created.ServiceName}\" (x{created.Quantity}). Lễ tân sẽ xử lý ngay.";

        return RedirectToPage(new { Lookup, Phone });
    }

    private void Load()
    {
        ActiveServices = stayStore.GetServices(activeOnly: true);

        if (string.IsNullOrWhiteSpace(Lookup) || string.IsNullOrWhiteSpace(Phone)) return;

        var q = Lookup.Trim();
        var normalizedPhone = NormalizePhone(Phone);
        if (string.IsNullOrEmpty(normalizedPhone)) return;
        MatchedStays = stayStore.FindStays(q)
            .Where(stay => MatchesCode(stay, q) && MatchesPhone(stay, normalizedPhone))
            .ToList();

        var checkedInBookingIds = MatchedStays.Where(s => s.BookingId.HasValue).Select(s => s.BookingId!.Value).ToHashSet();
        MatchedBookings = bookingStore.Bookings
            .Where(b => b.BookingCode.Equals(q, StringComparison.OrdinalIgnoreCase) &&
                        NormalizePhone(b.Customer.Phone) == normalizedPhone &&
                        !checkedInBookingIds.Contains(b.Id))
            .OrderByDescending(b => b.CreatedAt)
            .ToList();
    }

    private bool CanAccessStay(int stayId)
    {
        if (string.IsNullOrWhiteSpace(Lookup) || string.IsNullOrWhiteSpace(Phone)) return false;
        var stay = stayStore.GetStayById(stayId);
        return stay is not null && MatchesCode(stay, Lookup.Trim()) && MatchesPhone(stay, NormalizePhone(Phone));
    }

    private bool MatchesCode(Stay stay, string code) =>
        stay.StayCode.Equals(code, StringComparison.OrdinalIgnoreCase) ||
        (!string.IsNullOrWhiteSpace(stay.BookingCode) && stay.BookingCode.Equals(code, StringComparison.OrdinalIgnoreCase));

    private bool MatchesPhone(Stay stay, string normalizedPhone) =>
        !string.IsNullOrEmpty(normalizedPhone) &&
        (NormalizePhone(stay.PrimaryGuestPhone) == normalizedPhone ||
         (stay.BookingId.HasValue && bookingStore.GetBooking(stay.BookingId.Value) is { } booking &&
          NormalizePhone(booking.Customer.Phone) == normalizedPhone));

    private static string NormalizePhone(string? phone) =>
        new((phone ?? string.Empty).Where(char.IsDigit).ToArray());
}
