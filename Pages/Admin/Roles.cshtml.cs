using System.ComponentModel.DataAnnotations;
using HotelManagement.Data;
using HotelManagement.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace HotelManagement.Pages.Admin;

public class RolesModel(HotelDbContext db) : PageModel
{
    public List<Role> Roles { get; set; } = new();
    public List<Permission> Permissions { get; set; } = new();
    public Role? SelectedRole { get; set; }
    public HashSet<int> SelectedRolePermissionIds { get; set; } = new();

    public int TotalRolePermissions { get; set; }
    public int AssignedAccountCount { get; set; }

    [BindProperty(SupportsGet = true)]
    public string Tab { get; set; } = "matrix";

    [BindProperty(SupportsGet = true)]
    public int? SelectedRoleId { get; set; }

    [BindProperty]
    public RoleInputModel RoleInput { get; set; } = new();

    [BindProperty]
    public PermissionInputModel PermissionInput { get; set; } = new();

    [BindProperty]
    public int MatrixRoleId { get; set; }

    [BindProperty]
    public List<int> GrantedPermissionIds { get; set; } = new();

    public async Task OnGetAsync(int? editRoleId, int? editPermissionId)
    {
        Tab = NormalizeTab(Tab);
        await LoadDataAsync();

        if (editRoleId.HasValue)
        {
            Tab = "roles";
            var role = Roles.FirstOrDefault(r => r.Id == editRoleId.Value);
            if (role != null)
            {
                RoleInput = new RoleInputModel
                {
                    Id = role.Id,
                    Code = role.Code,
                    Name = role.Name,
                    Description = role.Description,
                    IsActive = role.IsActive,
                    IsSystem = role.IsSystem
                };
            }
        }

        if (editPermissionId.HasValue)
        {
            Tab = "permissions";
            var perm = Permissions.FirstOrDefault(p => p.Id == editPermissionId.Value);
            if (perm != null)
            {
                PermissionInput = new PermissionInputModel
                {
                    Id = perm.Id,
                    Code = perm.Code,
                    Name = perm.Name,
                    Module = perm.Module,
                    Description = perm.Description,
                    IsActive = perm.IsActive
                };
            }
        }
    }

    public async Task<IActionResult> OnPostSaveMatrixAsync()
    {
        var role = await db.Roles
            .Include(r => r.RolePermissions)
            .FirstOrDefaultAsync(r => r.Id == MatrixRoleId);

        if (role == null)
        {
            TempData["Error"] = "Không tìm thấy vai trò cần phân quyền.";
            return RedirectToPage(new { tab = "matrix" });
        }

        var selectedIds = (GrantedPermissionIds ?? new List<int>()).Distinct().ToList();
        var validIds = await db.Permissions
            .Where(p => selectedIds.Contains(p.Id))
            .Select(p => p.Id)
            .ToListAsync();

        // Đảm bảo vai trò ADMIN luôn giữ các quyền hệ thống cốt lõi
        if (role.Code == "ADMIN")
        {
            var requiredCodes = new[] { PermissionConstants.RoleManage, PermissionConstants.AccountManage, PermissionConstants.DashboardView };
            var requiredIds = await db.Permissions
                .Where(p => requiredCodes.Contains(p.Code))
                .Select(p => p.Id)
                .ToListAsync();

            foreach (var reqId in requiredIds)
            {
                if (!validIds.Contains(reqId)) validIds.Add(reqId);
            }
        }

        db.RolePermissions.RemoveRange(role.RolePermissions);
        foreach (var permId in validIds)
        {
            db.RolePermissions.Add(new RolePermission
            {
                RoleId = role.Id,
                PermissionId = permId,
                GrantedAt = DateTime.UtcNow
            });
        }

        await db.SaveChangesAsync();
        TempData["Message"] = $"Đã cập nhật ma trận phân quyền ({validIds.Count} quyền) cho vai trò '{role.Name}'.";
        return RedirectToPage(new { tab = "matrix", selectedRoleId = role.Id });
    }

