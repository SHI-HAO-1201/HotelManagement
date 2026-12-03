using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using HotelManagement.Data;
using HotelManagement.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace HotelManagement.Pages.User;

public class ReviewModel(BillingStore billingStore, StayServiceStore stayStore, HotelDbContext db) : PageModel
{
    public List<StayedRoomItem> StayedRooms { get; private set; } = new();
    public List<ServiceReview> Reviews { get; private set; } = new();
    public string CurrentUserName { get; private set; } = "";
    public string CurrentUserPhone { get; private set; } = "";

    [BindProperty]
    public ReviewInput Input { get; set; } = new();

    [TempData]
    public string? FlashMessage { get; set; }

    [TempData]
    public string? FlashError { get; set; }

    public async Task<IActionResult> OnGetAsync()
    {
        if (User.Identity?.IsAuthenticated != true)
            return RedirectToPage("/User/Login", new { returnUrl = "/User/Review" });

        await LoadDataAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (User.Identity?.IsAuthenticated != true)
            return RedirectToPage("/User/Login", new { returnUrl = "/User/Review" });

        await LoadDataAsync();

        var customerName = string.IsNullOrWhiteSpace(Input.CustomerName) ? CurrentUserName : Input.CustomerName.Trim();
        var customerPhone = string.IsNullOrWhiteSpace(Input.CustomerPhone) ? CurrentUserPhone : Input.CustomerPhone.Trim();

        if (string.IsNullOrWhiteSpace(Input.Comment))
        {
            FlashError = "Vui lòng nhập nội dung nhận xét cho phòng đã lưu trú.";
            return RedirectToPage();
        }

        billingStore.AddReview(
            Input.StayCode ?? "",
            customerName,
            customerPhone,
            Input.RoomRating,
            Input.ServiceRating,
            Input.OverallRating,
            Input.Comment,
            out var error,
            roomNumber: Input.RoomNumber);

        if (error != null)
        {
            FlashError = error;
            return RedirectToPage();
        }

        FlashMessage = Input.RoomNumber.HasValue
            ? $"Cảm ơn bạn đã gửi đánh giá cho Phòng {Input.RoomNumber}!"
            : "Cảm ơn bạn đã gửi đánh giá! Phản hồi của bạn giúp Aurelia Grand phục vụ tốt hơn.";
        return RedirectToPage();
    }

    private async Task LoadDataAsync()
    {
        Reviews = billingStore.GetReviews();

        Account? account = null;
        if (int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var accountId))
        {
            account = await db.Accounts
                .AsNoTracking()
                .Include(a => a.Customer)
                .Include(a => a.Employee)
                .FirstOrDefaultAsync(a => a.Id == accountId);
        }

        CurrentUserName = account?.DisplayName ?? User.FindFirstValue("display_name") ?? User.Identity?.Name ?? "Khách hàng";
        CurrentUserPhone = (account?.Customer?.Phone ?? account?.Employee?.Phone ?? User.FindFirstValue("customer_phone") ?? "").Trim();
        var email = (account?.Email ?? account?.Customer?.Email ?? "").Trim().ToLowerInvariant();
        var customerId = account?.CustomerId;

        var matchedStays = new List<Stay>();

        // 1. Lấy danh sách lưu trú từ DB
        var dbStays = await db.Stays
            .AsNoTracking()
            .Where(s =>
                (customerId.HasValue && s.CustomerId == customerId.Value) ||
                (!string.IsNullOrEmpty(CurrentUserPhone) && s.PrimaryGuestPhone == CurrentUserPhone) ||
                (!string.IsNullOrEmpty(email) && s.PrimaryGuestEmail != null && s.PrimaryGuestEmail.ToLower() == email))
            .OrderByDescending(s => s.ActualCheckIn)
            .ToListAsync();
        matchedStays.AddRange(dbStays);

        // 2. Bổ sung lưu trú từ StayServiceStore (nếu có)
        var storeStays = stayStore.GetStays().Where(s =>
            (customerId.HasValue && s.CustomerId == customerId.Value) ||
            (!string.IsNullOrEmpty(CurrentUserPhone) && string.Equals(s.PrimaryGuestPhone?.Trim(), CurrentUserPhone, StringComparison.OrdinalIgnoreCase)) ||
            (!string.IsNullOrEmpty(email) && string.Equals(s.PrimaryGuestEmail?.Trim(), email, StringComparison.OrdinalIgnoreCase)));

