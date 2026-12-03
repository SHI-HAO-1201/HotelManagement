using System.ComponentModel.DataAnnotations;
using HotelManagement.Data;
using HotelManagement.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace HotelManagement.Pages.User;

public class BookRoomModel(BookingStore store, HotelDbContext db, RoomMaintenanceStore maintenanceStore) : PageModel
{
    [BindProperty(SupportsGet = true)] public int? RoomNumber { get; set; }
    [BindProperty(SupportsGet = true)] public string? RoomCode { get; set; }
    [BindProperty(SupportsGet = true)] public DateTime CheckIn { get; set; } = DateTime.Today.AddDays(1);
    [BindProperty(SupportsGet = true)] public DateTime CheckOut { get; set; } = DateTime.Today.AddDays(2);
    [BindProperty(SupportsGet = true)] public int Guests { get; set; }
    [BindProperty] public BookingInput Input { get; set; } = new();
    public RoomCategoryItem? SelectedRoom { get; private set; }
    public string? SuccessMessage { get; private set; }
    public string? CleaningNotice { get; private set; }
    public int Nights => Math.Max(1, (CheckOut.Date - CheckIn.Date).Days);
    public decimal EstimatedTotal => (SelectedRoom?.PricePerNight ?? 0) * Nights;

    public async Task<IActionResult> OnGetAsync()
    {
        if (RoomNumber is null) return RedirectToPage("/User/Rooms");
        NormalizeDates();
        await LoadSelectedRoomAsync();
        return SelectedRoom is null ? NotFound() : Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        NormalizeDates();
        await LoadSelectedRoomAsync();
        if (SelectedRoom is null) return NotFound();
        if (!ModelState.IsValid) return Page();

        var booking = store.CreateBooking(Input.FullName, Input.Phone, Input.Email, CheckIn,
            CheckOut, new[] { RoomNumber!.Value }, Input.Note, out var error, out var warning);
        if (booking == null)
        {
            ModelState.AddModelError(string.Empty, error!);
            return Page();
        }

        SuccessMessage = $"Yêu cầu đã được gửi. Mã đặt phòng: {booking.BookingCode}. Khách sạn sẽ liên hệ xác nhận.";
        if (warning is not null) TempData["CleaningWarning"] = warning;
        ModelState.Clear();
        Input = new BookingInput();
        return Page();
    }

    private void NormalizeDates()
    {
        if (CheckIn == default) CheckIn = DateTime.Today.AddDays(1);
        if (CheckOut <= CheckIn) CheckOut = CheckIn.AddDays(1);
    }

    private async Task LoadSelectedRoomAsync()
    {
        SelectedRoom = HotelRoomCatalog.GetIndividualHotelRooms()
            .FirstOrDefault(room => int.TryParse(room.RoomNumber, out var number) && number == RoomNumber &&
                (string.IsNullOrWhiteSpace(RoomCode) || string.Equals(room.Code, RoomCode, StringComparison.OrdinalIgnoreCase)));
        if (SelectedRoom is null) return;

var storedRoom = await db.Rooms.AsNoTracking().Include(room => room.InventoryItems.Where(item => item.Status == RoomInventoryStatus.Installed)).Include(room => room.RoomType)
            .FirstOrDefaultAsync(room => room.RoomNumber == SelectedRoom.RoomNumber);
        if (storedRoom?.RoomType is { IsActive: false })
        {
            SelectedRoom = null;
            return;
        }
        if (storedRoom is not null)
        {
            SelectedRoom.InventoryItems = storedRoom.InventoryItems.Select(item => new RoomInventoryItem(item.Category, item.Name, item.Quantity, item.Unit, item.IsEssential)).ToList();
        }

        var seasonalRates = await db.RoomPrices.AsNoTracking().Include(price => price.Room)
            .Where(price => price.IsSeasonal && price.IsActive && price.EffectiveFrom <= CheckIn.Date
                && (price.EffectiveTo == null || price.EffectiveTo >= CheckIn.Date))
            .ToListAsync();
        RoomPricing.ApplySeasonalRates(new[] { SelectedRoom }, seasonalRates, CheckIn);

        var selectedRoomNumber = int.Parse(SelectedRoom.RoomNumber);
        var adjacentStay = await db.Stays.AsNoTracking().Include(stay => stay.Guests)
            .Where(stay => stay.RoomNumber == selectedRoomNumber
                && ((stay.Status == "CheckedOut" && stay.CleaningUntil > DateTime.UtcNow && stay.ActualCheckOut.HasValue)
                    || (stay.Status == "CheckedIn" && stay.ExpectedCheckOut == CheckIn.Date)))
            .FirstOrDefaultAsync();
        if (adjacentStay is not null && (adjacentStay.Status == "CheckedIn" || adjacentStay.ActualCheckOut!.Value.ToLocalTime().Date == CheckIn.Date))
        {
            var estimate = adjacentStay.CleaningUntil.HasValue
                ? $"dự kiến xong lúc {adjacentStay.CleaningUntil.Value.ToLocalTime():HH:mm}"
                : $"cần khoảng {Math.Clamp(15 + 10 * (Math.Max(1, adjacentStay.Guests.Count) - 1), 15, 60)} phút dọn sau khi khách trả";
            CleaningNotice = $"Phòng này có lượt lưu trú liền trước và có thể cần chờ dọn phòng ({estimate}). Bạn vẫn có thể gửi yêu cầu; khách sạn sẽ xác nhận giờ nhận phòng.";
        }
        var isBooked = store.GetUnavailableRoomNumbers(CheckIn, CheckOut).Contains(selectedRoomNumber);
        SelectedRoom.IsAvailable = !isBooked && !maintenanceStore.GetRoomNumbers().Contains(selectedRoomNumber);
        SelectedRoom.IsUnderMaintenance = store.GetRoomNumbersUnderMaintenance().Contains(selectedRoomNumber);
        SelectedRoom.IsAvailable = SelectedRoom.IsAvailable && !SelectedRoom.IsUnderMaintenance;
        if (Guests <= 0) Guests = SelectedRoom.MaxGuests;
    }
}

public class BookingInput
{
    [Required(ErrorMessage = "Vui lòng nhập họ tên.")]
    [StringLength(120)] public string FullName { get; set; } = "";
    [Required(ErrorMessage = "Vui lòng nhập số điện thoại.")]
    [Phone(ErrorMessage = "Số điện thoại không hợp lệ.")] public string Phone { get; set; } = "";
    [EmailAddress(ErrorMessage = "Email không hợp lệ.")] public string? Email { get; set; }
    [StringLength(1000)] public string? Note { get; set; }
}
