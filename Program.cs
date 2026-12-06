using HotelManagement.Data;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.ClearProviders();
builder.Logging.AddConsole();

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddRazorPages(options =>
{
    options.Conventions.AuthorizeFolder("/Admin");
    options.Conventions.AllowAnonymousToPage("/Admin/Login");
    options.Conventions.AuthorizePage("/Admin/Accounts", PermissionConstants.AccountManage);
    options.Conventions.AuthorizePage("/Admin/Roles", PermissionConstants.RoleManage);
    options.Conventions.AuthorizePage("/Admin/Employees", PermissionConstants.EmployeeManage);
    options.Conventions.AuthorizePage("/Admin/Index", PermissionConstants.DashboardView);
    options.Conventions.AuthorizePage("/Admin/RoomTypes", PermissionConstants.RoomManage);
    options.Conventions.AuthorizePage("/Admin/Amenities", PermissionConstants.RoomManage);
    options.Conventions.AuthorizePage("/Admin/RoomPrices", PermissionConstants.RoomManage);
    options.Conventions.AuthorizePage("/Admin/Rooms", PermissionConstants.RoomManage);
    options.Conventions.AuthorizePage("/Admin/Maintenances", PermissionConstants.RoomManage);
    options.Conventions.AuthorizePage("/Admin/Bookings", PermissionConstants.BookingManage);
    options.Conventions.AuthorizePage("/Admin/Customers", PermissionConstants.BookingManage);
    options.Conventions.AuthorizePage("/Admin/Stays", PermissionConstants.StayManage);
    options.Conventions.AuthorizePage("/Admin/Services", PermissionConstants.ServiceManage);
    options.Conventions.AuthorizePage("/Admin/Invoices", PermissionConstants.BillingManage);
    options.Conventions.AuthorizePage("/Admin/Reviews", PermissionConstants.BillingManage);
    options.Conventions.AuthorizePage("/Admin/Reports", PermissionConstants.ReportView);
});
builder.Services.AddOpenApi();
builder.Services.AddSingleton<BookingStore>();
builder.Services.AddSingleton<StayServiceStore>();
builder.Services.AddSingleton<RoomMaintenanceStore>();
builder.Services.AddSingleton<BillingStore>();
builder.Services.AddScoped<AuthService>();

var sqlServerConnectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Missing SQL Server connection string (ConnectionStrings:DefaultConnection).");
builder.Services.AddDbContextFactory<HotelDbContext>(options =>
    options.UseSqlServer(sqlServerConnectionString)
           .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.PendingModelChangesWarning)));

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Admin/Login";
        options.LogoutPath = "/Admin/Login";
        options.AccessDeniedPath = "/Admin/Login";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
        options.Cookie.Name = "AureliaHotel.Auth";
        options.Cookie.HttpOnly = true;
    });

builder.Services.AddAuthorization(options =>
{
    foreach (var permission in PermissionConstants.All)
    {
        options.AddPolicy(permission, policy =>
            policy.RequireAssertion(context => context.User.HasPermission(permission)));
    }
});

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

var app = builder.Build();

// Tự động áp dụng migration và khởi tạo dữ liệu mẫu khi khởi động ứng dụng
using (var scope = app.Services.CreateScope())
{
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    try
    {
        var db = scope.ServiceProvider.GetRequiredService<HotelDbContext>();
        await db.Database.EnsureCreatedAsync();
        await DbSeeder.SeedAsync(db);
    }
    catch (Exception ex)
    {
        logger.LogWarning(ex, "Không thể tự động migrate/seed cơ sở dữ liệu khi khởi động.");
    }
}

app.UseForwardedHeaders();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseHttpsRedirection();
}

// Phục vụ file tĩnh trong wwwroot (css/user.css, js/site.js...)
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();

// Mở trang quản trị khi truy cập gốc "/"
app.MapGet("/", () => Results.Redirect("/Admin/Index"));

app.MapControllers();
app.MapRazorPages();

app.Run();

