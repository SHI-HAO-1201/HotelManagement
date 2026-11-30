using HotelManagement.Models;
using Microsoft.EntityFrameworkCore;

namespace HotelManagement.Data;

// DbContext ready for a configured relational provider when database connection is supplied.
public class HotelDbContext(DbContextOptions<HotelDbContext> options) : DbContext(options)
{
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<BookingDetail> BookingDetails => Set<BookingDetail>();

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
    }
}
