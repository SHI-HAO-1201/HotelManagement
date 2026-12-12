using System.Text;
using System.Text.Json;
using HotelManagement.Models;
using Microsoft.EntityFrameworkCore;

namespace HotelManagement.Data;

/// <summary>
/// Process-local store for Invoices (HoaDon), Payments (ThanhToan), and ServiceReviews (DanhGia),
/// integrated with StayServiceStore for checkout billing, service verification, and revenue reporting.
/// </summary>
public class BillingStore
{
    private readonly object _sync = new();
    private readonly StayServiceStore _stayStore;
    private readonly IDbContextFactory<HotelDbContext> _dbFactory;

    private readonly List<Invoice> _invoices = new();
    private readonly List<Payment> _payments = new();
    private readonly List<ServiceReview> _reviews = new();

    private int _nextInvoiceId = 1;
    private int _nextPaymentId = 1;
    private int _nextReviewId = 1;

    public BillingStore(StayServiceStore stayStore, IDbContextFactory<HotelDbContext> dbFactory)
    {
        _stayStore = stayStore;
        _dbFactory = dbFactory;
        SeedInitialData();
    }

    private void SeedInitialData()
    {
        List<Stay> stays;
        try
        {
            stays = _stayStore.GetStays();
        }
        catch
        {
            stays = new List<Stay>();
        }
        var checkedOutStay = stays.FirstOrDefault(s => s.Status == "CheckedOut");
        var checkedInStay = stays.FirstOrDefault(s => s.Status == "CheckedIn");

        if (checkedOutStay != null)
        {
            var inv1 = BuildInvoiceFromStay(checkedOutStay, discount: 0m, taxRate: 0.08m, note: "Hóa đơn đã hoàn tất khi trả phòng.");
            inv1.CreatedAt = checkedOutStay.ActualCheckOut ?? DateTime.UtcNow.AddDays(-1);
            inv1.PaidAmount = inv1.TotalAmount;
            inv1.Status = "Paid";
            inv1.PaidAt = inv1.CreatedAt.AddMinutes(5);
            _invoices.Add(inv1);

            _payments.Add(new Payment
            {
                Id = _nextPaymentId++,
                PaymentCode = $"TT{inv1.CreatedAt:yyMMdd}0001",
                InvoiceId = inv1.Id,
                Amount = inv1.TotalAmount,
                Method = "Transfer",
                Status = "Completed",
                PaidAt = inv1.PaidAt.Value,
                TransactionRef = "VCB-99881234",
                Note = "Thanh toán chuyển khoản khi trả phòng."
            });
        }
        else
        {
            // Fallback seed if no CheckedOut stay exists
            var invSample = new Invoice
            {
                Id = _nextInvoiceId++,
                InvoiceCode = $"HD{DateTime.UtcNow:yyMMdd}0001",
                StayId = 0,
                StayCode = "ST-SAMPLE-01",
                CustomerName = "Lê Quốc Bảo",
                CustomerPhone = "0912345678",
                RoomNumber = 402,
                RoomType = "Deluxe Ocean",
                Nights = 2,
                RoomCharge = 3600000m,
                ServiceCharge = 680000m,
                Discount = 0m,
                Tax = 342400m,
                TotalAmount = 4622400m,
                PaidAmount = 4622400m,
                Status = "Paid",
                CreatedAt = DateTime.UtcNow.AddDays(-1),
                PaidAt = DateTime.UtcNow.AddDays(-1).AddMinutes(10),
                Note = "Hóa đơn mẫu đã thanh toán."
            };
            _invoices.Add(invSample);
            _payments.Add(new Payment
            {
                Id = _nextPaymentId++,
                PaymentCode = $"TT{DateTime.UtcNow:yyMMdd}0001",
                InvoiceId = invSample.Id,
                Amount = invSample.TotalAmount,
                Method = "Card",
                Status = "Completed",
                PaidAt = invSample.PaidAt.Value,
                TransactionRef = "POS-442109",
                Note = "Thanh toán thẻ Visa."
            });
        }

        if (checkedInStay != null)
        {
            var inv2 = BuildInvoiceFromStay(checkedInStay, discount: 100000m, taxRate: 0.08m, note: "Tạm tính tiền phòng và dịch vụ đang lưu trú.");
            inv2.CreatedAt = DateTime.UtcNow.AddHours(-2);
            inv2.PaidAmount = 500000m;
            inv2.Status = inv2.PaidAmount >= inv2.TotalAmount ? "Paid" : "Partial";
            inv2.PaidAt = DateTime.UtcNow.AddHours(-1);
            _invoices.Add(inv2);

            _payments.Add(new Payment
            {
                Id = _nextPaymentId++,
                PaymentCode = $"TT{DateTime.UtcNow:yyMMdd}0002",
                InvoiceId = inv2.Id,
                Amount = 500000m,
                Method = "Cash",
                Status = "Completed",
                PaidAt = inv2.PaidAt.Value,
                Note = "Đặt cọc tiền mặt khi nhận phòng."
            });
        }

        _reviews.AddRange([
            new ServiceReview
            {
                Id = _nextReviewId++,
                StayId = checkedOutStay?.Id,
                StayCode = checkedOutStay?.StayCode ?? "ST-SAMPLE-01",
                CustomerName = checkedOutStay?.PrimaryGuestName ?? "Lê Quốc Bảo",
                CustomerPhone = checkedOutStay?.PrimaryGuestPhone ?? "0912345678",
                RoomNumber = checkedOutStay?.RoomNumber ?? 402,
                RoomRating = 5,
                ServiceRating = 5,
                OverallRating = 5,
                Comment = "Phòng sạch sẽ, view biển đẹp, nhân viên lễ tân và spa hỗ trợ rất nhiệt tình.",
                CreatedAt = DateTime.UtcNow.AddDays(-1),
                AdminReply = "Aurelia Grand Hotel chân thành cảm ơn quý khách đã tin tưởng lựa chọn!",
                RepliedAt = DateTime.UtcNow.AddHours(-12)
            },
            new ServiceReview
            {
                Id = _nextReviewId++,
                StayId = checkedInStay?.Id,
                StayCode = checkedInStay?.StayCode ?? "",
                CustomerName = checkedInStay?.PrimaryGuestName ?? "Nguyễn Minh Anh",
                CustomerPhone = checkedInStay?.PrimaryGuestPhone ?? "0909123456",
                RoomNumber = checkedInStay?.RoomNumber ?? 301,
                RoomRating = 5,
                ServiceRating = 4,
                OverallRating = 5,
                Comment = "Buffet sáng ngon, thủ tục nhận phòng nhanh gọn.",
                CreatedAt = DateTime.UtcNow.AddHours(-4)
            }
        ]);
    }

