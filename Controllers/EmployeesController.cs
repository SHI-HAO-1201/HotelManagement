using System.ComponentModel.DataAnnotations;
using HotelManagement.Data;
using HotelManagement.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HotelManagement.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = PermissionConstants.EmployeeManage)]
public class EmployeesController(HotelDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetEmployees([FromQuery] string? search, [FromQuery] string? department, [FromQuery] string? status)
    {
        var query = db.Employees.Include(e => e.Account).AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var kw = search.Trim().ToLower();
            query = query.Where(e =>
                e.EmployeeCode.ToLower().Contains(kw) ||
                e.FullName.ToLower().Contains(kw) ||
                e.Phone.Contains(kw) ||
                (e.Email != null && e.Email.ToLower().Contains(kw)));
        }

        if (!string.IsNullOrWhiteSpace(department))
            query = query.Where(e => e.Department == department.Trim());

        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(e => e.Status == status.Trim());

        var result = await query
            .OrderBy(e => e.EmployeeCode)
            .Select(e => new
            {
                e.Id,
                e.EmployeeCode,
                e.FullName,
                e.Gender,
                e.DateOfBirth,
                e.Phone,
                e.Email,
                e.IdentityNumber,
                e.Department,
                e.Position,
                e.HireDate,
                e.Status,
                e.Address,
                e.Note,
                HasAccount = e.Account != null,
                AccountUsername = e.Account != null ? e.Account.Username : null,
                e.CreatedAt
            })
            .ToListAsync();

        return Ok(result);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetEmployee(int id)
    {
        var employee = await db.Employees.Include(e => e.Account).FirstOrDefaultAsync(e => e.Id == id);
        return employee == null ? NotFound(new { message = "Không tìm thấy nhân viên." }) : Ok(employee);
    }

    [HttpPost]
    public async Task<IActionResult> CreateEmployee([FromBody] EmployeeRequest request)
    {
        var code = string.IsNullOrWhiteSpace(request.EmployeeCode)
            ? await GenerateNextCodeAsync()
            : request.EmployeeCode.Trim().ToUpperInvariant();

        if (await db.Employees.AnyAsync(e => e.EmployeeCode.ToUpper() == code))
            return BadRequest(new { message = $"Mã nhân viên '{code}' đã tồn tại." });

        var employee = new Employee
        {
            EmployeeCode = code,
            FullName = request.FullName.Trim(),
            Gender = string.IsNullOrWhiteSpace(request.Gender) ? "Nam" : request.Gender.Trim(),
            DateOfBirth = request.DateOfBirth,
            Phone = request.Phone.Trim(),
            Email = string.IsNullOrWhiteSpace(request.Email) ? null : request.Email.Trim(),
            IdentityNumber = string.IsNullOrWhiteSpace(request.IdentityNumber) ? null : request.IdentityNumber.Trim(),
            Department = request.Department.Trim(),
            Position = request.Position.Trim(),
            HireDate = request.HireDate ?? DateTime.Today,
            Status = string.IsNullOrWhiteSpace(request.Status) ? "Active" : request.Status.Trim(),
            Address = string.IsNullOrWhiteSpace(request.Address) ? null : request.Address.Trim(),
            Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        db.Employees.Add(employee);
        await db.SaveChangesAsync();
        return CreatedAtAction(nameof(GetEmployee), new { id = employee.Id }, employee);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateEmployee(int id, [FromBody] EmployeeRequest request)
    {
        var employee = await db.Employees.FirstOrDefaultAsync(e => e.Id == id);
        if (employee == null) return NotFound(new { message = "Không tìm thấy nhân viên." });

        var code = string.IsNullOrWhiteSpace(request.EmployeeCode)
            ? employee.EmployeeCode
            : request.EmployeeCode.Trim().ToUpperInvariant();

        if (await db.Employees.AnyAsync(e => e.Id != id && e.EmployeeCode.ToUpper() == code))
            return BadRequest(new { message = $"Mã nhân viên '{code}' đã được sử dụng." });

        employee.EmployeeCode = code;
        employee.FullName = request.FullName.Trim();
        employee.Gender = string.IsNullOrWhiteSpace(request.Gender) ? employee.Gender : request.Gender.Trim();
        employee.DateOfBirth = request.DateOfBirth;
        employee.Phone = request.Phone.Trim();
        employee.Email = string.IsNullOrWhiteSpace(request.Email) ? null : request.Email.Trim();
        employee.IdentityNumber = string.IsNullOrWhiteSpace(request.IdentityNumber) ? null : request.IdentityNumber.Trim();
        employee.Department = request.Department.Trim();
        employee.Position = request.Position.Trim();
        employee.HireDate = request.HireDate ?? employee.HireDate;
        employee.Status = string.IsNullOrWhiteSpace(request.Status) ? employee.Status : request.Status.Trim();
        employee.Address = string.IsNullOrWhiteSpace(request.Address) ? null : request.Address.Trim();
        employee.Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();

        await db.SaveChangesAsync();
        return Ok(employee);
    }

    [HttpPatch("{id:int}/status")]
    public async Task<IActionResult> UpdateStatus(int id, [FromBody] EmployeeStatusRequest request)
    {
        var employee = await db.Employees.FirstOrDefaultAsync(e => e.Id == id);
        if (employee == null) return NotFound(new { message = "Không tìm thấy nhân viên." });

        employee.Status = request.Status.Trim();
        await db.SaveChangesAsync();
        return Ok(new { employee.Id, employee.Status });
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteEmployee(int id)
    {
        var employee = await db.Employees.Include(e => e.Account).FirstOrDefaultAsync(e => e.Id == id);
        if (employee == null) return NotFound(new { message = "Không tìm thấy nhân viên." });

        if (employee.Account != null)
            return BadRequest(new { message = $"Nhân viên đang liên kết với tài khoản '{employee.Account.Username}'. Vui lòng gỡ liên kết hoặc xóa tài khoản trước." });

        db.Employees.Remove(employee);
        await db.SaveChangesAsync();
        return NoContent();
    }

    private async Task<string> GenerateNextCodeAsync()
    {
        var count = await db.Employees.CountAsync();
        var next = count + 1;
        while (await db.Employees.AnyAsync(e => e.EmployeeCode == $"NV{next:000}"))
            next++;
        return $"NV{next:000}";
    }
}

public record EmployeeRequest(
    [StringLength(20)] string? EmployeeCode,
    [Required, StringLength(120)] string FullName,
    [StringLength(15)] string? Gender,
    DateTime? DateOfBirth,
    [Required, Phone, StringLength(20)] string Phone,
    [EmailAddress, StringLength(160)] string? Email,
    [StringLength(20)] string? IdentityNumber,
    [Required, StringLength(80)] string Department,
    [Required, StringLength(80)] string Position,
    DateTime? HireDate,
    [StringLength(20)] string? Status,
    [StringLength(250)] string? Address,
    [StringLength(400)] string? Note);

public record EmployeeStatusRequest([Required, StringLength(20)] string Status);