    public async Task<IActionResult> OnPostSaveRoleAsync()
    {
        var code = (RoleInput.Code ?? string.Empty).Trim().ToUpperInvariant();
        var name = (RoleInput.Name ?? string.Empty).Trim();

        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name))
        {
            TempData["Error"] = "Vui lòng nhập đầy đủ mã vai trò và tên vai trò.";
            return RedirectToPage(new { tab = "roles", editRoleId = RoleInput.Id > 0 ? RoleInput.Id : (int?)null });
        }

        if (RoleInput.Id == 0)
        {
            if (await db.Roles.AnyAsync(r => r.Code.ToUpper() == code || r.Name.ToLower() == name.ToLower()))
            {
                TempData["Error"] = "Mã vai trò hoặc tên vai trò đã tồn tại.";
                return RedirectToPage(new { tab = "roles" });
            }

            var role = new Role
            {
                Code = code,
                Name = name,
                Description = RoleInput.Description?.Trim(),
                IsActive = RoleInput.IsActive,
                IsSystem = false,
                CreatedAt = DateTime.UtcNow
            };
            db.Roles.Add(role);
            await db.SaveChangesAsync();
            TempData["Message"] = $"Đã thêm vai trò '{role.Name}' ({role.Code}).";
        }
        else
        {
            var role = await db.Roles.FirstOrDefaultAsync(r => r.Id == RoleInput.Id);
            if (role == null)
            {
                TempData["Error"] = "Không tìm thấy vai trò.";
                return RedirectToPage(new { tab = "roles" });
            }

            if (await db.Roles.AnyAsync(r => r.Id != RoleInput.Id && (r.Code.ToUpper() == code || r.Name.ToLower() == name.ToLower())))
            {
                TempData["Error"] = "Mã vai trò hoặc tên vai trò bị trùng với vai trò khác.";
                return RedirectToPage(new { tab = "roles", editRoleId = RoleInput.Id });
            }

            if (!role.IsSystem) role.Code = code;
            role.Name = name;
            role.Description = RoleInput.Description?.Trim();
            role.IsActive = role.IsSystem || RoleInput.IsActive;

            await db.SaveChangesAsync();
            TempData["Message"] = $"Đã cập nhật vai trò '{role.Name}'.";
        }

        return RedirectToPage(new { tab = "roles" });
    }

    public async Task<IActionResult> OnPostDeleteRoleAsync(int id)
    {
        var role = await db.Roles.Include(r => r.Accounts).FirstOrDefaultAsync(r => r.Id == id);
        if (role == null)
        {
            TempData["Error"] = "Không tìm thấy vai trò.";
            return RedirectToPage(new { tab = "roles" });
        }

        if (role.IsSystem)
        {
            TempData["Error"] = "Không thể xóa vai trò mặc định của hệ thống.";
            return RedirectToPage(new { tab = "roles" });
        }

        if (role.Accounts.Count > 0)
        {
            TempData["Error"] = $"Vai trò '{role.Name}' đang có {role.Accounts.Count} tài khoản sử dụng. Vui lòng chuyển vai trò cho các tài khoản trước khi xóa.";
            return RedirectToPage(new { tab = "roles" });
        }

        db.Roles.Remove(role);
        await db.SaveChangesAsync();
        TempData["Message"] = $"Đã xóa vai trò '{role.Name}'.";
        return RedirectToPage(new { tab = "roles" });
    }

    public async Task<IActionResult> OnPostSavePermissionAsync()
    {
        var code = (PermissionInput.Code ?? string.Empty).Trim().ToUpperInvariant();
        var name = (PermissionInput.Name ?? string.Empty).Trim();
        var module = (PermissionInput.Module ?? "Hệ thống").Trim();

        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name))
        {
            TempData["Error"] = "Vui lòng nhập đầy đủ mã quyền và tên quyền.";
            return RedirectToPage(new { tab = "permissions", editPermissionId = PermissionInput.Id > 0 ? PermissionInput.Id : (int?)null });
        }

        if (PermissionInput.Id == 0)
        {
            if (await db.Permissions.AnyAsync(p => p.Code.ToUpper() == code))
            {
                TempData["Error"] = $"Mã quyền '{code}' đã tồn tại.";
                return RedirectToPage(new { tab = "permissions" });
            }

            db.Permissions.Add(new Permission
            {
                Code = code,
                Name = name,
                Module = module,
                Description = PermissionInput.Description?.Trim(),
                IsActive = PermissionInput.IsActive
            });
            await db.SaveChangesAsync();
            TempData["Message"] = $"Đã thêm quyền '{code}'.";
        }
        else
        {
            var perm = await db.Permissions.FirstOrDefaultAsync(p => p.Id == PermissionInput.Id);
            if (perm == null)
            {
                TempData["Error"] = "Không tìm thấy quyền cần sửa.";
                return RedirectToPage(new { tab = "permissions" });
            }

            if (await db.Permissions.AnyAsync(p => p.Id != PermissionInput.Id && p.Code.ToUpper() == code))
            {
                TempData["Error"] = $"Mã quyền '{code}' đã được sử dụng.";
                return RedirectToPage(new { tab = "permissions", editPermissionId = PermissionInput.Id });
            }

            perm.Code = code;
            perm.Name = name;
            perm.Module = module;
            perm.Description = PermissionInput.Description?.Trim();
            perm.IsActive = PermissionInput.IsActive;
            await db.SaveChangesAsync();
            TempData["Message"] = $"Đã cập nhật quyền '{perm.Code}'.";
        }

        return RedirectToPage(new { tab = "permissions" });
    }

    public async Task<IActionResult> OnPostDeletePermissionAsync(int id)
    {
        var perm = await db.Permissions.FirstOrDefaultAsync(p => p.Id == id);
        if (perm == null)
        {
            TempData["Error"] = "Không tìm thấy quyền.";
            return RedirectToPage(new { tab = "permissions" });
        }

        if (PermissionConstants.All.Contains(perm.Code, StringComparer.OrdinalIgnoreCase))
        {
            TempData["Error"] = $"Không thể xóa quyền cốt lõi '{perm.Code}' của hệ thống.";
            return RedirectToPage(new { tab = "permissions" });
        }

        db.Permissions.Remove(perm);
        await db.SaveChangesAsync();
        TempData["Message"] = $"Đã xóa quyền '{perm.Code}'.";
        return RedirectToPage(new { tab = "permissions" });
    }

    private async Task LoadDataAsync()
    {
        Roles = await db.Roles
            .Include(r => r.RolePermissions)
            .Include(r => r.Accounts)
            .OrderBy(r => r.Id)
            .ToListAsync();

        Permissions = await db.Permissions
            .OrderBy(p => p.Module)
            .ThenBy(p => p.Id)
            .ToListAsync();

        TotalRolePermissions = Roles.Sum(r => r.RolePermissions.Count);
        AssignedAccountCount = Roles.Sum(r => r.Accounts.Count);

        SelectedRole = SelectedRoleId.HasValue
            ? Roles.FirstOrDefault(r => r.Id == SelectedRoleId.Value) ?? Roles.FirstOrDefault()
            : Roles.FirstOrDefault();

        if (SelectedRole != null)
        {
            SelectedRoleId = SelectedRole.Id;
            MatrixRoleId = SelectedRole.Id;
            SelectedRolePermissionIds = SelectedRole.RolePermissions.Select(rp => rp.PermissionId).ToHashSet();
        }
    }

    private static string NormalizeTab(string? tab)
        => tab?.ToLowerInvariant() switch
        {
            "roles" => "roles",
            "permissions" => "permissions",
            _ => "matrix"
        };

    public class RoleInputModel
    {
        public int Id { get; set; }
        [Required, StringLength(50)] public string Code { get; set; } = "";
        [Required, StringLength(100)] public string Name { get; set; } = "";
        [StringLength(300)] public string? Description { get; set; }
        public bool IsActive { get; set; } = true;
        public bool IsSystem { get; set; }
    }

    public class PermissionInputModel
    {
        public int Id { get; set; }
        [Required, StringLength(60)] public string Code { get; set; } = "";
        [Required, StringLength(120)] public string Name { get; set; } = "";
        [Required, StringLength(60)] public string Module { get; set; } = "Hệ thống";
        [StringLength(300)] public string? Description { get; set; }
        public bool IsActive { get; set; } = true;
    }
}
