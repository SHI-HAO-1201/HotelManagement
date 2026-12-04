using System.Text;
using HotelManagement.Models;
using Microsoft.EntityFrameworkCore;

namespace HotelManagement.Data;

/// <summary>
/// PostgreSQL-backed store for Invoices (HoaDon), Payments (ThanhToan), and ServiceReviews (DanhGia),
/// integrated with StayServiceStore for checkout billing, service verification, and revenue reporting.
/// </summary>
public class BillingStore
{
    private readonly IDbContextFactory<HotelDbContext> _dbFactory;
    private readonly StayServiceStore _stayStore;
    private readonly object _seedLock = new();
    private bool _seeded;

    public BillingStore(IDbContextFactory<HotelDbContext> dbFactory, StayServiceStore stayStore)
    {
        _dbFactory = dbFactory;
        _stayStore = stayStore;
    }

    private void EnsureSeedData()
    {
        if (_seeded) return;
        lock (_seedLock)
        {
            if (_seeded) return;
            try
            {
                using var db = _dbFactory.CreateDbContext();
                if (!db.Invoices.Any())
                {
                    var stays = db.Stays.Include(s => s.ServiceUsages).ToList();
                    var checkedOutStay = stays.FirstOrDefault(s => s.Status == "CheckedOut");
                    var checkedInStay = stays.FirstOrDefault(s => s.Status == "CheckedIn");

                    if (checkedOutStay != null)
                    {
                        var inv1 = BuildInvoiceFromStay(checkedOutStay, discount: 0m, taxRate: 0.08m,
                            note: "Hóa đơn đã hoàn tất khi trả phòng.", codeSeq: 1);
                        inv1.CreatedAt = checkedOutStay.ActualCheckOut ?? DateTime.UtcNow.AddDays(-1);
                        inv1.PaidAmount = inv1.TotalAmount;
                        inv1.Status = "Paid";
                        inv1.PaidAt = inv1.CreatedAt.AddMinutes(5);
                        db.Invoices.Add(inv1);
                        db.SaveChanges();

                        db.Payments.Add(new Payment
                        {
                            PaymentCode = $"TT{inv1.CreatedAt:yyMMdd}0001",
                            InvoiceId = inv1.Id,
                            Amount = inv1.TotalAmount,
                            Method = "Transfer",
                            Status = "Completed",
                            PaidAt = inv1.PaidAt.Value,
                            TransactionRef = "VCB-99881234",
                            Note = "Thanh toán chuyển khoản khi trả phòng."
                        });
                        db.SaveChanges();
                    }
                    else
                    {
                        var invSample = new Invoice
                        {
                            InvoiceCode = $"HD{DateTime.UtcNow:yyMMdd}0001",
                            StayId = null,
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
                        db.Invoices.Add(invSample);
                        db.SaveChanges();

                        db.Payments.Add(new Payment
                        {
                            PaymentCode = $"TT{DateTime.UtcNow:yyMMdd}0001",
                            InvoiceId = invSample.Id,
                            Amount = invSample.TotalAmount,
                            Method = "Card",
                            Status = "Completed",
                            PaidAt = invSample.PaidAt.Value,
                            TransactionRef = "POS-442109",
                            Note = "Thanh toán thẻ Visa."
                        });
                        db.SaveChanges();
                    }

                    if (checkedInStay != null)
                    {
                        var inv2 = BuildInvoiceFromStay(checkedInStay, discount: 100000m, taxRate: 0.08m,
                            note: "Tạm tính tiền phòng và dịch vụ đang lưu trú.", codeSeq: 2);
                        inv2.CreatedAt = DateTime.UtcNow.AddHours(-2);
                        inv2.PaidAmount = 500000m;
                        inv2.Status = inv2.PaidAmount >= inv2.TotalAmount ? "Paid" : "Partial";
                        inv2.PaidAt = DateTime.UtcNow.AddHours(-1);
                        db.Invoices.Add(inv2);
                        db.SaveChanges();

                        db.Payments.Add(new Payment
                        {
                            PaymentCode = $"TT{DateTime.UtcNow:yyMMdd}0002",
                            InvoiceId = inv2.Id,
                            Amount = 500000m,
                            Method = "Cash",
                            Status = "Completed",
                            PaidAt = inv2.PaidAt.Value,
                            Note = "Đặt cọc tiền mặt khi nhận phòng."
                        });
                        db.SaveChanges();
                    }
                }

                if (!db.ServiceReviews.Any())
                {
                    var stays = db.Stays.ToList();
                    var checkedOutStay = stays.FirstOrDefault(s => s.Status == "CheckedOut");
                    var checkedInStay = stays.FirstOrDefault(s => s.Status == "CheckedIn");

                    db.ServiceReviews.AddRange(
                        new ServiceReview
                        {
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
                        });
                    db.SaveChanges();
                }

                _seeded = true;
            }
            catch
            {
                // Avoid crashing if DB isn't ready yet during design-time or startup
            }
        }
    }

    private static Invoice BuildInvoiceFromStay(Stay stay, decimal discount, decimal taxRate, string? note, int codeSeq)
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

        return new Invoice
        {
            InvoiceCode = $"HD{DateTime.UtcNow:yyMMdd}{codeSeq:D4}",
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
    }

    // ==================== INVOICES & CHECKOUT ====================

    public List<Invoice> GetInvoices(string? status = null, string? query = null)
    {
        EnsureSeedData();
        using var db = _dbFactory.CreateDbContext();

        var q = db.Invoices
            .Include(i => i.Payments)
            .Include(i => i.Stay)!.ThenInclude(s => s!.ServiceUsages)
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(status) && !status.Equals("All", StringComparison.OrdinalIgnoreCase))
        {
            var normalized = status.Trim();
            q = q.Where(i => i.Status == normalized);
        }

        if (!string.IsNullOrWhiteSpace(query))
        {
            var term = query.Trim().ToLower();
            q = q.Where(i =>
                i.InvoiceCode.ToLower().Contains(term) ||
                i.StayCode.ToLower().Contains(term) ||
                i.CustomerName.ToLower().Contains(term) ||
                i.CustomerPhone.ToLower().Contains(term) ||
                i.RoomNumber.ToString().Contains(term));
        }

        var list = q.OrderByDescending(i => i.CreatedAt).ToList();
        foreach (var inv in list)
            inv.Payments = inv.Payments.OrderByDescending(p => p.PaidAt).ToList();
        return list;
    }

