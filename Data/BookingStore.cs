using System.Data;
using HotelManagement.Models;
using Microsoft.EntityFrameworkCore;

namespace HotelManagement.Data;

/// <summary>Database-backed booking and customer access shared by pages and API controllers.</summary>
public class BookingStore(IDbContextFactory<HotelDbContext> dbFactory)
{
    private readonly object _sync = new();

    public List<Customer> Customers
    {
        get
        {
            using var db = dbFactory.CreateDbContext();
            return db.Customers.AsNoTracking().OrderBy(c => c.FullName).ToList();
        }
    }

    public List<Booking> Bookings
    {
        get
        {
            using var db = dbFactory.CreateDbContext();
            return db.Bookings.AsNoTracking().Include(b => b.Customer).Include(b => b.Details)
                .OrderByDescending(b => b.CreatedAt).ToList().Select(Clone).ToList();
        }
    }

    public Customer? FindCustomer(string phone, string? email)
    {
        using var db = dbFactory.CreateDbContext();
        return db.Customers.AsNoTracking().FirstOrDefault(c => c.Phone == phone ||
            (!string.IsNullOrWhiteSpace(email) && c.Email == email));
    }

    public Customer? GetCustomer(int id)
    {
        using var db = dbFactory.CreateDbContext();
        return db.Customers.AsNoTracking().FirstOrDefault(c => c.Id == id);
    }

    public Booking? CreateBooking(string name, string phone, string? email, DateTime checkIn,
        DateTime checkOut, IReadOnlyCollection<int> rooms, string? note, out string? error, out string? warning)
    {
        lock (_sync)
        {
            error = null;
            warning = null;
            if (checkIn.Date < DateTime.Today || checkOut.Date <= checkIn.Date)
            { error = "Ngày nhận phòng phải từ hôm nay và ngày trả phòng phải sau ngày nhận phòng."; return null; }
            var roomMap = HotelRoomCatalog.GetIndividualHotelRooms().ToDictionary(r => int.Parse(r.RoomNumber));
            if (rooms.Count == 0 || rooms.Distinct().Count() != rooms.Count || rooms.Any(id => !roomMap.ContainsKey(id)))
            { error = "Vui lòng chọn ít nhất một phòng hợp lệ."; return null; }

            using var db = dbFactory.CreateDbContext();
            using var transaction = db.Database.BeginTransaction(IsolationLevel.Serializable);
            var conflictingRooms = db.BookingDetails
                .Where(detail => rooms.Contains(detail.RoomNumber) && db.Bookings.Any(booking =>
                    booking.Id == detail.BookingId && booking.Status != "Cancelled" &&
                    booking.CheckIn < checkOut.Date && checkIn.Date < booking.CheckOut))
                .Select(detail => detail.RoomNumber).Distinct().ToHashSet();
            conflictingRooms.UnionWith(db.Stays
                .Where(stay => stay.Status == "CheckedIn" && rooms.Contains(stay.RoomNumber) &&
                    stay.ActualCheckIn < checkOut.Date && checkIn.Date < stay.ExpectedCheckOut)
                .Select(stay => stay.RoomNumber).ToHashSet());
            if (rooms.Any(conflictingRooms.Contains))
            { error = "Một hoặc nhiều phòng vừa được đặt trong khoảng ngày này. Vui lòng chọn phòng khác."; return null; }

            var now = DateTime.UtcNow;
            var adjacentStays = db.Stays.AsNoTracking().Include(stay => stay.Guests)
                .Where(stay => rooms.Contains(stay.RoomNumber)
                    && ((stay.Status == "CheckedOut" && stay.CleaningUntil > now && stay.ActualCheckOut.HasValue)
                        || (stay.Status == "CheckedIn" && stay.ExpectedCheckOut == checkIn.Date)))
                .ToList()
                .Where(stay => stay.Status == "CheckedIn" || stay.ActualCheckOut!.Value.ToLocalTime().Date == checkIn.Date)
                .ToList();
            if (adjacentStays.Count > 0)
            {
                var roomList = string.Join(", ", adjacentStays.Select(stay => stay.RoomNumber));
                var durations = adjacentStays.Select(stay => stay.CleaningUntil.HasValue
                    ? $"phòng {stay.RoomNumber} dự kiến dọn xong lúc {stay.CleaningUntil.Value.ToLocalTime():HH:mm}"
                    : $"phòng {stay.RoomNumber} sẽ cần khoảng {Math.Clamp(15 + 10 * (Math.Max(1, stay.Guests.Count) - 1), 15, 60)} phút dọn sau khi khách trả");
                warning = $"Phòng {roomList} có lượt lưu trú liền trước, nên có thể cần chờ dọn phòng. Đặt phòng vẫn được ghi nhận; {string.Join("; ", durations)}.";
            }

            var cleanName = name.Trim();
            var cleanPhone = phone.Trim();
            var cleanEmail = string.IsNullOrWhiteSpace(email) ? null : email.Trim();

            var customer = db.Customers.FirstOrDefault(c => c.Phone == cleanPhone);
            if (customer == null)
            {
                customer = new Customer
                {
                    FullName = cleanName, Phone = cleanPhone, Email = cleanEmail, CreatedAt = DateTime.UtcNow
                };
                db.Customers.Add(customer);
            }

            var booking = new Booking
            {
                BookingCode = $"AG{DateTime.UtcNow:yyMMdd}{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}",
                Customer = customer,
                CheckIn = checkIn.Date,
                CheckOut = checkOut.Date,
                CreatedAt = DateTime.UtcNow,
                Note = note?.Trim(),
                Status = "Pending",
                Details = rooms.Select(id => new BookingDetail
                {
                    RoomNumber = id,
                    RoomType = roomMap[id].Code,
                    PricePerNight = roomMap[id].PricePerNight
                }).ToList()
            };
            db.Bookings.Add(booking);
            db.SaveChanges();
            transaction.Commit();
            return Clone(booking);
        }
    }

