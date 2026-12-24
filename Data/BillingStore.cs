using System.Text;
using HotelManagement.Models;
using Microsoft.EntityFrameworkCore;

namespace HotelManagement.Data;

/// <summary>Database-backed invoices, payments, and customer reviews.</summary>
public sealed class BillingStore
{
    private readonly StayServiceStore _stayStore;
    private readonly IDbContextFactory<HotelDbContext> _dbFactory;

    public BillingStore(StayServiceStore stayStore, IDbContextFactory<HotelDbContext> dbFactory)
    {
        _stayStore = stayStore;
        _dbFactory = dbFactory;
    }

    public Invoice CreateBookingInvoice(Booking booking, decimal pricePerNight)
    {
        using var db = _dbFactory.CreateDbContext();
        var existing = db.Invoices.AsNoTracking()
            .Include(invoice => invoice.Payments)
            .FirstOrDefault(invoice => invoice.BookingId == booking.Id);
        if (existing is not null) return CloneInvoice(existing);
        if (booking.Details.Count == 0)
            throw new InvalidOperationException("Đơn đặt phòng chưa có chi tiết phòng để lập hóa đơn.");

        var nights = Math.Max(1, (booking.CheckOut.Date - booking.CheckIn.Date).Days);
        var roomCharge = pricePerNight * nights;
        var tax = Math.Round(roomCharge * 0.08m, 0, MidpointRounding.AwayFromZero);
        var invoice = new Invoice
        {
            InvoiceCode = CreateInvoiceCode(db),
            BookingId = booking.Id,
            StayCode = booking.BookingCode,
            CustomerName = booking.Customer.FullName,
            CustomerPhone = booking.Customer.Phone,
            RoomNumber = booking.Details[0].RoomNumber,
            RoomType = booking.Details[0].RoomType,
            Nights = nights,
            RoomCharge = roomCharge,
            Tax = tax,
            TotalAmount = roomCharge + tax,
            Status = "PendingPayment",
            CreatedAt = DateTime.UtcNow,
            Note = "Hóa đơn đặt phòng · chờ thanh toán QR"
        };
        db.Invoices.Add(invoice);
        db.SaveChanges();
        return CloneInvoice(invoice);
    }

    public bool CancelBookingInvoice(int bookingId, string phone)
    {
        using var db = _dbFactory.CreateDbContext();
        var invoice = db.Invoices.FirstOrDefault(item => item.BookingId == bookingId);
        if (invoice is null || !PhoneMatches(invoice.CustomerPhone, phone) || invoice.Status != "PendingPayment")
            return false;
        invoice.Status = "Cancelled";
        invoice.Note = "Khách đã hủy đặt phòng.";
        db.SaveChanges();
        return true;
    }

    public bool CancelBookingAndInvoice(int bookingId, string phone)
    {
        using var db = _dbFactory.CreateDbContext();
        using var transaction = db.Database.BeginTransaction();
        var booking = db.Bookings.Include(b => b.Customer).FirstOrDefault(b => b.Id == bookingId);
        var invoice = db.Invoices.FirstOrDefault(item => item.BookingId == bookingId);
        if (booking is null || invoice is null ||
            !PhoneMatches(booking.Customer.Phone, phone) ||
            !PhoneMatches(invoice.CustomerPhone, phone) ||
            invoice.Status != "PendingPayment")
            return false;

        if (booking.Status != "Cancelled")
            booking.Status = "Cancelled";
        invoice.Status = "Cancelled";
        invoice.Note = "Khách đã hủy đặt phòng.";
        db.SaveChanges();
        transaction.Commit();
        return true;
    }

    public Invoice? GetBookingInvoice(int bookingId, string phone)
    {
        using var db = _dbFactory.CreateDbContext();
        var invoice = db.Invoices.AsNoTracking()
            .Include(item => item.Detail)
            .Include(item => item.Payments)
            .FirstOrDefault(item => item.BookingId == bookingId);
        return invoice is null || !PhoneMatches(invoice.CustomerPhone, phone) ? null : CloneInvoice(invoice);
    }