    public Invoice? GetInvoiceById(int id)
    {
        EnsureSeedData();
        using var db = _dbFactory.CreateDbContext();
        var inv = db.Invoices
            .Include(i => i.Payments)
            .Include(i => i.Stay)!.ThenInclude(s => s!.ServiceUsages)
            .AsNoTracking()
            .FirstOrDefault(i => i.Id == id);
        if (inv != null)
            inv.Payments = inv.Payments.OrderByDescending(p => p.PaidAt).ToList();
        return inv;
    }

    public Invoice? GetInvoiceByStayId(int stayId)
    {
        EnsureSeedData();
        using var db = _dbFactory.CreateDbContext();
        var inv = db.Invoices
            .Include(i => i.Payments)
            .Include(i => i.Stay)!.ThenInclude(s => s!.ServiceUsages)
            .AsNoTracking()
            .FirstOrDefault(i => i.StayId == stayId);
        if (inv != null)
            inv.Payments = inv.Payments.OrderByDescending(p => p.PaidAt).ToList();
        return inv;
    }

    public Invoice? CheckoutAndCreateInvoice(int stayId, decimal discount, decimal taxRate, string? note, string? identityNumber, out string? error)
    {
        EnsureSeedData();
        error = null;

        var stay = _stayStore.GetStayById(stayId);
        if (stay == null)
        {
            error = "Không tìm thấy kỳ lưu trú.";
            return null;
        }

        if (stay.Status != "CheckedOut")
        {
            if (!_stayStore.CheckOut(stayId, identityNumber, out _, out var checkoutErr))
            {
                error = checkoutErr;
                return null;
            }
            stay = _stayStore.GetStayById(stayId)!;
        }

        using var db = _dbFactory.CreateDbContext();
        var existing = db.Invoices.FirstOrDefault(i => i.StayId == stayId);
        if (existing != null)
        {
            var nextSeq = db.Invoices.Count() + 1;
            var updated = BuildInvoiceFromStay(stay, discount > 0 ? discount : existing.Discount, taxRate, note ?? existing.Note, nextSeq);
            existing.Nights = updated.Nights;
            existing.RoomCharge = updated.RoomCharge;
            existing.ServiceCharge = updated.ServiceCharge;
            existing.Discount = updated.Discount;
            existing.Tax = updated.Tax;
            existing.TotalAmount = updated.TotalAmount;
            existing.Status = existing.PaidAmount >= existing.TotalAmount ? "Paid"
                : existing.PaidAmount > 0 ? "Partial" : "Unpaid";
            if (!string.IsNullOrWhiteSpace(note)) existing.Note = note;
            db.SaveChanges();
            return GetInvoiceById(existing.Id);
        }

        var seq = (db.Invoices.Max(i => (int?)i.Id) ?? 0) + 1;
        var invoice = BuildInvoiceFromStay(stay, discount, taxRate, note, seq);
        db.Invoices.Add(invoice);
        db.SaveChanges();
        return GetInvoiceById(invoice.Id);
    }

    // ==================== PAYMENTS ====================

