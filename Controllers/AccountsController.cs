using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using HotelManagement.Data;
using HotelManagement.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HotelManagement.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class AccountsController(HotelDbContext db, AuthService authService) : ControllerBase
{
    // ---- TaiKhoan (Accounts) ----

    [HttpGet]
    [Authorize(Policy = PermissionConstants.AccountManage)]
    public async Task<IActionResult> GetAccounts([FromQuery] string? search, [FromQuery] int? roleId, [FromQuery] bool? active)
    {
        var query = db.Accounts
            .Include(a => a.Role)
            .Include(a => a.Employee)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var kw = search.Trim().ToLower();
            query = query.Where(a =>
                a.Username.ToLower().Contains(kw) ||
                a.DisplayName.ToLower().Contains(kw) ||
                (a.Email != null && a.Email.ToLower().Contains(kw)));
        }

        if (roleId.HasValue) query = query.Where(a => a.RoleId == roleId.Value);
        if (active.HasValue) query = query.Where(a => a.IsActive == active.Value);

        var accounts = await query
            .OrderBy(a => a.Id)
            .Select(a => new
            {
                a.Id,
                a.Username,
                a.DisplayName,
                a.Email,
                a.RoleId,
                RoleCode = a.Role != null ? a.Role.Code : "",
                RoleName = a.Role != null ? a.Role.Name : "",
                a.EmployeeId,
                EmployeeCode = a.Employee != null ? a.Employee.EmployeeCode : null,
                EmployeeName = a.Employee != null ? a.Employee.FullName : null,
                a.IsActive,
                a.LastLoginAt,
                a.CreatedAt
            })
            .ToListAsync();

        return Ok(accounts);
    }

    [HttpGet("{id:int}")]
    [Authorize(Policy = PermissionConstants.AccountManage)]
    public async Task<IActionResult> GetAccount(int id)
    {
        var account = await db.Accounts
            .Include(a => a.Role)
            .Include(a => a.Employee)
            .FirstOrDefaultAsync(a => a.Id == id);

        return account == null ? NotFound(new { message = "Không tìm thấy tài khoản." }) : Ok(account);
    }

    [HttpPost]
    [Authorize(Policy = PermissionConstants.AccountManage)]
    public async Task<IActionResult> CreateAccount([FromBody] CreateAccountRequest request)
    {
        var username = request.Username.Trim();
        if (await db.Accounts.AnyAsync(a => a.Username.ToLower() == username.ToLower()))
            return BadRequest(new { message = $"Tên đăng nhập '{username}' đã tồn tại." });

        if (!await db.Roles.AnyAsync(r => r.Id == request.RoleId))
            return BadRequest(new { message = "Vai trò được chọn không tồn tại." });

        if (request.EmployeeId.HasValue)
        {
            var empExists = await db.Employees.AnyAsync(e => e.Id == request.EmployeeId.Value);
            if (!empExists)
                return BadRequest(new { message = "Nhân viên được chọn không tồn tại." });

            if (await db.Accounts.AnyAsync(a => a.EmployeeId == request.EmployeeId.Value))
                return BadRequest(new { message = "Nhân viên này đã được gán tài khoản khác." });
        }

        var account = new Account
        {
            Username = username,
            DisplayName = request.DisplayName.Trim(),
            Email = string.IsNullOrWhiteSpace(request.Email) ? null : request.Email.Trim(),
            RoleId = request.RoleId,
            EmployeeId = request.EmployeeId,
            IsActive = request.IsActive,
            CreatedAt = DateTime.UtcNow
        };
        account.PasswordHash = authService.HashPassword(account, request.Password);

        db.Accounts.Add(account);
        await db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetAccount), new { id = account.Id }, account);
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = PermissionConstants.AccountManage)]
    public async Task<IActionResult> UpdateAccount(int id, [FromBody] UpdateAccountRequest request)
    {
        var account = await db.Accounts.FirstOrDefaultAsync(a => a.Id == id);
        if (account == null)
            return NotFound(new { message = "Không tìm thấy tài khoản." });

        if (!await db.Roles.AnyAsync(r => r.Id == request.RoleId))
            return BadRequest(new { message = "Vai trò được chọn không tồn tại." });

        if (request.EmployeeId.HasValue)
        {
            if (!await db.Employees.AnyAsync(e => e.Id == request.EmployeeId.Value))
                return BadRequest(new { message = "Nhân viên được chọn không tồn tại." });

            if (await db.Accounts.AnyAsync(a => a.EmployeeId == request.EmployeeId.Value && a.Id != id))
                return BadRequest(new { message = "Nhân viên này đã được gán cho tài khoản khác." });
        }

        account.DisplayName = request.DisplayName.Trim();
        account.Email = string.IsNullOrWhiteSpace(request.Email) ? null : request.Email.Trim();
        account.RoleId = request.RoleId;
        account.EmployeeId = request.EmployeeId;
        account.IsActive = request.IsActive;

        await db.SaveChangesAsync();
        return Ok(account);
    }

    [HttpPatch("{id:int}/toggle-status")]
    [Authorize(Policy = PermissionConstants.AccountManage)]
    public async Task<IActionResult> ToggleStatus(int id)
    {
        var account = await db.Accounts.FirstOrDefaultAsync(a => a.Id == id);
        if (account == null)
            return NotFound(new { message = "Không tìm thấy tài khoản." });

        if (int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var currentId) && currentId == id)
            return BadRequest(new { message = "Không thể tự khóa tài khoản đang đăng nhập." });

        account.IsActive = !account.IsActive;
        await db.SaveChangesAsync();
        return Ok(new { account.Id, account.IsActive });
    }

    [HttpPost("{id:int}/reset-password")]
    [Authorize(Policy = PermissionConstants.AccountManage)]
    public async Task<IActionResult> ResetPassword(int id, [FromBody] ResetPasswordRequest request)
    {
        var account = await db.Accounts.FirstOrDefaultAsync(a => a.Id == id);
        if (account == null)
            return NotFound(new { message = "Không tìm thấy tài khoản." });

        account.PasswordHash = authService.HashPassword(account, request.NewPassword);
        await db.SaveChangesAsync();
        return Ok(new { message = $"Đã đặt lại mật khẩu cho tài khoản '{account.Username}'." });
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = PermissionConstants.AccountManage)]
    public async Task<IActionResult> DeleteAccount(int id)
    {
        var account = await db.Accounts.Include(a => a.Role).FirstOrDefaultAsync(a => a.Id == id);
        if (account == null)
            return NotFound(new { message = "Không tìm thấy tài khoản." });

        if (int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var currentId) && currentId == id)
            return BadRequest(new { message = "Không thể tự xóa tài khoản đang đăng nhập." });

        if (account.Role?.Code == "ADMIN")
        {
            var otherAdmins = await db.Accounts.CountAsync(a => a.Id != id && a.IsActive && a.Role != null && a.Role.Code == "ADMIN");
            if (otherAdmins == 0)
                return BadRequest(new { message = "Phải giữ lại ít nhất một tài khoản quản trị viên (ADMIN) đang hoạt động." });
        }

        db.Accounts.Remove(account);
        await db.SaveChangesAsync();
        return NoContent();
    }

    // ---- VaiTro (Roles) & Quyen (Permissions) & PhanQuyen (RolePermissions) ----

    [HttpGet("roles")]
    [Authorize(Policy = PermissionConstants.RoleManage)]
    public async Task<IActionResult> GetRoles()
    {
        var roles = await db.Roles
            .Include(r => r.RolePermissions)
                .ThenInclude(rp => rp.Permission)
            .Include(r => r.Accounts)
            .OrderBy(r => r.Id)
            .Select(r => new
            {
                r.Id,
                r.Code,
                r.Name,
                r.Description,
                r.IsSystem,
                r.IsActive,
                AccountCount = r.Accounts.Count,
                PermissionIds = r.RolePermissions.Select(rp => rp.PermissionId).ToList(),
                PermissionCodes = r.RolePermissions
                    .Where(rp => rp.Permission != null)
                    .Select(rp => rp.Permission!.Code)
                    .ToList()
            })
            .ToListAsync();

        return Ok(roles);
    }

    [HttpPost("roles")]
    [Authorize(Policy = PermissionConstants.RoleManage)]
    public async Task<IActionResult> CreateRole([FromBody] RoleRequest request)
    {
        var code = request.Code.Trim().ToUpperInvariant();
        var name = request.Name.Trim();

        if (await db.Roles.AnyAsync(r => r.Code.ToUpper() == code || r.Name.ToLower() == name.ToLower()))
            return BadRequest(new { message = "Mã vai trò hoặc tên vai trò đã tồn tại." });

        var role = new Role
        {
            Code = code,
            Name = name,
            Description = request.Description?.Trim(),
            IsActive = request.IsActive,
            IsSystem = false,
            CreatedAt = DateTime.UtcNow
        };
        db.Roles.Add(role);
        await db.SaveChangesAsync();
        return Ok(role);
    }

    [HttpPut("roles/{id:int}")]
    [Authorize(Policy = PermissionConstants.RoleManage)]
    public async Task<IActionResult> UpdateRole(int id, [FromBody] RoleRequest request)
    {
        var role = await db.Roles.FirstOrDefaultAsync(r => r.Id == id);
        if (role == null) return NotFound(new { message = "Không tìm thấy vai trò." });

        var code = request.Code.Trim().ToUpperInvariant();
        var name = request.Name.Trim();

        if (await db.Roles.AnyAsync(r => r.Id != id && (r.Code.ToUpper() == code || r.Name.ToLower() == name.ToLower())))
            return BadRequest(new { message = "Mã vai trò hoặc tên vai trò bị trùng." });

        if (!role.IsSystem) role.Code = code;
        role.Name = name;
        role.Description = request.Description?.Trim();
        role.IsActive = role.IsSystem || request.IsActive;

        await db.SaveChangesAsync();
        return Ok(role);
    }

    [HttpDelete("roles/{id:int}")]
    [Authorize(Policy = PermissionConstants.RoleManage)]
    public async Task<IActionResult> DeleteRole(int id)
    {
        var role = await db.Roles.Include(r => r.Accounts).FirstOrDefaultAsync(r => r.Id == id);
        if (role == null) return NotFound(new { message = "Không tìm thấy vai trò." });
        if (role.IsSystem) return BadRequest(new { message = "Không thể xóa vai trò mặc định của hệ thống." });
        if (role.Accounts.Count > 0) return BadRequest(new { message = "Không thể xóa vai trò đang có tài khoản sử dụng." });

        db.Roles.Remove(role);
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpGet("permissions")]
    [Authorize(Policy = PermissionConstants.RoleManage)]
    public async Task<IActionResult> GetPermissions()
        => Ok(await db.Permissions.OrderBy(p => p.Module).ThenBy(p => p.Id).ToListAsync());

    [HttpPost("permissions")]
    [Authorize(Policy = PermissionConstants.RoleManage)]
    public async Task<IActionResult> CreatePermission([FromBody] PermissionRequest request)
    {
        var code = request.Code.Trim().ToUpperInvariant();
        if (await db.Permissions.AnyAsync(p => p.Code.ToUpper() == code))
            return BadRequest(new { message = $"Mã quyền '{code}' đã tồn tại." });

        var perm = new Permission
        {
            Code = code,
            Name = request.Name.Trim(),
            Module = request.Module.Trim(),
            Description = request.Description?.Trim(),
            IsActive = request.IsActive
        };
        db.Permissions.Add(perm);
        await db.SaveChangesAsync();
        return Ok(perm);
    }

    [HttpPut("roles/{id:int}/permissions")]
    [Authorize(Policy = PermissionConstants.RoleManage)]
    public async Task<IActionResult> UpdateRolePermissions(int id, [FromBody] UpdateRolePermissionsRequest request)
    {
        var role = await db.Roles.Include(r => r.RolePermissions).FirstOrDefaultAsync(r => r.Id == id);
        if (role == null) return NotFound(new { message = "Không tìm thấy vai trò." });

        var validPermissionIds = await db.Permissions
            .Where(p => request.PermissionIds.Contains(p.Id))
            .Select(p => p.Id)
            .ToListAsync();

        db.RolePermissions.RemoveRange(role.RolePermissions);
        foreach (var permId in validPermissionIds.Distinct())
        {
            db.RolePermissions.Add(new RolePermission
            {
                RoleId = role.Id,
                PermissionId = permId,
                GrantedAt = DateTime.UtcNow
            });
        }

        await db.SaveChangesAsync();
        return Ok(new { message = $"Đã cập nhật {validPermissionIds.Count} quyền cho vai trò '{role.Name}'." });
    }
}

public record CreateAccountRequest(
    [Required, StringLength(50, MinimumLength = 3)] string Username,
    [Required, StringLength(100, MinimumLength = 6)] string Password,
    [Required, StringLength(120)] string DisplayName,
    [EmailAddress, StringLength(160)] string? Email,
    int RoleId,
    int? EmployeeId,
    bool IsActive = true);

public record UpdateAccountRequest(
    [Required, StringLength(120)] string DisplayName,
    [EmailAddress, StringLength(160)] string? Email,
    int RoleId,
    int? EmployeeId,
    bool IsActive = true);

public record ResetPasswordRequest([Required, StringLength(100, MinimumLength = 6)] string NewPassword);

public record RoleRequest(
    [Required, StringLength(50)] string Code,
    [Required, StringLength(100)] string Name,
    [StringLength(300)] string? Description,
    bool IsActive = true);

public record PermissionRequest(
    [Required, StringLength(60)] string Code,
    [Required, StringLength(120)] string Name,
    [Required, StringLength(60)] string Module,
    [StringLength(300)] string? Description,
    bool IsActive = true);

public record UpdateRolePermissionsRequest(List<int> PermissionIds);
