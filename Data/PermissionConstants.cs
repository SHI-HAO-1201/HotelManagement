using System.Security.Claims;

namespace HotelManagement.Data;

public static class PermissionConstants
{
    public const string ClaimType = "permission";

    public const string DashboardView = "DASHBOARD_VIEW";
    public const string AccountManage = "ACCOUNT_MANAGE";
    public const string RoleManage = "ROLE_MANAGE";
    public const string EmployeeManage = "EMPLOYEE_MANAGE";
    public const string RoomManage = "ROOM_MANAGE";
    public const string BookingManage = "BOOKING_MANAGE";
    public const string StayManage = "STAY_MANAGE";
    public const string ServiceManage = "SERVICE_MANAGE";
    public const string BillingManage = "BILLING_MANAGE";
    public const string ReportView = "REPORT_VIEW";

    public static readonly string[] All =
    [
        DashboardView,
        AccountManage,
        RoleManage,
        EmployeeManage,
        RoomManage,
        BookingManage,
        StayManage,
        ServiceManage,
        BillingManage,
        ReportView
    ];

    public static bool HasPermission(this ClaimsPrincipal? user, string permissionCode)
    {
        if (user?.Identity?.IsAuthenticated != true)
            return false;

        if (user.IsInRole("ADMIN"))
            return true;

        return user.Claims.Any(c =>
            c.Type == ClaimType &&
            string.Equals(c.Value, permissionCode, StringComparison.OrdinalIgnoreCase));
    }
}
