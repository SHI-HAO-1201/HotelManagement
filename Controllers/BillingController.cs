using System.ComponentModel.DataAnnotations;
using HotelManagement.Data;
using HotelManagement.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HotelManagement.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = PermissionConstants.BillingManage)]
public class BillingController(BillingStore store) : ControllerBase
{
    [HttpGet("invoices")]
    public ActionResult<IEnumerable<Invoice>> GetInvoices([FromQuery] string? status, [FromQuery] string? query)
        => Ok(store.GetInvoices(status, query));

    [HttpGet("invoices/{id:int}")]
    public ActionResult<Invoice> GetInvoice(int id)
    {
        var invoice = store.GetInvoiceById(id);
        return invoice == null ? NotFound() : Ok(invoice);
    }

    [HttpPost("invoices/checkout/{stayId:int}")]
    public IActionResult CheckoutAndCreateInvoice(int stayId, [FromBody] CheckoutInvoiceRequest? request)
    {
        var invoice = store.CheckoutAndCreateInvoice(
            stayId,
            request?.Discount ?? 0m,
            request?.TaxRate ?? 0.08m,
            request?.Note,
            request?.IdentityNumber,
            out var error);

        return invoice == null
            ? BadRequest(new { message = error })
            : CreatedAtAction(nameof(GetInvoice), new { id = invoice.Id }, invoice);
    }

    [HttpGet("payments")]
    public ActionResult<IEnumerable<Payment>> GetPayments([FromQuery] int? invoiceId)
        => Ok(store.GetPayments(invoiceId));

    [HttpPost("payments")]
    public IActionResult RecordPayment([FromBody] CreatePaymentRequest request)
    {
        var payment = store.RecordPayment(
            request.InvoiceId,
            request.Amount,
            request.Method,
            request.TransactionRef,
            request.Note,
            out var error);

        return payment == null ? BadRequest(new { message = error }) : Ok(payment);
    }

    [HttpGet("stats")]
    public ActionResult<BillingSummaryDto> GetStats([FromQuery] DateTime? from, [FromQuery] DateTime? to)
        => Ok(store.GetBillingSummary(from, to));

    [HttpGet("export/excel")]
    public IActionResult ExportExcel([FromQuery] DateTime? from, [FromQuery] DateTime? to)
    {
        var bytes = store.ExportInvoicesCsv(from, to);
        var fileName = $"BaoCaoDoanhThu_{DateTime.Now:yyyyMMdd_HHmm}.csv";
        return File(bytes, "text/csv; charset=utf-8", fileName);
    }

    [HttpGet("reviews")]
    public ActionResult<IEnumerable<ServiceReview>> GetReviews([FromQuery] int? minRating, [FromQuery] bool? pendingReplyOnly)
        => Ok(store.GetReviews(minRating, pendingReplyOnly));

    [HttpPost("reviews")]
    public IActionResult AddReview([FromBody] CreateReviewRequest request)
    {
        var review = store.AddReview(
            request.StayCode ?? "",
            request.CustomerName,
            request.CustomerPhone,
            request.RoomRating,
            request.ServiceRating,
            request.OverallRating,
            request.Comment,
            out var error);

        return error != null ? BadRequest(new { message = error }) : Ok(review);
    }

    [HttpPost("reviews/{id:int}/reply")]
    public IActionResult ReplyReview(int id, [FromBody] ReplyReviewRequest request)
    {
        return store.ReplyReview(id, request.Reply, out var error)
            ? NoContent()
            : BadRequest(new { message = error });
    }
}

public record CheckoutInvoiceRequest(decimal Discount = 0m, decimal TaxRate = 0.08m, [StringLength(500)] string? Note = null, string? IdentityNumber = null);
public record CreatePaymentRequest(
    int InvoiceId,
    [Range(1, 1000000000)] decimal Amount,
    [Required, StringLength(30)] string Method,
    [StringLength(100)] string? TransactionRef,
    [StringLength(300)] string? Note);
public record CreateReviewRequest(
    [StringLength(24)] string? StayCode,
    [Required, StringLength(120)] string CustomerName,
    [StringLength(20)] string? CustomerPhone,
    [Range(1, 5)] int RoomRating,
    [Range(1, 5)] int ServiceRating,
    [Range(1, 5)] int OverallRating,
    [Required, StringLength(1000)] string Comment);
public record ReplyReviewRequest([Required, StringLength(500)] string Reply);
