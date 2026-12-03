using HotelManagement.Data;
using HotelManagement.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HotelManagement.Pages.Admin;

public class ServicesModel(StayServiceStore store) : PageModel
{
    [BindProperty(SupportsGet = true)] public string Tab { get; set; } = "catalog";
    [BindProperty(SupportsGet = true)] public int? CategoryFilter { get; set; }
    [BindProperty(SupportsGet = true)] public string? Search { get; set; }
    [BindProperty(SupportsGet = true)] public int? EditCategoryId { get; set; }
    [BindProperty(SupportsGet = true)] public int? EditServiceId { get; set; }

    public List<ServiceCategory> Categories { get; private set; } = new();
    public List<ServiceItem> Services { get; private set; } = new();
    public List<ServiceItem> ActiveServices { get; private set; } = new();
    public List<Stay> ActiveStays { get; private set; } = new();
    public List<ServiceUsageRow> UsageRows { get; private set; } = new();

    public int TotalServicesCount { get; private set; }
    public int ActiveServicesCount { get; private set; }
    public decimal TotalServiceRevenue { get; private set; }

    [BindProperty] public ServiceCategory CategoryInput { get; set; } = new() { IsActive = true };
    [BindProperty] public ServiceItem ServiceInput { get; set; } = new() { IsActive = true, Unit = "Lượt" };
    [BindProperty] public UsageCreateInput UsageInput { get; set; } = new();

    public void OnGet() => Load();

    public IActionResult OnPostSaveCategory()
    {
        var saved = store.SaveCategory(CategoryInput, out var error);
        if (saved == null)
            TempData["Error"] = error ?? "Không thể lưu loại dịch vụ.";
        else
            TempData["Message"] = CategoryInput.Id > 0
                ? $"Đã cập nhật loại dịch vụ: {saved.Name}."
                : $"Đã thêm loại dịch vụ mới: {saved.Name}.";

        return RedirectToPage(new { Tab = "categories" });
    }

    public IActionResult OnPostDeleteCategory(int id)
    {
        var category = store.GetCategories().FirstOrDefault(item => item.Id == id);
        if (category == null)
            TempData["Error"] = "Không tìm thấy loại dịch vụ.";
        else if (category.IsActive)
        {
            if (store.SetCategoryActive(id, false, out var hideError)) TempData["Message"] = "Đã ẩn loại dịch vụ.";
            else TempData["Error"] = hideError ?? "Không thể ẩn loại dịch vụ.";
        }
        else if (!store.DeleteCategory(id, out var error))
            TempData["Error"] = error ?? "Không thể xóa loại dịch vụ.";
        else
            TempData["Message"] = "Đã xóa hẳn loại dịch vụ.";

        return RedirectToPage(new { Tab = "categories" });
    }

    public IActionResult OnPostSaveService()
    {
        var saved = store.SaveService(ServiceInput, out var error);
        if (saved == null)
            TempData["Error"] = error ?? "Không thể lưu dịch vụ.";
        else
            TempData["Message"] = ServiceInput.Id > 0
                ? $"Đã cập nhật dịch vụ: {saved.Name}."
                : $"Đã thêm dịch vụ mới: {saved.Name}.";

        return RedirectToPage(new { Tab = "catalog", CategoryFilter, Search });
    }

    public IActionResult OnPostDeleteService(int id)
    {
        var service = store.GetServices().FirstOrDefault(item => item.Id == id);
        if (service == null)
            TempData["Error"] = "Không tìm thấy dịch vụ.";
        else if (service.IsActive)
        {
            if (store.SetServiceActive(id, false, out var hideError)) TempData["Message"] = "Đã ẩn dịch vụ khỏi danh mục đang cung cấp.";
            else TempData["Error"] = hideError ?? "Không thể ẩn dịch vụ.";
        }
        else if (!store.DeleteService(id, out var error))
            TempData["Error"] = error ?? "Không thể xóa dịch vụ.";
        else
            TempData["Message"] = "Đã xóa hẳn dịch vụ.";

        return RedirectToPage(new { Tab = "catalog", CategoryFilter, Search });
    }

