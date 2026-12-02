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
            .Include(a => a.Customer)
            .Include(a => a.Role!)
                .ThenInclude(r => r.RolePermissions)
                    .ThenInclude(rp => rp.Permission)
            .FirstOrDefaultAsync(a => a.Username.ToLower() == normalized.ToLower());

        if (account == null || !VerifyPassword(account, password))
            return (null, null, "Tên đăng nhập hoặc mật khẩu không chính xác.");

        if (!account.IsActive)
            return (null, null, "Tài khoản này đang bị khóa. Vui lòng liên hệ bộ phận hỗ trợ.");

        if (account.Role == null || !account.Role.IsActive)
            return (null, null, "Vai trò của tài khoản hiện đang bị vô hiệu hóa.");

        account.LastLoginAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        var principal = BuildPrincipal(account);
        return (account, principal, null);
    }

    public async Task<(Account? Account, ClaimsPrincipal? Principal, string? Error)> RegisterCustomerAsync(
        string username,
        string password,
        string fullName,
        string phone,
        string? email,
        string? identityNumber)
    {
        var normalizedUsername = (username ?? string.Empty).Trim();
        var cleanName = (fullName ?? string.Empty).Trim();
        var cleanPhone = (phone ?? string.Empty).Trim();
        var cleanEmail = string.IsNullOrWhiteSpace(email) ? null : email.Trim();
        var cleanIdentity = string.IsNullOrWhiteSpace(identityNumber) ? null : identityNumber.Trim();

        if (normalizedUsername.Length < 3)
            return (null, null, "Tên đăng nhập phải có ít nhất 3 ký tự.");

        if (string.IsNullOrWhiteSpace(password) || password.Length < 6)
            return (null, null, "Mật khẩu phải có ít nhất 6 ký tự.");

        if (string.IsNullOrWhiteSpace(cleanName) || string.IsNullOrWhiteSpace(cleanPhone))
            return (null, null, "Vui lòng nhập đầy đủ họ tên và số điện thoại.");

        if (await db.Accounts.AnyAsync(a => a.Username.ToLower() == normalizedUsername.ToLower()))
            return (null, null, $"Tên đăng nhập '{normalizedUsername}' đã tồn tại.");

        var customerRole = await db.Roles
            .Include(r => r.RolePermissions)
                .ThenInclude(rp => rp.Permission)
            .FirstOrDefaultAsync(r => r.Code == "CUSTOMER");

        if (customerRole == null)
        {
            customerRole = new Role
            {
                Code = "CUSTOMER",
                Name = "Khách hàng",
                Description = "Tài khoản khách hàng để đặt phòng, tra cứu kỳ lưu trú, hóa đơn và gửi đánh giá.",
                IsSystem = true,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };
            db.Roles.Add(customerRole);
            await db.SaveChangesAsync();
        }

        var existingCustomer = await db.Customers.FirstOrDefaultAsync(c =>
            c.Phone == cleanPhone ||
            (cleanEmail != null && c.Email != null && c.Email.ToLower() == cleanEmail.ToLower()));

        if (existingCustomer != null)
        {
            var customerHasAccount = await db.Accounts.AnyAsync(a => a.CustomerId == existingCustomer.Id);
            if (customerHasAccount)
                return (null, null, "Số điện thoại hoặc email này đã được đăng ký tài khoản.");

            existingCustomer.FullName = cleanName;
            existingCustomer.Phone = cleanPhone;
            existingCustomer.Email = cleanEmail ?? existingCustomer.Email;
            existingCustomer.IdentityNumber = cleanIdentity ?? existingCustomer.IdentityNumber;
        }
        else
        {
            existingCustomer = new Customer
            {
                FullName = cleanName,
                Phone = cleanPhone,
                Email = cleanEmail,
                IdentityNumber = cleanIdentity,
                CreatedAt = DateTime.UtcNow
            };
            db.Customers.Add(existingCustomer);
            await db.SaveChangesAsync();
        }

        var account = new Account
        {
            Username = normalizedUsername,
            DisplayName = cleanName,
            Email = cleanEmail,
            RoleId = customerRole.Id,
            Role = customerRole,
            CustomerId = existingCustomer.Id,
            Customer = existingCustomer,
            IsActive = true,
            LastLoginAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow
        };
        account.PasswordHash = HashPassword(account, password);

        db.Accounts.Add(account);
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
            new(ClaimTypes.Role, account.Role?.Code ?? "CUSTOMER"),
            new("role_name", account.Role?.Name ?? "Khách hàng"),
            new("employee_code", account.Employee?.EmployeeCode ?? ""),
            new("customer_phone", account.Customer?.Phone ?? "")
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
