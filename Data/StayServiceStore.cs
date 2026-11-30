using HotelManagement.Models;
using HotelManagement.Pages.User;

namespace HotelManagement.Data;

/// <summary>
/// Process-local store for Stays, StayGuests, ServiceCategories, ServiceItems, and ServiceUsages,
/// synchronized with BookingStore and the hotel's 60-room inventory.
/// </summary>
public class StayServiceStore
{
    private readonly object _sync = new();
    private readonly BookingStore _bookingStore;

    private readonly List<ServiceCategory> _categories = new();
    private readonly List<ServiceItem> _services = new();
    private readonly List<Stay> _stays = new();
    private readonly List<StayGuest> _guests = new();
    private readonly List<ServiceUsage> _usages = new();

    private int _nextCategoryId = 1;
    private int _nextServiceId = 1;
    private int _nextStayId = 1;
    private int _nextGuestId = 1;
    private int _nextUsageId = 1;

    public StayServiceStore(BookingStore bookingStore)
    {
        _bookingStore = bookingStore;
        SeedInitialData();
    }

    private void SeedInitialData()
    {
        var food = new ServiceCategory { Id = _nextCategoryId++, Name = "Ẩm thực & Minibar", Description = "Buffet sáng, nhà hàng hải sản, phục vụ tại phòng và minibar.", IsActive = true };
        var spa = new ServiceCategory { Id = _nextCategoryId++, Name = "Spa & Thư giãn", Description = "Liệu trình massage, xông hơi thảo dược và chăm sóc sức khỏe.", IsActive = true };
        var laundry = new ServiceCategory { Id = _nextCategoryId++, Name = "Giặt ủi & Buồng phòng", Description = "Giặt ủi nhanh, giặt hấp cao cấp và tiện ích bổ sung tại phòng.", IsActive = true };
        var transport = new ServiceCategory { Id = _nextCategoryId++, Name = "Đưa đón & Du lịch", Description = "Xe riêng đưa đón sân bay, thuê xe tham quan thành phố.", IsActive = true };
        _categories.AddRange([food, spa, laundry, transport]);

        _services.AddRange([
            new ServiceItem { Id = _nextServiceId++, CategoryId = food.Id, Name = "Buffet sáng quốc tế", UnitPrice = 250000m, Unit = "Khách", Description = "Phục vụ từ 06:30 – 10:00 tại nhà hàng tầng 2.", IsActive = true },
            new ServiceItem { Id = _nextServiceId++, CategoryId = food.Id, Name = "Set bữa tối hải sản ven biển", UnitPrice = 650000m, Unit = "Phần", Description = "Thực đơn 5 món hải sản tươi sống kèm nước uống.", IsActive = true },
            new ServiceItem { Id = _nextServiceId++, CategoryId = food.Id, Name = "Phục vụ bữa ăn tại phòng (Room Service)", UnitPrice = 180000m, Unit = "Lượt", Description = "Giao đồ ăn tận phòng 24/7.", IsActive = true },
            new ServiceItem { Id = _nextServiceId++, CategoryId = food.Id, Name = "Combo Minibar tiêu chuẩn", UnitPrice = 150000m, Unit = "Set", Description = "Nước ngọt, bia thủ công và đồ ăn nhẹ trong phòng.", IsActive = true },
            new ServiceItem { Id = _nextServiceId++, CategoryId = spa.Id, Name = "Massage đá nóng toàn thân (60 phút)", UnitPrice = 550000m, Unit = "Lượt", Description = "Thư giãn cơ bắp với tinh dầu thiên nhiên.", IsActive = true },
            new ServiceItem { Id = _nextServiceId++, CategoryId = spa.Id, Name = "Xông hơi thảo dược & Jacuzzi", UnitPrice = 300000m, Unit = "Lượt", Description = "Không gian xông hơi riêng tư chuẩn resort.", IsActive = true },
            new ServiceItem { Id = _nextServiceId++, CategoryId = laundry.Id, Name = "Giặt ủi thường", UnitPrice = 80000m, Unit = "Kg", Description = "Trả đồ trong vòng 12 giờ.", IsActive = true },
            new ServiceItem { Id = _nextServiceId++, CategoryId = laundry.Id, Name = "Giặt hấp cao cấp (Vest / Đầm)", UnitPrice = 150000m, Unit = "Bộ", Description = "Chăm sóc trang phục cao cấp không nhăn.", IsActive = true },
            new ServiceItem { Id = _nextServiceId++, CategoryId = laundry.Id, Name = "Giường phụ (Extra Bed)", UnitPrice = 350000m, Unit = "Đêm", Description = "Bổ sung giường đơn kèm đầy đủ chăn ga.", IsActive = true },
            new ServiceItem { Id = _nextServiceId++, CategoryId = transport.Id, Name = "Xe riêng đưa đón sân bay", UnitPrice = 450000m, Unit = "Chuyến", Description = "Xe 4-7 chỗ đón tiễn đúng giờ.", IsActive = true },
            new ServiceItem { Id = _nextServiceId++, CategoryId = transport.Id, Name = "Thuê xe máy tham quan", UnitPrice = 180000m, Unit = "Ngày", Description = "Kèm 2 mũ bảo hiểm và áo mưa.", IsActive = true }
        ]);

        // Seed 2 realistic stays mapped to valid rooms from RoomsModel
        var allRooms = RoomsModel.GetIndividualHotelRooms();
        var room1 = allRooms.FirstOrDefault(r => r.RoomNumber == "301") ?? allRooms[0];
        var room2 = allRooms.FirstOrDefault(r => r.RoomNumber == "501") ?? allRooms[Math.Min(1, allRooms.Count - 1)];

        var stay1 = new Stay
        {
            Id = _nextStayId++,
            StayCode = $"ST{DateTime.UtcNow:yyMMdd}0001",
            PrimaryGuestName = "Nguyễn Minh Anh",
            PrimaryGuestPhone = "0909123456",
            PrimaryGuestEmail = "minhanh.nguyen@email.vn",
            RoomNumber = int.Parse(room1.RoomNumber),
            RoomType = room1.Code,
            PricePerNight = room1.PricePerNight,
            ActualCheckIn = DateTime.UtcNow.AddHours(-18),
            ExpectedCheckOut = DateTime.Today.AddDays(2),
            Status = "CheckedIn",
            Note = "Khách nhận phòng sớm, yêu cầu gối mềm."
        };
        _stays.Add(stay1);

        _guests.AddRange([
            new StayGuest
            {
                Id = _nextGuestId++,
                StayId = stay1.Id,
                FullName = "Nguyễn Minh Anh",
                IdentityNumber = "079201001234",
                Phone = "0909123456",
                DateOfBirth = new DateTime(1995, 5, 14),
                Relationship = "Chủ phòng",
                IsPrimaryGuest = true,
                CreatedAt = stay1.ActualCheckIn
            },
            new StayGuest
            {
                Id = _nextGuestId++,
                StayId = stay1.Id,
                FullName = "Trần Hoàng Nam",
                IdentityNumber = "079194008765",
                Phone = "0909654321",
                DateOfBirth = new DateTime(1994, 11, 20),
                Relationship = "Vợ/Chồng",
                IsPrimaryGuest = false,
                CreatedAt = stay1.ActualCheckIn.AddMinutes(10)
            }
        ]);

        var buffet = _services[0];
        var massage = _services[4];
        _usages.AddRange([
            new ServiceUsage
            {
                Id = _nextUsageId++,
                StayId = stay1.Id,
                ServiceItemId = buffet.Id,
                ServiceName = buffet.Name,
                Unit = buffet.Unit,
                Quantity = 2,
                UnitPrice = buffet.UnitPrice,
                TotalPrice = buffet.UnitPrice * 2,
                UsedAt = DateTime.UtcNow.AddHours(-6),
                Status = "Completed",
                Note = "Buffet sáng ngày đầu tiên"
            },
            new ServiceUsage
            {
                Id = _nextUsageId++,
                StayId = stay1.Id,
                ServiceItemId = massage.Id,
                ServiceName = massage.Name,
                Unit = massage.Unit,
                Quantity = 1,
                UnitPrice = massage.UnitPrice,
                TotalPrice = massage.UnitPrice,
                UsedAt = DateTime.UtcNow.AddHours(-2),
                Status = "Pending",
                Note = "Đặt lịch lúc 19:00 tại Spa tầng 2"
            }
        ]);

        var stay2 = new Stay
        {
            Id = _nextStayId++,
            StayCode = $"ST{DateTime.UtcNow:yyMMdd}0002",
            PrimaryGuestName = "Lê Quốc Bảo",
            PrimaryGuestPhone = "0912888999",
            PrimaryGuestEmail = "quocbao.le@email.vn",
            RoomNumber = int.Parse(room2.RoomNumber),
            RoomType = room2.Code,
            PricePerNight = room2.PricePerNight,
            ActualCheckIn = DateTime.UtcNow.AddDays(-2),
            ExpectedCheckOut = DateTime.Today,
            ActualCheckOut = DateTime.UtcNow.AddHours(-4),
            Status = "CheckedOut",
            Note = "Đã hoàn tất trả phòng đúng giờ."
        };
        _stays.Add(stay2);

        _guests.Add(new StayGuest
        {
            Id = _nextGuestId++,
            StayId = stay2.Id,
            FullName = "Lê Quốc Bảo",
            IdentityNumber = "001090005678",
            Phone = "0912888999",
            DateOfBirth = new DateTime(1990, 3, 8),
            Relationship = "Chủ phòng",
            IsPrimaryGuest = true,
            CreatedAt = stay2.ActualCheckIn
        });

        var airport = _services[9];
        _usages.Add(new ServiceUsage
        {
            Id = _nextUsageId++,
            StayId = stay2.Id,
            ServiceItemId = airport.Id,
            ServiceName = airport.Name,
            Unit = airport.Unit,
            Quantity = 1,
            UnitPrice = airport.UnitPrice,
            TotalPrice = airport.UnitPrice,
            UsedAt = DateTime.UtcNow.AddHours(-5),
            Status = "Completed",
            Note = "Đưa ra sân bay Tân Sơn Nhất"
        });
    }

