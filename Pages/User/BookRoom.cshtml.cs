using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using HotelManagement.Data;
using HotelManagement.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace HotelManagement.Pages.User;

public class BookRoomModel(BookingStore store, BillingStore billingStore, HotelDbContext db, RoomMaintenanceStore maintenanceStore) : PageModel
{
    [BindProperty(SupportsGet = true)] public int? RoomNumber { get; set; }
    [BindProperty(SupportsGet = true)] public string? RoomCode { get; set; }
    [BindProperty(SupportsGet = true)] public DateTime CheckIn { get; set; } = DateTime.Today.AddDays(1);
    [BindProperty(SupportsGet = true)] public DateTime CheckOut { get; set; } = DateTime.Today.AddDays(2);
    [BindProperty(SupportsGet = true)] public int Guests { get; set; }
    [BindProperty] public BookingInput Input { get; set; } = new();
    public RoomCategoryItem? SelectedRoom { get; private set; }
    public string? SelectedRoomImageUrl { get; private set; }
    public string? SelectedRoomImageAltText { get; private set; }
    public List<RoomChoice> RoomChoices { get; private set; } = new();
    public List<RoomTypeOption> RoomTypeOptions { get; private set; } = new();
    public bool HasSelectedCategory { get; private set; }
    public int SelectedCategoryAvailableCount { get; private set; }
    public string? SuccessMessage { get; private set; }
    public string? CleaningNotice { get; private set; }
    public int Nights => Math.Max(1, (CheckOut.Date - CheckIn.Date).Days);
    public decimal EstimatedTotal => (SelectedRoom?.PricePerNight ?? 0) * Nights;

    public async Task<IActionResult> OnGetAsync()
    {
        NormalizeDates();
        await LoadRoomTypeChoicesAsync();
        HasSelectedCategory = !string.IsNullOrWhiteSpace(RoomCode) || RoomNumber.HasValue;
        ResolveSelectedCategoryRoom();
        await LoadSelectedRoomAsync();
        if (SelectedRoom is null) return RedirectToPage("/User/Rooms");

        if (User.Identity?.IsAuthenticated == true)
        {
            if (string.IsNullOrWhiteSpace(Input.FullName))
                Input.FullName = User.FindFirstValue("display_name") ?? "";
            if (string.IsNullOrWhiteSpace(Input.Phone))
                Input.Phone = User.FindFirstValue("customer_phone") ?? "";
            if (string.IsNullOrWhiteSpace(Input.Email))
                Input.Email = User.FindFirstValue(ClaimTypes.Email);
        }

        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        NormalizeDates();
        await LoadRoomTypeChoicesAsync();
        HasSelectedCategory = !string.IsNullOrWhiteSpace(RoomCode) || RoomNumber.HasValue;
        ResolveSelectedCategoryRoom();
        await LoadSelectedRoomAsync();
        if (SelectedRoom is null) return NotFound();
        if (!ModelState.IsValid) return Page();

        var booking = store.CreateBooking(Input.FullName, Input.Phone, Input.Email, CheckIn,
            CheckOut, new[] { RoomNumber!.Value }, Input.Note, out var error, out _);
        if (booking == null)
        {
            ModelState.AddModelError(string.Empty, error!);
            return Page();
        }

        var invoice = billingStore.CreateBookingInvoice(booking, SelectedRoom.PricePerNight);
        TempData["FlashMessage"] = $"Đặt phòng thành công. Hóa đơn {invoice.InvoiceCode} đã được tạo; bạn có thể xác nhận thanh toán QR hoặc hủy đặt phòng tại đây.";
        return RedirectToPage("/User/Billing", new { Query = invoice.InvoiceCode });


    }

    private void NormalizeDates()
    {
        if (CheckIn == default) CheckIn = DateTime.Today.AddDays(1);
        if (CheckOut <= CheckIn) CheckOut = CheckIn.AddDays(1);
    }

