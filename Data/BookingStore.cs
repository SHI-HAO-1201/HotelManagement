using HotelManagement.Models;
using HotelManagement.Pages.User;

namespace HotelManagement.Data;

/// <summary>Process-local store used until a database provider and connection are configured.</summary>
public class BookingStore
{
    private readonly object _sync = new();
    private readonly List<Customer> _customers = new();
    private readonly List<Booking> _bookings = new();
    private int _nextCustomerId = 1;
    private int _nextBookingId = 1;

    public List<Customer> Customers { get { lock (_sync) return _customers.ToList(); } }
    public List<Booking> Bookings { get { lock (_sync) return _bookings.Select(Clone).ToList(); } }

    public Customer? FindCustomer(string phone, string? email)
    {
        lock (_sync) return _customers.FirstOrDefault(c => c.Phone == phone ||
            (!string.IsNullOrWhiteSpace(email) && string.Equals(c.Email, email, StringComparison.OrdinalIgnoreCase)));
    }

    public Booking? CreateBooking(string name, string phone, string? email, DateTime checkIn,
        DateTime checkOut, IReadOnlyCollection<int> rooms, string? note, out string? error)
    {
        lock (_sync)
        {
            error = null;
            if (checkIn.Date < DateTime.Today || checkOut.Date <= checkIn.Date)
            { error = "Ngày nhận phòng phải từ hôm nay và ngày trả phòng phải sau ngày nhận phòng."; return null; }
            var roomMap = RoomsModel.GetIndividualHotelRooms().ToDictionary(r => int.Parse(r.RoomNumber));
            if (rooms.Count == 0 || rooms.Distinct().Count() != rooms.Count || rooms.Any(id => !roomMap.ContainsKey(id)))
            { error = "Vui lòng chọn ít nhất một phòng hợp lệ."; return null; }
            var conflict = _bookings.Where(b => b.Status != "Cancelled" && b.CheckIn.Date < checkOut.Date && checkIn.Date < b.CheckOut.Date)
                .SelectMany(b => b.Details).Select(d => d.RoomNumber).ToHashSet();
            if (rooms.Any(conflict.Contains))
            { error = "Một hoặc nhiều phòng vừa được đặt trong khoảng ngày này. Vui lòng chọn phòng khác."; return null; }

            var customer = _customers.FirstOrDefault(c => c.Phone == phone ||
                (!string.IsNullOrWhiteSpace(email) && string.Equals(c.Email, email, StringComparison.OrdinalIgnoreCase)));
            if (customer == null)
            {
                customer = new Customer { Id = _nextCustomerId++, FullName = name.Trim(), Phone = phone.Trim(), Email = email?.Trim(), CreatedAt = DateTime.UtcNow };
                _customers.Add(customer);
            }
            else { customer.FullName = name.Trim(); customer.Phone = phone.Trim(); customer.Email = email?.Trim(); }

            var booking = new Booking
            {
                Id = _nextBookingId++, BookingCode = $"AG{DateTime.UtcNow:yyMMdd}{_nextBookingId - 1:0000}",
                CustomerId = customer.Id, Customer = customer, CheckIn = checkIn.Date, CheckOut = checkOut.Date,
                CreatedAt = DateTime.UtcNow, Note = note?.Trim(), Status = "Pending",
                Details = rooms.Select(id => new BookingDetail { RoomNumber = id, RoomType = roomMap[id].Code, PricePerNight = roomMap[id].PricePerNight }).ToList()
            };
            _bookings.Add(booking);
            return Clone(booking);
        }
    }

    public bool SetStatus(int id, string status)
    {
        lock (_sync)
        {
            var booking = _bookings.FirstOrDefault(b => b.Id == id);
            if (booking == null) return false;
            booking.Status = status;
            return true;
        }
    }

    public bool RemoveCustomer(int id)
    {
        lock (_sync)
        {
            if (_bookings.Any(b => b.CustomerId == id)) return false;
            return _customers.RemoveAll(c => c.Id == id) > 0;
        }
    }

    public Customer? SaveCustomer(Customer input)
    {
        lock (_sync)
        {
            var match = _customers.FirstOrDefault(c => c.Id == input.Id && input.Id > 0);
            if (match == null && _customers.Any(c => c.Phone == input.Phone.Trim())) return null;
            if (match == null)
            {
                input.Id = _nextCustomerId++;
                input.FullName = input.FullName.Trim(); input.Phone = input.Phone.Trim(); input.Email = input.Email?.Trim();
                input.CreatedAt = DateTime.UtcNow; _customers.Add(input);
                return input;
            }
            match.FullName = input.FullName.Trim(); match.Phone = input.Phone.Trim(); match.Email = input.Email?.Trim();
            match.IdentityNumber = input.IdentityNumber?.Trim();
            return match;
        }
    }

    public static Booking Clone(Booking b) => new()
    {
        Id = b.Id, BookingCode = b.BookingCode, CustomerId = b.CustomerId, Customer = new Customer
        { Id = b.Customer.Id, FullName = b.Customer.FullName, Phone = b.Customer.Phone, Email = b.Customer.Email },
        CheckIn = b.CheckIn, CheckOut = b.CheckOut, CreatedAt = b.CreatedAt, Status = b.Status, Note = b.Note,
        Details = b.Details.Select(d => new BookingDetail { Id = d.Id, BookingId = b.Id, RoomNumber = d.RoomNumber, RoomType = d.RoomType, PricePerNight = d.PricePerNight }).ToList()
    };
}
