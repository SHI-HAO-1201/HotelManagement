using HotelManagement.Models;
using Microsoft.EntityFrameworkCore;

namespace HotelManagement.Data;

/// <summary>Database-backed stays, registered guests, service catalog, and service usage.</summary>
public class StayServiceStore
{
    private readonly IDbContextFactory<HotelDbContext> _dbFactory;
    private readonly BookingStore _bookingStore;
    private readonly RoomMaintenanceStore _roomMaintenanceStore;

    public StayServiceStore(IDbContextFactory<HotelDbContext> dbFactory, BookingStore bookingStore, RoomMaintenanceStore roomMaintenanceStore)
    {
        _dbFactory = dbFactory;
        _bookingStore = bookingStore;
        _roomMaintenanceStore = roomMaintenanceStore;
        EnsureSeedData();
    }

    private void EnsureSeedData()
    {
        using var db = _dbFactory.CreateDbContext();
        if (!db.ServiceCategories.Any())
        {
            var food = new ServiceCategory { Name = "Ẩm thực & Minibar", Description = "Buffet sáng, nhà hàng và phục vụ tại phòng.", IsActive = true };
            var spa = new ServiceCategory { Name = "Spa & Thư giãn", Description = "Massage, xông hơi và chăm sóc sức khỏe.", IsActive = true };
            var laundry = new ServiceCategory { Name = "Giặt ủi & Buồng phòng", Description = "Giặt ủi và tiện ích bổ sung tại phòng.", IsActive = true };
            var transport = new ServiceCategory { Name = "Đưa đón & Du lịch", Description = "Đưa đón sân bay và thuê xe tham quan.", IsActive = true };
            db.ServiceCategories.AddRange(food, spa, laundry, transport);
            db.SaveChanges();

            db.ServiceItems.AddRange(
                new ServiceItem { CategoryId = food.Id, Name = "Buffet sáng quốc tế", UnitPrice = 250000m, Unit = "Khách", Description = "Phục vụ tại nhà hàng tầng 2.", IsActive = true },
                new ServiceItem { CategoryId = food.Id, Name = "Set bữa tối hải sản ven biển", UnitPrice = 650000m, Unit = "Phần", Description = "Thực đơn hải sản tươi sống.", IsActive = true },
                new ServiceItem { CategoryId = food.Id, Name = "Phục vụ bữa ăn tại phòng (Room Service)", UnitPrice = 180000m, Unit = "Lượt", Description = "Giao đồ ăn tận phòng.", IsActive = true },
                new ServiceItem { CategoryId = food.Id, Name = "Combo Minibar tiêu chuẩn", UnitPrice = 150000m, Unit = "Set", Description = "Nước uống và đồ ăn nhẹ trong phòng.", IsActive = true },
                new ServiceItem { CategoryId = spa.Id, Name = "Massage đá nóng toàn thân (60 phút)", UnitPrice = 550000m, Unit = "Lượt", Description = "Thư giãn cơ bắp với tinh dầu tự nhiên.", IsActive = true },
                new ServiceItem { CategoryId = spa.Id, Name = "Xông hơi thảo dược & Jacuzzi", UnitPrice = 300000m, Unit = "Lượt", Description = "Không gian xông hơi riêng tư.", IsActive = true },
                new ServiceItem { CategoryId = laundry.Id, Name = "Giặt ủi thường", UnitPrice = 80000m, Unit = "Kg", Description = "Trả đồ trong vòng 12 giờ.", IsActive = true },
                new ServiceItem { CategoryId = laundry.Id, Name = "Giặt hấp cao cấp (Vest / Đầm)", UnitPrice = 150000m, Unit = "Bộ", Description = "Chăm sóc trang phục cao cấp.", IsActive = true },
                new ServiceItem { CategoryId = laundry.Id, Name = "Giường phụ (Extra Bed)", UnitPrice = 350000m, Unit = "Đêm", Description = "Bổ sung giường đơn kèm chăn ga.", IsActive = true },
                new ServiceItem { CategoryId = transport.Id, Name = "Xe riêng đưa đón sân bay", UnitPrice = 450000m, Unit = "Chuyến", Description = "Xe 4–7 chỗ đón tiễn đúng giờ.", IsActive = true },
                new ServiceItem { CategoryId = transport.Id, Name = "Thuê xe máy tham quan", UnitPrice = 180000m, Unit = "Ngày", Description = "Kèm mũ bảo hiểm và áo mưa.", IsActive = true });
            db.SaveChanges();
        }

        if (db.Stays.Any()) return;
        if (!db.ServiceItems.Any(s => s.Name == "Buffet sáng quốc tế") ||
            !db.ServiceItems.Any(s => s.Name == "Massage đá nóng toàn thân (60 phút)") ||
            !db.ServiceItems.Any(s => s.Name == "Xe riêng đưa đón sân bay"))
        {
            return;
        }

        var reservedRooms = _bookingStore.Bookings
            .Where(b => b.Status != "Cancelled" && b.CheckIn.Date <= DateTime.Today && DateTime.Today < b.CheckOut.Date)
            .SelectMany(b => b.Details).Select(d => d.RoomNumber).ToHashSet();
        var rooms = HotelRoomCatalog.GetIndividualHotelRooms();
        var available = rooms.Where(r => !reservedRooms.Contains(int.Parse(r.RoomNumber))).ToList();
        if (available.Count < 2) return;

        var stay1 = new Stay
        {
            StayCode = CreateStayCode(), PrimaryGuestName = "Nguyễn Minh Anh", PrimaryGuestPhone = "0909123456",
            PrimaryGuestEmail = "minhanh.nguyen@email.vn", RoomNumber = int.Parse(available[0].RoomNumber),
            RoomType = available[0].Code, PricePerNight = available[0].PricePerNight,
            ActualCheckIn = DateTime.UtcNow.AddHours(-18), ExpectedCheckOut = DateTime.Today.AddDays(2),
            Status = "CheckedIn", Note = "Khách nhận phòng sớm, yêu cầu gối mềm."
        };
        var stay2 = new Stay
        {
            StayCode = CreateStayCode(), PrimaryGuestName = "Lê Quốc Bảo", PrimaryGuestPhone = "0912888999",
            PrimaryGuestEmail = "quocbao.le@email.vn", RoomNumber = int.Parse(available[1].RoomNumber),
            RoomType = available[1].Code, PricePerNight = available[1].PricePerNight,
            ActualCheckIn = DateTime.UtcNow.AddDays(-2), ExpectedCheckOut = DateTime.Today,
            ActualCheckOut = DateTime.UtcNow.AddHours(-4), Status = "CheckedOut", Note = "Đã hoàn tất trả phòng đúng giờ."
        };
        db.Stays.AddRange(stay1, stay2);
        db.SaveChanges();

        db.StayGuests.AddRange(
            new StayGuest { StayId = stay1.Id, FullName = stay1.PrimaryGuestName, IdentityNumber = "079201001234", Phone = stay1.PrimaryGuestPhone, DateOfBirth = new DateTime(1995, 5, 14), Relationship = "Chủ phòng", IsPrimaryGuest = true, CreatedAt = stay1.ActualCheckIn },
            new StayGuest { StayId = stay1.Id, FullName = "Trần Hoàng Nam", IdentityNumber = "079194008765", Phone = "0909654321", DateOfBirth = new DateTime(1994, 11, 20), Relationship = "Vợ/Chồng", IsPrimaryGuest = false, CreatedAt = stay1.ActualCheckIn.AddMinutes(10) },
            new StayGuest { StayId = stay2.Id, FullName = stay2.PrimaryGuestName, IdentityNumber = "001090005678", Phone = stay2.PrimaryGuestPhone, DateOfBirth = new DateTime(1990, 3, 8), Relationship = "Chủ phòng", IsPrimaryGuest = true, CreatedAt = stay2.ActualCheckIn });

        var services = db.ServiceItems.ToDictionary(s => s.Name);
        var buffet = services["Buffet sáng quốc tế"];
        var massage = services["Massage đá nóng toàn thân (60 phút)"];
        var airport = services["Xe riêng đưa đón sân bay"];
        db.ServiceUsages.AddRange(
            new ServiceUsage { StayId = stay1.Id, ServiceItemId = buffet.Id, ServiceName = buffet.Name, Unit = buffet.Unit, Quantity = 2, UnitPrice = buffet.UnitPrice, TotalPrice = buffet.UnitPrice * 2, UsedAt = DateTime.UtcNow.AddHours(-6), Status = "Completed", Note = "Buffet sáng ngày đầu tiên" },
            new ServiceUsage { StayId = stay1.Id, ServiceItemId = massage.Id, ServiceName = massage.Name, Unit = massage.Unit, Quantity = 1, UnitPrice = massage.UnitPrice, TotalPrice = massage.UnitPrice, UsedAt = DateTime.UtcNow.AddHours(-2), Status = "Pending", Note = "Đặt lịch lúc 19:00 tại Spa tầng 2" },
            new ServiceUsage { StayId = stay2.Id, ServiceItemId = airport.Id, ServiceName = airport.Name, Unit = airport.Unit, Quantity = 1, UnitPrice = airport.UnitPrice, TotalPrice = airport.UnitPrice, UsedAt = DateTime.UtcNow.AddHours(-5), Status = "Completed", Note = "Đưa ra sân bay Tân Sơn Nhất" });
        db.SaveChanges();
    }

