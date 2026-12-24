using System.ComponentModel.DataAnnotations;
using HotelManagement.Data;
using HotelManagement.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HotelManagement.Pages.User;

public class GuestsModel(StayServiceStore stayStore, BookingStore bookingStore) : PageModel
{
    [BindProperty(SupportsGet = true)] public string? Lookup { get; set; }
    [BindProperty(SupportsGet = true)] public string? Phone { get; set; }
    [BindProperty(SupportsGet = true)] public int? StayId { get; set; }
    [BindProperty(SupportsGet = true)] public int? EditGuestId { get; set; }

    public List<Stay> MatchedStays { get; private set; } = new();
    public Stay? SelectedStay { get; private set; }
    public List<Booking> PendingBookings { get; private set; } = new();

    [BindProperty] public GuestFormInput Input { get; set; } = new();

    public void OnGet() => Load();

    public IActionResult OnPostSaveGuest(int stayId)
    {
        if (!CanAccessStay(stayId)) return Forbid();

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

        return RedirectToPage(new { Lookup, Phone, StayId = stayId });
    }

    public IActionResult OnPostDeleteGuest(int stayId, int guestId)
    {
        if (!CanAccessStay(stayId)) return Forbid();

        if (!stayStore.DeleteGuest(stayId, guestId, out var error))
            TempData["Error"] = error ?? "Không thể xóa thông tin khách lưu trú.";
        else
            TempData["Message"] = "Đã xóa khách đi cùng khỏi danh sách lưu trú.";

        return RedirectToPage(new { Lookup, Phone, StayId = stayId });
    }

    private void Load()
    {
        if (!string.IsNullOrWhiteSpace(Lookup) && !string.IsNullOrWhiteSpace(Phone))
        {
            var q = Lookup.Trim();
            var normalizedPhone = NormalizePhone(Phone);
            if (!string.IsNullOrEmpty(normalizedPhone))
            {
                MatchedStays = stayStore.FindStays(q)
                    .Where(stay => MatchesCode(stay, q) && MatchesPhone(stay, normalizedPhone))
                    .ToList();
                PendingBookings = bookingStore.Bookings
                    .Where(b => b.BookingCode.Equals(q, StringComparison.OrdinalIgnoreCase) &&
                                NormalizePhone(b.Customer.Phone) == normalizedPhone)
                    .OrderByDescending(b => b.CreatedAt)
                    .ToList();
            }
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
