using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using HotelManagement.Data;
using HotelManagement.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace HotelManagement.Pages.Admin;

public class AccountsModel(HotelDbContext db, AuthService authService) : PageModel
{
    public List<Account> Accounts { get; set; } = new();
    public List<Role> Roles { get; set; } = new();
    public List<Employee> AvailableEmployees { get; set; } = new();

    public int TotalAccounts { get; set; }
    public int ActiveAccounts { get; set; }
    public int LockedAccounts { get; set; }
    public int LinkedEmployeeAccounts { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Search { get; set; }

    [BindProperty(SupportsGet = true)]
    public int? FilterRoleId { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? FilterStatus { get; set; }

    [BindProperty]
    public AccountInputModel Input { get; set; } = new();

    [BindProperty]
    public ResetPasswordInputModel ResetInput { get; set; } = new();

    public async Task OnGetAsync(int? editId, int? createForEmployeeId)
    {
        await LoadDataAsync(editId);

        if (editId.HasValue)
        {
            var acc = await db.Accounts.FirstOrDefaultAsync(a => a.Id == editId.Value);
            if (acc != null)
            {
                Input = new AccountInputModel
                {
                    Id = acc.Id,
                    Username = acc.Username,
                    DisplayName = acc.DisplayName,
                    Email = acc.Email,
                    RoleId = acc.RoleId,
                    EmployeeId = acc.EmployeeId,
                    IsActive = acc.IsActive
                };
                ResetInput.AccountId = acc.Id;
            }
        }
        else if (createForEmployeeId.HasValue)
        {
            var emp = await db.Employees.Include(e => e.Account).FirstOrDefaultAsync(e => e.Id == createForEmployeeId.Value);
            if (emp != null && emp.Account == null)
            {
                Input.EmployeeId = emp.Id;
                Input.DisplayName = emp.FullName;
                Input.Email = emp.Email;
                Input.Username = emp.EmployeeCode.ToLowerInvariant();
            }
        }
    }

    public async Task<IActionResult> OnPostSaveAsync()
    {
        var username = (Input.Username ?? string.Empty).Trim();
        var displayName = (Input.DisplayName ?? string.Empty).Trim();

        if (string.IsNullOrWhiteSpace(username) || username.Length < 3)
        {
            TempData["Error"] = "Tên đăng nhập phải có ít nhất 3 ký tự.";
            return RedirectToPage(new { editId = Input.Id > 0 ? Input.Id : (int?)null });
        }

        if (string.IsNullOrWhiteSpace(displayName))
        {
            TempData["Error"] = "Vui lòng nhập tên hiển thị cho tài khoản.";
            return RedirectToPage(new { editId = Input.Id > 0 ? Input.Id : (int?)null });
        }

        if (!await db.Roles.AnyAsync(r => r.Id == Input.RoleId))
        {
            TempData["Error"] = "Vui lòng chọn vai trò hợp lệ.";
            return RedirectToPage(new { editId = Input.Id > 0 ? Input.Id : (int?)null });
        }

        if (Input.EmployeeId.HasValue)
        {
            var taken = await db.Accounts.AnyAsync(a => a.EmployeeId == Input.EmployeeId.Value && a.Id != Input.Id);
            if (taken)
            {
                TempData["Error"] = "Nhân viên được chọn đã có tài khoản khác.";
                return RedirectToPage(new { editId = Input.Id > 0 ? Input.Id : (int?)null });
            }
        }

        if (Input.Id == 0)
        {
            if (await db.Accounts.AnyAsync(a => a.Username.ToLower() == username.ToLower()))
            {
                TempData["Error"] = $"Tên đăng nhập '{username}' đã tồn tại.";
                return RedirectToPage();
            }

            if (string.IsNullOrWhiteSpace(Input.Password) || Input.Password.Length < 6)
            {
                TempData["Error"] = "Mật khẩu tạo mới phải có ít nhất 6 ký tự.";
                return RedirectToPage();
            }

            var account = new Account
            {
                Username = username,
                DisplayName = displayName,
                Email = string.IsNullOrWhiteSpace(Input.Email) ? null : Input.Email.Trim(),
                RoleId = Input.RoleId,
                EmployeeId = Input.EmployeeId,
                IsActive = Input.IsActive,
                CreatedAt = DateTime.UtcNow
            };
            account.PasswordHash = authService.HashPassword(account, Input.Password);

            db.Accounts.Add(account);
            await db.SaveChangesAsync();
            TempData["Message"] = $"Đã tạo tài khoản '{account.Username}' thành công.";
        }
        else
        {
            var account = await db.Accounts.FirstOrDefaultAsync(a => a.Id == Input.Id);
            if (account == null)
            {
                TempData["Error"] = "Không tìm thấy tài khoản cần cập nhật.";
                return RedirectToPage();
            }

            if (await db.Accounts.AnyAsync(a => a.Id != Input.Id && a.Username.ToLower() == username.ToLower()))
            {
                TempData["Error"] = $"Tên đăng nhập '{username}' đã được sử dụng bởi tài khoản khác.";
                return RedirectToPage(new { editId = Input.Id });
            }

            if (int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var currentId) && currentId == account.Id && !Input.IsActive)
            {
                TempData["Error"] = "Không thể tự khóa tài khoản đang đăng nhập.";
                return RedirectToPage(new { editId = Input.Id });
            }

            account.Username = username;
            account.DisplayName = displayName;
            account.Email = string.IsNullOrWhiteSpace(Input.Email) ? null : Input.Email.Trim();
            account.RoleId = Input.RoleId;
            account.EmployeeId = Input.EmployeeId;
            account.IsActive = Input.IsActive;

            if (!string.IsNullOrWhiteSpace(Input.Password))
            {
                if (Input.Password.Length < 6)
                {
                    TempData["Error"] = "Mật khẩu mới phải có ít nhất 6 ký tự.";
                    return RedirectToPage(new { editId = Input.Id });
                }
                account.PasswordHash = authService.HashPassword(account, Input.Password);
            }

            await db.SaveChangesAsync();
            TempData["Message"] = $"Đã cập nhật tài khoản '{account.Username}'.";
        }

        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostToggleStatusAsync(int id)
    {
        var account = await db.Accounts.FirstOrDefaultAsync(a => a.Id == id);
        if (account == null)
        {
            TempData["Error"] = "Không tìm thấy tài khoản.";
            return RedirectToPage();
        }

        if (int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var currentId) && currentId == id)
        {
            TempData["Error"] = "Không thể tự khóa tài khoản đang đăng nhập.";
            return RedirectToPage();
        }

        account.IsActive = !account.IsActive;
        await db.SaveChangesAsync();
        TempData["Message"] = account.IsActive
            ? $"Đã mở khóa tài khoản '{account.Username}'."
            : $"Đã khóa tài khoản '{account.Username}'.";

        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostResetPasswordAsync()
    {
        if (string.IsNullOrWhiteSpace(ResetInput.NewPassword) || ResetInput.NewPassword.Length < 6)
        {
            TempData["Error"] = "Mật khẩu mới phải có ít nhất 6 ký tự.";
            return RedirectToPage(new { editId = ResetInput.AccountId });
        }

        var account = await db.Accounts.FirstOrDefaultAsync(a => a.Id == ResetInput.AccountId);
        if (account == null)
        {
            TempData["Error"] = "Không tìm thấy tài khoản.";
            return RedirectToPage();
        }

        account.PasswordHash = authService.HashPassword(account, ResetInput.NewPassword);
        await db.SaveChangesAsync();
        TempData["Message"] = $"Đã đặt lại mật khẩu mới cho tài khoản '{account.Username}'.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var account = await db.Accounts.Include(a => a.Role).FirstOrDefaultAsync(a => a.Id == id);
        if (account == null)
        {
            TempData["Error"] = "Không tìm thấy tài khoản.";
            return RedirectToPage();
        }

        if (int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var currentId) && currentId == id)
        {
            TempData["Error"] = "Không thể tự xóa tài khoản đang đăng nhập.";
            return RedirectToPage();
        }

        if (account.Role?.Code == "ADMIN")
        {
            var otherAdmins = await db.Accounts.CountAsync(a => a.Id != id && a.IsActive && a.Role != null && a.Role.Code == "ADMIN");
            if (otherAdmins == 0)
            {
                TempData["Error"] = "Hệ thống phải giữ lại ít nhất 1 tài khoản quản trị viên (ADMIN) đang hoạt động.";
                return RedirectToPage();
            }
        }

        var username = account.Username;
        db.Accounts.Remove(account);
        await db.SaveChangesAsync();
        TempData["Message"] = $"Đã xóa tài khoản '{username}'.";
        return RedirectToPage();
    }

    private async Task LoadDataAsync(int? editId)
    {
        var allAccounts = await db.Accounts
            .Include(a => a.Role)
            .Include(a => a.Employee)
            .Include(a => a.Customer)
            .OrderBy(a => a.Id)
            .ToListAsync();

        TotalAccounts = allAccounts.Count;
        ActiveAccounts = allAccounts.Count(a => a.IsActive);
        LockedAccounts = allAccounts.Count(a => !a.IsActive);
        LinkedEmployeeAccounts = allAccounts.Count(a => a.EmployeeId.HasValue);

        IEnumerable<Account> filtered = allAccounts;
        if (!string.IsNullOrWhiteSpace(Search))
        {
            var kw = Search.Trim().ToLowerInvariant();
            filtered = filtered.Where(a =>
                a.Username.ToLowerInvariant().Contains(kw) ||
                a.DisplayName.ToLowerInvariant().Contains(kw) ||
                (a.Email != null && a.Email.ToLowerInvariant().Contains(kw)) ||
                (a.Employee != null && a.Employee.EmployeeCode.ToLowerInvariant().Contains(kw)));
        }
        if (FilterRoleId.HasValue)
            filtered = filtered.Where(a => a.RoleId == FilterRoleId.Value);
        if (FilterStatus == "active")
            filtered = filtered.Where(a => a.IsActive);
        else if (FilterStatus == "locked")
            filtered = filtered.Where(a => !a.IsActive);

        Accounts = filtered.ToList();
        Roles = await db.Roles.OrderBy(r => r.Id).ToListAsync();

        var linkedEmpIds = allAccounts
            .Where(a => a.EmployeeId.HasValue && a.Id != editId)
            .Select(a => a.EmployeeId!.Value)
            .ToHashSet();

        AvailableEmployees = await db.Employees
            .Where(e => !linkedEmpIds.Contains(e.Id))
            .OrderBy(e => e.EmployeeCode)
            .ToListAsync();
    }

    public class AccountInputModel
    {
        public int Id { get; set; }

        [Required, StringLength(50, MinimumLength = 3)]
        public string Username { get; set; } = "";

        [StringLength(100)]
        public string? Password { get; set; }

        [Required, StringLength(120)]
        public string DisplayName { get; set; } = "";

        [EmailAddress, StringLength(160)]
        public string? Email { get; set; }

        public int RoleId { get; set; }

        public int? EmployeeId { get; set; }

        public bool IsActive { get; set; } = true;
    }

    public class ResetPasswordInputModel
    {
        public int AccountId { get; set; }

        [Required, StringLength(100, MinimumLength = 6)]
        public string NewPassword { get; set; } = "";
    }
}