    private Invoice BuildInvoiceFromStay(Stay stay, decimal discount, decimal taxRate, string? note)
    {
        var checkOutRef = stay.ActualCheckOut ?? stay.ExpectedCheckOut;
        var nights = Math.Max(1, (int)Math.Ceiling((checkOutRef.Date - stay.ActualCheckIn.Date).TotalDays));
        var roomCharge = nights * stay.PricePerNight;
        var serviceCharge = stay.ServiceUsages
            .Where(u => u.Status != "Cancelled")
            .Sum(u => u.TotalPrice);

        var safeDiscount = Math.Clamp(discount, 0m, roomCharge + serviceCharge);
        var taxable = Math.Max(0m, roomCharge + serviceCharge - safeDiscount);
        var tax = Math.Round(taxable * taxRate, 0, MidpointRounding.AwayFromZero);
        var total = taxable + tax;

        var invoice = new Invoice
        {
            Id = _nextInvoiceId++,
            InvoiceCode = $"HD{DateTime.UtcNow:yyMMdd}{_nextInvoiceId - 1:D4}",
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
            PaidAmount = 0m,
            Status = "Unpaid",
            CreatedAt = DateTime.UtcNow,
            Note = note
        };
        invoice.Detail = new InvoiceDetail { InvoiceId = invoice.Id, StayId = stay.Id, RoomCharge = roomCharge, ServiceCharge = serviceCharge, Discount = safeDiscount, TaxRate = taxRate, Tax = tax, TotalAmount = total, AmountDue = total };
        return invoice;
    }