        foreach (var st in storeStays)
        {
            if (!matchedStays.Any(x => string.Equals(x.StayCode, st.StayCode, StringComparison.OrdinalIgnoreCase)))
                matchedStays.Add(st);
        }

        var items = new List<StayedRoomItem>();
        var coveredBookingIds = matchedStays.Where(s => s.BookingId.HasValue).Select(s => s.BookingId!.Value).ToHashSet();

        foreach (var stay in matchedStays.OrderByDescending(s => s.ActualCheckIn))
        {
            var existingReview = Reviews.FirstOrDefault(r =>
                (!string.IsNullOrWhiteSpace(stay.StayCode) && string.Equals(r.StayCode, stay.StayCode, StringComparison.OrdinalIgnoreCase)) ||
                (r.RoomNumber == stay.RoomNumber &&
                 !string.IsNullOrEmpty(CurrentUserPhone) &&
                 string.Equals(r.CustomerPhone?.Trim(), CurrentUserPhone, StringComparison.OrdinalIgnoreCase)));

            items.Add(new StayedRoomItem
            {
                StayCode = stay.StayCode,
                RoomNumber = stay.RoomNumber,
                RoomType = string.IsNullOrWhiteSpace(stay.RoomType) ? "Phòng nghỉ" : stay.RoomType,
                CheckInDate = stay.ActualCheckIn,
                CheckOutDate = stay.ActualCheckOut ?? stay.ExpectedCheckOut,
                Status = stay.Status == "CheckedOut" ? "Đã trả phòng" : "Đang lưu trú",
                IsCheckedOut = stay.Status == "CheckedOut",
                ExistingReview = existingReview
            });
        }

        // 3. Bổ sung các phòng từ đơn đặt đã xác nhận đến ngày nhận phòng (nếu chưa có bản ghi lưu trú)
        var confirmedBookings = await db.Bookings
            .AsNoTracking()
            .Include(b => b.Customer)
            .Include(b => b.Details)
            .Where(b =>
                b.Status == "Confirmed" &&
                b.CheckIn.Date <= DateTime.Today &&
                !coveredBookingIds.Contains(b.Id) &&
                ((customerId.HasValue && b.CustomerId == customerId.Value) ||
                 (!string.IsNullOrEmpty(CurrentUserPhone) && b.Customer.Phone == CurrentUserPhone) ||
                 (!string.IsNullOrEmpty(email) && b.Customer.Email != null && b.Customer.Email.ToLower() == email)))
            .OrderByDescending(b => b.CheckIn)
            .ToListAsync();

        foreach (var booking in confirmedBookings)
        {
            foreach (var detail in booking.Details)
            {
                var existingReview = Reviews.FirstOrDefault(r =>
                    string.Equals(r.StayCode, booking.BookingCode, StringComparison.OrdinalIgnoreCase) &&
                    r.RoomNumber == detail.RoomNumber);

                items.Add(new StayedRoomItem
                {
                    StayCode = booking.BookingCode,
                    RoomNumber = detail.RoomNumber,
                    RoomType = string.IsNullOrWhiteSpace(detail.RoomType) ? "Phòng nghỉ" : detail.RoomType,
                    CheckInDate = booking.CheckIn,
                    CheckOutDate = booking.CheckOut,
                    Status = booking.CheckOut.Date < DateTime.Today ? "Đã hoàn tất" : "Đang lưu trú",
                    IsCheckedOut = booking.CheckOut.Date < DateTime.Today,
                    ExistingReview = existingReview
                });
            }
        }

        StayedRooms = items;
    }

    public class StayedRoomItem
    {
        public string StayCode { get; set; } = "";
        public int RoomNumber { get; set; }
        public string RoomType { get; set; } = "";
        public DateTime CheckInDate { get; set; }
        public DateTime CheckOutDate { get; set; }
        public string Status { get; set; } = "";
        public bool IsCheckedOut { get; set; }
        public ServiceReview? ExistingReview { get; set; }
    }

    public class ReviewInput
    {
        [StringLength(24)]
        public string? StayCode { get; set; }

        public int? RoomNumber { get; set; }

        [StringLength(120)]
        public string? CustomerName { get; set; }

        [StringLength(20)]
        public string? CustomerPhone { get; set; }

        [Range(1, 5)]
        public int RoomRating { get; set; } = 5;

        [Range(1, 5)]
        public int ServiceRating { get; set; } = 5;

        [Range(1, 5)]
        public int OverallRating { get; set; } = 5;

        [Required(ErrorMessage = "Vui lòng nhập nội dung nhận xét."), StringLength(1000)]
        public string Comment { get; set; } = "";
    }
}
