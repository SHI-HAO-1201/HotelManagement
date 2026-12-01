# HotelManagement — Aurelia Grand Hotel

Hệ thống quản lý khách sạn xây dựng bằng **ASP.NET Core 10 (Razor Pages + Web API)** và **Entity Framework Core 10 (SQL Server)**.

## Phân hệ 1: Xác thực, Tài khoản, Phân quyền & Nhân sự

### Các thực thể (EF Core / SQL Server — `HotelDbContext`)
- `VaiTro` (`Models/Role.cs`): Nhóm vai trò người dùng (`ADMIN`, `MANAGER`, `RECEPTIONIST`, `ACCOUNTANT`, `HOUSEKEEPING`).
- `Quyen` (`Models/Permission.cs`): Danh mục quyền chức năng theo phân hệ (`DASHBOARD_VIEW`, `ACCOUNT_MANAGE`, `ROLE_MANAGE`, `EMPLOYEE_MANAGE`, `ROOM_MANAGE`, `BOOKING_MANAGE`, `STAY_MANAGE`, `SERVICE_MANAGE`, `BILLING_MANAGE`, `REPORT_VIEW`).
- `PhanQuyen` (`Models/RolePermission.cs`): Ma trận ánh xạ nhiều-nhiều giữa `VaiTro` và `Quyen`.
- `TaiKhoan` (`Models/Account.cs`): Tài khoản đăng nhập (mật khẩu băm PBKDF2 qua `PasswordHasher<Account>`), liên kết `VaiTro` và `NhanVien`.
- `NhanVien` (`Models/Employee.cs`): Hồ sơ nhân viên khách sạn theo phòng ban, chức vụ, trạng thái làm việc.

### Chức năng & Đường dẫn
- **Đăng nhập / Đăng xuất**: `/Admin/Login` • API: `POST /api/auth/login`, `POST /api/auth/logout`, `GET /api/auth/me`, `POST /api/auth/change-password`
- **Quản lý tài khoản**: `/Admin/Accounts` • API: `/api/accounts`
- **Vai trò & Phân quyền**: `/Admin/Roles` • API: `/api/accounts/roles`, `/api/accounts/permissions`, `PUT /api/accounts/roles/{id}/permissions`
- **Quản lý nhân viên**: `/Admin/Employees` • API: `/api/employees`

### Tài khoản mẫu (tự động khởi tạo qua `Data/DbSeeder.cs`)
| Tên đăng nhập | Mật khẩu | Vai trò | Mã NV |
| :--- | :--- | :--- | :--- |
| `admin` | `Admin@123` | Quản trị viên hệ thống | `NV001` |
| `manager` | `Manager@123` | Quản lý khách sạn | `NV002` |
| `letan` | `Letan@123` | Lễ tân | `NV003` |
| `ketoan` | `Ketoan@123` | Kế toán | `NV005` |
| `buongphong` | `Buongphong@123` | Buồng phòng & Bảo trì | `NV006` |

## Cấu hình Database, Migration & Chạy dự án

1. Kiểm tra chuỗi kết nối `ConnectionStrings:DefaultConnection` trong `appsettings.json` (mặc định: `Server=.\SQLEXPRESS;Database=HotelManagementDb;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True`).
2. Áp dụng migration thủ công (hoặc ứng dụng tự chạy `Database.MigrateAsync()` & `DbSeeder.SeedAsync()` khi khởi động):
   ```powershell
   dotnet ef database update
   ```
3. Khởi chạy dự án:
   ```powershell
   dotnet run
   ```
   Mở trình duyệt tại `http://localhost:5036/Admin/Login` (hoặc trang khách tại `http://localhost:5036/User/Index`).

## Triển khai lên server (Publish)
```powershell
dotnet publish -c Release -o ./publish
```
Cập nhật biến môi trường `ConnectionStrings__DefaultConnection` (hoặc `appsettings.Production.json`) trỏ tới SQL Server đích trước khi chạy `dotnet HotelManagement.dll`.