    // ==================== INVOICES & CHECKOUT ====================

    public Invoice CreateBookingInvoice(Booking booking, decimal pricePerNight)
    {
        lock (_sync)
        {
            var existing = _invoices.FirstOrDefault(i => i.BookingId == booking.Id);
            if (existing != null) return CloneInvoiceWithDetails(existing);
            var nights = Math.Max(1, (booking.CheckOut.Date - booking.CheckIn.Date).Days);
            var roomCharge = pricePerNight * nights;
            var tax = Math.Round(roomCharge * 0.08m, 0, MidpointRounding.AwayFromZero);
            var invoice = new Invoice
            {
                Id = _nextInvoiceId++, InvoiceCode = $"HD{DateTime.UtcNow:yyMMdd}{_nextInvoiceId - 1:D4}",
                BookingId = booking.Id, StayId = 0, StayCode = booking.BookingCode,
                CustomerName = booking.Customer.FullName, CustomerPhone = booking.Customer.Phone,
                RoomNumber = booking.Details[0].RoomNumber, RoomType = booking.Details[0].RoomType,
                Nights = nights, RoomCharge = roomCharge, Tax = tax, TotalAmount = roomCharge + tax,
                Status = "PendingPayment", CreatedAt = DateTime.UtcNow,
                Note = "Hóa đơn đặt phòng · chờ thanh toán QR"
            };
            using (var db = _dbFactory.CreateDbContext())
            {
                invoice.PersistentId = booking.Id;
            }
            invoice.Detail = new InvoiceDetail { InvoiceId = invoice.Id, RoomCharge = roomCharge, TaxRate = 0.08m, Tax = tax, TotalAmount = invoice.TotalAmount, AmountDue = invoice.TotalAmount };
            SavePersistentBookingInvoice(invoice);
            _invoices.Add(invoice);
            return CloneInvoiceWithDetails(invoice);
        }
    }

    public bool CancelBookingInvoice(int bookingId, string phone)
    {
        lock (_sync)
        {
            var invoice = _invoices.FirstOrDefault(i => i.BookingId == bookingId);
            if (invoice == null || !string.Equals(invoice.CustomerPhone, phone.Trim(), StringComparison.OrdinalIgnoreCase)
                || invoice.Status != "PendingPayment") return false;
            invoice.Status = "Cancelled";
            invoice.Note = "Khách đã hủy đặt phòng.";
            return true;
        }
    }

    public Invoice? GetBookingInvoice(int bookingId, string phone)
    {
        lock (_sync)
        {
            SyncPersistedBookingInvoices();
            var invoice = _invoices.FirstOrDefault(i => i.BookingId == bookingId &&
                string.Equals(i.CustomerPhone, phone.Trim(), StringComparison.OrdinalIgnoreCase));
            return invoice == null ? null : CloneInvoiceWithDetails(invoice);
        }
    }

