using System.ComponentModel.DataAnnotations;
using HotelManagement.Models;
using HotelManagement.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HotelManagement.Pages.Admin;

public class StaysModel(StayServiceStore store) : PageModel
{
    [BindProperty(SupportsGet = true)] public string? StatusFilter { get; set; } = "ALL";
    [BindProperty(SupportsGet = true)] public string? Search { get; set; }
    [BindProperty(SupportsGet = true)] public int? StayId { get; set; }

    public List<Stay> Stays { get; private set; } = new();
    public Stay? SelectedStay { get; private set; }
    public List<PendingBookingCheckIn> PendingBookings { get; private set; } = new();
    public List<RoomCategoryItem> AvailableRooms { get; private set; } = new();
    public List<ServiceItem> ActiveServices { get; private set; } = new();

    public int CheckedInCount { get; private set; }
    public int ActiveGuestCount { get; private set; }
    public decimal ActiveServiceRevenue { get; private set; }

    [BindProperty] public WalkInInput WalkIn { get; set; } = new();
    [BindProperty] public GuestInput NewGuest { get; set; } = new();
    [BindProperty] public UsageInput NewUsage { get; set; } = new();

    public void OnGet() => Load();

    public IActionResult OnPostCheckInBooking(int bookingId, int? roomNumber, string? primaryIdentityNumber, string? note)
    {
        var created = store.CheckInFromBooking(bookingId, roomNumber, primaryIdentityNumber, note, out var error);
        if (created.Count == 0)
        {
            TempData["Error"] = error ?? "Không thể nhận phòng từ đơn đặt phòng.";
            return RedirectToPage(new { StatusFilter, Search });
        }

        TempData["Message"] = $"Đã nhận phòng thành công ({string.Join(", ", created.Select(s => $"Phòng {s.RoomNumber} - {s.StayCode}"))}).";
        return RedirectToPage(new { StatusFilter, Search, StayId = created[0].Id });
    }

    public IActionResult OnPostCheckInWalkIn()
    {
        var created = store.CheckInWalkIn(
            WalkIn.FullName,
            WalkIn.Phone,
            WalkIn.Email,
            WalkIn.IdentityNumber,
            WalkIn.RoomNumber,
            WalkIn.ExpectedCheckOut,
            WalkIn.Note,
            out var error);

        if (created == null)
        {
            TempData["Error"] = error ?? "Không thể nhận phòng trực tiếp.";
            return RedirectToPage(new { StatusFilter, Search });
        }

        TempData["Message"] = $"Đã nhận phòng trực tiếp thành công: Phòng {created.RoomNumber} ({created.StayCode}).";
        return RedirectToPage(new { StatusFilter, Search, StayId = created.Id });
    }

    public IActionResult OnPostCheckOut(int id, string identityNumber)
    {
        if (!store.CheckOut(id, identityNumber, out var error, out var warning))
            TempData["Error"] = error ?? "Không thể trả phòng.";
        else
        {
            TempData["Message"] = "Đã hoàn tất thủ tục trả phòng (Check-out).";
            if (warning is not null) TempData["Warning"] = warning;
        }

        return RedirectToPage(new { StatusFilter, Search, StayId = id });
    }

    public IActionResult OnPostAddGuest(int stayId)
    {
        var saved = store.SaveGuest(stayId, new StayGuest
        {
            FullName = NewGuest.FullName,
            IdentityNumber = NewGuest.IdentityNumber,
            Phone = NewGuest.Phone,
            DateOfBirth = NewGuest.DateOfBirth,
            Relationship = NewGuest.Relationship,
            Note = NewGuest.Note
        }, out var error);

        if (saved == null)
            TempData["Error"] = error ?? "Không thể thêm khách lưu trú.";
        else
            TempData["Message"] = $"Đã thêm khách lưu trú: {saved.FullName}.";

        return RedirectToPage(new { StatusFilter, Search, StayId = stayId });
    }

    public IActionResult OnPostDeleteGuest(int stayId, int guestId)
    {
        if (!store.DeleteGuest(stayId, guestId, out var error))
            TempData["Error"] = error ?? "Không thể xóa khách lưu trú.";
        else
            TempData["Message"] = "Đã xóa thông tin khách lưu trú.";

        return RedirectToPage(new { StatusFilter, Search, StayId = stayId });
    }