    public IActionResult OnPostAddUsage()
    {
        var created = store.AddUsage(UsageInput.StayId, UsageInput.ServiceItemId, UsageInput.Quantity, UsageInput.Note, UsageInput.Status, out var error);
        if (created == null)
            TempData["Error"] = error ?? "Không thể ghi nhận sử dụng dịch vụ.";
        else
            TempData["Message"] = $"Đã ghi nhận sử dụng dịch vụ: {created.ServiceName} x{created.Quantity} ({created.TotalPrice:N0}đ).";

        return RedirectToPage(new { Tab = "usages" });
    }

    public IActionResult OnPostUpdateUsageStatus(int usageId, string status)
    {
        if (!store.UpdateUsageStatus(usageId, status, out var error))
            TempData["Error"] = error ?? "Không thể cập nhật trạng thái sử dụng dịch vụ.";
        else
            TempData["Message"] = "Đã cập nhật trạng thái sử dụng dịch vụ.";

        return RedirectToPage(new { Tab = "usages" });
    }

    private void Load()
    {
        Tab = Tab is "catalog" or "categories" or "usages" ? Tab : "catalog";

        Categories = store.GetCategories();
        var allServices = store.GetServices();
        TotalServicesCount = allServices.Count;
        ActiveServicesCount = allServices.Count(s => s.IsActive);
        ActiveServices = store.GetServices(activeOnly: true);

        var filteredServices = store.GetServices(CategoryFilter);
        if (!string.IsNullOrWhiteSpace(Search))
        {
            var q = Search.Trim();
            filteredServices = filteredServices
                .Where(s => s.Name.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                            (!string.IsNullOrWhiteSpace(s.Description) && s.Description.Contains(q, StringComparison.OrdinalIgnoreCase)))
                .ToList();
        }
        Services = filteredServices;

        var allStays = store.GetStays();
        ActiveStays = allStays.Where(s => s.Status == "CheckedIn").ToList();
        var stayMap = allStays.ToDictionary(s => s.Id);

        var allUsages = store.GetUsages();
        TotalServiceRevenue = allUsages.Where(u => u.Status != "Cancelled").Sum(u => u.TotalPrice);

        UsageRows = allUsages.Select(u =>
        {
            stayMap.TryGetValue(u.StayId, out var stay);
            return new ServiceUsageRow(u, stay?.StayCode ?? $"#{u.StayId}", stay?.RoomNumber ?? 0, stay?.PrimaryGuestName ?? "—");
        }).ToList();

        if (EditCategoryId.HasValue)
        {
            var cat = Categories.FirstOrDefault(c => c.Id == EditCategoryId.Value);
            if (cat != null)
            {
                CategoryInput = new ServiceCategory { Id = cat.Id, Name = cat.Name, Description = cat.Description, IsActive = cat.IsActive };
                Tab = "categories";
            }
        }

        if (EditServiceId.HasValue)
        {
            var svc = allServices.FirstOrDefault(s => s.Id == EditServiceId.Value);
            if (svc != null)
            {
                ServiceInput = new ServiceItem
                {
                    Id = svc.Id,
                    CategoryId = svc.CategoryId,
                    Name = svc.Name,
                    UnitPrice = svc.UnitPrice,
                    Unit = svc.Unit,
                    Description = svc.Description,
                    IsActive = svc.IsActive
                };
                Tab = "catalog";
            }
        }
        else if (ServiceInput.CategoryId == 0 && Categories.Count > 0)
        {
            ServiceInput.CategoryId = Categories[0].Id;
        }
    }

    public class UsageCreateInput
    {
        public int StayId { get; set; }
        public int ServiceItemId { get; set; }
        public int Quantity { get; set; } = 1;
        public string Status { get; set; } = "Completed";
        public string? Note { get; set; }
    }

    public record ServiceUsageRow(ServiceUsage Usage, string StayCode, int RoomNumber, string GuestName);
}