    public List<Invoice> GetInvoices(string? status = null, string? query = null)
    {
        lock (_sync)
        {
            SyncPersistedBookingInvoices();
            var items = _invoices.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(status) && !status.Equals("All", StringComparison.OrdinalIgnoreCase))
            {
                items = items.Where(i => i.Status.Equals(status, StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrWhiteSpace(query))
            {
                var q = query.Trim();
                items = items.Where(i =>
                    i.InvoiceCode.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                    i.StayCode.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                    i.CustomerName.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                    i.CustomerPhone.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                    i.RoomNumber.ToString().Contains(q, StringComparison.OrdinalIgnoreCase));
            }

            return items
                .OrderByDescending(i => i.CreatedAt)
                .Select(CloneInvoiceWithDetails)
                .ToList();
        }
    }

    public Invoice? GetInvoiceById(int id)
    {
        lock (_sync)
        {
            SyncPersistedBookingInvoices();
            var inv = _invoices.FirstOrDefault(i => i.Id == id);
            return inv == null ? null : CloneInvoiceWithDetails(inv);
        }
    }

    public Invoice? GetInvoiceByStayId(int stayId)
    {
        lock (_sync)
        {
            var inv = _invoices.FirstOrDefault(i => i.StayId == stayId);
            return inv == null ? null : CloneInvoiceWithDetails(inv);
        }
    }

    public Invoice? CheckoutAndCreateInvoice(int stayId, decimal discount, decimal taxRate, string? note, string? identityNumber, out string? error)
    {
        error = null;
        var stay = _stayStore.GetStayById(stayId);
        if (stay == null)
        {
            error = "Không tìm thấy kỳ lưu trú.";
            return null;
        }

        if (stay.Status != "CheckedOut")
        {
            if (!_stayStore.CheckOut(stayId, identityNumber, out var checkoutErr, out _))
            {
                error = checkoutErr;
                return null;
            }
            stay = _stayStore.GetStayById(stayId)!;
        }

        lock (_sync)
        {
            var existing = _invoices.FirstOrDefault(i => i.StayId == stayId);
            if (existing != null)
            {
                // Re-sync charges in case additional services were used before checkout
                var updated = BuildInvoiceFromStay(stay, discount > 0 ? discount : existing.Discount, taxRate, note ?? existing.Note);
                existing.Nights = updated.Nights;
                existing.RoomCharge = updated.RoomCharge;
                existing.ServiceCharge = updated.ServiceCharge;
                existing.Discount = updated.Discount;
                existing.Tax = updated.Tax;
                existing.TotalAmount = updated.TotalAmount;
                existing.Detail = updated.Detail;
                existing.Status = existing.PaidAmount >= existing.TotalAmount ? "Paid"
                    : existing.PaidAmount > 0 ? "Partial" : "Unpaid";
                if (!string.IsNullOrWhiteSpace(note)) existing.Note = note;
                return CloneInvoiceWithDetails(existing);
            }

            var invoice = BuildInvoiceFromStay(stay, discount, taxRate, note);
            _invoices.Add(invoice);
            return CloneInvoiceWithDetails(invoice);
        }
    }

    // ==================== PAYMENTS ====================

    public Payment? RecordPayment(int invoiceId, decimal amount, string method, string? transactionRef, string? note, out string? error)
    {
        lock (_sync)
        {
            error = null;
            var invoice = _invoices.FirstOrDefault(i => i.Id == invoiceId);
            if (invoice == null)
            {
                error = "Không tìm thấy hóa đơn.";
                return null;
            }
            if (invoice.Status == "Cancelled")
            { error = "Hóa đơn đã bị hủy."; return null; }
            if (amount <= 0)
            {
                error = "Số tiền thanh toán phải lớn hơn 0.";
                return null;
            }
            if (invoice.RemainingAmount <= 0)
            {
                error = "Hóa đơn này đã được thanh toán đủ.";
                return null;
            }
            if (amount > invoice.RemainingAmount)
            {
                error = $"Số tiền vượt quá phần còn lại ({invoice.RemainingAmount:N0} đ).";
                return null;
            }

            var payment = new Payment
            {
                Id = _nextPaymentId++,
                PaymentCode = $"TT{DateTime.UtcNow:yyMMdd}{_nextPaymentId - 1:D4}",
                InvoiceId = invoice.Id,
                Amount = amount,
                Method = string.IsNullOrWhiteSpace(method) ? "Cash" : method.Trim(),
                Status = "Completed",
                PaidAt = DateTime.UtcNow,
                TransactionRef = string.IsNullOrWhiteSpace(transactionRef) ? null : transactionRef.Trim(),
                Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim()
            };

            _payments.Add(payment);
            invoice.Payments.Add(ClonePayment(payment));
            invoice.PaidAmount += amount;
            invoice.PaidAt = payment.PaidAt;
            invoice.Status = invoice.PaidAmount >= invoice.TotalAmount ? "Paid" : "Partial";
            SavePersistentBookingInvoice(invoice);

            return ClonePayment(payment);
        }
    }

    public Payment? RecordFailedPaymentAttempt(int invoiceId, string? note, out string? error)
    {
        lock (_sync)
        {
            error = null;
            var invoice = _invoices.FirstOrDefault(i => i.Id == invoiceId);
            if (invoice == null) { error = "Không tìm thấy hóa đơn."; return null; }
            if (invoice.Status is "Paid" or "Cancelled" || invoice.RemainingAmount <= 0)
            { error = "Hóa đơn này không còn khoản cần thanh toán."; return null; }

            var payment = new Payment
            {
                Id = _nextPaymentId++, PaymentCode = $"TT{DateTime.UtcNow:yyMMdd}{_nextPaymentId - 1:D4}",
                InvoiceId = invoice.Id, Amount = invoice.RemainingAmount, Method = "QR", Status = "Failed",
                PaidAt = DateTime.UtcNow, Note = string.IsNullOrWhiteSpace(note) ? "Khách báo thanh toán QR thất bại." : note.Trim()
            };
            _payments.Add(payment);
            invoice.Payments.Add(ClonePayment(payment));
            SavePersistentBookingInvoice(invoice);
            return ClonePayment(payment);
        }
    }

    public List<Payment> GetPayments(int? invoiceId = null)
    {
        lock (_sync)
        {
            var q = _payments.AsEnumerable();
            if (invoiceId.HasValue) q = q.Where(p => p.InvoiceId == invoiceId.Value);
            return q.OrderByDescending(p => p.PaidAt).Select(ClonePayment).ToList();
        }
    }

    // ==================== REPORTS & EXPORT ====================

    public BillingSummaryDto GetBillingSummary(DateTime? from = null, DateTime? to = null)
    {
        lock (_sync)
        {
            var start = from?.Date ?? DateTime.Today.AddDays(-30);
            var end = (to?.Date ?? DateTime.Today).AddDays(1).AddTicks(-1);

            var filtered = _invoices
                .Where(i => i.Status != "Cancelled")
                .Where(i => i.CreatedAt.ToLocalTime() >= start && i.CreatedAt.ToLocalTime() <= end)
                .ToList();

            var filteredPayments = _payments
                .Where(p => p.Status == "Completed" && p.PaidAt.ToLocalTime() >= start && p.PaidAt.ToLocalTime() <= end)
                .ToList();

            var daily = filtered
                .GroupBy(i => i.CreatedAt.ToLocalTime().Date)
                .OrderBy(g => g.Key)
                .Select(g => new DailyRevenuePoint(
                    g.Key.ToString("dd/MM"),
                    g.Sum(x => x.RoomCharge),
                    g.Sum(x => x.ServiceCharge),
                    g.Sum(x => x.TotalAmount)))
                .ToList();

            var byMethod = filteredPayments
                .GroupBy(p => p.Method)
                .Select(g => new PaymentMethodPoint(g.Key, g.Sum(x => x.Amount), g.Count()))
                .ToList();

            return new BillingSummaryDto(
                TotalInvoices: filtered.Count,
                PaidInvoices: filtered.Count(i => i.Status == "Paid"),
                UnpaidOrPartialInvoices: filtered.Count(i => i.Status != "Paid"),
                TotalRoomRevenue: filtered.Sum(i => i.RoomCharge),
                TotalServiceRevenue: filtered.Sum(i => i.ServiceCharge),
                TotalRevenue: filtered.Sum(i => i.TotalAmount),
                TotalCollected: filteredPayments.Sum(payment => payment.Amount),
                TotalOutstanding: filtered.Sum(i => i.RemainingAmount),
                DailyRevenue: daily,
                PaymentMethods: byMethod
            );
        }
    }

    public byte[] ExportInvoicesCsv(DateTime? from = null, DateTime? to = null)
    {
        var invoices = GetInvoices();
        if (from.HasValue)
            invoices = invoices.Where(i => i.CreatedAt.ToLocalTime().Date >= from.Value.Date).ToList();
        if (to.HasValue)
            invoices = invoices.Where(i => i.CreatedAt.ToLocalTime().Date <= to.Value.Date).ToList();

        var sb = new StringBuilder();
        sb.AppendLine("MaHoaDon,MaLuuTru,KhachHang,SoDienThoai,Phong,SoDem,TienPhong,TienDichVu,GiamGia,Thue,TongCong,DaThanhToan,ConLai,TrangThai,NgayTao");

        foreach (var inv in invoices)
        {
            var statusVi = inv.Status switch
            {
                "Paid" => "Đã thanh toán",
                "Partial" => "Thanh toán một phần",
                _ => "Chưa thanh toán"
            };
            sb.AppendLine(string.Join(",",
                EscapeCsv(inv.InvoiceCode),
                EscapeCsv(inv.StayCode),
                EscapeCsv(inv.CustomerName),
                EscapeCsv(inv.CustomerPhone),
                inv.RoomNumber,
                inv.Nights,
                inv.RoomCharge,
                inv.ServiceCharge,
                inv.Discount,
                inv.Tax,
                inv.TotalAmount,
                inv.PaidAmount,
                inv.RemainingAmount,
                EscapeCsv(statusVi),
                EscapeCsv(inv.CreatedAt.ToLocalTime().ToString("dd/MM/yyyy HH:mm"))
            ));
        }

        // UTF-8 BOM so Excel opens Vietnamese text without garbled characters
        var utf8Bom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: true);
        return utf8Bom.GetBytes(sb.ToString());
    }

