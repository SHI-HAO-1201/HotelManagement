using System.Security.Claims;
using HotelManagement.Models;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace HotelManagement.Data;

public class AuthService(HotelDbContext db)
{
    private readonly PasswordHasher<Account> _hasher = new();

    public string HashPassword(Account account, string plainPassword)
        => _hasher.HashPassword(account, plainPassword);

    public bool VerifyPassword(Account account, string plainPassword)
    {
        if (string.IsNullOrWhiteSpace(account.PasswordHash)) return false;
        var result = _hasher.VerifyHashedPassword(account, account.PasswordHash, plainPassword);
        return result is PasswordVerificationResult.Success or PasswordVerificationResult.SuccessRehashNeeded;
    }

    public async Task<(Account? Account, ClaimsPrincipal? Principal, string? Error)> ValidateCredentialsAsync(
        string username, string password)
    {
        var normalized = (username ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(normalized) || string.IsNullOrWhiteSpace(password))
            return (null, null, "Vui lòng nhập đầy đủ tên đăng nhập và mật khẩu.");

        var account = await db.Accounts
            .Include(a => a.Employee)
            .Include(a => a.Role!)
                .ThenInclude(r => r.RolePermissions)
                    .ThenInclude(rp => rp.Permission)
            .FirstOrDefaultAsync(a => a.Username.ToLower() == normalized.ToLower());

        if (account == null || !VerifyPassword(account, password))
            return (null, null, "Tên đăng nhập hoặc mật khẩu không chính xác.");

        if (!account.IsActive)
            return (null, null, "Tài khoản này đang bị khóa. Vui lòng liên hệ quản trị viên.");

        if (account.Role == null || !account.Role.IsActive)
            return (null, null, "Vai trò của tài khoản hiện đang bị vô hiệu hóa.");

        account.LastLoginAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        var principal = BuildPrincipal(account);
        return (account, principal, null);
    }

    public static ClaimsPrincipal BuildPrincipal(Account account)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, account.Id.ToString()),
            new(ClaimTypes.Name, account.Username),
            new("display_name", account.DisplayName),
            new(ClaimTypes.Email, account.Email ?? ""),
            new(ClaimTypes.Role, account.Role?.Code ?? "STAFF"),
            new("role_name", account.Role?.Name ?? "Nhân viên"),
            new("employee_code", account.Employee?.EmployeeCode ?? "")
        };

        var permissions = account.Role?.RolePermissions
            .Where(rp => rp.Permission != null && rp.Permission.IsActive)
            .Select(rp => rp.Permission!.Code)
            .Distinct(StringComparer.OrdinalIgnoreCase) ?? Enumerable.Empty<string>();

        foreach (var perm in permissions)
        {
            claims.Add(new Claim(PermissionConstants.ClaimType, perm));
        }

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        return new ClaimsPrincipal(identity);
    }
}
