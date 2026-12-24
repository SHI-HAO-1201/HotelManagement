using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using HotelManagement.Data;
using HotelManagement.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace HotelManagement.Pages.User;

public class ProfileModel(HotelDbContext db, AuthService authService, StayServiceStore stayStore) : PageModel
{
    public Account CurrentAccount { get; private set; } = new();
    public List<BookingHistoryRow> BookingHistory { get; private set; } = new();
    public List<SupportRequest> SupportRequests { get; private set; } = new();

    [BindProperty(SupportsGet = true)]
    public string Tab { get; set; } = "profile";

    [BindProperty]
    public ProfileInputModel ProfileInput { get; set; } = new();

    [BindProperty]
    public PasswordInputModel PasswordInput { get; set; } = new();

    [BindProperty]
    public RescheduleInputModel RescheduleInput { get; set; } = new();

    public async Task<IActionResult> OnGetAsync()
    {
        if (User.Identity?.IsAuthenticated != true)
            return RedirectToPage("/User/Login", new { returnUrl = "/User/Profile" });

        Tab = NormalizeTab(Tab);
        var loaded = await LoadUserDataAsync();
        if (!loaded)
            return RedirectToPage("/User/Login");

        ProfileInput = new ProfileInputModel
        {
            DisplayName = CurrentAccount.DisplayName,
            Phone = CurrentAccount.Customer?.Phone ?? CurrentAccount.Employee?.Phone ?? "",
            Email = CurrentAccount.Email ?? CurrentAccount.Customer?.Email ?? "",
            IdentityNumber = CurrentAccount.Customer?.IdentityNumber ?? CurrentAccount.Employee?.IdentityNumber ?? ""
        };

        return Page();
    }

    public async Task<IActionResult> OnPostUpdateProfileAsync()
    {
        if (User.Identity?.IsAuthenticated != true)
            return RedirectToPage("/User/Login", new { returnUrl = "/User/Profile" });

        var account = await GetCurrentAccountAsync();
        if (account == null)
            return RedirectToPage("/User/Login");

        var cleanName = (ProfileInput.DisplayName ?? string.Empty).Trim();
        var cleanPhone = (ProfileInput.Phone ?? string.Empty).Trim();
        var cleanEmail = string.IsNullOrWhiteSpace(ProfileInput.Email) ? null : ProfileInput.Email.Trim();
        var cleanIdentity = string.IsNullOrWhiteSpace(ProfileInput.IdentityNumber) ? null : ProfileInput.IdentityNumber.Trim();

        if (string.IsNullOrWhiteSpace(cleanName))
        {
            TempData["Error"] = "Vui lòng nhập họ và tên.";
            return RedirectToPage(new { tab = "profile" });
        }

        if (!string.IsNullOrWhiteSpace(cleanPhone))
        {
            var phoneTaken = await db.Customers.AnyAsync(c =>
                c.Phone == cleanPhone && (!account.CustomerId.HasValue || c.Id != account.CustomerId.Value));
            if (phoneTaken)
            {
                TempData["Error"] = "Số điện thoại này đã thuộc về khách hàng khác. Vui lòng kiểm tra lại.";
                return RedirectToPage(new { tab = "profile" });
            }
        }

        if (!string.IsNullOrWhiteSpace(cleanEmail))
        {
            var normalizedEmail = cleanEmail.ToLowerInvariant();
            var emailTakenByAccount = await db.Accounts.AnyAsync(a =>
                a.Id != account.Id && a.Email != null && a.Email.ToLower() == normalizedEmail);
            var emailTakenByCustomer = await db.Customers.AnyAsync(c =>
                (!account.CustomerId.HasValue || c.Id != account.CustomerId.Value) &&
                c.Email != null && c.Email.ToLower() == normalizedEmail);
            if (emailTakenByAccount || emailTakenByCustomer)
            {
                TempData["Error"] = "Email này đã được sử dụng bởi tài khoản khác.";
                return RedirectToPage(new { tab = "profile" });
            }
        }

        account.DisplayName = cleanName;
        account.Email = cleanEmail;

        if (account.Customer != null)
        {
            account.Customer.FullName = cleanName;
            if (!string.IsNullOrWhiteSpace(cleanPhone))
                account.Customer.Phone = cleanPhone;
            account.Customer.Email = cleanEmail;
            account.Customer.IdentityNumber = cleanIdentity;
        }
        else if (!string.IsNullOrWhiteSpace(cleanPhone) && account.EmployeeId == null)
        {
            var customer = new Customer
            {
                FullName = cleanName,
                Phone = cleanPhone,
                Email = cleanEmail,
                IdentityNumber = cleanIdentity,
                CreatedAt = DateTime.UtcNow
            };
            db.Customers.Add(customer);
            await db.SaveChangesAsync();
            account.CustomerId = customer.Id;
            account.Customer = customer;
        }

        await db.SaveChangesAsync();

        // Cập nhật lại cookie để hiển thị tên/SĐT/email mới ngay lập tức
        var refreshedPrincipal = AuthService.BuildPrincipal(account);
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            refreshedPrincipal,
            new AuthenticationProperties { IsPersistent = true, ExpiresUtc = DateTimeOffset.UtcNow.AddDays(7) });

