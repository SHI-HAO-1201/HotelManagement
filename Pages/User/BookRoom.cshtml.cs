using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using HotelManagement.Data;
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
    public List<RoomCategoryItem> AllSelectableRooms { get; private set; } = new();
    public string? SuccessMessage { get; private set; }
    public int Nights => Math.Max(1, (CheckOut.Date - CheckIn.Date).Days);
    public decimal EstimatedTotal => (SelectedRoom?.PricePerNight ?? 0) * Nights;

    public async Task<IActionResult> OnGetAsync()
    {
        NormalizeDates();
        await LoadSelectableRoomsAsync();
        if (RoomNumber is null)
        {
            var defaultRoom = AllSelectableRooms.FirstOrDefault(r => r.IsAvailable) ?? AllSelectableRooms.FirstOrDefault();
            if (defaultRoom is null) return RedirectToPage("/User/Rooms");
            RoomNumber = int.Parse(defaultRoom.RoomNumber);
            RoomCode = defaultRoom.Code;
        }
        await LoadSelectedRoomAsync();
        if (SelectedRoom is null) return NotFound();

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
        await LoadSelectableRoomsAsync();
        await LoadSelectedRoomAsync();
        if (SelectedRoom is null) return NotFound();
        if (!ModelState.IsValid) return Page();

        var booking = store.CreateBooking(Input.FullName, Input.Phone, Input.Email, CheckIn,
            CheckOut, new[] { RoomNumber!.Value }, Input.Note, out var error);
        if (booking == null)
        {
            ModelState.AddModelError(string.Empty, error!);
            return Page();
        }

        SuccessMessage = $"Yêu cầu đã được gửi. Mã đặt phòng: {booking.BookingCode}. Khách sạn sẽ liên hệ xác nhận.";
        ModelState.Clear();
        Input = new BookingInput();
        return Page();
    }

    private void NormalizeDates()
    {
        if (CheckIn == default) CheckIn = DateTime.Today.AddDays(1);
        if (CheckOut <= CheckIn) CheckOut = CheckIn.AddDays(1);
    }

    private async Task LoadSelectableRoomsAsync()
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
            .OrderBy(r => int.Parse(r.RoomNumber))
            .ToList();

        foreach (var r in rooms)
        {
            var num = int.Parse(r.RoomNumber);
            r.IsUnderMaintenance = maintDb.Contains(num) || maintMem.Contains(num);
            r.IsAvailable = !unavailable.Contains(num) && !r.IsUnderMaintenance;
        }

        AllSelectableRooms = rooms;
    }

    private async Task LoadSelectedRoomAsync()
    {
        SelectedRoom = HotelRoomCatalog.GetIndividualHotelRooms()
            .FirstOrDefault(room => int.TryParse(room.RoomNumber, out var number) && number == RoomNumber &&
                (string.IsNullOrWhiteSpace(RoomCode) || string.Equals(room.Code, RoomCode, StringComparison.OrdinalIgnoreCase)));
        if (SelectedRoom is null) return;

var storedRoom = await db.Rooms.AsNoTracking().Include(room => room.InventoryItems).Include(room => room.RoomType)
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
