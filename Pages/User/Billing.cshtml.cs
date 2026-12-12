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
        if (User.Identity?.IsAuthenticated != true) return Challenge();
        if (outcome is not ("success" or "failure")) return BadRequest();
        var phone = User.FindFirstValue("customer_phone")?.Trim();
        var invoice = billingStore.GetInvoiceById(invoiceId);
        if (string.IsNullOrWhiteSpace(phone) || invoice == null || invoice.CustomerPhone != phone || invoice.Status is "Cancelled" or "Paid")
            return Forbid();
        var payment = string.Equals(outcome, "success", StringComparison.OrdinalIgnoreCase)
            ? billingStore.RecordPayment(invoiceId, invoice.RemainingAmount, "QR", null, "Khách báo đã chuyển khoản QR thành công.", out var error)
            : billingStore.RecordFailedPaymentAttempt(invoiceId, null, out error);
        FlashMessage = payment == null ? error : payment.Status == "Completed"
            ? $"Đã ghi nhận thanh toán QR thành công cho hóa đơn {invoice.InvoiceCode}."
            : $"Đã ghi nhận lần thanh toán QR thất bại cho hóa đơn {invoice.InvoiceCode}; số tiền chưa được cộng vào hóa đơn.";
        return RedirectToPage(new { Query = phone });
    }

    public IActionResult OnPostCancelBooking(int bookingId)
    {
        if (User.Identity?.IsAuthenticated != true) return Challenge();
        var phone = User.FindFirstValue("customer_phone")?.Trim();
        var invoice = !string.IsNullOrWhiteSpace(phone) ? billingStore.GetBookingInvoice(bookingId, phone) : null;
        if (invoice?.Status != "PendingPayment" || !bookingStore.CancelBooking(bookingId, phone!) || !billingStore.CancelBookingInvoice(bookingId, phone!))
            return Forbid();
        FlashMessage = "Đã hủy đặt phòng và cập nhật hóa đơn.";
        return RedirectToPage(new { Query = phone });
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
