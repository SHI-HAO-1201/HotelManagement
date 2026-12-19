using System.Security.Claims;
using HotelManagement.Data;
using HotelManagement.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HotelManagement.Pages.User;

public class BillingModel(BillingStore billingStore, BookingStore bookingStore) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public string? Query { get; set; }

    public List<Invoice> Results { get; private set; } = new();
    [TempData] public string? FlashMessage { get; set; }

    public IActionResult OnPostPayQr(int invoiceId, string outcome)
    {
        if (User.Identity?.IsAuthenticated != true)
            return RedirectToPage("/User/Login", new { returnUrl = "/User/Billing" });
        if (outcome is not ("success" or "failure"))
        {
            FlashMessage = "Kết quả thanh toán không hợp lệ.";
            return RedirectToPage();
        }
        var phone = User.FindFirstValue("customer_phone")?.Trim();
        var invoice = billingStore.GetInvoiceById(invoiceId);
        if (string.IsNullOrWhiteSpace(phone) || invoice == null || invoice.CustomerPhone != phone || invoice.Status is "Cancelled" or "Paid")
        {
            FlashMessage = "Không thể xác nhận thanh toán hóa đơn này. Hãy kiểm tra tài khoản và trạng thái hóa đơn.";
            return invoice != null && invoice.CustomerPhone == phone
                ? RedirectToPage(new { Query = invoice.InvoiceCode })
                : RedirectToPage();
        }
        var payment = string.Equals(outcome, "success", StringComparison.OrdinalIgnoreCase)
            ? billingStore.RecordPayment(invoiceId, invoice.RemainingAmount, "QR", null, "Khách báo đã chuyển khoản QR thành công.", out var error)
            : billingStore.RecordFailedPaymentAttempt(invoiceId, null, out error);
        FlashMessage = payment == null ? error : payment.Status == "Completed"
            ? $"Đã ghi nhận thanh toán QR thành công cho hóa đơn {invoice.InvoiceCode}."
            : $"Đã ghi nhận lần thanh toán QR thất bại cho hóa đơn {invoice.InvoiceCode}; số tiền chưa được cộng vào hóa đơn.";
        return RedirectToPage(new { Query = invoice.InvoiceCode });
    }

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
        if (!bookingStore.CancelBooking(bookingId, phone) || !billingStore.CancelBookingInvoice(bookingId, phone))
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

        if (!string.IsNullOrWhiteSpace(Query))
        {
            Results = billingStore.GetInvoices(query: Query);
            return Page();
        }

        if (User.HasPermission(PermissionConstants.DashboardView))
        {
            Results = billingStore.GetInvoices().Take(5).ToList();
        }
        else
        {
            var phone = User.FindFirstValue("customer_phone")?.Trim();
            Results = !string.IsNullOrWhiteSpace(phone)
                ? billingStore.GetInvoices(query: phone)
                : new List<Invoice>();
        }

        return Page();
    }
}
