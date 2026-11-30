using HotelManagement.Data;
using HotelManagement.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HotelManagement.Pages.Admin;

public class CustomersModel(BookingStore store) : PageModel
{
    public List<Customer> Customers { get; private set; } = new();
    [BindProperty] public Customer Input { get; set; } = new();

    public void OnGet() => Load();
    public IActionResult OnPostSave()
    {
        if (!ModelState.IsValid) { Load(); return Page(); }
        if (store.SaveCustomer(Input) == null) { ModelState.AddModelError("Input.Phone", "Số điện thoại đã được sử dụng."); Load(); return Page(); }
        TempData["Message"] = "Đã lưu thông tin khách hàng.";
        return RedirectToPage();
    }
    public IActionResult OnPostDelete(int id)
    {
        TempData["Message"] = store.RemoveCustomer(id) ? "Đã xóa khách hàng." : "Không thể xóa khách hàng đang có đặt phòng.";
        return RedirectToPage();
    }
    private void Load() => Customers = store.Customers.OrderBy(c => c.FullName).ToList();
}
