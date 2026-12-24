using HotelManagement.Data;
using HotelManagement.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace HotelManagement.Pages.Admin;

public class AmenitiesModel(HotelDbContext db) : PageModel
{
    public List<RoomTypeInventorySection> RoomTypes { get; private set; } = new();
    public List<string> InventoryCategories { get; private set; } = new();
    public List<Amenity> CatalogAmenities { get; private set; } = new();
    public List<RoomType> CatalogRoomTypes { get; private set; } = new();

    [TempData]
    public string? StatusMessage { get; set; }

    public async Task OnGetAsync() => await LoadAsync();

    public async Task<IActionResult> OnPostAddCatalogAmenityAsync(string name, string? description)
    {
        name = name?.Trim() ?? string.Empty;
        description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        if (name.Length is 0 or > 100 || (description is not null && description.Length > 255)) return BadRequest();

        if (await db.Amenities.AnyAsync(item => item.Name == name))
        {
            StatusMessage = "Tên tiện nghi đã tồn tại.";
            return RedirectToPage();
        }

        db.Amenities.Add(new Amenity { Name = name, Description = description });
        await db.SaveChangesAsync();
        StatusMessage = "Đã thêm tiện nghi vào danh mục.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostAssignCatalogAmenityAsync(int roomTypeId, int amenityId, int quantity)
    {
        if (roomTypeId <= 0 || amenityId <= 0 || quantity < 1) return BadRequest();
        if (!await db.RoomTypes.AnyAsync(item => item.Id == roomTypeId && item.IsActive)
            || !await db.Amenities.AnyAsync(item => item.Id == amenityId)) return NotFound();

        var assignment = await db.RoomTypeAmenities.FindAsync(roomTypeId, amenityId);
        if (assignment is null)
        {
            db.RoomTypeAmenities.Add(new RoomTypeAmenity
            {
                RoomTypeId = roomTypeId,
                AmenityId = amenityId,
                Quantity = quantity
            });
        }
        else
        {
            assignment.Quantity = quantity;
        }

        await db.SaveChangesAsync();
        StatusMessage = "Đã lưu tiện nghi cho hạng phòng.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostRemoveCatalogAmenityAsync(int roomTypeId, int amenityId)
    {
        var assignment = await db.RoomTypeAmenities.FindAsync(roomTypeId, amenityId);
        if (assignment is null) return NotFound();

        db.RoomTypeAmenities.Remove(assignment);
        await db.SaveChangesAsync();
        StatusMessage = "Đã gỡ tiện nghi khỏi hạng phòng.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostAddAsync(string roomTypeCode, string category, string name, int quantity, string unit, bool isEssential)
    {
        if (string.IsNullOrWhiteSpace(roomTypeCode) || string.IsNullOrWhiteSpace(category)
            || string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(unit) || quantity < 0)
            return BadRequest();

        var rooms = await db.Rooms.Include(room => room.InventoryItems).Include(room => room.RoomType)
            .Where(room => room.RoomType != null && room.RoomType.Code == roomTypeCode).ToListAsync();
        if (rooms.Count == 0) return NotFound();
        foreach (var room in rooms)
        {
            if (!room.InventoryItems.Any(item => item.Category == category && item.Name == name))
                room.InventoryItems.Add(new RoomInventoryAsset
                {
                    Category = category.Trim(), Name = name.Trim(), Quantity = quantity,
                    Unit = unit.Trim(), IsEssential = isEssential, Status = RoomInventoryStatus.NeedsAddition
                });
        }
        await db.SaveChangesAsync();
        StatusMessage = $"Đã thêm “{name.Trim()}” vào {rooms.Count} phòng {roomTypeCode}.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostEditAsync(string roomTypeCode, string oldCategory, string oldName, string category, string name, int quantity, string unit, bool isEssential)
    {
        if (string.IsNullOrWhiteSpace(roomTypeCode) || string.IsNullOrWhiteSpace(category)
            || string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(unit) || quantity < 0)
            return BadRequest();
        var items = await GetScopedItemsAsync(roomTypeCode, oldCategory, oldName);
        if (items.Count == 0) return NotFound();
        foreach (var item in items)
        {
            item.Category = category.Trim(); item.Name = name.Trim(); item.Quantity = quantity;
            item.Unit = unit.Trim(); item.IsEssential = isEssential;
        }
        await db.SaveChangesAsync();
        StatusMessage = $"Đã cập nhật “{name.Trim()}” cho {items.Count} phòng {roomTypeCode}.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteAsync(string roomTypeCode, string category, string name)
    {
        var items = await GetScopedItemsAsync(roomTypeCode, category, name);
        if (items.Count == 0) return NotFound();
        db.RoomInventoryAssets.RemoveRange(items);
        await db.SaveChangesAsync();
        StatusMessage = $"Đã xóa “{name}” khỏi {items.Count} phòng {roomTypeCode}.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostConfirmAddedAsync(string roomTypeCode, string category, string name)
    {
        if (string.IsNullOrWhiteSpace(roomTypeCode) || string.IsNullOrWhiteSpace(category) || string.IsNullOrWhiteSpace(name))
            return BadRequest();

        var items = await GetScopedItemsAsync(roomTypeCode, category, name);
        var pendingItems = items.Where(item => item.Status == RoomInventoryStatus.NeedsAddition).ToList();
        if (pendingItems.Count == 0) return NotFound();

        foreach (var item in pendingItems)
        {
            item.Status = RoomInventoryStatus.Installed;
            item.NeedsMaintenance = false;
        }

        await db.SaveChangesAsync();
        StatusMessage = $"Đã xác nhận bổ sung “{name}” cho {pendingItems.Count} phòng {roomTypeCode}. Vật dụng đã xuất hiện trong mục Bảo trì.";
        return RedirectToPage();
    }

    private async Task<List<RoomInventoryAsset>> GetScopedItemsAsync(string roomTypeCode, string category, string name) =>
        await db.RoomInventoryAssets.Where(item => item.Category == category && item.Name == name
            && item.Room != null && item.Room.RoomType != null && item.Room.RoomType.Code == roomTypeCode).ToListAsync();

    private async Task LoadAsync()
    {
        CatalogRoomTypes = await db.RoomTypes.AsNoTracking().Where(type => type.IsActive)
            .OrderBy(type => type.DisplayOrder).ThenBy(type => type.Name).ToListAsync();
        CatalogAmenities = await db.Amenities.AsNoTracking()
            .Include(amenity => amenity.RoomTypeAmenities)
            .ThenInclude(assignment => assignment.RoomType)
            .OrderBy(amenity => amenity.Name)
            .ToListAsync();

        var types = await db.RoomTypes.AsNoTracking().Where(type => type.IsActive).OrderBy(type => type.Name)
            .Select(type => new { type.Code, type.Name }).ToListAsync();
        var roomCounts = await db.Rooms.AsNoTracking().GroupBy(room => room.RoomType!.Code)
            .Select(group => new { Code = group.Key, Count = group.Count() }).ToListAsync();
        var rows = await db.RoomInventoryAssets.AsNoTracking()
            .Where(item => item.Room != null && item.Room.RoomType != null)
            .Select(item => new
            {
                RoomTypeCode = item.Room!.RoomType!.Code,
                item.Category, item.Name, item.Unit, item.IsEssential, item.Status, item.Quantity
            }).ToListAsync();
        InventoryCategories = rows.Select(row => row.Category)
            .Where(category => !string.IsNullOrWhiteSpace(category))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(category => category)
            .ToList();

        var displayOrder = new[] { "STANDARD", "SUPERIOR", "DELUXE", "PREMIER", "SUITE" };
        RoomTypes = types.OrderBy(type => Array.IndexOf(displayOrder, type.Code))
            .Select(type =>
        {
            var typeRows = rows.Where(row => row.RoomTypeCode == type.Code).ToList();
            var items = typeRows.GroupBy(row => new { row.Category, row.Name, row.Unit, row.IsEssential, row.Status })
                .Select(group => new InventoryAggregate(
                    type.Code, group.Key.Category, group.Key.Name, group.Key.Unit, group.Key.IsEssential, group.Key.Status,
                    group.Min(item => item.Quantity), group.Max(item => item.Quantity), group.Count()))
                .OrderBy(item => item.Category).ThenBy(item => item.Name).ToList();
            var groups = items.GroupBy(item => item.Category)
                .Select(group => new InventoryGroup(group.Key, group.ToList())).ToList();
            return new RoomTypeInventorySection(type.Code, type.Name,
                roomCounts.FirstOrDefault(count => count.Code == type.Code)?.Count ?? 0, groups);
        }).ToList();
    }
}

public sealed record RoomTypeInventorySection(string Code, string Name, int RoomCount, List<InventoryGroup> Groups);
public sealed record InventoryGroup(string Category, List<InventoryAggregate> Items);
public sealed record InventoryAggregate(string RoomTypeCode, string Category, string Name, string Unit, bool IsEssential, string Status, int MinQuantity, int MaxQuantity, int RoomCount)
{
    public string QuantityText => MinQuantity == MaxQuantity ? $"{MinQuantity} {Unit}" : $"{MinQuantity}–{MaxQuantity} {Unit}";
}