    public List<Invoice> GetInvoices(string? status = null, string? query = null)
    {
        using var db = _dbFactory.CreateDbContext();
        var items = db.Invoices.AsNoTracking()
            .Include(invoice => invoice.Detail)
            .Include(invoice => invoice.Payments)
            .ToList();

        if (!string.IsNullOrWhiteSpace(status) && !status.Equals("All", StringComparison.OrdinalIgnoreCase))
            items = items.Where(invoice => invoice.Status.Equals(status, StringComparison.OrdinalIgnoreCase)).ToList();
        if (!string.IsNullOrWhiteSpace(query))
        {
            var term = query.Trim();
            items = items.Where(invoice =>
                invoice.InvoiceCode.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                invoice.StayCode.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                invoice.CustomerName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                invoice.CustomerPhone.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                invoice.RoomNumber.ToString().Contains(term, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        return items.OrderByDescending(invoice => invoice.CreatedAt).Select(CloneInvoice).ToList();
    }

    public Invoice? GetInvoiceById(int id)
    {
        using var db = _dbFactory.CreateDbContext();
        var invoice = db.Invoices.AsNoTracking()
            .Include(item => item.Detail)
            .Include(item => item.Payments)
            .FirstOrDefault(item => item.Id == id);
        return invoice is null ? null : CloneInvoice(invoice);
    }

    public Invoice? GetInvoiceByStayId(int stayId)
    {
        using var db = _dbFactory.CreateDbContext();
        var invoice = db.Invoices.AsNoTracking()
            .Include(item => item.Detail)
            .Include(item => item.Payments)
            .FirstOrDefault(item => item.StayId == stayId);
        return invoice is null ? null : CloneInvoice(invoice);
    }

    public Invoice? CheckoutAndCreateInvoice(int stayId, decimal discount, decimal taxRate,
        string? note, string? identityNumber, out string? error)
    {
        error = null;
        var stay = _stayStore.GetStayById(stayId);
        if (stay is null)
        {
            error = "Không tìm thấy kỳ lưu trú.";
            return null;
        }
        if (stay.Status != "CheckedOut")
        {
            if (!_stayStore.CheckOut(stayId, identityNumber, out error, out _)) return null;
            stay = _stayStore.GetStayById(stayId);
            if (stay is null)
            {
                error = "Không tải lại được kỳ lưu trú sau khi trả phòng.";
                return null;
            }
        }
        if (taxRate is < 0 or > 1)
        {
            error = "Thuế suất phải nằm trong khoảng từ 0 đến 1.";
            return null;
        }

        using var db = _dbFactory.CreateDbContext();
        using var transaction = db.Database.BeginTransaction(System.Data.IsolationLevel.Serializable);
        var existing = db.Invoices.Include(invoice => invoice.Detail)
            .Include(invoice => invoice.Payments)
            .FirstOrDefault(invoice => invoice.StayId == stayId);
        var updated = BuildInvoiceFromStay(stay, discount, taxRate, note);
        if (existing is null)
        {
            updated.InvoiceCode = CreateInvoiceCode(db);
            db.Invoices.Add(updated);
        }
        else
        {
            existing.Nights = updated.Nights;
            existing.RoomCharge = updated.RoomCharge;
            existing.ServiceCharge = updated.ServiceCharge;
            existing.Discount = updated.Discount;
            existing.Tax = updated.Tax;
            existing.TotalAmount = updated.TotalAmount;
            existing.Status = existing.PaidAmount >= updated.TotalAmount ? "Paid"
                : existing.PaidAmount > 0 ? "Partial" : "Unpaid";
            if (!string.IsNullOrWhiteSpace(note)) existing.Note = note.Trim();
            if (existing.Detail is null)
                existing.Detail = updated.Detail;
            else
            {
                existing.Detail.RoomCharge = updated.Detail!.RoomCharge;
                existing.Detail.ServiceCharge = updated.Detail.ServiceCharge;
                existing.Detail.Discount = updated.Detail.Discount;
                existing.Detail.TaxRate = updated.Detail.TaxRate;
                existing.Detail.Tax = updated.Detail.Tax;
                existing.Detail.TotalAmount = updated.Detail.TotalAmount;
                existing.Detail.AmountDue = Math.Max(0m, updated.TotalAmount - existing.PaidAmount);
            }
        }
        db.SaveChanges();
        transaction.Commit();
        return CloneInvoice(existing ?? updated);
    }

    public Payment? RecordPayment(int invoiceId, decimal amount, string method, string? transactionRef,
        string? note, out string? error)
    {
        error = null;
        using var db = _dbFactory.CreateDbContext();
        using var transaction = db.Database.BeginTransaction(System.Data.IsolationLevel.Serializable);
        var invoice = db.Invoices.Include(item => item.Payments).FirstOrDefault(item => item.Id == invoiceId);
        if (invoice is null) { error = "Không tìm thấy hóa đơn."; return null; }
        if (invoice.Status == "Cancelled") { error = "Hóa đơn đã bị hủy."; return null; }
        if (amount <= 0) { error = "Số tiền thanh toán phải lớn hơn 0."; return null; }
        if (invoice.RemainingAmount <= 0) { error = "Hóa đơn này đã được thanh toán đủ."; return null; }
        if (amount > invoice.RemainingAmount)
        {
            error = $"Số tiền vượt quá phần còn lại ({invoice.RemainingAmount:N0} đ).";
            return null;
        }

        var payment = new Payment
        {
            PaymentCode = CreatePaymentCode(db),
            InvoiceId = invoice.Id,
            Amount = amount,
            Method = string.IsNullOrWhiteSpace(method) ? "Cash" : method.Trim(),
            Status = "Completed",
            PaidAt = DateTime.UtcNow,
            TransactionRef = string.IsNullOrWhiteSpace(transactionRef) ? null : transactionRef.Trim(),
            Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim()
        };
        invoice.Payments.Add(payment);
        invoice.PaidAmount += amount;
        invoice.PaidAt = payment.PaidAt;
        invoice.Status = invoice.PaidAmount >= invoice.TotalAmount ? "Paid" : "Partial";
        if (invoice.Detail is not null)
            invoice.Detail.AmountDue = Math.Max(0m, invoice.TotalAmount - invoice.PaidAmount);
        db.SaveChanges();
        transaction.Commit();
        return ClonePayment(payment);
    }

    public Payment? RecordFailedPaymentAttempt(int invoiceId, string? note, out string? error)
    {
        error = null;
        using var db = _dbFactory.CreateDbContext();
        var invoice = db.Invoices.FirstOrDefault(item => item.Id == invoiceId);
        if (invoice is null) { error = "Không tìm thấy hóa đơn."; return null; }
        if (invoice.Status is "Paid" or "Cancelled" || invoice.RemainingAmount <= 0)
        {
            error = "Hóa đơn này không còn khoản cần thanh toán.";
            return null;
        }
        var payment = new Payment
        {
            PaymentCode = CreatePaymentCode(db),
            InvoiceId = invoice.Id,
            Amount = invoice.RemainingAmount,
            Method = "QR",
            Status = "Failed",
            PaidAt = DateTime.UtcNow,
            Note = string.IsNullOrWhiteSpace(note) ? "Khách báo thanh toán QR thất bại." : note.Trim()
        };
        db.Payments.Add(payment);
        db.SaveChanges();
        return ClonePayment(payment);
    }

    public List<Payment> GetPayments(int? invoiceId = null)
    {
        using var db = _dbFactory.CreateDbContext();
        var query = db.Payments.AsNoTracking().AsQueryable();
        if (invoiceId.HasValue) query = query.Where(payment => payment.InvoiceId == invoiceId.Value);
        return query.OrderByDescending(payment => payment.PaidAt).ToList().Select(ClonePayment).ToList();
    }

    public BillingSummaryDto GetBillingSummary(DateTime? from = null, DateTime? to = null)
    {
        var start = from?.Date ?? DateTime.Today.AddDays(-30);
        var end = (to?.Date ?? DateTime.Today).AddDays(1).AddTicks(-1);
        using var db = _dbFactory.CreateDbContext();
        var invoices = db.Invoices.AsNoTracking().Where(invoice => invoice.Status != "Cancelled")
            .Where(invoice => invoice.CreatedAt >= start && invoice.CreatedAt <= end).ToList();
        var payments = db.Payments.AsNoTracking().Where(payment => payment.Status == "Completed")
            .Where(payment => payment.PaidAt >= start && payment.PaidAt <= end).ToList();
        var daily = invoices.GroupBy(invoice => invoice.CreatedAt.ToLocalTime().Date)
            .OrderBy(group => group.Key)
            .Select(group => new DailyRevenuePoint(group.Key.ToString("dd/MM"), group.Sum(x => x.RoomCharge),
                group.Sum(x => x.ServiceCharge), group.Sum(x => x.TotalAmount))).ToList();
        var byMethod = payments.GroupBy(payment => payment.Method)
            .Select(group => new PaymentMethodPoint(group.Key, group.Sum(x => x.Amount), group.Count())).ToList();
        return new BillingSummaryDto(
            invoices.Count,
            invoices.Count(invoice => invoice.Status == "Paid"),
            invoices.Count(invoice => invoice.Status != "Paid"),
            invoices.Sum(invoice => invoice.RoomCharge),
            invoices.Sum(invoice => invoice.ServiceCharge),
            invoices.Sum(invoice => invoice.TotalAmount),
            payments.Sum(payment => payment.Amount),
            invoices.Sum(invoice => invoice.RemainingAmount),
            daily,
            byMethod);
    }

    public byte[] ExportInvoicesCsv(DateTime? from = null, DateTime? to = null)
    {
        var invoices = GetInvoices();
        if (from.HasValue) invoices = invoices.Where(invoice => invoice.CreatedAt.ToLocalTime().Date >= from.Value.Date).ToList();
        if (to.HasValue) invoices = invoices.Where(invoice => invoice.CreatedAt.ToLocalTime().Date <= to.Value.Date).ToList();
        var csv = new StringBuilder();
        csv.AppendLine("MaHoaDon,MaLuuTru,KhachHang,SoDienThoai,Phong,SoDem,TienPhong,TienDichVu,GiamGia,Thue,TongCong,DaThanhToan,ConLai,TrangThai,NgayTao");
        foreach (var invoice in invoices)
        {
            var status = invoice.Status switch
            {
                "Paid" => "Đã thanh toán",
                "Partial" => "Thanh toán một phần",
                _ => "Chưa thanh toán"
            };
            csv.AppendLine(string.Join(",", EscapeCsv(invoice.InvoiceCode), EscapeCsv(invoice.StayCode),
                EscapeCsv(invoice.CustomerName), EscapeCsv(invoice.CustomerPhone), invoice.RoomNumber,
                invoice.Nights, invoice.RoomCharge, invoice.ServiceCharge, invoice.Discount, invoice.Tax,
                invoice.TotalAmount, invoice.PaidAmount, invoice.RemainingAmount, EscapeCsv(status),
                EscapeCsv(invoice.CreatedAt.ToLocalTime().ToString("dd/MM/yyyy HH:mm"))));
        }
        return new UTF8Encoding(encoderShouldEmitUTF8Identifier: true).GetBytes(csv.ToString());
    }

    public List<ServiceReview> GetReviews(int? minRating = null, bool? pendingReplyOnly = null)
    {
        using var db = _dbFactory.CreateDbContext();
        var query = db.ServiceReviews.AsNoTracking().AsQueryable();
        if (minRating.HasValue) query = query.Where(review => review.OverallRating >= minRating.Value);
        if (pendingReplyOnly == true) query = query.Where(review => review.AdminReply == null || review.AdminReply == "");
        return query.OrderByDescending(review => review.CreatedAt).ToList().Select(CloneReview).ToList();
    }

    public ServiceReview AddReview(string stayCode, string customerName, string? phone,
        int roomRating, int serviceRating, int overallRating, string comment,
        out string? error, int? roomNumber = null)
    {
        error = null;
        var matchedStay = string.IsNullOrWhiteSpace(stayCode)
            ? null
            : _stayStore.FindStays(stayCode.Trim()).FirstOrDefault(stay =>
                stay.StayCode.Equals(stayCode.Trim(), StringComparison.OrdinalIgnoreCase));
        var review = new ServiceReview
        {
            StayId = matchedStay?.Id,
            StayCode = matchedStay?.StayCode ?? stayCode.Trim(),
            CustomerName = string.IsNullOrWhiteSpace(customerName) ? matchedStay?.PrimaryGuestName ?? "Khách hàng" : customerName.Trim(),
            CustomerPhone = string.IsNullOrWhiteSpace(phone) ? matchedStay?.PrimaryGuestPhone : phone.Trim(),
            RoomNumber = matchedStay?.RoomNumber ?? roomNumber,
            RoomRating = Math.Clamp(roomRating, 1, 5),
            ServiceRating = Math.Clamp(serviceRating, 1, 5),
            OverallRating = Math.Clamp(overallRating, 1, 5),
            Comment = comment.Trim(),
            CreatedAt = DateTime.UtcNow
        };
        using var db = _dbFactory.CreateDbContext();
        db.ServiceReviews.Add(review);
        db.SaveChanges();
        return CloneReview(review);
    }

    public bool ReplyReview(int reviewId, string reply, out string? error)
    {
        error = null;
        if (string.IsNullOrWhiteSpace(reply))
        {
            error = "Nội dung phản hồi không được để trống.";
            return false;
        }
        using var db = _dbFactory.CreateDbContext();
        var review = db.ServiceReviews.FirstOrDefault(item => item.Id == reviewId);
        if (review is null)
        {
            error = "Không tìm thấy đánh giá.";
            return false;
        }
        review.AdminReply = reply.Trim();
        review.RepliedAt = DateTime.UtcNow;
        db.SaveChanges();
        return true;
    }

    private static Invoice BuildInvoiceFromStay(Stay stay, decimal discount, decimal taxRate, string? note)
    {
        var checkout = stay.ActualCheckOut ?? stay.ExpectedCheckOut;
        var nights = Math.Max(1, (int)Math.Ceiling((checkout.Date - stay.ActualCheckIn.Date).TotalDays));
        var roomCharge = nights * stay.PricePerNight;
        var serviceCharge = stay.ServiceUsages.Where(usage => usage.Status != "Cancelled").Sum(usage => usage.TotalPrice);
        var safeDiscount = Math.Clamp(discount, 0m, roomCharge + serviceCharge);
        var taxable = Math.Max(0m, roomCharge + serviceCharge - safeDiscount);
        var tax = Math.Round(taxable * taxRate, 0, MidpointRounding.AwayFromZero);
        var total = taxable + tax;
        var invoice = new Invoice
        {
            StayId = stay.Id,
            StayCode = stay.StayCode,
            CustomerName = stay.PrimaryGuestName,
            CustomerPhone = stay.PrimaryGuestPhone,
            RoomNumber = stay.RoomNumber,
            RoomType = stay.RoomType,
            Nights = nights,
            RoomCharge = roomCharge,
            ServiceCharge = serviceCharge,
            Discount = safeDiscount,
            Tax = tax,
            TotalAmount = total,
            Status = "Unpaid",
            CreatedAt = DateTime.UtcNow,
            Note = note
        };
        invoice.Detail = new InvoiceDetail
        {
            StayId = stay.Id,
            RoomCharge = roomCharge,
            ServiceCharge = serviceCharge,
            Discount = safeDiscount,
            TaxRate = taxRate,
            Tax = tax,
            TotalAmount = total,
            AmountDue = total
        };
        return invoice;
    }

    private static string CreateInvoiceCode(HotelDbContext db) =>
        $"HD{DateTime.UtcNow:yyMMdd}{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";

    private static string CreatePaymentCode(HotelDbContext db) =>
        $"TT{DateTime.UtcNow:yyMMdd}{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";

    private static bool PhoneMatches(string storedPhone, string phone) =>
        string.Equals(storedPhone.Trim(), phone.Trim(), StringComparison.OrdinalIgnoreCase);

    private static string EscapeCsv(string? value)
    {
        if (string.IsNullOrEmpty(value)) return "";
        return value.Contains(',') || value.Contains('"') || value.Contains('\n')
            ? $"\"{value.Replace("\"", "\"\"")}\""
            : value;
    }

    private static Invoice CloneInvoice(Invoice invoice) => new()
    {
        Id = invoice.Id,
        InvoiceCode = invoice.InvoiceCode,
        StayId = invoice.StayId,
        BookingId = invoice.BookingId,
        StayCode = invoice.StayCode,
        CustomerName = invoice.CustomerName,
        CustomerPhone = invoice.CustomerPhone,
        RoomNumber = invoice.RoomNumber,
        RoomType = invoice.RoomType,
        Nights = invoice.Nights,
        RoomCharge = invoice.RoomCharge,
        ServiceCharge = invoice.ServiceCharge,
        Discount = invoice.Discount,
        Tax = invoice.Tax,
        TotalAmount = invoice.TotalAmount,
        PaidAmount = invoice.PaidAmount,
        Status = invoice.Status,
        CreatedAt = invoice.CreatedAt,
        PaidAt = invoice.PaidAt,
        Note = invoice.Note,
        Detail = invoice.Detail is null ? null : CloneDetail(invoice.Detail),
        Payments = invoice.Payments.OrderByDescending(payment => payment.PaidAt).Select(ClonePayment).ToList()
    };

    private static InvoiceDetail CloneDetail(InvoiceDetail detail) => new()
    {
        Id = detail.Id,
        InvoiceId = detail.InvoiceId,
        StayId = detail.StayId,
        RoomCharge = detail.RoomCharge,
        ServiceCharge = detail.ServiceCharge,
        Surcharge = detail.Surcharge,
        Discount = detail.Discount,
        TaxRate = detail.TaxRate,
        Tax = detail.Tax,
        TotalAmount = detail.TotalAmount,
        DepositApplied = detail.DepositApplied,
        AmountDue = detail.AmountDue
    };

    private static Payment ClonePayment(Payment payment) => new()
    {
        Id = payment.Id,
        PaymentCode = payment.PaymentCode,
        InvoiceId = payment.InvoiceId,
        Amount = payment.Amount,
        Method = payment.Method,
        Status = payment.Status,
        PaidAt = payment.PaidAt,
        TransactionRef = payment.TransactionRef,
        Note = payment.Note
    };

    private static ServiceReview CloneReview(ServiceReview review) => new()
    {
        Id = review.Id,
        StayId = review.StayId,
        StayCode = review.StayCode,
        CustomerName = review.CustomerName,
        CustomerPhone = review.CustomerPhone,
        RoomNumber = review.RoomNumber,
        RoomRating = review.RoomRating,
        ServiceRating = review.ServiceRating,
        OverallRating = review.OverallRating,
        Comment = review.Comment,
        CreatedAt = review.CreatedAt,
        AdminReply = review.AdminReply,
        RepliedAt = review.RepliedAt
    };
}

public record DailyRevenuePoint(string Label, decimal RoomRevenue, decimal ServiceRevenue, decimal TotalRevenue);
public record PaymentMethodPoint(string Method, decimal Amount, int Count);
public record BillingSummaryDto(
    int TotalInvoices,
    int PaidInvoices,
    int UnpaidOrPartialInvoices,
    decimal TotalRoomRevenue,
    decimal TotalServiceRevenue,
    decimal TotalRevenue,
    decimal TotalCollected,
    decimal TotalOutstanding,
    List<DailyRevenuePoint> DailyRevenue,
    List<PaymentMethodPoint> PaymentMethods);