    public Booking? GetBooking(int id)
    {
        using var db = dbFactory.CreateDbContext();
        var booking = db.Bookings.AsNoTracking().Include(b => b.Customer).Include(b => b.Details)
            .FirstOrDefault(b => b.Id == id);
        return booking == null ? null : Clone(booking);
    }

    public HashSet<int> GetUnavailableRoomNumbers(DateTime checkIn, DateTime checkOut)
    {
        using var db = dbFactory.CreateDbContext();
        var unavailable = db.BookingDetails
            .Where(detail => db.Bookings.Any(booking => booking.Id == detail.BookingId &&
                booking.Status != "Cancelled" && booking.CheckIn < checkOut.Date && checkIn.Date < booking.CheckOut))
            .Select(detail => detail.RoomNumber).ToHashSet();
        unavailable.UnionWith(db.Stays
            .Where(stay => stay.Status == "CheckedIn" && stay.ActualCheckIn < checkOut.Date && checkIn.Date < stay.ExpectedCheckOut)
            .Select(stay => stay.RoomNumber).ToHashSet());
        return unavailable;
    }

    public HashSet<int> GetBookedRoomNumbers(DateTime checkIn, DateTime checkOut)
        => GetUnavailableRoomNumbers(checkIn, checkOut);

    public HashSet<int> GetRoomNumbersUnderMaintenance()
    {
        using var db = dbFactory.CreateDbContext();
        return db.Rooms.AsNoTracking()
            .Where(room => room.InventoryItems.Any(item => item.NeedsMaintenance))
            .Select(room => room.RoomNumber)
            .AsEnumerable()
            .Select(roomNumber => int.TryParse(roomNumber, out var number) ? number : 0)
            .Where(number => number > 0)
            .ToHashSet();
    }

    public bool SetStatus(int id, string status) => SetStatus(id, status, out _);

