using System.ComponentModel.DataAnnotations;
using HotelManagement.Data;
using HotelManagement.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace HotelManagement.Pages.Admin;

public class EmployeesModel(HotelDbContext db) : PageModel
{
    public static readonly string[] DefaultDepartments =
    [
        "Ban Giám đốc",
        "Quản lý vận hành",
        "Lễ tân",
        "Buồng phòng & Kỹ thuật",
        "Kế toán",
        "Dịch vụ & Nhà hàng",
        "An ninh & Bảo vệ"
    ];
    public static readonly IReadOnlyDictionary<string, string[]> PositionsByDepartment = new Dictionary<string, string[]>
    {
        ["Ban Giám đốc"] = ["Giám đốc điều hành", "Phó giám đốc", "Trợ lý giám đốc"],
        ["Quản lý vận hành"] = ["Trưởng phòng vận hành", "Giám sát vận hành", "Điều phối viên"],
        ["Lễ tân"] = ["Trưởng ca lễ tân", "Nhân viên lễ tân", "Nhân viên chăm sóc khách hàng"],
        ["Buồng phòng & Kỹ thuật"] = ["Trưởng bộ phận buồng phòng", "Nhân viên buồng phòng", "Kỹ thuật viên", "Nhân viên bảo trì"],
        ["Kế toán"] = ["Kế toán trưởng", "Kế toán viên", "Thu ngân"],
        ["Dịch vụ & Nhà hàng"] = ["Quản lý nhà hàng", "Nhân viên nhà hàng", "Nhân viên dịch vụ"],
        ["An ninh & Bảo vệ"] = ["Trưởng ca an ninh", "Nhân viên an ninh", "Nhân viên bảo vệ"]
    };

    public List<Employee> Employees { get; set; } = new();
    public List<string> Departments { get; set; } = new();
    public List<PositionOption> PositionOptions { get; set; } = new();

