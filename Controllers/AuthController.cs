using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using HotelManagement.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HotelManagement.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController(HotelDbContext db, AuthService authService) : ControllerBase
{
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var (account, principal, error) = await authService.ValidateCredentialsAsync(request.Username, request.Password);
        if (account == null || principal == null)
            return Unauthorized(new { message = error });

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            new AuthenticationProperties
            {
                IsPersistent = request.RememberMe,
                ExpiresUtc = request.RememberMe ? DateTimeOffset.UtcNow.AddDays(7) : DateTimeOffset.UtcNow.AddHours(8)
            });

        var permissions = principal.Claims
            .Where(c => c.Type == PermissionConstants.ClaimType)
            .Select(c => c.Value)
            .ToList();

        return Ok(new
        {
            account.Id,
            account.Username,
            account.DisplayName,
            account.Email,
            RoleCode = account.Role?.Code,
            RoleName = account.Role?.Name,
            EmployeeCode = account.Employee?.EmployeeCode,
            Permissions = permissions,
            account.LastLoginAt
        });
    }

    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request)
    {
        var (account, principal, error) = await authService.RegisterCustomerAsync(
            request.Username,
            request.Password,
            request.FullName,
            request.Phone,
            request.Email,
            request.IdentityNumber);

        if (account == null || principal == null)
            return BadRequest(new { message = error });

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            new AuthenticationProperties
            {
                IsPersistent = true,
                ExpiresUtc = DateTimeOffset.UtcNow.AddDays(7)
            });

        return Ok(new
        {
            account.Id,
            account.Username,
            account.DisplayName,
            account.Email,
            RoleCode = account.Role?.Code,
            RoleName = account.Role?.Name,
            account.CustomerId
        });
    }

    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return Ok(new { message = "Đã đăng xuất khỏi hệ thống." });
    }

    [HttpGet("me")]
    [Authorize]
    public IActionResult Me()
    {
        return Ok(new
        {
            Id = User.FindFirstValue(ClaimTypes.NameIdentifier),
            Username = User.Identity?.Name,
            DisplayName = User.FindFirstValue("display_name"),
            Email = User.FindFirstValue(ClaimTypes.Email),
            RoleCode = User.FindFirstValue(ClaimTypes.Role),
            RoleName = User.FindFirstValue("role_name"),
            EmployeeCode = User.FindFirstValue("employee_code"),
            Permissions = User.Claims
                .Where(c => c.Type == PermissionConstants.ClaimType)
                .Select(c => c.Value)
                .ToList()
        });
    }

    [HttpPost("change-password")]
    [Authorize]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var accountId))
            return Unauthorized(new { message = "Phiên đăng nhập không hợp lệ." });

        var account = await db.Accounts.FirstOrDefaultAsync(a => a.Id == accountId);
        if (account == null)
            return NotFound(new { message = "Không tìm thấy tài khoản." });

        if (!authService.VerifyPassword(account, request.CurrentPassword))
            return BadRequest(new { message = "Mật khẩu hiện tại không đúng." });

        account.PasswordHash = authService.HashPassword(account, request.NewPassword);
        await db.SaveChangesAsync();

        return Ok(new { message = "Đổi mật khẩu thành công." });
    }
}

public record LoginRequest(
    [Required] string Username,
    [Required] string Password,
    bool RememberMe = false);

public record ChangePasswordRequest(
    [Required] string CurrentPassword,
    [Required, StringLength(100, MinimumLength = 6)] string NewPassword);

public record RegisterRequest(
    [Required, StringLength(50, MinimumLength = 3)] string Username,
    [Required, StringLength(100, MinimumLength = 6)] string Password,
    [Required, StringLength(120)] string FullName,
    [Required, Phone, StringLength(20)] string Phone,
    [EmailAddress, StringLength(160)] string? Email,
    [StringLength(20)] string? IdentityNumber);