    private async Task LoadRoomTypeChoicesAsync()
    {
        var inactiveCodes = await db.RoomTypes.AsNoTracking()
            .Where(t => !t.IsActive)
            .Select(t => t.Code)
            .ToListAsync();
        var inactiveSet = inactiveCodes.ToHashSet(StringComparer.OrdinalIgnoreCase);

        var unavailable = store.GetUnavailableRoomNumbers(CheckIn, CheckOut);
        var maintMem = maintenanceStore.GetRoomNumbers();
        var maintDb = store.GetRoomNumbersUnderMaintenance();

        var rooms = HotelRoomCatalog.GetIndividualHotelRooms()
            .Where(r => !inactiveSet.Contains(r.Code))
            .OrderBy(r => r.DisplayOrder)
            .ThenBy(r => int.Parse(r.RoomNumber))
            .ToList();

        var seasonalRates = await db.RoomPrices.AsNoTracking().Include(price => price.Room)
            .Where(price => price.IsSeasonal && price.IsActive && price.EffectiveFrom <= CheckIn.Date
                && (price.EffectiveTo == null || price.EffectiveTo >= CheckIn.Date))
            .ToListAsync();
        RoomPricing.ApplySeasonalRates(rooms, seasonalRates, CheckIn);

        foreach (var r in rooms)
        {
            var num = int.Parse(r.RoomNumber);
            r.IsUnderMaintenance = maintDb.Contains(num) || maintMem.Contains(num);
            r.IsAvailable = !unavailable.Contains(num) && !r.IsUnderMaintenance;
        }

        RoomChoices = rooms.Select(r => new RoomChoice(
            int.Parse(r.RoomNumber), r.Code, r.Name, r.VietnameseTitle, r.Badge,
            r.PricePerNight, r.MaxGuests, r.IsAvailable, r.IsUnderMaintenance)).ToList();
        RoomTypeOptions = rooms.GroupBy(r => r.Code, StringComparer.OrdinalIgnoreCase)
            .Select(group => new RoomTypeOption(group.Key, group.First().Name, group.First().Badge,
                group.Count(room => room.IsAvailable), group.Min(room => room.PricePerNight)))
            .ToList();
    }

    private void ResolveSelectedCategoryRoom()
    {
        if (RoomChoices.Count == 0) return;

        var selected = RoomNumber.HasValue
            ? RoomChoices.FirstOrDefault(room => room.RoomNumber == RoomNumber.Value
                && (string.IsNullOrWhiteSpace(RoomCode) || room.Code.Equals(RoomCode, StringComparison.OrdinalIgnoreCase)))
            : null;

        if (selected is null && !string.IsNullOrWhiteSpace(RoomCode))
        {
            selected = RoomChoices.FirstOrDefault(room => room.Code.Equals(RoomCode, StringComparison.OrdinalIgnoreCase) && room.IsAvailable)
                ?? RoomChoices.FirstOrDefault(room => room.Code.Equals(RoomCode, StringComparison.OrdinalIgnoreCase));
        }

        selected ??= RoomChoices.FirstOrDefault(room => room.IsAvailable) ?? RoomChoices[0];

        RoomNumber = selected.RoomNumber;
        RoomCode = selected.Code;
        SelectedCategoryAvailableCount = RoomChoices.Count(room => room.Code.Equals(selected.Code, StringComparison.OrdinalIgnoreCase) && room.IsAvailable);
    }

    private async Task LoadSelectedRoomAsync()
    {
        SelectedRoom = HotelRoomCatalog.GetIndividualHotelRooms()
            .FirstOrDefault(room => int.TryParse(room.RoomNumber, out var number) && number == RoomNumber &&
                (string.IsNullOrWhiteSpace(RoomCode) || string.Equals(room.Code, RoomCode, StringComparison.OrdinalIgnoreCase)));
        if (SelectedRoom is null) return;

        var defaultPhoto = RoomPhotoCatalog.GetForRoomNumber(SelectedRoom.RoomNumber);
        SelectedRoomImageUrl = defaultPhoto.Url;
        SelectedRoomImageAltText = defaultPhoto.AltText;

        var storedRoom = await db.Rooms.AsNoTracking()
            .Include(room => room.InventoryItems.Where(item => item.Status == RoomInventoryStatus.Installed))
            .Include(room => room.RoomType)
            .Include(room => room.GalleryImages)
            .FirstOrDefaultAsync(room => room.RoomNumber == SelectedRoom.RoomNumber);
        if (storedRoom?.RoomType is { IsActive: false })
        {
            SelectedRoom = null;
            return;
        }
        if (storedRoom is not null)
        {
            SelectedRoom.InventoryItems = storedRoom.InventoryItems.Select(item => new RoomInventoryItem(item.Category, item.Name, item.Quantity, item.Unit, item.IsEssential)).ToList();
            var coverImage = storedRoom.GalleryImages.OrderBy(image => image.SortOrder).FirstOrDefault();
            if (coverImage is not null && !string.IsNullOrWhiteSpace(coverImage.ImageUrl))
            {
                SelectedRoomImageUrl = coverImage.ImageUrl;
                SelectedRoomImageAltText = coverImage.AltText;
            }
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

public record RoomChoice(
    int RoomNumber, string Code, string Name, string VietnameseTitle, string Badge,
    decimal PricePerNight, int MaxGuests, bool IsAvailable, bool IsUnderMaintenance);

public record RoomTypeOption(string Code, string Name, string Badge, int AvailableCount, decimal StartingPrice);

public class BookingInput
{
    [Required(ErrorMessage = "Vui lòng nhập họ tên.")]
    [StringLength(120)] public string FullName { get; set; } = "";
    [Required(ErrorMessage = "Vui lòng nhập số điện thoại.")]
    [Phone(ErrorMessage = "Số điện thoại không hợp lệ.")] public string Phone { get; set; } = "";
    [EmailAddress(ErrorMessage = "Email không hợp lệ.")] public string? Email { get; set; }
    [StringLength(1000)] public string? Note { get; set; }
}
