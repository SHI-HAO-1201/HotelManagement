using HotelManagement.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.ClearProviders();
builder.Logging.AddConsole();

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddRazorPages();
builder.Services.AddOpenApi();
builder.Services.AddSingleton<BookingStore>();
builder.Services.AddSingleton<StayServiceStore>();
builder.Services.AddSingleton<BillingStore>();

// Bật khi nối database (kiểm tra tên ConnectionStrings trong appsettings.json)
// builder.Services.AddDbContext<HotelDbContext>(options =>
//     options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

// Phục vụ file tĩnh trong wwwroot (css/user.css, js/site.js...)
app.UseStaticFiles();

app.UseAuthorization();

// Mở trang quản trị khi truy cập gốc "/"
app.MapGet("/", () => Results.Redirect("/Admin/Index"));

app.MapControllers();
app.MapRazorPages();

app.Run();
