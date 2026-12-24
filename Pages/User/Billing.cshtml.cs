using System.Security.Claims;
using HotelManagement.Data;
using HotelManagement.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HotelManagement.Pages.User;

public class BillingModel(BillingStore billingStore) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public string? Query { get; set; }

    public List<Invoice> Results { get; private set; } = new();
    [TempData] public string? FlashMessage { get; set; }

    public IActionResult OnPostCancelBooking(int bookingId)
    {
        if (User.Identity?.IsAuthenticated != true)
            return RedirectToPage("/User/Login", new { returnUrl = "/User/Billing" });
        var phone = User.FindFirstValue("customer_phone")?.Trim();
        if (string.IsNullOrWhiteSpace(phone))
        {
            FlashMessage = "Tài khoản chưa có số điện thoại để xác minh đặt phòng.";
            return RedirectToPage();
        }

        var invoice = billingStore.GetBookingInvoice(bookingId, phone);
        if (invoice == null)
        {
            FlashMessage = "Không tìm thấy đặt phòng thuộc số điện thoại của tài khoản này.";
            return RedirectToPage();
        }
        if (invoice.Status != "PendingPayment")
        {
            FlashMessage = invoice.Status == "Cancelled"
                ? "Đặt phòng này đã được hủy trước đó."
                : "Chỉ có thể hủy đặt phòng khi hóa đơn đang chờ thanh toán.";
            return RedirectToPage(new { Query = invoice.InvoiceCode });
        }
        if (!billingStore.CancelBookingAndInvoice(bookingId, phone))
        {
            FlashMessage = "Chưa thể hủy đặt phòng. Trạng thái có thể vừa được cập nhật; hãy tải lại hóa đơn.";
            return RedirectToPage(new { Query = invoice.InvoiceCode });
        }
        FlashMessage = "Đã hủy đặt phòng và cập nhật hóa đơn.";
        return RedirectToPage(new { Query = invoice.InvoiceCode });
    }

    public IActionResult OnGet()
    {
        if (User.Identity?.IsAuthenticated != true)
            return RedirectToPage("/User/Login", new { returnUrl = "/User/Billing" });

        if (User.HasPermission(PermissionConstants.DashboardView))
        {
            Results = !string.IsNullOrWhiteSpace(Query)
                ? billingStore.GetInvoices(query: Query)
                : billingStore.GetInvoices().Take(5).ToList();
            return Page();
        }

        var phone = User.FindFirstValue("customer_phone")?.Trim();
        var normalizedPhone = NormalizePhone(phone);
        if (string.IsNullOrEmpty(normalizedPhone))
        {
            Results = new List<Invoice>();
            return Page();
        }

        var ownInvoices = billingStore.GetInvoices()
            .Where(inv => NormalizePhone(inv.CustomerPhone) == normalizedPhone)
            .ToList();

        if (!string.IsNullOrWhiteSpace(Query))
        {
            var term = Query.Trim();
            ownInvoices = ownInvoices.Where(inv =>
                inv.InvoiceCode.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                inv.StayCode.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                inv.CustomerName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                inv.CustomerPhone.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                inv.RoomNumber.ToString().Contains(term, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        Results = ownInvoices;
        return Page();
    }

    private static string NormalizePhone(string? phone) =>
        new((phone ?? string.Empty).Where(char.IsDigit).ToArray());
}
