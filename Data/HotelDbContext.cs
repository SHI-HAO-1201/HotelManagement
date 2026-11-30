using HotelManagement.Models;
using Microsoft.EntityFrameworkCore;

namespace HotelManagement.Data;

// DbContext ready for a configured relational provider when database connection is supplied.
public class HotelDbContext(DbContextOptions<HotelDbContext> options) : DbContext(options)
{
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<BookingDetail> BookingDetails => Set<BookingDetail>();
    public DbSet<Stay> Stays => Set<Stay>();
    public DbSet<StayGuest> StayGuests => Set<StayGuest>();
    public DbSet<ServiceCategory> ServiceCategories => Set<ServiceCategory>();
    public DbSet<ServiceItem> ServiceItems => Set<ServiceItem>();
    public DbSet<ServiceUsage> ServiceUsages => Set<ServiceUsage>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<ServiceReview> ServiceReviews => Set<ServiceReview>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Customer>().HasKey(x => x.Id);
        modelBuilder.Entity<Booking>().HasKey(x => x.Id);
        modelBuilder.Entity<BookingDetail>().HasKey(x => x.Id);
        modelBuilder.Entity<Booking>().HasIndex(x => x.BookingCode).IsUnique();
        modelBuilder.Entity<Booking>().HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<BookingDetail>().HasOne<Booking>().WithMany(x => x.Details)
            .HasForeignKey(x => x.BookingId).OnDelete(DeleteBehavior.Cascade);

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
    }
}
