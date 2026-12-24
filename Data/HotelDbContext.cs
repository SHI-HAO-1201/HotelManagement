using HotelManagement.Models;
using Microsoft.EntityFrameworkCore;

namespace HotelManagement.Data;

public class HotelDbContext(DbContextOptions<HotelDbContext> options) : DbContext(options)
{
    // Module 1: Vai trò, Quyền, Phân quyền, Tài khoản, Nhân viên
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<RoomType> RoomTypes => Set<RoomType>();
    public DbSet<Amenity> Amenities => Set<Amenity>();
    public DbSet<RoomTypeAmenity> RoomTypeAmenities => Set<RoomTypeAmenity>();
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<RoomMaintenance> RoomMaintenances => Set<RoomMaintenance>();
    public DbSet<RoomPrice> RoomPrices => Set<RoomPrice>();
    public DbSet<RoomInventoryAsset> RoomInventoryAssets => Set<RoomInventoryAsset>();
    public DbSet<RoomGalleryImage> RoomGalleryImages => Set<RoomGalleryImage>();

    // Module 3 & 4: Khách hàng, Đặt phòng, Lưu trú, Dịch vụ
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<BookingDetail> BookingDetails => Set<BookingDetail>();
    public DbSet<Stay> Stays => Set<Stay>();
    public DbSet<StayGuest> StayGuests => Set<StayGuest>();
    public DbSet<ServiceCategory> ServiceCategories => Set<ServiceCategory>();
    public DbSet<ServiceItem> ServiceItems => Set<ServiceItem>();
    public DbSet<ServiceUsage> ServiceUsages => Set<ServiceUsage>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<InvoiceDetail> InvoiceDetails => Set<InvoiceDetail>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<ServiceReview> ServiceReviews => Set<ServiceReview>();
    public DbSet<SupportRequest> SupportRequests => Set<SupportRequest>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // ---- VaiTro (Role) ----
        modelBuilder.Entity<Role>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.Code).IsUnique();
            entity.HasIndex(x => x.Name).IsUnique();
        });

        // ---- Quyen (Permission) ----
        modelBuilder.Entity<Permission>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.Code).IsUnique();
        });

        // ---- PhanQuyen (RolePermission) ----
        modelBuilder.Entity<RolePermission>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => new { x.RoleId, x.PermissionId }).IsUnique();
            entity.HasOne(x => x.Role)
                .WithMany(r => r.RolePermissions)
                .HasForeignKey(x => x.RoleId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.Permission)
                .WithMany(p => p.RolePermissions)
                .HasForeignKey(x => x.PermissionId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // ---- NhanVien (Employee) ----
        modelBuilder.Entity<Employee>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.EmployeeCode).IsUnique();
            entity.HasIndex(x => x.Phone);
        });

        // ---- TaiKhoan (Account) ----
        modelBuilder.Entity<Account>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.Username).IsUnique();
            var sqlServer = Database.ProviderName == "Microsoft.EntityFrameworkCore.SqlServer";
            entity.HasIndex(x => x.EmployeeId)
                .IsUnique()
                .HasFilter(sqlServer ? "[EmployeeId] IS NOT NULL" : "\"EmployeeId\" IS NOT NULL");
            entity.HasIndex(x => x.CustomerId)
                .IsUnique()
                .HasFilter(sqlServer ? "[CustomerId] IS NOT NULL" : "\"CustomerId\" IS NOT NULL");

            entity.HasOne(x => x.Role)
                .WithMany(r => r.Accounts)
                .HasForeignKey(x => x.RoleId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Employee)
                .WithOne(e => e.Account)
                .HasForeignKey<Account>(x => x.EmployeeId)
                .OnDelete(DeleteBehavior.SetNull);
            entity.HasOne(x => x.Customer)
                .WithOne()
                .HasForeignKey<Account>(x => x.CustomerId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        // ---- Existing entities ----
        modelBuilder.Entity<Customer>().HasKey(x => x.Id);

        modelBuilder.Entity<Booking>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.BookingCode).HasMaxLength(24);
            entity.HasIndex(x => x.BookingCode).IsUnique();
            entity.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<BookingDetail>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.RoomType).HasMaxLength(40);
            entity.Property(x => x.PricePerNight).HasColumnType("decimal(18,2)");
            entity.HasOne<Booking>().WithMany(x => x.Details)
                .HasForeignKey(x => x.BookingId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Stay>().HasKey(x => x.Id);
        modelBuilder.Entity<Stay>().HasIndex(x => x.StayCode).IsUnique();
        modelBuilder.Entity<Stay>().HasOne(x => x.Booking).WithMany().HasForeignKey(x => x.BookingId)
            .OnDelete(DeleteBehavior.SetNull);
        modelBuilder.Entity<Stay>().HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<StayGuest>().HasKey(x => x.Id);
        modelBuilder.Entity<StayGuest>().HasOne<Stay>().WithMany(x => x.Guests)
            .HasForeignKey(x => x.StayId).OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<ServiceCategory>().HasKey(x => x.Id);
        modelBuilder.Entity<ServiceCategory>().HasIndex(x => x.Name).IsUnique();

        modelBuilder.Entity<ServiceItem>().HasKey(x => x.Id);
        modelBuilder.Entity<ServiceItem>().HasOne(x => x.Category).WithMany(x => x.Services)
            .HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<ServiceUsage>().HasKey(x => x.Id);
        modelBuilder.Entity<ServiceUsage>().HasOne<Stay>().WithMany(x => x.ServiceUsages)
            .HasForeignKey(x => x.StayId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<ServiceUsage>().HasOne(x => x.ServiceItem).WithMany()
            .HasForeignKey(x => x.ServiceItemId).OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Invoice>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.InvoiceCode).IsUnique();
            entity.HasIndex(x => x.BookingId).IsUnique().HasFilter(
                Database.ProviderName == "Microsoft.EntityFrameworkCore.SqlServer"
                    ? "[BookingId] IS NOT NULL"
                    : "\"BookingId\" IS NOT NULL");
            entity.HasOne(x => x.Stay).WithMany().HasForeignKey(x => x.StayId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Booking>().WithMany().HasForeignKey(x => x.BookingId)
                .OnDelete(DeleteBehavior.SetNull);
            entity.HasMany(x => x.Payments).WithOne(x => x.Invoice)
                .HasForeignKey(x => x.InvoiceId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Payment>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.PaymentCode).IsUnique();
        });

        modelBuilder.Entity<ServiceReview>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasOne(x => x.Stay).WithMany().HasForeignKey(x => x.StayId)
                .OnDelete(DeleteBehavior.SetNull);
        });
        // ---- Room catalog (Code First) ----
        modelBuilder.Entity<RoomType>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.IsActive).HasDefaultValue(true);
            entity.HasIndex(x => x.Code).IsUnique();
        });

        modelBuilder.Entity<Amenity>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.Name).IsUnique();
        });

        modelBuilder.Entity<RoomTypeAmenity>(entity =>
        {
            entity.HasKey(x => new { x.RoomTypeId, x.AmenityId });
            entity.Property(x => x.Quantity).HasDefaultValue(1);
            entity.HasOne(x => x.RoomType).WithMany(x => x.RoomTypeAmenities)
                .HasForeignKey(x => x.RoomTypeId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.Amenity).WithMany(x => x.RoomTypeAmenities)
                .HasForeignKey(x => x.AmenityId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Room>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.RoomNumber).IsUnique();
            entity.HasOne(x => x.RoomType).WithMany(x => x.Rooms)
                .HasForeignKey(x => x.RoomTypeId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<RoomMaintenance>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Cost).HasColumnType("decimal(18,2)");
            entity.HasIndex(x => new { x.RoomId, x.Status, x.StartedAt });
            entity.HasOne(x => x.Room).WithMany().HasForeignKey(x => x.RoomId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.Employee).WithMany().HasForeignKey(x => x.EmployeeId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<RoomPrice>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.PricePerNight).HasColumnType("decimal(18,2)");
            entity.Property(x => x.IncreasePercent).HasPrecision(5, 2);
            entity.Property(x => x.IsActive).HasDefaultValue(true);
            entity.HasIndex(x => new { x.RoomId, x.EffectiveFrom });
            entity.HasOne(x => x.Room).WithMany(x => x.Prices)
                .HasForeignKey(x => x.RoomId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<RoomInventoryAsset>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Status).HasMaxLength(30).HasDefaultValue(RoomInventoryStatus.Installed);
            entity.HasIndex(x => x.RoomId);
            entity.HasOne(x => x.Room).WithMany(x => x.InventoryItems)
                .HasForeignKey(x => x.RoomId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<RoomGalleryImage>(entity =>
        {
            entity.HasKey(image => image.Id);
            entity.HasIndex(image => new { image.RoomId, image.SortOrder });
            entity.HasOne(image => image.Room).WithMany(room => room.GalleryImages)
                .HasForeignKey(image => image.RoomId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<InvoiceDetail>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.InvoiceId).IsUnique();
            entity.HasIndex(x => x.StayId).IsUnique();
            entity.HasOne(x => x.Invoice).WithOne(x => x.Detail)
                .HasForeignKey<InvoiceDetail>(x => x.InvoiceId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.Stay).WithOne(x => x.InvoiceDetail)
                .HasForeignKey<InvoiceDetail>(x => x.StayId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<SupportRequest>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.BookingId);
            entity.HasIndex(x => x.AccountId);
            entity.HasOne(x => x.Account)
                .WithMany()
                .HasForeignKey(x => x.AccountId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.Booking)
                .WithMany()
                .HasForeignKey(x => x.BookingId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