        TempData["Message"] = "Đã cập nhật thông tin hồ sơ thành công.";
        return RedirectToPage(new { tab = "profile" });
    }

    public async Task<IActionResult> OnPostChangePasswordAsync()
    {
        if (User.Identity?.IsAuthenticated != true)
            return RedirectToPage("/User/Login", new { returnUrl = "/User/Profile?tab=password" });

        var account = await GetCurrentAccountAsync();
        if (account == null)
            return RedirectToPage("/User/Login");

        if (string.IsNullOrWhiteSpace(PasswordInput.CurrentPassword) ||
            string.IsNullOrWhiteSpace(PasswordInput.NewPassword))
        {
            TempData["Error"] = "Vui lòng nhập đầy đủ mật khẩu hiện tại và mật khẩu mới.";
            return RedirectToPage(new { tab = "password" });
        }

        if (!authService.VerifyPassword(account, PasswordInput.CurrentPassword))
        {
            TempData["Error"] = "Mật khẩu hiện tại không chính xác.";
            return RedirectToPage(new { tab = "password" });
        }

        if (PasswordInput.NewPassword.Length < 6)
        {
            TempData["Error"] = "Mật khẩu mới phải có ít nhất 6 ký tự.";
            return RedirectToPage(new { tab = "password" });
        }

        if (PasswordInput.NewPassword != PasswordInput.ConfirmNewPassword)
        {
            TempData["Error"] = "Mật khẩu xác nhận không khớp với mật khẩu mới.";
            return RedirectToPage(new { tab = "password" });
        }

        account.PasswordHash = authService.HashPassword(account, PasswordInput.NewPassword);
        await db.SaveChangesAsync();

        TempData["Message"] = "Đổi mật khẩu thành công.";
        return RedirectToPage(new { tab = "password" });
    }

    public async Task<IActionResult> OnPostRescheduleRequestAsync()
    {
        if (User.Identity?.IsAuthenticated != true)
            return RedirectToPage("/User/Login", new { returnUrl = "/User/Profile?tab=bookings" });

        var account = await GetCurrentAccountAsync();
        if (account == null)
            return RedirectToPage("/User/Login");

        var message = (RescheduleInput.Message ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(message))
        {
            TempData["Error"] = "Vui lòng nhập nội dung cần trao đổi với bộ phận CSKH.";
            return RedirectToPage(new { tab = "bookings" });
        }

        var booking = await db.Bookings
            .Include(b => b.Customer)
            .FirstOrDefaultAsync(b => b.Id == RescheduleInput.BookingId);

        if (booking == null || !IsBookingOwnedByAccount(booking, account))
        {
            TempData["Error"] = "Không tìm thấy đơn đặt phòng hợp lệ thuộc tài khoản của bạn.";
            return RedirectToPage(new { tab = "bookings" });
        }

        if (booking.Status == "Cancelled")
        {
            TempData["Error"] = "Đơn đặt phòng này đã hủy, không thể yêu cầu đổi lịch.";
            return RedirectToPage(new { tab = "bookings" });
        }

        var hasCheckedIn = await HasBookingCheckedInAsync(booking);
        if (hasCheckedIn)
        {
            TempData["Error"] = "Đơn đặt phòng này đã nhận phòng, không thể gửi yêu cầu đổi lịch đặt trước.";
            return RedirectToPage(new { tab = "bookings" });
        }

        if (RescheduleInput.RequestedCheckIn.HasValue && RescheduleInput.RequestedCheckOut.HasValue)
        {
            if (RescheduleInput.RequestedCheckIn.Value.Date < DateTime.Today ||
                RescheduleInput.RequestedCheckOut.Value.Date <= RescheduleInput.RequestedCheckIn.Value.Date)
            {
                TempData["Error"] = "Ngày nhận phòng mới phải từ hôm nay và ngày trả phòng phải sau ngày nhận phòng.";
                return RedirectToPage(new { tab = "bookings" });
            }
        }

        var request = new SupportRequest
        {
            AccountId = account.Id,
            BookingId = booking.Id,
            BookingCode = booking.BookingCode,
            CustomerName = booking.Customer?.FullName ?? account.DisplayName,
            CustomerPhone = booking.Customer?.Phone ?? account.Customer?.Phone ?? "",
            CurrentCheckIn = booking.CheckIn,
            CurrentCheckOut = booking.CheckOut,
            RequestedCheckIn = RescheduleInput.RequestedCheckIn?.Date,
            RequestedCheckOut = RescheduleInput.RequestedCheckOut?.Date,
            Message = message,
            Status = "Pending",
            CreatedAt = DateTime.UtcNow
        };

        db.SupportRequests.Add(request);
        await db.SaveChangesAsync();

        TempData["Message"] = $"Đã gửi yêu cầu đổi lịch cho đơn {booking.BookingCode} đến bộ phận CSKH. Chúng tôi sẽ phản hồi sớm nhất.";
        return RedirectToPage(new { tab = "bookings" });
    }

    private async Task<Account?> GetCurrentAccountAsync()
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var accountId))
            return null;

        return await db.Accounts
            .Include(a => a.Customer)
            .Include(a => a.Employee)
            .Include(a => a.Role!)
                .ThenInclude(r => r.RolePermissions)
                    .ThenInclude(rp => rp.Permission)
            .FirstOrDefaultAsync(a => a.Id == accountId);
    }

    private async Task<bool> LoadUserDataAsync()
    {
        var account = await GetCurrentAccountAsync();
        if (account == null) return false;

        CurrentAccount = account;

        var customerId = account.CustomerId;

        var allCandidateBookings = customerId.HasValue
            ? await db.Bookings
                .AsNoTracking()
                .Include(b => b.Customer)
                .Include(b => b.Details)
                .Where(b => b.CustomerId == customerId.Value)
                .OrderByDescending(b => b.CreatedAt)
                .ToListAsync()
            : new List<Booking>();

        var bookingIds = allCandidateBookings.Select(b => b.Id).ToList();
        var bookingCodes = allCandidateBookings.Select(b => b.BookingCode).ToList();

        var dbStays = await db.Stays
            .AsNoTracking()
            .Where(s =>
                (s.BookingId.HasValue && bookingIds.Contains(s.BookingId.Value)) ||
                (s.BookingCode != null && bookingCodes.Contains(s.BookingCode)))
            .ToListAsync();

        var storeStays = stayStore.GetStays();

        SupportRequests = await db.SupportRequests
            .AsNoTracking()
            .Where(r => r.AccountId == account.Id || bookingIds.Contains(r.BookingId))
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();

        var requestsByBooking = SupportRequests
            .GroupBy(r => r.BookingId)
            .ToDictionary(g => g.Key, g => g.ToList());

        BookingHistory = allCandidateBookings.Select(booking =>
        {
            var matchedStay = dbStays.FirstOrDefault(s =>
                s.BookingId == booking.Id ||
                string.Equals(s.BookingCode, booking.BookingCode, StringComparison.OrdinalIgnoreCase))
                ?? storeStays.FirstOrDefault(s =>
                s.BookingId == booking.Id ||
                string.Equals(s.BookingCode, booking.BookingCode, StringComparison.OrdinalIgnoreCase));

            var stayStatus = matchedStay?.Status;
            var canReschedule = booking.Status != "Cancelled" && string.IsNullOrEmpty(stayStatus);
            var nights = Math.Max(1, (booking.CheckOut.Date - booking.CheckIn.Date).Days);
            var totalAmount = booking.Details.Sum(d => d.PricePerNight) * nights;

            return new BookingHistoryRow
            {
                Booking = booking,
                StayStatus = stayStatus,
                StayCode = matchedStay?.StayCode,
                CanReschedule = canReschedule,
                Nights = nights,
                EstimatedTotal = totalAmount,
                SupportRequests = requestsByBooking.TryGetValue(booking.Id, out var list) ? list : new()
            };
        }).ToList();

        return true;
    }

    private async Task<bool> HasBookingCheckedInAsync(Booking booking)
    {
        var inDb = await db.Stays.AnyAsync(s =>
            s.BookingId == booking.Id ||
            (s.BookingCode != null && s.BookingCode == booking.BookingCode));
        if (inDb) return true;

        return stayStore.GetStays().Any(s =>
            s.BookingId == booking.Id ||
            string.Equals(s.BookingCode, booking.BookingCode, StringComparison.OrdinalIgnoreCase));
    }

    private static bool IsBookingOwnedByAccount(Booking booking, Account account)
    {
        return account.CustomerId.HasValue && booking.CustomerId == account.CustomerId.Value;
    }

    private static string NormalizeTab(string? tab)
        => tab?.ToLowerInvariant() switch
        {
            "password" => "password",
            "bookings" => "bookings",
            _ => "profile"
        };

    public class BookingHistoryRow
    {
        public Booking Booking { get; set; } = new();
        public string? StayStatus { get; set; }
        public string? StayCode { get; set; }
        public bool CanReschedule { get; set; }
        public int Nights { get; set; }
        public decimal EstimatedTotal { get; set; }
        public List<SupportRequest> SupportRequests { get; set; } = new();
    }

    public class ProfileInputModel
    {
        [Required, StringLength(120)]
        public string DisplayName { get; set; } = "";

        [Phone, StringLength(20)]
        public string? Phone { get; set; }

        [EmailAddress, StringLength(160)]
        public string? Email { get; set; }

        [StringLength(20)]
        public string? IdentityNumber { get; set; }
    }

    public class PasswordInputModel
    {
        [Required, DataType(DataType.Password)]
        public string CurrentPassword { get; set; } = "";

        [Required, StringLength(100, MinimumLength = 6), DataType(DataType.Password)]
        public string NewPassword { get; set; } = "";

        [Required, DataType(DataType.Password)]
        public string ConfirmNewPassword { get; set; } = "";
    }

    public class RescheduleInputModel
    {
        public int BookingId { get; set; }

        [DataType(DataType.Date)]
        public DateTime? RequestedCheckIn { get; set; }

        [DataType(DataType.Date)]
        public DateTime? RequestedCheckOut { get; set; }

        [Required, StringLength(1000)]
        public string Message { get; set; } = "";
    }
}