    public IActionResult OnPostAddServiceUsage(int stayId)
    {
        var usage = store.AddUsage(stayId, NewUsage.ServiceItemId, NewUsage.Quantity, NewUsage.Note, NewUsage.Status, out var error);
        if (usage == null)
            TempData["Error"] = error ?? "Không thể ghi nhận sử dụng dịch vụ.";
        else
            TempData["Message"] = $"Đã ghi nhận dịch vụ {usage.ServiceName} (x{usage.Quantity}) - {usage.TotalPrice:N0}đ.";

        return RedirectToPage(new { StatusFilter, Search, StayId = stayId });
    }

    public IActionResult OnPostUpdateUsageStatus(int stayId, int usageId, string status)
    {
        if (!store.UpdateUsageStatus(usageId, status, out var error))
            TempData["Error"] = error ?? "Không thể cập nhật trạng thái dịch vụ.";
        else
            TempData["Message"] = "Đã cập nhật trạng thái sử dụng dịch vụ.";

        return RedirectToPage(new { StatusFilter, Search, StayId = stayId });
    }

    private void Load()
    {
        var allStays = store.GetStays();
        var activeStays = allStays.Where(s => s.Status == "CheckedIn").ToList();

        CheckedInCount = activeStays.Count;
        ActiveGuestCount = activeStays.Sum(s => s.Guests.Count);
        ActiveServiceRevenue = activeStays.SelectMany(s => s.ServiceUsages)
            .Where(u => u.Status != "Cancelled")
            .Sum(u => u.TotalPrice);

        var filtered = store.GetStays(StatusFilter);
        if (!string.IsNullOrWhiteSpace(Search))
        {
            var q = Search.Trim();
            filtered = filtered.Where(s =>
                s.StayCode.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                (!string.IsNullOrWhiteSpace(s.BookingCode) && s.BookingCode.Contains(q, StringComparison.OrdinalIgnoreCase)) ||
                s.PrimaryGuestName.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                s.PrimaryGuestPhone.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                s.RoomNumber.ToString().Contains(q, StringComparison.OrdinalIgnoreCase)).ToList();
        }
        Stays = filtered;

        PendingBookings = store.GetPendingCheckInBookings();

        var occupied = store.GetOccupiedRoomNumbers();
        occupied.UnionWith(store.GetCleaningRoomNumbers());
        occupied.UnionWith(store.GetRoomNumbersUnderMaintenance());
        AvailableRooms = HotelRoomCatalog.GetIndividualHotelRooms()
            .Where(r => !occupied.Contains(int.Parse(r.RoomNumber)))
            .OrderBy(r => int.Parse(r.RoomNumber))
            .ToList();

        ActiveServices = store.GetServices(activeOnly: true);

        if (StayId.HasValue)
            SelectedStay = store.GetStayById(StayId.Value);
        else
            SelectedStay = Stays.FirstOrDefault();

        if (WalkIn.ExpectedCheckOut <= DateTime.Today)
            WalkIn.ExpectedCheckOut = DateTime.Today.AddDays(1);
    }

    public class WalkInInput
    {
        [Required] public string FullName { get; set; } = "";
        [Required] public string Phone { get; set; } = "";
        public string? Email { get; set; }
        [Required] public string IdentityNumber { get; set; } = "";
        public int RoomNumber { get; set; }
        public DateTime ExpectedCheckOut { get; set; } = DateTime.Today.AddDays(1);
        public string? Note { get; set; }
    }

    public class GuestInput
    {
        [Required] public string FullName { get; set; } = "";
        [Required] public string IdentityNumber { get; set; } = "";
        public string? Phone { get; set; }
        public DateTime? DateOfBirth { get; set; }
        public string? Relationship { get; set; } = "Khách đi cùng";
        public string? Note { get; set; }
    }

    public class UsageInput
    {
        public int ServiceItemId { get; set; }
        public int Quantity { get; set; } = 1;
        public string Status { get; set; } = "Completed";
        public string? Note { get; set; }
    }
}