    // ==================== SERVICE CATEGORIES ====================

    public List<ServiceCategory> GetCategories()
    {
        lock (_sync)
        {
            return _categories
                .OrderBy(c => c.Name)
                .Select(c => new ServiceCategory
                {
                    Id = c.Id,
                    Name = c.Name,
                    Description = c.Description,
                    IsActive = c.IsActive,
                    Services = _services.Where(s => s.CategoryId == c.Id).Select(CloneService).ToList()
                })
                .ToList();
        }
    }

    public ServiceCategory? SaveCategory(ServiceCategory input, out string? error)
    {
        lock (_sync)
        {
            error = null;
            var name = input.Name?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(name))
            {
                error = "Tên loại dịch vụ không được để trống.";
                return null;
            }

            if (_categories.Any(c => c.Id != input.Id && string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase)))
            {
                error = "Tên loại dịch vụ đã tồn tại.";
                return null;
            }

            var existing = input.Id > 0 ? _categories.FirstOrDefault(c => c.Id == input.Id) : null;
            if (existing == null)
            {
                existing = new ServiceCategory
                {
                    Id = _nextCategoryId++,
                    Name = name,
                    Description = input.Description?.Trim(),
                    IsActive = input.IsActive
                };
                _categories.Add(existing);
            }
            else
            {
                existing.Name = name;
                existing.Description = input.Description?.Trim();
                existing.IsActive = input.IsActive;
            }