    public List<ServiceCategory> GetCategories()
    {
        using var db = _dbFactory.CreateDbContext();
        return db.ServiceCategories.AsNoTracking().Include(c => c.Services).OrderBy(c => c.Name)
            .ToList().Select(c => new ServiceCategory
            {
                Id = c.Id, Name = c.Name, Description = c.Description, IsActive = c.IsActive,
                Services = c.Services.Select(CloneService).ToList()
            }).ToList();
    }

    public ServiceCategory? SaveCategory(ServiceCategory input, out string? error)
    {
        error = null;
        var name = input.Name?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(name)) { error = "Tên loại dịch vụ không được để trống."; return null; }
        using var db = _dbFactory.CreateDbContext();
        if (db.ServiceCategories.Any(c => c.Id != input.Id && c.Name.ToLower() == name.ToLower()))
        { error = "Tên loại dịch vụ đã tồn tại."; return null; }
        var category = input.Id > 0 ? db.ServiceCategories.FirstOrDefault(c => c.Id == input.Id) : null;
        if (category == null)
        {
            category = new ServiceCategory();
            db.ServiceCategories.Add(category);
        }
        category.Name = name;
        category.Description = input.Description?.Trim();
        category.IsActive = input.IsActive;
        db.SaveChanges();
        return new ServiceCategory { Id = category.Id, Name = category.Name, Description = category.Description, IsActive = category.IsActive };
    }

    public bool DeleteCategory(int id, out string? error)
    {
        error = null;
        using var db = _dbFactory.CreateDbContext();
        var category = db.ServiceCategories.FirstOrDefault(c => c.Id == id);
        if (category == null) { error = "Không tìm thấy loại dịch vụ."; return false; }
        if (db.ServiceItems.Any(s => s.CategoryId == id)) { error = "Không thể xóa loại đang chứa dịch vụ. Vui lòng xóa hoặc chuyển dịch vụ trước."; return false; }
        db.ServiceCategories.Remove(category);
        db.SaveChanges();
        return true;
    }

    public bool SetCategoryActive(int id, bool isActive, out string? error)
    {
        error = null;
        using var db = _dbFactory.CreateDbContext();
        var category = db.ServiceCategories.FirstOrDefault(item => item.Id == id);
        if (category == null) { error = "Không tìm thấy loại dịch vụ."; return false; }
        category.IsActive = isActive;
        db.SaveChanges();
        return true;
    }

    public List<ServiceItem> GetServices(int? categoryId = null, bool activeOnly = false)
    {
        using var db = _dbFactory.CreateDbContext();
        var query = db.ServiceItems.AsNoTracking().Include(s => s.Category).AsQueryable();
        if (categoryId is > 0) query = query.Where(s => s.CategoryId == categoryId.Value);
        if (activeOnly) query = query.Where(s => s.IsActive && s.Category!.IsActive);
        return query.OrderBy(s => s.CategoryId).ThenBy(s => s.Name).ToList().Select(s =>
        {
            var item = CloneService(s);
            if (s.Category != null) item.Category = new ServiceCategory { Id = s.Category.Id, Name = s.Category.Name, Description = s.Category.Description, IsActive = s.Category.IsActive };
            return item;
        }).ToList();
    }

    public ServiceItem? SaveService(ServiceItem input, out string? error)
    {
        error = null;
        var name = input.Name?.Trim() ?? "";
        var unit = input.Unit?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(name)) { error = "Tên dịch vụ không được để trống."; return null; }
        if (string.IsNullOrWhiteSpace(unit)) { error = "Đơn vị tính không được để trống."; return null; }
        if (input.UnitPrice < 0) { error = "Đơn giá dịch vụ phải lớn hơn hoặc bằng 0."; return null; }
        using var db = _dbFactory.CreateDbContext();
        if (!db.ServiceCategories.Any(c => c.Id == input.CategoryId)) { error = "Loại dịch vụ không hợp lệ."; return null; }
        if (db.ServiceItems.Any(s => s.Id != input.Id && s.CategoryId == input.CategoryId && s.Name.ToLower() == name.ToLower()))
        { error = "Dịch vụ này đã tồn tại trong cùng loại dịch vụ."; return null; }
        var service = input.Id > 0 ? db.ServiceItems.FirstOrDefault(s => s.Id == input.Id) : null;
        if (service == null)
        {
            service = new ServiceItem();
            db.ServiceItems.Add(service);
        }
        service.CategoryId = input.CategoryId;
        service.Name = name;
        service.UnitPrice = input.UnitPrice;
        service.Unit = unit;
        service.Description = input.Description?.Trim();
        service.IsActive = input.IsActive;
        db.SaveChanges();
        return CloneService(service);
    }

    public bool DeleteService(int id, out string? error)
    {
        error = null;
        using var db = _dbFactory.CreateDbContext();
        var service = db.ServiceItems.FirstOrDefault(s => s.Id == id);
        if (service == null) { error = "Không tìm thấy dịch vụ."; return false; }
        if (db.ServiceUsages.Any(u => u.ServiceItemId == id)) { error = "Không thể xóa dịch vụ đã có lịch sử sử dụng. Hãy chuyển sang trạng thái ngừng cung cấp."; return false; }
        db.ServiceItems.Remove(service);
        db.SaveChanges();
        return true;
    }

    public bool SetServiceActive(int id, bool isActive, out string? error)
    {
        error = null;
        using var db = _dbFactory.CreateDbContext();
        var service = db.ServiceItems.FirstOrDefault(item => item.Id == id);
        if (service == null) { error = "Không tìm thấy dịch vụ."; return false; }
        service.IsActive = isActive;
        db.SaveChanges();
        return true;
    }

    public List<Stay> GetStays(string? status = null)
    {
        using var db = _dbFactory.CreateDbContext();
        var query = StayQuery(db);
        if (!string.IsNullOrWhiteSpace(status) && !status.Equals("ALL", StringComparison.OrdinalIgnoreCase))
            query = query.Where(s => s.Status == status);
        return query.OrderByDescending(s => s.Status == "CheckedIn").ThenByDescending(s => s.ActualCheckIn).ToList().Select(CloneStay).ToList();
    }

    public Stay? GetStayById(int id)
    {
        using var db = _dbFactory.CreateDbContext();
        var stay = StayQuery(db).FirstOrDefault(s => s.Id == id);
        return stay == null ? null : CloneStay(stay);
    }

    public List<Stay> FindStays(string? keyword)
    {
        var q = keyword?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(q)) return new();
        using var db = _dbFactory.CreateDbContext();
        return StayQuery(db).AsEnumerable().Where(s => s.StayCode.Equals(q, StringComparison.OrdinalIgnoreCase) ||
                (!string.IsNullOrWhiteSpace(s.BookingCode) && s.BookingCode.Equals(q, StringComparison.OrdinalIgnoreCase)) ||
                s.PrimaryGuestPhone.Equals(q, StringComparison.OrdinalIgnoreCase) || s.RoomNumber.ToString() == q)
            .OrderByDescending(s => s.Status == "CheckedIn").ThenByDescending(s => s.ActualCheckIn).Select(CloneStay).ToList();
    }

    public HashSet<int> GetOccupiedRoomNumbers()
    {
        using var db = _dbFactory.CreateDbContext();
        return db.Stays.AsNoTracking().Where(s => s.Status == "CheckedIn").Select(s => s.RoomNumber).ToHashSet();
    }

    public HashSet<int> GetCleaningRoomNumbers()
    {
        var now = DateTime.UtcNow;
        using var db = _dbFactory.CreateDbContext();
        return db.Stays.AsNoTracking()
            .Where(stay => stay.RoomNumber != 0 && stay.CleaningUntil > now)
            .Select(stay => stay.RoomNumber)
            .ToHashSet();
    }

    public HashSet<int> GetRoomNumbersUnderMaintenance()
    {
        var roomNumbers = _bookingStore.GetRoomNumbersUnderMaintenance();
        roomNumbers.UnionWith(_roomMaintenanceStore.GetRoomNumbers());
        using var db = _dbFactory.CreateDbContext();
        var persistedRoomNumbers = db.RoomMaintenances.AsNoTracking()
            .Where(maintenance => maintenance.Status == "Open")
            .Select(maintenance => maintenance.Room!.RoomNumber)
            .ToList();
        foreach (var roomNumber in persistedRoomNumbers)
        {
            if (int.TryParse(roomNumber, out var parsedRoomNumber))
                roomNumbers.Add(parsedRoomNumber);
        }
        return roomNumbers;
    }

    public List<PendingBookingCheckIn> GetPendingCheckInBookings()
    {
        // Keep every non-cancelled reservation visible to the stay team. Previously this
        // only returned confirmed bookings arriving today, making pending/future bookings
        // look as if they had disappeared from the booking-to-stay flow.
        var bookings = _bookingStore.Bookings
            .Where(b => b.Status != "Cancelled")
            .OrderBy(b => b.CheckIn)
            .ToList();
        using var db = _dbFactory.CreateDbContext();
        var checkedInRooms = db.Stays.AsNoTracking().Where(s => s.BookingId.HasValue)
            .Select(s => new { BookingId = s.BookingId!.Value, s.RoomNumber }).ToList()
            .GroupBy(x => x.BookingId).ToDictionary(g => g.Key, g => g.Select(x => x.RoomNumber).ToHashSet());
        var occupiedRooms = db.Stays.AsNoTracking().Where(s => s.Status == "CheckedIn")
            .Select(s => s.RoomNumber).ToHashSet();
        var cleaningRooms = db.Stays.AsNoTracking()
            .Where(s => s.RoomNumber != 0 && s.CleaningUntil > DateTime.UtcNow)
            .Select(s => s.RoomNumber).ToHashSet();
        var roomsUnderMaintenance = GetRoomNumbersUnderMaintenance();
        return bookings.Select(booking =>
        {
            var checkedIn = checkedInRooms.GetValueOrDefault(booking.Id) ?? new HashSet<int>();
            var remaining = booking.Details.Where(d => !checkedIn.Contains(d.RoomNumber)).ToList();
            return remaining.Count == 0 ? null : new PendingBookingCheckIn(booking, remaining, occupiedRooms, roomsUnderMaintenance, cleaningRooms);
        }).Where(x => x != null).Cast<PendingBookingCheckIn>().ToList();
    }

    public List<Stay> CheckInFromBooking(int bookingId, int? roomNumber, string? primaryIdentityNumber, string? note, out string? error)
    {
        error = null;
        var booking = _bookingStore.GetBooking(bookingId);
        if (booking == null) { error = "Không tìm thấy đơn đặt phòng."; return new(); }
        if (booking.Status != "Confirmed") { error = "Chỉ có thể nhận phòng cho đơn đặt phòng đã xác nhận."; return new(); }
        if (booking.CheckIn.Date > DateTime.Today || booking.CheckOut.Date <= DateTime.Today)
        { error = "Chỉ nhận phòng trong khoảng ngày lưu trú của đơn đặt phòng."; return new(); }
        var targets = roomNumber.HasValue ? booking.Details.Where(d => d.RoomNumber == roomNumber.Value).ToList() : booking.Details.ToList();
        var roomsUnderMaintenance = GetRoomNumbersUnderMaintenance();
        if (targets.Any(detail => roomsUnderMaintenance.Contains(detail.RoomNumber)))
        { error = "Phòng đang bảo trì, không thể nhận khách vào lưu trú."; return new(); }
        if (targets.Count == 0) { error = "Không tìm thấy phòng phù hợp trong đơn đặt phòng."; return new(); }

        using var db = _dbFactory.CreateDbContext();
        using var transaction = db.Database.BeginTransaction(System.Data.IsolationLevel.Serializable);
        var cleaningRoomNumbers = db.Stays.Where(stay => stay.RoomNumber != 0 && stay.CleaningUntil > DateTime.UtcNow)
            .Select(stay => stay.RoomNumber).ToHashSet();
        if (targets.Any(detail => cleaningRoomNumbers.Contains(detail.RoomNumber)))
        { error = "Phòng đang được dọn dẹp sau lượt lưu trú trước, vui lòng chờ hoàn tất trước khi nhận khách."; return new(); }
        var alreadyCheckedIn = db.Stays.Where(s => s.BookingId == booking.Id).Select(s => s.RoomNumber).ToHashSet();
        targets = targets.Where(d => !alreadyCheckedIn.Contains(d.RoomNumber)).ToList();
        if (targets.Count == 0) { error = "Các phòng thuộc đơn này đã được nhận phòng trước đó."; return new(); }
        var occupied = db.Stays.Where(s => s.Status == "CheckedIn").Select(s => s.RoomNumber).ToHashSet();
        var busy = targets.Where(d => occupied.Contains(d.RoomNumber)).Select(d => d.RoomNumber).ToList();
        if (busy.Count > 0) { error = $"Phòng {string.Join(", ", busy)} hiện đang có khách lưu trú."; return new(); }

        var customer = _bookingStore.GetCustomer(booking.CustomerId);
        var idNumber = primaryIdentityNumber?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(idNumber))
        { error = "Vui lòng nhập CCCD hoặc hộ chiếu của khách đại diện khi nhận phòng."; return new(); }
        var bookingIdentity = customer?.IdentityNumber;
        if (HasIdentityNumber(bookingIdentity)
            && !string.Equals(bookingIdentity!.Trim(), idNumber, StringComparison.OrdinalIgnoreCase))
        { error = "CCCD/hộ chiếu không khớp với thông tin khách trong đơn đặt phòng."; return new(); }
        var createdIds = new List<int>();
        foreach (var detail in targets)
        {
            var stay = new Stay
            {
                StayCode = CreateStayCode(), BookingId = booking.Id, BookingCode = booking.BookingCode,
                CustomerId = booking.CustomerId, PrimaryGuestName = booking.Customer.FullName,
                PrimaryGuestPhone = booking.Customer.Phone, PrimaryGuestEmail = booking.Customer.Email,
                RoomNumber = detail.RoomNumber, RoomType = detail.RoomType, PricePerNight = detail.PricePerNight,
                ActualCheckIn = DateTime.UtcNow,
                ExpectedCheckOut = booking.CheckOut.Date > DateTime.Today ? booking.CheckOut.Date : DateTime.Today.AddDays(1),
                Status = "CheckedIn", Note = string.IsNullOrWhiteSpace(note) ? booking.Note : note.Trim()
            };
            db.Stays.Add(stay);
            db.SaveChanges();
            db.StayGuests.Add(new StayGuest
            {
                StayId = stay.Id, FullName = stay.PrimaryGuestName, IdentityNumber = idNumber,
                Phone = stay.PrimaryGuestPhone, Relationship = "Chủ phòng", IsPrimaryGuest = true
            });
            createdIds.Add(stay.Id);
        }
        db.SaveChanges();
        transaction.Commit();
        return StayQuery(db).Where(s => createdIds.Contains(s.Id)).ToList().Select(CloneStay).ToList();
    }

    public Stay? CheckInWalkIn(string fullName, string phone, string? email, string identityNumber,
        int roomNumber, DateTime expectedCheckOut, string? note, out string? error)
    {
        error = null;
        if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(phone)) { error = "Vui lòng nhập họ tên và số điện thoại khách hàng."; return null; }
        if (string.IsNullOrWhiteSpace(identityNumber)) { error = "Vui lòng nhập CCCD/CMND hoặc hộ chiếu khi nhận phòng."; return null; }
        if (expectedCheckOut.Date <= DateTime.Today) { error = "Ngày trả phòng dự kiến phải sau hôm nay."; return null; }
        var room = HotelRoomCatalog.GetIndividualHotelRooms().FirstOrDefault(r => int.TryParse(r.RoomNumber, out var n) && n == roomNumber);
        if (GetRoomNumbersUnderMaintenance().Contains(roomNumber))
        { error = $"Phòng {roomNumber} đang bảo trì, vui lòng chọn phòng khác."; return null; }
        if (room == null) { error = "Số phòng không tồn tại trong hệ thống."; return null; }

        using var db = _dbFactory.CreateDbContext();
        using var transaction = db.Database.BeginTransaction(System.Data.IsolationLevel.Serializable);
        if (db.Stays.Any(stay => stay.RoomNumber == roomNumber && stay.CleaningUntil > DateTime.UtcNow))
        { error = $"Phòng {roomNumber} đang được dọn dẹp sau lượt lưu trú trước."; return null; }
        if (db.Stays.Any(s => s.Status == "CheckedIn" && s.RoomNumber == roomNumber))
        { error = $"Phòng {roomNumber} hiện đang có khách lưu trú."; return null; }
        if (db.BookingDetails.Any(detail => detail.RoomNumber == roomNumber &&
            db.Bookings.Any(booking => booking.Id == detail.BookingId && booking.Status != "Cancelled" &&
                booking.CheckIn < expectedCheckOut.Date && DateTime.Today < booking.CheckOut)))
        { error = $"Phòng {roomNumber} đã được đặt trong khoảng ngày lưu trú."; return null; }

        var customer = _bookingStore.FindCustomer(phone.Trim(), email?.Trim()) ?? _bookingStore.SaveCustomer(new Customer
        {
            FullName = fullName.Trim(), Phone = phone.Trim(), Email = email?.Trim(), IdentityNumber = identityNumber.Trim()
        });
        var stay = new Stay
        {
            StayCode = CreateStayCode(), CustomerId = customer?.Id,
            PrimaryGuestName = fullName.Trim(), PrimaryGuestPhone = phone.Trim(), PrimaryGuestEmail = email?.Trim(),
            RoomNumber = roomNumber, RoomType = room.Code, PricePerNight = room.PricePerNight,
            ActualCheckIn = DateTime.UtcNow, ExpectedCheckOut = expectedCheckOut.Date,
            Status = "CheckedIn", Note = note?.Trim()
        };
        db.Stays.Add(stay);
        db.SaveChanges();
        db.StayGuests.Add(new StayGuest
        {
            StayId = stay.Id, FullName = stay.PrimaryGuestName, IdentityNumber = identityNumber.Trim(),
            Phone = stay.PrimaryGuestPhone, Relationship = "Chủ phòng", IsPrimaryGuest = true
        });
        db.SaveChanges();
        transaction.Commit();
        return GetStayById(stay.Id);
    }

    public bool CheckOut(int stayId, string? identityNumber, out string? error, out string? warning)
    {
        error = null;
        warning = null;
        using var db = _dbFactory.CreateDbContext();
        var stay = db.Stays.FirstOrDefault(s => s.Id == stayId);
        if (stay == null) { error = "Không tìm thấy kỳ lưu trú."; return false; }
        if (stay.Status == "CheckedOut") { error = "Kỳ lưu trú này đã trả phòng trước đó."; return false; }
        var enteredIdentity = identityNumber?.Trim();
        if (string.IsNullOrWhiteSpace(enteredIdentity))
        { error = "Vui lòng nhập CCCD hoặc hộ chiếu của khách đại diện để xác nhận trả phòng."; return false; }
        var primaryGuest = db.StayGuests.FirstOrDefault(guest => guest.StayId == stayId && guest.IsPrimaryGuest);
        if (primaryGuest == null || !HasIdentityNumber(primaryGuest.IdentityNumber))
        { error = "Kỳ lưu trú chưa có CCCD/hộ chiếu hợp lệ của khách đại diện. Vui lòng cập nhật hồ sơ khách trước khi trả phòng."; return false; }
        var bookingIdentity = stay.BookingId.HasValue
            ? db.Bookings.Where(booking => booking.Id == stay.BookingId.Value)
                .Select(booking => booking.Customer.IdentityNumber).FirstOrDefault()
            : null;
        var expectedIdentity = HasIdentityNumber(bookingIdentity) ? bookingIdentity!.Trim() : primaryGuest.IdentityNumber.Trim();
        if (!string.Equals(primaryGuest.IdentityNumber.Trim(), expectedIdentity, StringComparison.OrdinalIgnoreCase))
        { error = "CCCD/hộ chiếu đã lưu tại kỳ lưu trú không khớp với thông tin khách trong đơn đặt phòng. Vui lòng kiểm tra hồ sơ trước khi trả phòng."; return false; }
        if (!string.Equals(enteredIdentity, expectedIdentity, StringComparison.OrdinalIgnoreCase))
        { error = "CCCD/hộ chiếu không khớp với thông tin khách đại diện đã đăng ký cho kỳ lưu trú."; return false; }
        var guestCount = db.StayGuests.Count(guest => guest.StayId == stayId);
        var cleaningMinutes = Math.Clamp(15 + 10 * (Math.Max(1, guestCount) - 1), 15, 60);
        stay.Status = "CheckedOut";
        stay.ActualCheckOut = DateTime.UtcNow;
        stay.CleaningUntil = stay.ActualCheckOut.Value.AddMinutes(cleaningMinutes);
        db.SaveChanges();
        var checkoutDate = stay.ActualCheckOut.Value.ToLocalTime().Date;
        var hasConsecutiveBooking = db.BookingDetails.Any(detail => detail.RoomNumber == stay.RoomNumber
            && db.Bookings.Any(booking => booking.Id == detail.BookingId && booking.Status != "Cancelled"
                && booking.CheckIn == checkoutDate));
        if (hasConsecutiveBooking)
            warning = $"Phòng {stay.RoomNumber} có lượt đặt nối tiếp trong hôm nay. Dự kiến dọn xong lúc {stay.CleaningUntil.Value.ToLocalTime():HH:mm}; vui lòng báo khách nhận phòng sau khi buồng phòng xác nhận.";
        return true;
    }

    public List<StayGuest> GetGuests(int stayId)
    {
        using var db = _dbFactory.CreateDbContext();
        return db.StayGuests.AsNoTracking().Where(g => g.StayId == stayId)
            .OrderByDescending(g => g.IsPrimaryGuest).ThenBy(g => g.CreatedAt).ToList().Select(CloneGuest).ToList();
    }

    public StayGuest? SaveGuest(int stayId, StayGuest input, out string? error)
    {
        error = null;
        using var db = _dbFactory.CreateDbContext();
        var stay = db.Stays.FirstOrDefault(s => s.Id == stayId);
        if (stay == null) { error = "Không tìm thấy kỳ lưu trú."; return null; }
        if (stay.Status != "CheckedIn") { error = "Không thể chỉnh sửa khách lưu trú cho kỳ đã trả phòng."; return null; }
        var fullName = input.FullName?.Trim() ?? "";
        var identity = input.IdentityNumber?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(identity)) { error = "Vui lòng nhập họ tên và CCCD/Hộ chiếu."; return null; }
        if (!identity.Equals("Chờ bổ sung", StringComparison.OrdinalIgnoreCase) &&
            db.StayGuests.Any(g => g.StayId == stayId && g.Id != input.Id && g.IdentityNumber == identity))
        { error = "Số CCCD/Hộ chiếu này đã được khai báo trong cùng phòng lưu trú."; return null; }
        var guest = input.Id > 0 ? db.StayGuests.FirstOrDefault(g => g.Id == input.Id && g.StayId == stayId) : null;
        if (guest == null)
        {
            guest = new StayGuest { StayId = stayId, IsPrimaryGuest = false, CreatedAt = DateTime.UtcNow };
            db.StayGuests.Add(guest);
        }
        guest.FullName = fullName;
        guest.IdentityNumber = identity;
        guest.Phone = input.Phone?.Trim();
        guest.DateOfBirth = input.DateOfBirth;
        guest.Relationship = string.IsNullOrWhiteSpace(input.Relationship) ? guest.Relationship ?? "Khách đi cùng" : input.Relationship.Trim();
        guest.Note = input.Note?.Trim();
        db.SaveChanges();
        return CloneGuest(guest);
    }

    public bool DeleteGuest(int stayId, int guestId, out string? error)
    {
        error = null;
        using var db = _dbFactory.CreateDbContext();
        var stay = db.Stays.FirstOrDefault(s => s.Id == stayId);
        if (stay == null) { error = "Không tìm thấy kỳ lưu trú."; return false; }
        if (stay.Status != "CheckedIn") { error = "Không thể xóa khách của kỳ lưu trú đã trả phòng."; return false; }
        var guest = db.StayGuests.FirstOrDefault(g => g.Id == guestId && g.StayId == stayId);
        if (guest == null) { error = "Không tìm thấy thông tin khách lưu trú."; return false; }
        if (guest.IsPrimaryGuest) { error = "Không thể xóa khách đại diện chính."; return false; }
        db.StayGuests.Remove(guest);
        db.SaveChanges();
        return true;
    }

    public List<ServiceUsage> GetUsages(int? stayId = null)
    {
        using var db = _dbFactory.CreateDbContext();
        var query = db.ServiceUsages.AsNoTracking().AsQueryable();
        if (stayId is > 0) query = query.Where(u => u.StayId == stayId.Value);
        return query.OrderByDescending(u => u.UsedAt).ToList().Select(CloneUsage).ToList();
    }

    public ServiceUsage? AddUsage(int stayId, int serviceItemId, int quantity, string? note, string status, out string? error)
    {
        error = null;
        using var db = _dbFactory.CreateDbContext();
        var stay = db.Stays.FirstOrDefault(s => s.Id == stayId);
        if (stay == null) { error = "Không tìm thấy kỳ lưu trú."; return null; }
        if (stay.Status != "CheckedIn") { error = "Chỉ ghi nhận dịch vụ cho phòng đang lưu trú."; return null; }
        var service = db.ServiceItems.FirstOrDefault(s => s.Id == serviceItemId);
        if (service == null || !service.IsActive) { error = "Dịch vụ không tồn tại hoặc đã ngừng cung cấp."; return null; }
        if (quantity is < 1 or > 100) { error = "Số lượng phải từ 1 đến 100."; return null; }
        var usage = new ServiceUsage
        {
            StayId = stayId, ServiceItemId = service.Id, ServiceName = service.Name, Unit = service.Unit,
            Quantity = quantity, UnitPrice = service.UnitPrice, TotalPrice = service.UnitPrice * quantity,
            UsedAt = DateTime.UtcNow, Status = status is "Pending" or "Completed" or "Cancelled" ? status : "Completed",
            Note = note?.Trim()
        };
        db.ServiceUsages.Add(usage);
        db.SaveChanges();
        return CloneUsage(usage);
    }

    public bool UpdateUsageStatus(int usageId, string status, out string? error)
    {
        error = null;
        if (status is not ("Pending" or "Completed" or "Cancelled")) { error = "Trạng thái sử dụng dịch vụ không hợp lệ."; return false; }
        using var db = _dbFactory.CreateDbContext();
        var usage = db.ServiceUsages.FirstOrDefault(u => u.Id == usageId);
        if (usage == null) { error = "Không tìm thấy lượt sử dụng dịch vụ."; return false; }
        usage.Status = status;
        db.SaveChanges();
        return true;
    }

    private static IQueryable<Stay> StayQuery(HotelDbContext db) => db.Stays.AsNoTracking()
        .AsSplitQuery().Include(s => s.Guests).Include(s => s.ServiceUsages);

    private static string CreateStayCode() => $"ST{DateTime.UtcNow:yyMMdd}{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";

    private static bool HasIdentityNumber(string? identityNumber) =>
        !string.IsNullOrWhiteSpace(identityNumber)
        && !identityNumber.Equals("Chờ bổ sung", StringComparison.OrdinalIgnoreCase);

    private static Stay CloneStay(Stay s) => new()
    {
        Id = s.Id, StayCode = s.StayCode, BookingId = s.BookingId, BookingCode = s.BookingCode,
        CustomerId = s.CustomerId, PrimaryGuestName = s.PrimaryGuestName, PrimaryGuestPhone = s.PrimaryGuestPhone,
        PrimaryGuestEmail = s.PrimaryGuestEmail, RoomNumber = s.RoomNumber, RoomType = s.RoomType,
        PricePerNight = s.PricePerNight, ActualCheckIn = s.ActualCheckIn, ExpectedCheckOut = s.ExpectedCheckOut,
        ActualCheckOut = s.ActualCheckOut, Status = s.Status, Note = s.Note,
        CleaningUntil = s.CleaningUntil,
        Guests = s.Guests.OrderByDescending(g => g.IsPrimaryGuest).ThenBy(g => g.CreatedAt).Select(CloneGuest).ToList(),
        ServiceUsages = s.ServiceUsages.OrderByDescending(u => u.UsedAt).Select(CloneUsage).ToList()
    };

    private static StayGuest CloneGuest(StayGuest g) => new()
    {
        Id = g.Id, StayId = g.StayId, FullName = g.FullName, IdentityNumber = g.IdentityNumber,
        Phone = g.Phone, DateOfBirth = g.DateOfBirth, Relationship = g.Relationship,
        IsPrimaryGuest = g.IsPrimaryGuest, Note = g.Note, CreatedAt = g.CreatedAt
    };

    private static ServiceItem CloneService(ServiceItem s) => new()
    {
        Id = s.Id, CategoryId = s.CategoryId, Name = s.Name, UnitPrice = s.UnitPrice,
        Unit = s.Unit, Description = s.Description, IsActive = s.IsActive
    };

    private static ServiceUsage CloneUsage(ServiceUsage u) => new()
    {
        Id = u.Id, StayId = u.StayId, ServiceItemId = u.ServiceItemId, ServiceName = u.ServiceName,
        Unit = u.Unit, Quantity = u.Quantity, UnitPrice = u.UnitPrice, TotalPrice = u.TotalPrice,
        UsedAt = u.UsedAt, Status = u.Status, Note = u.Note
    };
}