    public Payment? RecordPayment(int invoiceId, decimal amount, string method, string? transactionRef, string? note, out string? error)
    {
        EnsureSeedData();
        error = null;
        using var db = _dbFactory.CreateDbContext();

        var invoice = db.Invoices.FirstOrDefault(i => i.Id == invoiceId);
        if (invoice == null)
        {
            error = "Không tìm thấy hóa đơn.";
            return null;
        }
        if (amount <= 0)
        {
            error = "Số tiền thanh toán phải lớn hơn 0.";
            return null;
        }
        var remaining = Math.Max(0m, invoice.TotalAmount - invoice.PaidAmount);
        if (remaining <= 0)
        {
            error = "Hóa đơn này đã được thanh toán đủ.";
            return null;
        }
        if (amount > remaining)
        {
            error = $"Số tiền vượt quá phần còn lại ({remaining:N0} đ).";
            return null;
        }

        var seq = (db.Payments.Max(p => (int?)p.Id) ?? 0) + 1;
        var payment = new Payment
        {
            PaymentCode = $"TT{DateTime.UtcNow:yyMMdd}{seq:D4}",
            InvoiceId = invoice.Id,
            Amount = amount,
            Method = string.IsNullOrWhiteSpace(method) ? "Cash" : method.Trim(),
            Status = "Completed",
            PaidAt = DateTime.UtcNow,
            TransactionRef = string.IsNullOrWhiteSpace(transactionRef) ? null : transactionRef.Trim(),
            Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim()
        };

        db.Payments.Add(payment);
        invoice.PaidAmount += amount;
        invoice.PaidAt = payment.PaidAt;
        invoice.Status = invoice.PaidAmount >= invoice.TotalAmount ? "Paid" : "Partial";
        db.SaveChanges();

        return payment;
    }

    public List<Payment> GetPayments(int? invoiceId = null)
    {
        EnsureSeedData();
        using var db = _dbFactory.CreateDbContext();
        var q = db.Payments.AsNoTracking().AsQueryable();
        if (invoiceId.HasValue) q = q.Where(p => p.InvoiceId == invoiceId.Value);
        return q.OrderByDescending(p => p.PaidAt).ToList();
    }

    // ==================== REPORTS & EXPORT ====================

    public BillingSummaryDto GetBillingSummary(DateTime? from = null, DateTime? to = null)
    {
        EnsureSeedData();
        using var db = _dbFactory.CreateDbContext();

        var start = from?.Date ?? DateTime.Today.AddDays(-30);
        var end = (to?.Date ?? DateTime.Today).AddDays(1).AddTicks(-1);

        var filtered = db.Invoices.AsNoTracking()
            .ToList()
            .Where(i => i.CreatedAt.ToLocalTime() >= start && i.CreatedAt.ToLocalTime() <= end)
            .ToList();

        var filteredPayments = db.Payments.AsNoTracking()
            .ToList()
            .Where(p => p.PaidAt.ToLocalTime() >= start && p.PaidAt.ToLocalTime() <= end)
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
            TotalCollected: filtered.Sum(i => i.PaidAmount),
            TotalOutstanding: filtered.Sum(i => i.RemainingAmount),
            DailyRevenue: daily,
            PaymentMethods: byMethod
        );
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
        EnsureSeedData();
        using var db = _dbFactory.CreateDbContext();

        var q = db.ServiceReviews.AsNoTracking().AsQueryable();
        if (minRating.HasValue)
            q = q.Where(r => r.OverallRating >= minRating.Value);
        if (pendingReplyOnly == true)
            q = q.Where(r => r.AdminReply == null || r.AdminReply == "");

        return q.OrderByDescending(r => r.CreatedAt).ToList();
    }

    public ServiceReview AddReview(string stayCode, string customerName, string? phone,
        int roomRating, int serviceRating, int overallRating, string comment, out string? error, int? roomNumber = null)
    {
        EnsureSeedData();
        error = null;
        using var db = _dbFactory.CreateDbContext();

        Stay? matchedStay = null;
        if (!string.IsNullOrWhiteSpace(stayCode))
        {
            var code = stayCode.Trim().ToLower();
            matchedStay = db.Stays.AsNoTracking().FirstOrDefault(s => s.StayCode.ToLower() == code);
        }

        var review = new ServiceReview
        {
            StayId = matchedStay?.Id,
            StayCode = matchedStay?.StayCode ?? stayCode.Trim(),
            CustomerName = string.IsNullOrWhiteSpace(customerName)
                ? (matchedStay?.PrimaryGuestName ?? "Khách hàng")
                : customerName.Trim(),
            CustomerPhone = string.IsNullOrWhiteSpace(phone) ? matchedStay?.PrimaryGuestPhone : phone.Trim(),
            RoomNumber = roomNumber ?? matchedStay?.RoomNumber,
            RoomRating = Math.Clamp(roomRating, 1, 5),
            ServiceRating = Math.Clamp(serviceRating, 1, 5),
            OverallRating = Math.Clamp(overallRating, 1, 5),
            Comment = comment.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        db.ServiceReviews.Add(review);
        db.SaveChanges();
        return review;
    }

    public bool ReplyReview(int reviewId, string reply, out string? error)
    {
        EnsureSeedData();
        error = null;
        using var db = _dbFactory.CreateDbContext();

        var review = db.ServiceReviews.FirstOrDefault(r => r.Id == reviewId);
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
        db.SaveChanges();
        return true;
    }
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