    public int TotalEmployees { get; set; }
    public int ActiveEmployees { get; set; }
    public int InactiveEmployees { get; set; }
    public int EmployeesWithAccount { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Search { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? FilterDepartment { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? FilterStatus { get; set; }

    [BindProperty]
    public EmployeeInputModel Input { get; set; } = new();

    public async Task OnGetAsync(int? editId)
    {
        await LoadDataAsync();

        if (editId.HasValue)
        {
            var emp = await db.Employees.FirstOrDefaultAsync(e => e.Id == editId.Value);
            if (emp != null)
            {
                Input = new EmployeeInputModel
                {
                    Id = emp.Id,
                    EmployeeCode = emp.EmployeeCode,
                    FullName = emp.FullName,
                    Gender = emp.Gender,
                    DateOfBirth = emp.DateOfBirth,
                    Phone = emp.Phone,
                    Email = emp.Email,
                    IdentityNumber = emp.IdentityNumber,
                    Department = emp.Department,
                    Position = emp.Position,
                    HireDate = emp.HireDate,
                    Status = emp.Status,
                    Address = emp.Address,
                    Note = emp.Note
                };
            }
        }
    }

    public async Task<IActionResult> OnPostSaveAsync()
    {
        var fullName = (Input.FullName ?? string.Empty).Trim();
        var phone = (Input.Phone ?? string.Empty).Trim();
        var department = (Input.Department ?? string.Empty).Trim();
        var position = (Input.Position ?? string.Empty).Trim();

        if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(phone) ||
            string.IsNullOrWhiteSpace(department) || string.IsNullOrWhiteSpace(position))
        {
            TempData["Error"] = "Vui lòng nhập đầy đủ họ tên, số điện thoại, phòng ban và chức vụ.";
            return RedirectToPage(new { editId = Input.Id > 0 ? Input.Id : (int?)null });
        }

        if (Input.Id == 0)
        {
            var code = string.IsNullOrWhiteSpace(Input.EmployeeCode)
                ? await GenerateNextCodeAsync()
                : Input.EmployeeCode.Trim().ToUpperInvariant();

            if (await db.Employees.AnyAsync(e => e.EmployeeCode.ToUpper() == code))
            {
                TempData["Error"] = $"Mã nhân viên '{code}' đã tồn tại.";
                return RedirectToPage();
            }

            var employee = new Employee
            {
                EmployeeCode = code,
                FullName = fullName,
                Gender = string.IsNullOrWhiteSpace(Input.Gender) ? "Nam" : Input.Gender.Trim(),
                DateOfBirth = Input.DateOfBirth,
                Phone = phone,
                Email = string.IsNullOrWhiteSpace(Input.Email) ? null : Input.Email.Trim(),
                IdentityNumber = string.IsNullOrWhiteSpace(Input.IdentityNumber) ? null : Input.IdentityNumber.Trim(),
                Department = department,
                Position = position,
                HireDate = Input.HireDate ?? DateTime.Today,
                Status = string.IsNullOrWhiteSpace(Input.Status) ? "Active" : Input.Status.Trim(),
                Address = string.IsNullOrWhiteSpace(Input.Address) ? null : Input.Address.Trim(),
                Note = string.IsNullOrWhiteSpace(Input.Note) ? null : Input.Note.Trim(),
                CreatedAt = DateTime.UtcNow
            };

            db.Employees.Add(employee);
            await db.SaveChangesAsync();
            TempData["Message"] = $"Đã thêm nhân viên '{employee.FullName}' ({employee.EmployeeCode}).";
        }
        else
        {
            var employee = await db.Employees.FirstOrDefaultAsync(e => e.Id == Input.Id);
            if (employee == null)
            {
                TempData["Error"] = "Không tìm thấy nhân viên cần cập nhật.";
                return RedirectToPage();
            }

            var code = string.IsNullOrWhiteSpace(Input.EmployeeCode)
                ? employee.EmployeeCode
                : Input.EmployeeCode.Trim().ToUpperInvariant();

            if (await db.Employees.AnyAsync(e => e.Id != Input.Id && e.EmployeeCode.ToUpper() == code))
            {
                TempData["Error"] = $"Mã nhân viên '{code}' đã được sử dụng.";
                return RedirectToPage(new { editId = Input.Id });
            }

            employee.EmployeeCode = code;
            employee.FullName = fullName;
            employee.Gender = string.IsNullOrWhiteSpace(Input.Gender) ? employee.Gender : Input.Gender.Trim();
            employee.DateOfBirth = Input.DateOfBirth;
            employee.Phone = phone;
            employee.Email = string.IsNullOrWhiteSpace(Input.Email) ? null : Input.Email.Trim();
            employee.IdentityNumber = string.IsNullOrWhiteSpace(Input.IdentityNumber) ? null : Input.IdentityNumber.Trim();
            employee.Department = department;
            employee.Position = position;
            employee.HireDate = Input.HireDate ?? employee.HireDate;
            employee.Status = string.IsNullOrWhiteSpace(Input.Status) ? employee.Status : Input.Status.Trim();
            employee.Address = string.IsNullOrWhiteSpace(Input.Address) ? null : Input.Address.Trim();
            employee.Note = string.IsNullOrWhiteSpace(Input.Note) ? null : Input.Note.Trim();

            await db.SaveChangesAsync();
            TempData["Message"] = $"Đã cập nhật hồ sơ nhân viên '{employee.FullName}' ({employee.EmployeeCode}).";
        }

        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostStatusAsync(int id, string status)
    {
        var employee = await db.Employees.FirstOrDefaultAsync(e => e.Id == id);
        if (employee == null)
        {
            TempData["Error"] = "Không tìm thấy nhân viên.";
            return RedirectToPage();
        }

        employee.Status = status;
        await db.SaveChangesAsync();
        TempData["Message"] = $"Đã cập nhật trạng thái nhân viên '{employee.FullName}'.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var employee = await db.Employees.Include(e => e.Account).FirstOrDefaultAsync(e => e.Id == id);
        if (employee == null)
        {
            TempData["Error"] = "Không tìm thấy nhân viên.";
            return RedirectToPage();
        }

        if (employee.Status != "Hidden")
        {
            employee.Status = "Hidden";
            await db.SaveChangesAsync();
            TempData["Message"] = $"Đã ẩn hồ sơ nhân viên '{employee.FullName}'.";
            return RedirectToPage();
        }

        if (employee.Account != null)
        {
            TempData["Error"] = $"Nhân viên '{employee.FullName}' đang liên kết với tài khoản '{employee.Account.Username}'. Vui lòng gỡ liên kết hoặc xóa tài khoản trước.";
            return RedirectToPage();
        }

        var name = employee.FullName;
        db.Employees.Remove(employee);
        await db.SaveChangesAsync();
        TempData["Message"] = $"Đã xóa hồ sơ nhân viên '{name}'.";
        return RedirectToPage();
    }

    private async Task LoadDataAsync()
    {
        var allEmployees = await db.Employees
            .Include(e => e.Account)
                .ThenInclude(a => a!.Role)
            .OrderBy(e => e.EmployeeCode)
            .ToListAsync();

        TotalEmployees = allEmployees.Count;
        ActiveEmployees = allEmployees.Count(e => e.Status == "Active");
        InactiveEmployees = allEmployees.Count(e => e.Status != "Active" && e.Status != "Hidden");
        EmployeesWithAccount = allEmployees.Count(e => e.Account != null);

        Departments = DefaultDepartments
            .Concat(allEmployees.Select(e => e.Department))
            .Distinct()
            .OrderBy(d => d)
            .ToList();
        PositionOptions = PositionsByDepartment.SelectMany(pair => pair.Value.Select(position => new PositionOption(pair.Key, position)))
            .Concat(allEmployees.Select(employee => new PositionOption(employee.Department, employee.Position)))
            .DistinctBy(option => new { option.Department, option.Name })
            .ToList();

        IEnumerable<Employee> filtered = allEmployees.Where(e => FilterStatus == "Hidden" ? e.Status == "Hidden" : e.Status != "Hidden");
        if (!string.IsNullOrWhiteSpace(Search))
        {
            var kw = Search.Trim().ToLowerInvariant();
            filtered = filtered.Where(e =>
                e.EmployeeCode.ToLowerInvariant().Contains(kw) ||
                e.FullName.ToLowerInvariant().Contains(kw) ||
                e.Phone.Contains(kw) ||
                (e.Email != null && e.Email.ToLowerInvariant().Contains(kw)) ||
                e.Position.ToLowerInvariant().Contains(kw));
        }

        if (!string.IsNullOrWhiteSpace(FilterDepartment))
            filtered = filtered.Where(e => e.Department == FilterDepartment);

        if (!string.IsNullOrWhiteSpace(FilterStatus))
            filtered = filtered.Where(e => e.Status == FilterStatus);

        Employees = filtered.ToList();
    }

    private async Task<string> GenerateNextCodeAsync()
    {
        var count = await db.Employees.CountAsync();
        var next = count + 1;
        while (await db.Employees.AnyAsync(e => e.EmployeeCode == $"NV{next:000}"))
            next++;
        return $"NV{next:000}";
    }

    public class EmployeeInputModel
    {
        public int Id { get; set; }
        [StringLength(20)] public string? EmployeeCode { get; set; }
        [Required, StringLength(120)] public string FullName { get; set; } = "";
        [StringLength(15)] public string Gender { get; set; } = "Nam";
        [DataType(DataType.Date)] public DateTime? DateOfBirth { get; set; }
        [Required, Phone, StringLength(20)] public string Phone { get; set; } = "";
        [EmailAddress, StringLength(160)] public string? Email { get; set; }
        [StringLength(20)] public string? IdentityNumber { get; set; }
        [Required, StringLength(80)] public string Department { get; set; } = "Lễ tân";
        [Required, StringLength(80)] public string Position { get; set; } = "Nhân viên lễ tân";
        [DataType(DataType.Date)] public DateTime? HireDate { get; set; } = DateTime.Today;
        [StringLength(20)] public string Status { get; set; } = "Active";
        [StringLength(250)] public string? Address { get; set; }
        [StringLength(400)] public string? Note { get; set; }
    }

    public record PositionOption(string Department, string Name);
}