            return new ServiceCategory
            {
                Id = existing.Id,
                Name = existing.Name,
                Description = existing.Description,
                IsActive = existing.IsActive
            };
        }
    }

    public bool DeleteCategory(int id, out string? error)
    {
        lock (_sync)
        {
            error = null;
            var existing = _categories.FirstOrDefault(c => c.Id == id);
            if (existing == null)
            {
                error = "Không tìm thấy loại dịch vụ.";
                return false;
            }

            if (_services.Any(s => s.CategoryId == id))
            {
                error = "Không thể xóa loại dịch vụ đang chứa dịch vụ. Vui lòng xóa hoặc chuyển dịch vụ trước.";
                return false;
            }

            _categories.Remove(existing);
            return true;
        }
    }

    // ==================== SERVICE ITEMS ====================

    public List<ServiceItem> GetServices(int? categoryId = null, bool activeOnly = false)
    {
        lock (_sync)
        {
            var catMap = _categories.ToDictionary(c => c.Id);
            var query = _services.AsEnumerable();
            if (categoryId.HasValue && categoryId.Value > 0)
                query = query.Where(s => s.CategoryId == categoryId.Value);
            if (activeOnly)
                query = query.Where(s => s.IsActive && catMap.TryGetValue(s.CategoryId, out var cat) && cat.IsActive);

            return query
                .OrderBy(s => s.CategoryId)
                .ThenBy(s => s.Name)
                .Select(s =>
                {
                    var clone = CloneService(s);
                    if (catMap.TryGetValue(s.CategoryId, out var cat))
                        clone.Category = new ServiceCategory { Id = cat.Id, Name = cat.Name, Description = cat.Description, IsActive = cat.IsActive };
                    return clone;
                })
                .ToList();
        }
    }

    public ServiceItem? SaveService(ServiceItem input, out string? error)
    {
        lock (_sync)
        {
            error = null;
            var name = input.Name?.Trim() ?? "";
            var unit = input.Unit?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(name))
            {
                error = "Tên dịch vụ không được để trống.";
                return null;
            }
            if (string.IsNullOrWhiteSpace(unit))
            {
                error = "Đơn vị tính không được để trống.";
                return null;
            }
            if (input.UnitPrice < 0)
            {
                error = "Đơn giá dịch vụ phải lớn hơn hoặc bằng 0.";
                return null;
            }
            if (!_categories.Any(c => c.Id == input.CategoryId))
            {
                error = "Loại dịch vụ không hợp lệ.";
                return null;
            }
            if (_services.Any(s => s.Id != input.Id && s.CategoryId == input.CategoryId && string.Equals(s.Name, name, StringComparison.OrdinalIgnoreCase)))
            {
                error = "Dịch vụ này đã tồn tại trong cùng loại dịch vụ.";
                return null;
            }

            var existing = input.Id > 0 ? _services.FirstOrDefault(s => s.Id == input.Id) : null;
            if (existing == null)
            {
                existing = new ServiceItem
                {
                    Id = _nextServiceId++,
                    CategoryId = input.CategoryId,
                    Name = name,
                    UnitPrice = input.UnitPrice,
                    Unit = unit,
                    Description = input.Description?.Trim(),
                    IsActive = input.IsActive
                };
                _services.Add(existing);
            }
            else
            {
                existing.CategoryId = input.CategoryId;
                existing.Name = name;
                existing.UnitPrice = input.UnitPrice;
                existing.Unit = unit;
                existing.Description = input.Description?.Trim();
                existing.IsActive = input.IsActive;
            }

            return CloneService(existing);
        }
    }

    public bool DeleteService(int id, out string? error)
    {
        lock (_sync)
        {
            error = null;
            var existing = _services.FirstOrDefault(s => s.Id == id);
            if (existing == null)
            {
                error = "Không tìm thấy dịch vụ.";
                return false;
            }
            if (_usages.Any(u => u.ServiceItemId == id))
            {
                error = "Không thể xóa dịch vụ đã có lịch sử sử dụng. Bạn có thể chuyển sang trạng thái ngừng cung cấp.";
                return false;
            }

            _services.Remove(existing);
            return true;
        }
    }

    // ==================== STAYS (CHECK-IN / CHECK-OUT) ====================

    public List<Stay> GetStays(string? status = null)
    {
        lock (_sync)
        {
            var query = _stays.AsEnumerable();
            if (!string.IsNullOrWhiteSpace(status) && !status.Equals("ALL", StringComparison.OrdinalIgnoreCase))
                query = query.Where(s => s.Status.Equals(status, StringComparison.OrdinalIgnoreCase));

            return query
                .OrderByDescending(s => s.Status == "CheckedIn")
                .ThenByDescending(s => s.ActualCheckIn)
                .Select(CloneStay)
                .ToList();
        }
    }

    public Stay? GetStayById(int id)
    {
        lock (_sync)
        {
            var stay = _stays.FirstOrDefault(s => s.Id == id);
            return stay == null ? null : CloneStay(stay);
        }
    }

    public List<Stay> FindStays(string? keyword)
    {
        lock (_sync)
        {
            var q = keyword?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(q)) return new List<Stay>();

            return _stays
                .Where(s =>
                    s.StayCode.Equals(q, StringComparison.OrdinalIgnoreCase) ||
                    (!string.IsNullOrWhiteSpace(s.BookingCode) && s.BookingCode.Equals(q, StringComparison.OrdinalIgnoreCase)) ||
                    s.PrimaryGuestPhone.Equals(q, StringComparison.OrdinalIgnoreCase) ||
                    s.RoomNumber.ToString() == q)
                .OrderByDescending(s => s.Status == "CheckedIn")
                .ThenByDescending(s => s.ActualCheckIn)
                .Select(CloneStay)
                .ToList();
        }
    }

    public HashSet<int> GetOccupiedRoomNumbers()
    {
        lock (_sync)
        {
            return _stays
                .Where(s => s.Status == "CheckedIn")
                .Select(s => s.RoomNumber)
                .ToHashSet();
        }
    }

    public List<PendingBookingCheckIn> GetPendingCheckInBookings()
    {
        var bookings = _bookingStore.Bookings
            .Where(b => b.Status == "Confirmed")
            .OrderBy(b => b.CheckIn)
            .ToList();

        lock (_sync)
        {
            var result = new List<PendingBookingCheckIn>();
            foreach (var booking in bookings)
            {
                var checkedInRooms = _stays
                    .Where(s => s.BookingId == booking.Id)
                    .Select(s => s.RoomNumber)
                    .ToHashSet();

                var remaining = booking.Details
                    .Where(d => !checkedInRooms.Contains(d.RoomNumber))
                    .ToList();

                if (remaining.Count > 0)
                {
                    result.Add(new PendingBookingCheckIn(booking, remaining));
                }
            }
            return result;
        }
    }

    public List<Stay> CheckInFromBooking(int bookingId, int? roomNumber, string? primaryIdentityNumber, string? note, out string? error)
    {
        error = null;
        var booking = _bookingStore.Bookings.FirstOrDefault(b => b.Id == bookingId);
        if (booking == null)
        {
            error = "Không tìm thấy đơn đặt phòng.";
            return new List<Stay>();
        }
        if (booking.Status != "Confirmed")
        {
            error = "Chỉ có thể nhận phòng cho đơn đặt phòng đã được xác nhận (Confirmed).";
            return new List<Stay>();
        }

        var targetRooms = roomNumber.HasValue
            ? booking.Details.Where(d => d.RoomNumber == roomNumber.Value).ToList()
            : booking.Details.ToList();

        if (targetRooms.Count == 0)
        {
            error = "Không tìm thấy phòng phù hợp trong đơn đặt phòng.";
            return new List<Stay>();
        }

        lock (_sync)
        {
            var alreadyCheckedInForBooking = _stays
                .Where(s => s.BookingId == booking.Id)
                .Select(s => s.RoomNumber)
                .ToHashSet();

            targetRooms = targetRooms.Where(d => !alreadyCheckedInForBooking.Contains(d.RoomNumber)).ToList();
            if (targetRooms.Count == 0)
            {
                error = "Các phòng thuộc đơn đặt này đã được nhận phòng trước đó.";
                return new List<Stay>();
            }

            var occupiedRooms = _stays.Where(s => s.Status == "CheckedIn").Select(s => s.RoomNumber).ToHashSet();
            var busy = targetRooms.Where(d => occupiedRooms.Contains(d.RoomNumber)).Select(d => d.RoomNumber).ToList();
            if (busy.Count > 0)
            {
                error = $"Phòng {string.Join(", ", busy)} hiện đang có khách lưu trú, chưa thể nhận phòng.";
                return new List<Stay>();
            }

            var customer = _bookingStore.Customers.FirstOrDefault(c => c.Id == booking.CustomerId);
            var idNumber = !string.IsNullOrWhiteSpace(primaryIdentityNumber)
                ? primaryIdentityNumber.Trim()
                : (!string.IsNullOrWhiteSpace(customer?.IdentityNumber) ? customer.IdentityNumber! : "Chờ bổ sung");

            var created = new List<Stay>();
            foreach (var detail in targetRooms)
            {
                var stay = new Stay
                {
                    Id = _nextStayId++,
                    StayCode = $"ST{DateTime.UtcNow:yyMMdd}{_nextStayId - 1:0000}",
                    BookingId = booking.Id,
                    BookingCode = booking.BookingCode,
                    CustomerId = booking.CustomerId,
                    PrimaryGuestName = booking.Customer.FullName,
                    PrimaryGuestPhone = booking.Customer.Phone,
                    PrimaryGuestEmail = booking.Customer.Email,
                    RoomNumber = detail.RoomNumber,
                    RoomType = detail.RoomType,
                    PricePerNight = detail.PricePerNight,
                    ActualCheckIn = DateTime.UtcNow,
                    ExpectedCheckOut = booking.CheckOut.Date > DateTime.Today ? booking.CheckOut.Date : DateTime.Today.AddDays(1),
                    Status = "CheckedIn",
                    Note = string.IsNullOrWhiteSpace(note) ? booking.Note : note.Trim()
                };
                _stays.Add(stay);

                _guests.Add(new StayGuest
                {
                    Id = _nextGuestId++,
                    StayId = stay.Id,
                    FullName = stay.PrimaryGuestName,
                    IdentityNumber = idNumber,
                    Phone = stay.PrimaryGuestPhone,
                    Relationship = "Chủ phòng",
                    IsPrimaryGuest = true,
                    CreatedAt = DateTime.UtcNow
                });

                created.Add(CloneStay(stay));
            }

            return created;
        }
    }

    public Stay? CheckInWalkIn(string fullName, string phone, string? email, string identityNumber,
        int roomNumber, DateTime expectedCheckOut, string? note, out string? error)
    {
        error = null;
        if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(phone))
        {
            error = "Vui lòng nhập đầy đủ họ tên và số điện thoại khách hàng.";
            return null;
        }
        if (string.IsNullOrWhiteSpace(identityNumber))
        {
            error = "Vui lòng nhập số CCCD/CMND hoặc Hộ chiếu khi nhận phòng.";
            return null;
        }
        if (expectedCheckOut.Date <= DateTime.Today)
        {
            error = "Ngày trả phòng dự kiến phải sau ngày hôm nay.";
            return null;
        }

        var roomMap = RoomsModel.GetIndividualHotelRooms().ToDictionary(r => int.Parse(r.RoomNumber));
        if (!roomMap.TryGetValue(roomNumber, out var room))
        {
            error = "Số phòng không tồn tại trong hệ thống 60 phòng.";
            return null;
        }

        lock (_sync)
        {
            if (_stays.Any(s => s.Status == "CheckedIn" && s.RoomNumber == roomNumber))
            {
                error = $"Phòng {roomNumber} hiện đang có khách lưu trú.";
                return null;
            }

            var existingCustomer = _bookingStore.FindCustomer(phone.Trim(), email?.Trim());
            var savedCustomer = existingCustomer ?? _bookingStore.SaveCustomer(new Customer
            {
                FullName = fullName.Trim(),
                Phone = phone.Trim(),
                Email = email?.Trim(),
                IdentityNumber = identityNumber.Trim()
            });

            var stay = new Stay
            {
                Id = _nextStayId++,
                StayCode = $"ST{DateTime.UtcNow:yyMMdd}{_nextStayId - 1:0000}",
                CustomerId = savedCustomer?.Id,
                PrimaryGuestName = fullName.Trim(),
                PrimaryGuestPhone = phone.Trim(),
                PrimaryGuestEmail = email?.Trim(),
                RoomNumber = roomNumber,
                RoomType = room.Code,
                PricePerNight = room.PricePerNight,
                ActualCheckIn = DateTime.UtcNow,
                ExpectedCheckOut = expectedCheckOut.Date,
                Status = "CheckedIn",
                Note = note?.Trim()
            };
            _stays.Add(stay);

            _guests.Add(new StayGuest
            {
                Id = _nextGuestId++,
                StayId = stay.Id,
                FullName = stay.PrimaryGuestName,
                IdentityNumber = identityNumber.Trim(),
                Phone = stay.PrimaryGuestPhone,
                Relationship = "Chủ phòng",
                IsPrimaryGuest = true,
                CreatedAt = DateTime.UtcNow
            });

            return CloneStay(stay);
        }
    }

    public bool CheckOut(int stayId, out string? error)
    {
        lock (_sync)
        {
            error = null;
            var stay = _stays.FirstOrDefault(s => s.Id == stayId);
            if (stay == null)
            {
                error = "Không tìm thấy kỳ lưu trú.";
                return false;
            }
            if (stay.Status == "CheckedOut")
            {
                error = "Kỳ lưu trú này đã trả phòng trước đó.";
                return false;
            }

            stay.Status = "CheckedOut";
            stay.ActualCheckOut = DateTime.UtcNow;
            return true;
        }
    }

    // ==================== STAY GUESTS ====================

    public List<StayGuest> GetGuests(int stayId)
    {
        lock (_sync)
        {
            return _guests
                .Where(g => g.StayId == stayId)
                .OrderByDescending(g => g.IsPrimaryGuest)
                .ThenBy(g => g.CreatedAt)
                .Select(CloneGuest)
                .ToList();
        }
    }

    public StayGuest? SaveGuest(int stayId, StayGuest input, out string? error)
    {
        lock (_sync)
        {
            error = null;
            var stay = _stays.FirstOrDefault(s => s.Id == stayId);
            if (stay == null)
            {
                error = "Không tìm thấy kỳ lưu trú.";
                return null;
            }
            if (stay.Status != "CheckedIn")
            {
                error = "Không thể chỉnh sửa khách lưu trú cho kỳ lưu trú đã trả phòng.";
                return null;
            }

            var fullName = input.FullName?.Trim() ?? "";
            var idNumber = input.IdentityNumber?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(idNumber))
            {
                error = "Vui lòng nhập đầy đủ họ tên và số CCCD/Hộ chiếu.";
                return null;
            }

            if (_guests.Any(g => g.StayId == stayId && g.Id != input.Id &&
                !string.Equals(idNumber, "Chờ bổ sung", StringComparison.OrdinalIgnoreCase) &&
                string.Equals(g.IdentityNumber, idNumber, StringComparison.OrdinalIgnoreCase)))
            {
                error = "Số CCCD/Hộ chiếu này đã được khai báo trong cùng phòng lưu trú.";
                return null;
            }

            var existing = input.Id > 0 ? _guests.FirstOrDefault(g => g.Id == input.Id && g.StayId == stayId) : null;
            if (existing == null)
            {
                existing = new StayGuest
                {
                    Id = _nextGuestId++,
                    StayId = stayId,
                    FullName = fullName,
                    IdentityNumber = idNumber,
                    Phone = input.Phone?.Trim(),
                    DateOfBirth = input.DateOfBirth,
                    Relationship = string.IsNullOrWhiteSpace(input.Relationship) ? "Khách đi cùng" : input.Relationship.Trim(),
                    IsPrimaryGuest = false,
                    Note = input.Note?.Trim(),
                    CreatedAt = DateTime.UtcNow
                };
                _guests.Add(existing);
            }
            else
            {
                existing.FullName = fullName;
                existing.IdentityNumber = idNumber;
                existing.Phone = input.Phone?.Trim();
                existing.DateOfBirth = input.DateOfBirth;
                existing.Relationship = string.IsNullOrWhiteSpace(input.Relationship) ? existing.Relationship : input.Relationship.Trim();
                existing.Note = input.Note?.Trim();
            }

            return CloneGuest(existing);
        }
    }

    public bool DeleteGuest(int stayId, int guestId, out string? error)
    {
        lock (_sync)
        {
            error = null;
            var stay = _stays.FirstOrDefault(s => s.Id == stayId);
            if (stay == null)
            {
                error = "Không tìm thấy kỳ lưu trú.";
                return false;
            }
            if (stay.Status != "CheckedIn")
            {
                error = "Không thể xóa khách lưu trú của kỳ lưu trú đã trả phòng.";
                return false;
            }

            var guest = _guests.FirstOrDefault(g => g.Id == guestId && g.StayId == stayId);
            if (guest == null)
            {
                error = "Không tìm thấy thông tin khách lưu trú.";
                return false;
            }
            if (guest.IsPrimaryGuest)
            {
                error = "Không thể xóa khách đại diện chính của phòng. Bạn có thể cập nhật thông tin thay thế.";
                return false;
            }

            _guests.Remove(guest);
            return true;
        }
    }

    // ==================== SERVICE USAGES ====================

    public List<ServiceUsage> GetUsages(int? stayId = null)
    {
        lock (_sync)
        {
            var query = _usages.AsEnumerable();
            if (stayId.HasValue && stayId.Value > 0)
                query = query.Where(u => u.StayId == stayId.Value);

            return query
                .OrderByDescending(u => u.UsedAt)
                .Select(CloneUsage)
                .ToList();
        }
    }

    public ServiceUsage? AddUsage(int stayId, int serviceItemId, int quantity, string? note, string status, out string? error)
    {
        lock (_sync)
        {
            error = null;
            var stay = _stays.FirstOrDefault(s => s.Id == stayId);
            if (stay == null)
            {
                error = "Không tìm thấy kỳ lưu trú.";
                return null;
            }
            if (stay.Status != "CheckedIn")
            {
                error = "Chỉ có thể ghi nhận dịch vụ cho phòng đang lưu trú (CheckedIn).";
                return null;
            }

            var service = _services.FirstOrDefault(s => s.Id == serviceItemId);
            if (service == null || !service.IsActive)
            {
                error = "Dịch vụ không tồn tại hoặc đã ngừng cung cấp.";
                return null;
            }
            if (quantity < 1 || quantity > 100)
            {
                error = "Số lượng phải từ 1 đến 100.";
                return null;
            }

            var validStatus = status is "Pending" or "Completed" or "Cancelled" ? status : "Completed";
            var usage = new ServiceUsage
            {
                Id = _nextUsageId++,
                StayId = stayId,
                ServiceItemId = service.Id,
                ServiceName = service.Name,
                Unit = service.Unit,
                Quantity = quantity,
                UnitPrice = service.UnitPrice,
                TotalPrice = service.UnitPrice * quantity,
                UsedAt = DateTime.UtcNow,
                Status = validStatus,
                Note = note?.Trim()
            };
            _usages.Add(usage);
            return CloneUsage(usage);
        }
    }

    public bool UpdateUsageStatus(int usageId, string status, out string? error)
    {
        lock (_sync)
        {
            error = null;
            if (status is not ("Pending" or "Completed" or "Cancelled"))
            {
                error = "Trạng thái sử dụng dịch vụ không hợp lệ.";
                return false;
            }

            var usage = _usages.FirstOrDefault(u => u.Id == usageId);
            if (usage == null)
            {
                error = "Không tìm thấy lượt sử dụng dịch vụ.";
                return false;
            }

            usage.Status = status;
            return true;
        }
    }

    // ==================== CLONE HELPERS ====================

    private Stay CloneStay(Stay s) => new()
    {
        Id = s.Id,
        StayCode = s.StayCode,
        BookingId = s.BookingId,
        BookingCode = s.BookingCode,
        CustomerId = s.CustomerId,
        PrimaryGuestName = s.PrimaryGuestName,
        PrimaryGuestPhone = s.PrimaryGuestPhone,
        PrimaryGuestEmail = s.PrimaryGuestEmail,
        RoomNumber = s.RoomNumber,
        RoomType = s.RoomType,
        PricePerNight = s.PricePerNight,
        ActualCheckIn = s.ActualCheckIn,
        ExpectedCheckOut = s.ExpectedCheckOut,
        ActualCheckOut = s.ActualCheckOut,
        Status = s.Status,
        Note = s.Note,
        Guests = _guests.Where(g => g.StayId == s.Id).OrderByDescending(g => g.IsPrimaryGuest).ThenBy(g => g.CreatedAt).Select(CloneGuest).ToList(),
        ServiceUsages = _usages.Where(u => u.StayId == s.Id).OrderByDescending(u => u.UsedAt).Select(CloneUsage).ToList()
    };

    private static StayGuest CloneGuest(StayGuest g) => new()
    {
        Id = g.Id,
        StayId = g.StayId,
        FullName = g.FullName,
        IdentityNumber = g.IdentityNumber,
        Phone = g.Phone,
        DateOfBirth = g.DateOfBirth,
        Relationship = g.Relationship,
        IsPrimaryGuest = g.IsPrimaryGuest,
        Note = g.Note,
        CreatedAt = g.CreatedAt
    };

    private static ServiceItem CloneService(ServiceItem s) => new()
    {
        Id = s.Id,
        CategoryId = s.CategoryId,
        Name = s.Name,
        UnitPrice = s.UnitPrice,
        Unit = s.Unit,
        Description = s.Description,
        IsActive = s.IsActive
    };

    private static ServiceUsage CloneUsage(ServiceUsage u) => new()
    {
        Id = u.Id,
        StayId = u.StayId,
        ServiceItemId = u.ServiceItemId,
        ServiceName = u.ServiceName,
        Unit = u.Unit,
        Quantity = u.Quantity,
        UnitPrice = u.UnitPrice,
        TotalPrice = u.TotalPrice,
        UsedAt = u.UsedAt,
        Status = u.Status,
        Note = u.Note
    };
}

public record PendingBookingCheckIn(Booking Booking, List<BookingDetail> RemainingRooms);
