using System.Text.RegularExpressions;
using HotelManagement.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace HotelManagement.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(HotelDbContext db)
    {
        // 1. Seed Quyen (Permissions)
        var seedPermissions = new List<Permission>
        {
            new() { Code = PermissionConstants.DashboardView, Name = "Xem bảng điều khiển", Module = "Hệ thống", Description = "Truy cập trang tổng quan quản trị khách sạn." },
            new() { Code = PermissionConstants.AccountManage, Name = "Quản lý tài khoản", Module = "Hệ thống", Description = "Tạo, sửa, khóa/mở khóa và đặt lại mật khẩu tài khoản đăng nhập." },
            new() { Code = PermissionConstants.RoleManage, Name = "Vai trò & phân quyền", Module = "Hệ thống", Description = "Quản lý vai trò, danh mục quyền và ma trận phân quyền." },
            new() { Code = PermissionConstants.EmployeeManage, Name = "Quản lý nhân viên", Module = "Nhân sự", Description = "Thêm mới, cập nhật hồ sơ, phòng ban và trạng thái làm việc nhân viên." },
            new() { Code = PermissionConstants.RoomManage, Name = "Quản lý phòng & bảo trì", Module = "Phòng", Description = "Quản lý loại phòng, tiện nghi, bảng giá, trạng thái và bảo trì phòng." },
            new() { Code = PermissionConstants.BookingManage, Name = "Quản lý đặt phòng & khách hàng", Module = "Vận hành", Description = "Xác nhận/hủy yêu cầu đặt phòng và quản lý hồ sơ khách hàng." },
            new() { Code = PermissionConstants.StayManage, Name = "Quản lý lưu trú", Module = "Vận hành", Description = "Thực hiện check-in, check-out và khai báo khách lưu trú." },
            new() { Code = PermissionConstants.ServiceManage, Name = "Quản lý dịch vụ", Module = "Dịch vụ", Description = "Quản lý loại dịch vụ, danh mục dịch vụ và ghi nhận sử dụng dịch vụ." },
            new() { Code = PermissionConstants.BillingManage, Name = "Hóa đơn & thanh toán", Module = "Tài chính", Description = "Lập hóa đơn, xác nhận thanh toán và quản lý đánh giá dịch vụ." },
            new() { Code = PermissionConstants.ReportView, Name = "Xem báo cáo thống kê", Module = "Tài chính", Description = "Xem thống kê công suất phòng và báo cáo doanh thu." }
        };

        foreach (var perm in seedPermissions)
        {
            if (!await db.Permissions.AnyAsync(p => p.Code == perm.Code))
            {
                db.Permissions.Add(perm);
            }
        }
        await db.SaveChangesAsync();

        // 2. Seed VaiTro (Roles)
        var seedRoles = new List<Role>
        {
            new() { Code = "ADMIN", Name = "Quản trị viên hệ thống", Description = "Toàn quyền quản trị hệ thống, tài khoản, phân quyền, nhân sự và vận hành khách sạn.", IsSystem = true, IsActive = true },
            new() { Code = "MANAGER", Name = "Quản lý khách sạn", Description = "Điều hành chung các bộ phận phòng, đặt phòng, lưu trú, nhân sự và xem báo cáo.", IsSystem = true, IsActive = true },
            new() { Code = "RECEPTIONIST", Name = "Lễ tân", Description = "Tiếp nhận đặt phòng, làm thủ tục nhận/trả phòng và ghi nhận dịch vụ cho khách.", IsSystem = false, IsActive = true },
            new() { Code = "ACCOUNTANT", Name = "Kế toán", Description = "Theo dõi hóa đơn, thanh toán, đối soát doanh thu và báo cáo tài chính.", IsSystem = false, IsActive = true },
            new() { Code = "HOUSEKEEPING", Name = "Buồng phòng & Bảo trì", Description = "Theo dõi tình trạng phòng, dọn dẹp và lập phiếu bảo trì trang thiết bị.", IsSystem = false, IsActive = true }
        };

        foreach (var role in seedRoles)
        {
            if (!await db.Roles.AnyAsync(r => r.Code == role.Code))
            {
                db.Roles.Add(role);
            }
        }
        await db.SaveChangesAsync();

        // 3. Seed PhanQuyen (RolePermissions)
        var roleMap = await db.Roles.ToDictionaryAsync(r => r.Code);
        var permMap = await db.Permissions.ToDictionaryAsync(p => p.Code);

        var matrix = new Dictionary<string, string[]>
        {
            ["ADMIN"] = PermissionConstants.All,
            ["MANAGER"] =
            [
                PermissionConstants.DashboardView,
                PermissionConstants.EmployeeManage,
                PermissionConstants.RoomManage,
                PermissionConstants.BookingManage,
                PermissionConstants.StayManage,
                PermissionConstants.ServiceManage,
                PermissionConstants.BillingManage,
                PermissionConstants.ReportView
            ],
            ["RECEPTIONIST"] =
            [
                PermissionConstants.DashboardView,
                PermissionConstants.BookingManage,
                PermissionConstants.StayManage,
                PermissionConstants.ServiceManage,
                PermissionConstants.BillingManage
            ],
            ["ACCOUNTANT"] =
            [
                PermissionConstants.DashboardView,
                PermissionConstants.BillingManage,
                PermissionConstants.ReportView
            ],
            ["HOUSEKEEPING"] =
            [
                PermissionConstants.DashboardView,
                PermissionConstants.RoomManage,
                PermissionConstants.ServiceManage
            ]
        };

        foreach (var (roleCode, permCodes) in matrix)
        {
            if (!roleMap.TryGetValue(roleCode, out var role)) continue;

            // Only seed permissions for roles that currently have no permission rows yet
            var alreadyConfigured = await db.RolePermissions.AnyAsync(rp => rp.RoleId == role.Id);
            if (alreadyConfigured) continue;

            foreach (var permCode in permCodes)
            {
                if (permMap.TryGetValue(permCode, out var perm))
                {
                    db.RolePermissions.Add(new RolePermission
                    {
                        RoleId = role.Id,
                        PermissionId = perm.Id,
                        GrantedAt = DateTime.UtcNow
                    });
                }
            }
        }
        await db.SaveChangesAsync();

        // 4. Seed NhanVien (Employees)
        var seedEmployees = new List<Employee>
        {
            new()
            {
                EmployeeCode = "NV001",
                FullName = "Nguyễn Hoàng Nam",
                Gender = "Nam",
                DateOfBirth = new DateTime(1986, 4, 15),
                Phone = "0901000001",
                Email = "nam.nguyen@aureliagrand.vn",
                IdentityNumber = "079086001122",
                Department = "Ban Giám đốc",
                Position = "Giám đốc điều hành",
                HireDate = new DateTime(2020, 1, 10),
                Status = "Active",
                Address = "Quận 1, TP. Hồ Chí Minh",
                Note = "Phụ trách toàn bộ hoạt động vận hành và quản trị hệ thống."
            },
            new()
            {
                EmployeeCode = "NV002",
                FullName = "Trần Minh Thư",
                Gender = "Nữ",
                DateOfBirth = new DateTime(1990, 9, 22),
                Phone = "0901000002",
                Email = "thu.tran@aureliagrand.vn",
                IdentityNumber = "079190002233",
                Department = "Quản lý vận hành",
                Position = "Trưởng phòng vận hành",
                HireDate = new DateTime(2021, 3, 15),
                Status = "Active",
                Address = "Quận 3, TP. Hồ Chí Minh",
                Note = "Điều phối các bộ phận lễ tân, buồng phòng và dịch vụ khách hàng."
            },
            new()
            {
                EmployeeCode = "NV003",
                FullName = "Lê Thanh Hà",
                Gender = "Nữ",
                DateOfBirth = new DateTime(1996, 6, 8),
                Phone = "0901000003",
                Email = "ha.le@aureliagrand.vn",
                IdentityNumber = "079196003344",
                Department = "Lễ tân",
                Position = "Trưởng ca lễ tân",
                HireDate = new DateTime(2022, 5, 1),
                Status = "Active",
                Address = "Quận Bình Thạnh, TP. Hồ Chí Minh",
                Note = "Phụ trách check-in/check-out và chăm sóc khách VIP."
            },
            new()
            {
                EmployeeCode = "NV004",
                FullName = "Phạm Quốc Bảo",
                Gender = "Nam",
                DateOfBirth = new DateTime(1998, 11, 3),
                Phone = "0901000004",
                Email = "bao.pham@aureliagrand.vn",
                IdentityNumber = "079098004455",
                Department = "Lễ tân",
                Position = "Nhân viên lễ tân",
                HireDate = new DateTime(2023, 8, 12),
                Status = "Active",
                Address = "Quận Phú Nhuận, TP. Hồ Chí Minh",
                Note = "Ca trực chiều & hỗ trợ đặt phòng trực tuyến."
            },
            new()
            {
                EmployeeCode = "NV005",
                FullName = "Võ Ngọc Hân",
                Gender = "Nữ",
                DateOfBirth = new DateTime(1993, 2, 19),
                Phone = "0901000005",
                Email = "han.vo@aureliagrand.vn",
                IdentityNumber = "079193005566",
                Department = "Kế toán",
                Position = "Kế toán tổng hợp",
                HireDate = new DateTime(2021, 10, 5),
                Status = "Active",
                Address = "TP. Thủ Đức, TP. Hồ Chí Minh",
                Note = "Đối soát hóa đơn, công nợ và lập báo cáo doanh thu."
            },
            new()
            {
                EmployeeCode = "NV006",
                FullName = "Đặng Văn Hùng",
                Gender = "Nam",
                DateOfBirth = new DateTime(1992, 7, 27),
                Phone = "0901000006",
                Email = "hung.dang@aureliagrand.vn",
                IdentityNumber = "079092006677",
                Department = "Buồng phòng & Kỹ thuật",
                Position = "Giám sát buồng phòng",
                HireDate = new DateTime(2022, 2, 20),
                Status = "Active",
                Address = "Quận 7, TP. Hồ Chí Minh",
                Note = "Quản lý vệ sinh 60 phòng và điều phối bảo trì thiết bị."
            }
        };

        foreach (var emp in seedEmployees)
        {
            if (!await db.Employees.AnyAsync(e => e.EmployeeCode == emp.EmployeeCode))
            {
                db.Employees.Add(emp);
            }
        }
        await db.SaveChangesAsync();

        // 5. Seed TaiKhoan (Accounts)
        var empMap = await db.Employees.ToDictionaryAsync(e => e.EmployeeCode);
        var hasher = new PasswordHasher<Account>();

        var seedAccounts = new (string Username, string Password, string RoleCode, string EmployeeCode)[]
        {
            ("admin", "Admin@123", "ADMIN", "NV001"),
            ("manager", "Manager@123", "MANAGER", "NV002"),
            ("letan", "Letan@123", "RECEPTIONIST", "NV003"),
            ("ketoan", "Ketoan@123", "ACCOUNTANT", "NV005"),
            ("buongphong", "Buongphong@123", "HOUSEKEEPING", "NV006")
        };

        foreach (var (username, password, roleCode, empCode) in seedAccounts)
        {
            if (await db.Accounts.AnyAsync(a => a.Username == username)) continue;
            if (!roleMap.TryGetValue(roleCode, out var role)) continue;

            empMap.TryGetValue(empCode, out var employee);

            var account = new Account
            {
                Username = username,
                DisplayName = employee?.FullName ?? username,
                Email = employee?.Email,
                RoleId = role.Id,
                EmployeeId = employee?.Id,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };
            account.PasswordHash = hasher.HashPassword(account, password);
            db.Accounts.Add(account);
        }
        await db.SaveChangesAsync();
        await SeedRoomCatalogAsync(db);
    }

    private static async Task SeedRoomCatalogAsync(HotelDbContext db)
    {
        var categories = HotelRoomCatalog.GetHotelRooms();
        var roomTypes = await db.RoomTypes.ToDictionaryAsync(type => type.Code, StringComparer.OrdinalIgnoreCase);

        foreach (var category in categories)
        {
            if (!roomTypes.TryGetValue(category.Code, out var roomType))
            {
                roomType = new RoomType
                {
                    Code = category.Code,
                    Badge = category.Badge,
                    Name = category.Name,
                    VietnameseTitle = category.VietnameseTitle,
                    FloorRange = category.FloorRange,
                    DisplayOrder = category.DisplayOrder,
                    DefaultAreaSqm = category.AreaSqm,
                    MaxGuests = category.MaxGuests,
                    CapacityText = category.CapacityText,
                    BedConfig = category.BedConfig,
                    ViewDescription = category.ViewDescription,
                    BasePricePerNight = category.PricePerNight,
                    PriceRangeText = category.PriceRangeText,
                    HighlightsText = string.Join(Environment.NewLine, category.Highlights),
                    TotalRooms = category.TotalRooms
                };
                db.RoomTypes.Add(roomType);
                roomTypes[category.Code] = roomType;
            }
            else if (HasLegacyBedSize(roomType.BedConfig))
            {
                roomType.BedConfig = category.BedConfig;
            }
        }
        await db.SaveChangesAsync();

        var existingRooms = await db.Rooms
            .Include(room => room.Prices)
            .Include(room => room.InventoryItems)
            .Include(room => room.GalleryImages)
            .ToDictionaryAsync(room => room.RoomNumber, StringComparer.OrdinalIgnoreCase);

        foreach (var roomData in HotelRoomCatalog.GetIndividualHotelRooms())
        {
            if (!roomTypes.TryGetValue(roomData.Code, out var roomType))
                continue;

            var isNewRoom = !existingRooms.TryGetValue(roomData.RoomNumber, out var room);
            if (isNewRoom)
            {
                room = new Room
                {
                    RoomNumber = roomData.RoomNumber,
                    Floor = roomData.Floor,
                    RoomTypeId = roomType.Id,
                    IsFamilyRoom = roomData.IsFamilyRoom,
                    AreaSqm = roomData.AreaSqm,
                    CapacityText = roomData.CapacityText,
                    MaxGuests = roomData.MaxGuests,
                    BedroomCount = roomData.BedroomCount,
                    BedCount = roomData.BedCount,
                    BathroomCount = roomData.BathroomCount,
                    HasKitchen = roomData.HasKitchen,
                    HasTV = roomData.HasTV,
                    HasWashingMachine = roomData.HasWashingMachine,
                    HasRangeHood = roomData.HasRangeHood,
                    BedConfig = roomData.BedConfig,
                    ViewDescription = roomData.ViewDescription,
                    VisualTheme = roomData.VisualTheme,
                    IconClass = roomData.IconClass,
                    IsActive = true,
                    Prices = new List<RoomPrice>
                    {
                        new()
                        {
                            PricePerNight = roomData.PricePerNight,
                            PriceRangeText = roomData.PriceRangeText,
                            EffectiveFrom = new DateTime(2026, 1, 1)
                        }
                    }
                };
                db.Rooms.Add(room);
                existingRooms[roomData.RoomNumber] = room;
            }
            else if (room is not null && HasLegacyBedSize(room.BedConfig))
            {
                room.BedConfig = roomData.BedConfig;
                room.BedCount = roomData.BedCount;
            }

            var targetRoom = room!;
            foreach (var itemData in roomData.InventoryItems)
            {
                var item = targetRoom.InventoryItems.FirstOrDefault(existing =>
                    existing.Category == itemData.Category && existing.Name == itemData.Name);

                if (item is null && itemData.Name is "Giường phụ 1m4" or "Sofa giường 1m6")
                {
                    item = targetRoom.InventoryItems.FirstOrDefault(existing =>
                        existing.Category == itemData.Category && existing.Name == "Sofa giường / giường phụ");
                    if (item is not null)
                        item.Name = itemData.Name;
                }

                // Also repair inventory for rooms created by an earlier seed version.
                // The lookup above keeps this idempotent and avoids duplicate assets.
                if (item is null)
                {
                    targetRoom.InventoryItems.Add(new RoomInventoryAsset
                    {
                        Category = itemData.Category,
                        Name = itemData.Name,
                        Quantity = itemData.Quantity,
                        Unit = itemData.Unit,
                        IsEssential = itemData.IsEssential
                    });
                }


            }

            // Replace the former shared category images with one stable, unique photo per physical room.
            foreach (var sharedImage in targetRoom.GalleryImages
                         .Where(existing => existing.ImageUrl is "/images/room-city.jpg" or "/images/room-ocean.jpg")
                         .ToList())
            {
                targetRoom.GalleryImages.Remove(sharedImage);
            }

            var roomImage = RoomPhotoCatalog.GetForRoomNumber(roomData.RoomNumber);
            var primaryImage = targetRoom.GalleryImages.FirstOrDefault(existing => existing.SortOrder == 1);
            if (primaryImage is not null)
            {
                primaryImage.ImageUrl = roomImage.Url;
                primaryImage.AltText = roomImage.AltText;
            }
            else
            {
                targetRoom.GalleryImages.Add(new RoomGalleryImage
                    {
                        ImageUrl = roomImage.Url,
                        AltText = roomImage.AltText,
                        SortOrder = 1
                    });
            }
        }

        await db.SaveChangesAsync();
    }

    private static bool HasLegacyBedSize(string? bedConfig) =>
        !string.IsNullOrWhiteSpace(bedConfig) && Regex.IsMatch(
            bedConfig,
            @"giường\s+(?:(?:đơn|đôi|king)(?:\s+cỡ\s+lớn)?\s+(?:1m[124]|2m)|king\s+cỡ\s+lớn\s*\(2m\))|sofa\s+giường\s+1m4",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
}