    public bool SetStatus(int id, string status, out string? error)
    {
        lock (_sync)
        {
            error = null;
            using var db = dbFactory.CreateDbContext();
            using var transaction = db.Database.BeginTransaction(IsolationLevel.Serializable);
            var booking = db.Bookings.Include(b => b.Details).FirstOrDefault(b => b.Id == id);
            if (booking == null)
            {
                error = "Không tìm thấy đặt phòng.";
                return false;
            }

            if (booking.Status == "Cancelled" && status is "Confirmed" or "Pending")
            {
                var rooms = booking.Details.Select(d => d.RoomNumber).Distinct().ToList();
                var hasBookingConflict = db.BookingDetails.Any(detail =>
                    rooms.Contains(detail.RoomNumber) &&
                    detail.BookingId != booking.Id &&
                    db.Bookings.Any(other =>
                        other.Id == detail.BookingId &&
                        other.Status != "Cancelled" &&
                        other.CheckIn < booking.CheckOut.Date &&
                        booking.CheckIn.Date < other.CheckOut));

                var hasStayConflict = db.Stays.Any(stay =>
                    stay.Status == "CheckedIn" &&
                    rooms.Contains(stay.RoomNumber) &&
                    stay.ActualCheckIn < booking.CheckOut.Date &&
                    booking.CheckIn.Date < stay.ExpectedCheckOut);

                if (hasBookingConflict || hasStayConflict)
                {
                    error = "Không thể xác nhận lại đơn đã hủy vì phòng đã có đơn đặt hoặc khách đang lưu trú trùng lịch.";
                    return false;
                }
            }

            booking.Status = status;
            db.SaveChanges();
            transaction.Commit();
            return true;
        }
    }

    public bool CancelBooking(int id, string phone)
    {
        using var db = dbFactory.CreateDbContext();
        var booking = db.Bookings.Include(b => b.Customer).FirstOrDefault(b => b.Id == id);
        if (booking == null || !string.Equals(booking.Customer.Phone, phone.Trim(), StringComparison.OrdinalIgnoreCase)) return false;
        if (booking.Status != "Cancelled")
        {
            booking.Status = "Cancelled";
            db.SaveChanges();
        }
        return true;
    }

    public bool RemoveCustomer(int id)
    {
        using var db = dbFactory.CreateDbContext();
        var customer = db.Customers.FirstOrDefault(c => c.Id == id);
        if (customer == null || db.Bookings.Any(b => b.CustomerId == id)) return false;
        db.Customers.Remove(customer);
        db.SaveChanges();
        return true;
    }

    public Customer? SaveCustomer(Customer input)
    {
        using var db = dbFactory.CreateDbContext();
        var customer = input.Id > 0 ? db.Customers.FirstOrDefault(c => c.Id == input.Id) : null;
        if (db.Customers.Any(c => c.Phone == input.Phone.Trim() && c.Id != input.Id)) return null;
        if (customer == null)
        {
            customer = new Customer { CreatedAt = DateTime.UtcNow };
            db.Customers.Add(customer);
        }
        customer.FullName = input.FullName.Trim();
        customer.Phone = input.Phone.Trim();
        customer.Email = input.Email?.Trim();
        customer.IdentityNumber = input.IdentityNumber?.Trim();
        db.SaveChanges();
        return new Customer
        {
            Id = customer.Id, FullName = customer.FullName, Phone = customer.Phone,
            Email = customer.Email, IdentityNumber = customer.IdentityNumber, CreatedAt = customer.CreatedAt
        };
    }

    public static Booking Clone(Booking b) => new()
    {
        Id = b.Id, BookingCode = b.BookingCode, CustomerId = b.CustomerId, Customer = new Customer
        { Id = b.Customer.Id, FullName = b.Customer.FullName, Phone = b.Customer.Phone, Email = b.Customer.Email },
        CheckIn = b.CheckIn, CheckOut = b.CheckOut, CreatedAt = b.CreatedAt, Status = b.Status, Note = b.Note,
        Details = b.Details.Select(d => new BookingDetail { Id = d.Id, BookingId = b.Id, RoomNumber = d.RoomNumber, RoomType = d.RoomType, PricePerNight = d.PricePerNight }).ToList()
    };
}
