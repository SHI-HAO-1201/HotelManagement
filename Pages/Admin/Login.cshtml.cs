using System.ComponentModel.DataAnnotations;
using HotelManagement.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HotelManagement.Pages.Admin;

[AllowAnonymous]
public class LoginModel(AuthService authService) : PageModel
{
    [BindProperty]
    public LoginInput Input { get; set; } = new();

    [BindProperty(SupportsGet = true)]
    public string? ReturnUrl { get; set; }

    public string? ErrorMessage { get; set; }
    public bool IsAccessDenied { get; set; }

    public void OnGet()
    {
        if (User.Identity?.IsAuthenticated == true && !string.IsNullOrWhiteSpace(ReturnUrl))
        {
            IsAccessDenied = true;
            ErrorMessage = "Tài khoản hiện tại không có quyền truy cập trang bạn yêu cầu. Vui lòng đăng nhập bằng tài khoản có thẩm quyền.";
        }
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
            return Page();

        var (account, principal, error) = await authService.ValidateCredentialsAsync(Input.Username, Input.Password);
        if (account == null || principal == null)
        {
            ErrorMessage = error ?? "Đăng nhập thất bại.";
            return Page();
        }

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            new AuthenticationProperties
            {
                IsPersistent = Input.RememberMe,
                ExpiresUtc = Input.RememberMe ? DateTimeOffset.UtcNow.AddDays(7) : DateTimeOffset.UtcNow.AddHours(8)
            });

        var isStaff = principal.HasPermission(PermissionConstants.DashboardView);

        if (!string.IsNullOrWhiteSpace(ReturnUrl) && Url.IsLocalUrl(ReturnUrl))
        {
            if (isStaff || !ReturnUrl.StartsWith("/Admin", StringComparison.OrdinalIgnoreCase))
                return LocalRedirect(ReturnUrl);
        }

        return isStaff ? RedirectToPage("/Admin/Index") : RedirectToPage("/User/Index");
    }

    public async Task<IActionResult> OnPostLogoutAsync()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        TempData["LogoutMessage"] = "Bạn đã đăng xuất khỏi hệ thống quản trị thành công.";
        return RedirectToPage("/Admin/Login");
    }

    public class LoginInput
    {
        [Required(ErrorMessage = "Vui lòng nhập tên đăng nhập.")]
        [Display(Name = "Tên đăng nhập")]
        public string Username { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập mật khẩu.")]
        [DataType(DataType.Password)]
        [Display(Name = "Mật khẩu")]
        public string Password { get; set; } = "";

        [Display(Name = "Ghi nhớ đăng nhập")]
        public bool RememberMe { get; set; }
    }
}