    private static string EscapeCsv(string? value)
    {
        if (string.IsNullOrEmpty(value)) return "";
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n'))
            return $"\"{value.Replace("\"", "\"\"")}\"";
        return value;
    }

    // ==================== REVIEWS (DanhGia) ====================

    public List<ServiceReview> GetReviews(int? minRating = null, bool? pendingReplyOnly = null)
    {
        lock (_sync)
        {
            var q = _reviews.AsEnumerable();
            if (minRating.HasValue)
                q = q.Where(r => r.OverallRating >= minRating.Value);
            if (pendingReplyOnly == true)
                q = q.Where(r => string.IsNullOrWhiteSpace(r.AdminReply));

            return q.OrderByDescending(r => r.CreatedAt).Select(CloneReview).ToList();
        }
    }

    public ServiceReview AddReview(string stayCode, string customerName, string? phone,
        int roomRating, int serviceRating, int overallRating, string comment, out string? error, int? roomNumber = null)
    {
        error = null;
        Stay? matchedStay = null;
        if (!string.IsNullOrWhiteSpace(stayCode))
        {
            try
            {
                matchedStay = _stayStore.FindStays(stayCode.Trim()).FirstOrDefault(s =>
                    s.StayCode.Equals(stayCode.Trim(), StringComparison.OrdinalIgnoreCase));
            }
            catch
            {
                matchedStay = null;
            }
        }

        lock (_sync)
        {
            var review = new ServiceReview
            {
                Id = _nextReviewId++,
                StayId = matchedStay?.Id,
                StayCode = matchedStay?.StayCode ?? stayCode.Trim(),
                CustomerName = string.IsNullOrWhiteSpace(customerName)
                    ? (matchedStay?.PrimaryGuestName ?? "Khách hàng")
                    : customerName.Trim(),
                CustomerPhone = string.IsNullOrWhiteSpace(phone) ? matchedStay?.PrimaryGuestPhone : phone.Trim(),
                RoomNumber = matchedStay?.RoomNumber ?? roomNumber,
                RoomRating = Math.Clamp(roomRating, 1, 5),
                ServiceRating = Math.Clamp(serviceRating, 1, 5),
                OverallRating = Math.Clamp(overallRating, 1, 5),
                Comment = comment.Trim(),
                CreatedAt = DateTime.UtcNow
            };
            _reviews.Add(review);
            return CloneReview(review);
        }
    }

    public bool ReplyReview(int reviewId, string reply, out string? error)
    {
        lock (_sync)
        {
            error = null;
            var review = _reviews.FirstOrDefault(r => r.Id == reviewId);
            if (review == null)
            {
                error = "Không tìm thấy đánh giá.";
                return false;
            }
            if (string.IsNullOrWhiteSpace(reply))
            {
                error = "Nội dung phản hồi không được để trống.";
                return false;
            }

            review.AdminReply = reply.Trim();
            review.RepliedAt = DateTime.UtcNow;
            return true;
        }
    }

    // ==================== CLONE HELPERS ====================

    private void EnsureBookingInvoiceStateTable(HotelDbContext db)
    {
        db.Database.ExecuteSqlRaw("IF OBJECT_ID(N'dbo.BookingInvoiceState', N'U') IS NULL CREATE TABLE dbo.BookingInvoiceState (BookingId int NOT NULL PRIMARY KEY, InvoiceJson nvarchar(max) NOT NULL)");
    }

    private void SavePersistentBookingInvoice(Invoice invoice)
    {
        if (!invoice.BookingId.HasValue) return;
        using var db = _dbFactory.CreateDbContext();
        EnsureBookingInvoiceStateTable(db);
        var snapshot = new BookingInvoiceSnapshot(invoice.InvoiceCode, invoice.StayCode, invoice.CustomerName,
            invoice.CustomerPhone, invoice.RoomNumber, invoice.RoomType, invoice.Nights, invoice.RoomCharge,
            invoice.ServiceCharge, invoice.Discount, invoice.Tax, invoice.TotalAmount, invoice.PaidAmount,
            invoice.Status, invoice.CreatedAt, invoice.PaidAt, invoice.Note,
            invoice.Payments.Select(payment => new BookingPaymentSnapshot(payment.PaymentCode, payment.Amount,
                payment.Method, payment.Status, payment.PaidAt, payment.TransactionRef, payment.Note)).ToList());
        var connection = db.Database.GetDbConnection();
        if (connection.State != System.Data.ConnectionState.Open) connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "UPDATE dbo.BookingInvoiceState SET InvoiceJson = @json WHERE BookingId = @id";
        var id = command.CreateParameter(); id.ParameterName = "@id"; id.Value = invoice.BookingId.Value; command.Parameters.Add(id);
        var json = command.CreateParameter(); json.ParameterName = "@json"; json.Value = JsonSerializer.Serialize(snapshot); command.Parameters.Add(json);
        if (command.ExecuteNonQuery() == 0)
        {
            command.CommandText = "INSERT INTO dbo.BookingInvoiceState (BookingId, InvoiceJson) VALUES (@id, @json)";
            command.ExecuteNonQuery();
        }
    }

    private void SyncPersistedBookingInvoices()
    {
        using var db = _dbFactory.CreateDbContext();
        EnsureBookingInvoiceStateTable(db);
        var snapshots = new Dictionary<int, BookingInvoiceSnapshot>();
        var connection = db.Database.GetDbConnection();
        if (connection.State != System.Data.ConnectionState.Open) connection.Open();
        using (var command = connection.CreateCommand())
        {
            command.CommandText = "SELECT BookingId, InvoiceJson FROM dbo.BookingInvoiceState";
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                var snapshot = JsonSerializer.Deserialize<BookingInvoiceSnapshot>(reader.GetString(1));
                if (snapshot != null) snapshots[reader.GetInt32(0)] = snapshot;
            }
        }

        var bookings = db.Bookings.AsNoTracking().Include(x => x.Customer).Include(x => x.Details).ToList();
        foreach (var booking in bookings)
        {
            if (!snapshots.TryGetValue(booking.Id, out var snapshot))
            {
                if (booking.Status != "Cancelled" && booking.Details.Count > 0)
                    CreateBookingInvoice(booking, booking.Details[0].PricePerNight);
                continue;
            }

            var memory = _invoices.FirstOrDefault(x => x.BookingId == booking.Id);
            if (memory == null)
            {
                memory = new Invoice { Id = _nextInvoiceId++, BookingId = booking.Id, PersistentId = booking.Id };
                _invoices.Add(memory);
            }
            memory.BookingId = booking.Id;
            memory.PersistentId = booking.Id;
            memory.InvoiceCode = snapshot.InvoiceCode;
            memory.StayId = 0;
            memory.StayCode = snapshot.StayCode;
            memory.CustomerName = snapshot.CustomerName;
            memory.CustomerPhone = snapshot.CustomerPhone;
            memory.RoomNumber = snapshot.RoomNumber;
            memory.RoomType = snapshot.RoomType;
            memory.Nights = snapshot.Nights;
            memory.RoomCharge = snapshot.RoomCharge;
            memory.ServiceCharge = snapshot.ServiceCharge;
            memory.Discount = snapshot.Discount;
            memory.Tax = snapshot.Tax;
            memory.TotalAmount = snapshot.TotalAmount;
            memory.PaidAmount = snapshot.PaidAmount;
            memory.Status = snapshot.Status;
            memory.CreatedAt = snapshot.CreatedAt;
            memory.PaidAt = snapshot.PaidAt;
            memory.Note = snapshot.Note;
            memory.Payments = snapshot.Payments.Select((payment, index) => new Payment
            {
                Id = index + 1, PaymentCode = payment.PaymentCode, InvoiceId = memory.Id,
                Amount = payment.Amount, Method = payment.Method, Status = payment.Status,
                PaidAt = payment.PaidAt, TransactionRef = payment.TransactionRef, Note = payment.Note
            }).ToList();
            memory.Detail = null;
        }
    }

    private sealed record BookingInvoiceSnapshot(string InvoiceCode, string StayCode, string CustomerName,
        string CustomerPhone, int RoomNumber, string RoomType, int Nights, decimal RoomCharge,
        decimal ServiceCharge, decimal Discount, decimal Tax, decimal TotalAmount, decimal PaidAmount,
        string Status, DateTime CreatedAt, DateTime? PaidAt, string? Note, List<BookingPaymentSnapshot> Payments);
    private sealed record BookingPaymentSnapshot(string PaymentCode, decimal Amount, string Method,
        string Status, DateTime PaidAt, string? TransactionRef, string? Note);

    private Invoice CloneInvoiceWithDetails(Invoice i)
    {
        Stay? stay = null;
        if (i.StayId > 0)
        {
            try
            {
                stay = _stayStore.GetStayById(i.StayId);
            }
            catch
            {
                stay = null;
            }
        }
        var payments = i.PersistentId.HasValue
            ? i.Payments.OrderByDescending(p => p.PaidAt).Select(ClonePayment).ToList()
            : _payments.Where(p => p.InvoiceId == i.Id).OrderByDescending(p => p.PaidAt).Select(ClonePayment).ToList();

        return new Invoice
        {
            Id = i.Id,
            InvoiceCode = i.InvoiceCode,
            StayId = i.StayId,
            BookingId = i.BookingId,
            PersistentId = i.PersistentId,
            StayCode = i.StayCode,
            CustomerName = i.CustomerName,
            CustomerPhone = i.CustomerPhone,
            RoomNumber = i.RoomNumber,
            RoomType = i.RoomType,
            Nights = i.Nights,
            RoomCharge = i.RoomCharge,
            ServiceCharge = i.ServiceCharge,
            Discount = i.Discount,
            Tax = i.Tax,
            TotalAmount = i.TotalAmount,
            PaidAmount = i.PaidAmount,
            Status = i.Status,
            CreatedAt = i.CreatedAt,
            PaidAt = i.PaidAt,
            Note = i.Note,
            Stay = stay,
            Detail = i.Detail is null ? null : new InvoiceDetail { Id = i.Detail.Id, InvoiceId = i.Detail.InvoiceId, StayId = i.Detail.StayId, RoomCharge = i.Detail.RoomCharge, ServiceCharge = i.Detail.ServiceCharge, Surcharge = i.Detail.Surcharge, Discount = i.Detail.Discount, TaxRate = i.Detail.TaxRate, Tax = i.Detail.Tax, TotalAmount = i.Detail.TotalAmount, DepositApplied = i.Detail.DepositApplied, AmountDue = i.Detail.AmountDue },
            Payments = payments
        };
    }

    private static Payment ClonePayment(Payment p) => new()
    {
        Id = p.Id,
        PaymentCode = p.PaymentCode,
        InvoiceId = p.InvoiceId,
        Amount = p.Amount,
        Method = p.Method,
        Status = p.Status,
        PaidAt = p.PaidAt,
        TransactionRef = p.TransactionRef,
        Note = p.Note
    };

    private static ServiceReview CloneReview(ServiceReview r) => new()
    {
        Id = r.Id,
        StayId = r.StayId,
        StayCode = r.StayCode,
        CustomerName = r.CustomerName,
        CustomerPhone = r.CustomerPhone,
        RoomNumber = r.RoomNumber,
        RoomRating = r.RoomRating,
        ServiceRating = r.ServiceRating,
        OverallRating = r.OverallRating,
        Comment = r.Comment,
        CreatedAt = r.CreatedAt,
        AdminReply = r.AdminReply,
        RepliedAt = r.RepliedAt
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
