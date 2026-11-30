using HotelManagement.Data;
using HotelManagement.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HotelManagement.Pages.User;

public class MyStayModel(StayServiceStore stayStore, BookingStore bookingStore) : PageModel
{
    [BindProperty(SupportsGet = true)] public string? Lookup { get; set; }

    public List<Stay> MatchedStays { get; private set; } = new();
    public List<Booking> MatchedBookings { get; private set; } = new();
    public List<ServiceItem> ActiveServices { get; private set; } = new();
    public string? DemoHintPhone { get; private set; }

    [BindProperty] public int RequestStayId { get; set; }
    [BindProperty] public int RequestServiceId { get; set; }
    [BindProperty] public int RequestQuantity { get; set; } = 1;
    [BindProperty] public string? RequestNote { get; set; }

    public void OnGet() => Load();

    public IActionResult OnPostRequestService()
    {
        var created = stayStore.AddUsage(RequestStayId, RequestServiceId, RequestQuantity, RequestNote, "Pending", out var error);
        if (created == null)
            TempData["Error"] = error ?? "Không thể gửi yêu cầu dịch vụ.";
        else
            TempData["Message"] = $"Đã gửi yêu cầu dịch vụ \"{created.ServiceName}\" (x{created.Quantity}). Lễ tân sẽ xử lý ngay.";

        return RedirectToPage(new { Lookup });
    }

    private void Load()
    {
        ActiveServices = stayStore.GetServices(activeOnly: true);
        DemoHintPhone = stayStore.GetStays("CheckedIn").FirstOrDefault()?.PrimaryGuestPhone;

        if (string.IsNullOrWhiteSpace(Lookup)) return;

        var q = Lookup.Trim();
        MatchedStays = stayStore.FindStays(q);

        var checkedInBookingIds = MatchedStays.Where(s => s.BookingId.HasValue).Select(s => s.BookingId!.Value).ToHashSet();
        MatchedBookings = bookingStore.Bookings
            .Where(b => (b.BookingCode.Equals(q, StringComparison.OrdinalIgnoreCase) ||
                         b.Customer.Phone.Equals(q, StringComparison.OrdinalIgnoreCase)) &&
                        !checkedInBookingIds.Contains(b.Id))
            .OrderByDescending(b => b.CreatedAt)
            .ToList();
    }
}
