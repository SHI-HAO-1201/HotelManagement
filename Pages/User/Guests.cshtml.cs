using System.ComponentModel.DataAnnotations;
using HotelManagement.Data;
using HotelManagement.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HotelManagement.Pages.User;

public class GuestsModel(StayServiceStore stayStore, BookingStore bookingStore) : PageModel
{
    [BindProperty(SupportsGet = true)] public string? Lookup { get; set; }
    [BindProperty(SupportsGet = true)] public int? StayId { get; set; }
    [BindProperty(SupportsGet = true)] public int? EditGuestId { get; set; }

    public List<Stay> MatchedStays { get; private set; } = new();
    public Stay? SelectedStay { get; private set; }
    public List<Booking> PendingBookings { get; private set; } = new();
    public string? DemoHintPhone { get; private set; }

    [BindProperty] public GuestFormInput Input { get; set; } = new();

    public void OnGet() => Load();

    public IActionResult OnPostSaveGuest(int stayId)
    {
        var saved = stayStore.SaveGuest(stayId, new StayGuest
        {
            Id = Input.Id,
            FullName = Input.FullName,
            IdentityNumber = Input.IdentityNumber,
            Phone = Input.Phone,
            DateOfBirth = Input.DateOfBirth,
            Relationship = Input.Relationship,
            Note = Input.Note
        }, out var error);

        if (saved == null)
            TempData["Error"] = error ?? "Không thể lưu thông tin khách lưu trú.";
        else
            TempData["Message"] = Input.Id > 0
                ? $"Đã cập nhật thông tin khách lưu trú: {saved.FullName}."
                : $"Đã khai báo thêm khách lưu trú: {saved.FullName}.";

        return RedirectToPage(new { Lookup, StayId = stayId });
    }

    public IActionResult OnPostDeleteGuest(int stayId, int guestId)
    {
        if (!stayStore.DeleteGuest(stayId, guestId, out var error))
            TempData["Error"] = error ?? "Không thể xóa thông tin khách lưu trú.";
        else
            TempData["Message"] = "Đã xóa khách đi cùng khỏi danh sách lưu trú.";

        return RedirectToPage(new { Lookup, StayId = stayId });
    }

    private void Load()
    {
        DemoHintPhone = stayStore.GetStays("CheckedIn").FirstOrDefault()?.PrimaryGuestPhone;

        if (!string.IsNullOrWhiteSpace(Lookup))
        {
            MatchedStays = stayStore.FindStays(Lookup);
            var q = Lookup.Trim();
            PendingBookings = bookingStore.Bookings
                .Where(b => b.BookingCode.Equals(q, StringComparison.OrdinalIgnoreCase) ||
                            b.Customer.Phone.Equals(q, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(b => b.CreatedAt)
                .ToList();
        }
        else if (StayId.HasValue)
        {
            var stay = stayStore.GetStayById(StayId.Value);
            if (stay != null) MatchedStays = [stay];
        }

        if (MatchedStays.Count > 0)
        {
            SelectedStay = StayId.HasValue
                ? MatchedStays.FirstOrDefault(s => s.Id == StayId.Value) ?? MatchedStays[0]
                : MatchedStays[0];
        }

        if (SelectedStay != null && EditGuestId.HasValue)
        {
            var g = SelectedStay.Guests.FirstOrDefault(x => x.Id == EditGuestId.Value);
            if (g != null)
            {
                Input = new GuestFormInput
                {
                    Id = g.Id,
                    FullName = g.FullName,
                    IdentityNumber = g.IdentityNumber == "Chờ bổ sung" ? "" : g.IdentityNumber,
                    Phone = g.Phone,
                    DateOfBirth = g.DateOfBirth,
                    Relationship = g.Relationship ?? "Khách đi cùng",
                    Note = g.Note
                };
            }
        }
    }

    public class GuestFormInput
    {
        public int Id { get; set; }
        [Required(ErrorMessage = "Vui lòng nhập họ và tên.")] public string FullName { get; set; } = "";
        [Required(ErrorMessage = "Vui lòng nhập số CCCD/Hộ chiếu.")] public string IdentityNumber { get; set; } = "";
        public string? Phone { get; set; }
        public DateTime? DateOfBirth { get; set; }
        public string? Relationship { get; set; } = "Khách đi cùng";
        public string? Note { get; set; }
    }
}
