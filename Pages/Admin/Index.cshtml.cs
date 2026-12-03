using System.Globalization;
using HotelManagement.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HotelManagement.Pages.Admin;

public class IndexModel(BookingStore bookingStore, StayServiceStore stayServiceStore, BillingStore billingStore, RoomMaintenanceStore maintenanceStore, IDbContextFactory<HotelDbContext> dbFactory) : PageModel
{
    public bool CanManageRooms => User.HasPermission(PermissionConstants.RoomManage);
    public bool CanManageBookings => User.HasPermission(PermissionConstants.BookingManage);
    public bool CanManageStays => User.HasPermission(PermissionConstants.StayManage);
    public bool CanManageServices => User.HasPermission(PermissionConstants.ServiceManage);
    public bool CanManageBilling => User.HasPermission(PermissionConstants.BillingManage);
    public bool CanViewReports => User.HasPermission(PermissionConstants.ReportView);
    public bool CanManageEmployees => User.HasPermission(PermissionConstants.EmployeeManage);
    public bool CanManageAccounts => User.HasPermission(PermissionConstants.AccountManage);
    public bool CanManageRoles => User.HasPermission(PermissionConstants.RoleManage);
    public string RoleDisplayName => User.FindFirst("role_name")?.Value ?? "Nhân viên";
    public int TotalRooms { get; set; }
    public int AvailableRooms { get; set; }
    public int OccupiedRooms { get; set; }
    public int CleaningRooms { get; set; }
    public int MaintenanceRooms { get; set; }
    public int RoomTypeCount { get; set; } = 5;
    public decimal YearToDateCollected { get; set; }
    public decimal TodayCollected { get; set; }
    public string[] MonthlyLabels { get; set; } = { "T1", "T2", "T3", "T4", "T5", "T6", "T7", "T8", "T9", "T10", "T11", "T12" };
    public decimal[] MonthlyRevenue { get; set; } = new decimal[12];
    public string[] WeeklyLabels { get; set; } = Array.Empty<string>();
    public decimal[] WeeklyRevenue { get; set; } = new decimal[7];

    public List<MaintenanceAlertItem> MaintenanceItems { get; private set; } = new();
    public int MaintenanceRoomCount => MaintenanceItems.Select(item => item.RoomNumber).Distinct().Count();

    public async Task OnGetAsync()
    {
        var today = DateTime.Today;
        if (CanManageRooms)
        {
            var rooms = HotelRoomCatalog.GetIndividualHotelRooms();
            var maintenance = maintenanceStore.GetRoomNumbers();
            maintenance.UnionWith(bookingStore.GetRoomNumbersUnderMaintenance());
            var occupied = stayServiceStore.GetOccupiedRoomNumbers();
            var cleaning = stayServiceStore.GetCleaningRoomNumbers();
            var reserved = bookingStore.GetBookedRoomNumbers(today, today.AddDays(1));
            reserved.ExceptWith(occupied);
            TotalRooms = rooms.Count;
            MaintenanceRooms = rooms.Count(room => int.TryParse(room.RoomNumber, out var number) && maintenance.Contains(number));
            OccupiedRooms = rooms.Count(room => int.TryParse(room.RoomNumber, out var number) && !maintenance.Contains(number) && occupied.Contains(number));
            CleaningRooms = rooms.Count(room => int.TryParse(room.RoomNumber, out var number) && !maintenance.Contains(number) && !occupied.Contains(number) && cleaning.Contains(number));
            var reservedRooms = rooms.Count(room => int.TryParse(room.RoomNumber, out var number) && !maintenance.Contains(number) && !occupied.Contains(number) && !cleaning.Contains(number) && reserved.Contains(number));
            AvailableRooms = TotalRooms - MaintenanceRooms - CleaningRooms - OccupiedRooms - reservedRooms;
            RoomTypeCount = rooms.Select(room => room.Code).Distinct().Count();

            await using var db = await dbFactory.CreateDbContextAsync();
            MaintenanceItems = await db.RoomInventoryAssets.AsNoTracking()
                .Where(item => item.NeedsMaintenance && item.Room != null)
                .OrderBy(item => item.Room!.RoomNumber)
                .ThenBy(item => item.Category)
                .ThenBy(item => item.Name)
                .Select(item => new MaintenanceAlertItem(item.Room!.RoomNumber, item.Room.Floor,
                    item.Category, item.Name, item.Quantity, item.Unit))
                .ToListAsync();
        }

        if (CanManageBilling || CanViewReports)
        {
            var payments = billingStore.GetPayments()
                .Where(payment => payment.Status == "Completed")
                .Select(payment => new { Date = payment.PaidAt.ToLocalTime().Date, payment.Amount })
                .ToList();
            YearToDateCollected = payments.Where(payment => payment.Date.Year == today.Year).Sum(payment => payment.Amount);
            TodayCollected = payments.Where(payment => payment.Date == today).Sum(payment => payment.Amount);
            for (var month = 1; month <= 12; month++)
                MonthlyRevenue[month - 1] = payments.Where(payment => payment.Date.Year == today.Year && payment.Date.Month == month).Sum(payment => payment.Amount);

            var days = Enumerable.Range(0, 7).Select(offset => today.AddDays(offset - 6)).ToArray();
            var vi = CultureInfo.GetCultureInfo("vi-VN");
            WeeklyLabels = days.Select(day => day.ToString("ddd dd/MM", vi)).ToArray();
            WeeklyRevenue = days.Select(day => payments.Where(payment => payment.Date == day).Sum(payment => payment.Amount)).ToArray();
        }
    }

    public record MaintenanceAlertItem(string RoomNumber, int Floor, string Category, string Name, int Quantity, string Unit);
}
