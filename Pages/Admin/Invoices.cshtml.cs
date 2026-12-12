using System.Text.Json;
using HotelManagement.Data;
using HotelManagement.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HotelManagement.Pages.Admin;

public class InvoicesModel(BillingStore billingStore, StayServiceStore stayStore) : PageModel
{
    public List<Invoice> Invoices { get; private set; } = new();
    public List<Stay> PendingCheckoutStays { get; private set; } = new();
    public BillingSummaryDto Summary { get; private set; } = null!;

    [BindProperty(SupportsGet = true)]
    public string? StatusFilter { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Query { get; set; }

    [BindProperty(SupportsGet = true)]
    public DateTime? From { get; set; }

    [BindProperty(SupportsGet = true)]
    public DateTime? To { get; set; }

    [TempData]
    public string? FlashMessage { get; set; }

    [TempData]
    public string? FlashError { get; set; }

    public string DailyChartJson { get; private set; } = "[]";
    public string MethodChartJson { get; private set; } = "[]";

    public void OnGet()
    {
        LoadData();
    }

    public IActionResult OnPostCheckout(int stayId, decimal discount, string? note, string? identityNumber)
    {
        var invoice = billingStore.CheckoutAndCreateInvoice(stayId, discount, 0.08m, note, identityNumber, out var error);
        if (invoice == null)
            FlashError = error ?? "Không thể lập hóa đơn.";
        else
            FlashMessage = $"Đã trả phòng và xuất hóa đơn {invoice.InvoiceCode} (Tổng: {invoice.TotalAmount:N0} đ).";

        return RedirectToPage(new { StatusFilter, Query, From, To });
    }

    public IActionResult OnPostPay(int invoiceId, decimal amount, string method, string? transactionRef, string? note)
    {
        var acceptedMethod = method is "Cash" or "Card" or "Transfer" ? method : "Cash";
        var payment = billingStore.RecordPayment(invoiceId, amount, acceptedMethod, transactionRef, note, out var error);
        if (payment == null)
            FlashError = error ?? "Không thể ghi nhận thanh toán.";
        else
            FlashMessage = $"Đã ghi nhận thanh toán {payment.PaymentCode}: {payment.Amount:N0} đ ({payment.Method}).";

        return RedirectToPage(new { StatusFilter, Query, From, To });
    }

    private void LoadData()
    {
        From ??= DateTime.Today.AddDays(-30);
        To ??= DateTime.Today;

        Invoices = billingStore.GetInvoices(StatusFilter, Query);
        PendingCheckoutStays = stayStore.GetStays()
            .Where(s => s.Status == "CheckedIn" || billingStore.GetInvoiceByStayId(s.Id) == null)
            .OrderByDescending(s => s.ActualCheckIn)
            .ToList();

        Summary = billingStore.GetBillingSummary(From, To);
        DailyChartJson = JsonSerializer.Serialize(Summary.DailyRevenue);
        MethodChartJson = JsonSerializer.Serialize(Summary.PaymentMethods);
    }
}