public record PendingBookingCheckIn(Booking Booking, List<BookingDetail> RemainingRooms,
    HashSet<int> OccupiedRoomNumbers, HashSet<int> MaintenanceRoomNumbers, HashSet<int> CleaningRoomNumbers)
{
    public bool IsRoomOccupied(int roomNumber) => OccupiedRoomNumbers.Contains(roomNumber);
    public bool IsRoomUnderMaintenance(int roomNumber) => MaintenanceRoomNumbers.Contains(roomNumber);
    public bool IsRoomCleaning(int roomNumber) => CleaningRoomNumbers.Contains(roomNumber);
    public bool HasUnavailableRooms => RemainingRooms.Any(room => IsRoomOccupied(room.RoomNumber) ||
        IsRoomUnderMaintenance(room.RoomNumber) || IsRoomCleaning(room.RoomNumber));
    public bool CanCheckIn => Booking.Status == "Confirmed" &&
        Booking.CheckIn.Date <= DateTime.Today && Booking.CheckOut.Date > DateTime.Today && !HasUnavailableRooms;
    public string WorkflowStatus => Booking.Status switch
    {
        "Pending" => "Chờ xác nhận đặt phòng",
        "Confirmed" when Booking.CheckIn.Date > DateTime.Today => "Đã xác nhận · Chưa đến ngày nhận",
        "Confirmed" when Booking.CheckOut.Date <= DateTime.Today => "Đã quá ngày lưu trú",
        "Confirmed" when HasUnavailableRooms => "Chờ phòng trống / hoàn tất dọn phòng",
        "Confirmed" => "Sẵn sàng nhận phòng",
        _ => Booking.Status
    };
}
