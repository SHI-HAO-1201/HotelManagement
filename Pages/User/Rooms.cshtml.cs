using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using HotelManagement.Data;

namespace HotelManagement.Pages.User;

public class RoomsModel(BookingStore bookingStore) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public DateTime CheckIn { get; set; } = DateTime.Today;

    [BindProperty(SupportsGet = true)]
    public DateTime CheckOut { get; set; } = DateTime.Today.AddDays(1);

    [BindProperty(SupportsGet = true)]
    public int Guests { get; set; }

    [BindProperty(SupportsGet = true)]
    public int Floor { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Category { get; set; } = "ALL";

    [BindProperty(SupportsGet = true)]
    public string? SortBy { get; set; }

    public List<RoomCategoryItem> Rooms { get; set; } = new();

    public void OnGet()
    {
        if (CheckIn < DateTime.Today) CheckIn = DateTime.Today;
        if (CheckOut <= CheckIn) CheckOut = CheckIn.AddDays(1);
        if (Floor is < 3 or > 7) Floor = 0;
        if (Guests is < 0 or > 5) Guests = 0;

        Category = Category?.Trim().ToUpperInvariant();
        if (Category is not ("ALL" or "STANDARD" or "SUPERIOR" or "DELUXE" or "PREMIER" or "SUITE"))
        {
            Category = "ALL";
        }

        if (SortBy is not (null or "" or "price_asc" or "price_desc" or "area_desc"))
        {
            SortBy = null;
        }

        var bookedRoomNumbers = bookingStore.Bookings
            .Where(b => b.Status != "Cancelled" && b.CheckIn.Date < CheckOut.Date && CheckIn.Date < b.CheckOut.Date)
            .SelectMany(b => b.Details)
            .Select(d => d.RoomNumber)
            .ToHashSet();
        var allRooms = GetIndividualHotelRooms();
        foreach (var room in allRooms)
        {
            room.IsAvailable = !bookedRoomNumbers.Contains(int.Parse(room.RoomNumber));
        }

        var query = allRooms.AsEnumerable();

        if (Guests > 0)
        {
            query = Guests == 5
                ? query.Where(r => r.IsFamilyRoom)
                : query.Where(r => r.MaxGuests == Guests);
        }

        if (Floor != 0)
        {
            query = query.Where(r => r.Floor == Floor);
        }

        if (!string.IsNullOrWhiteSpace(Category) && Category != "ALL")
        {
            query = query.Where(r => r.Code.Equals(Category, StringComparison.OrdinalIgnoreCase));
        }

        query = SortBy switch
        {
            "price_asc" => query.OrderBy(r => r.PricePerNight),
            "price_desc" => query.OrderByDescending(r => r.PricePerNight),
            "area_desc" => query.OrderByDescending(r => r.AreaSqm),
            _ => query.OrderBy(r => r.DisplayOrder)
        };

        Rooms = query.ToList();
    }

    public static List<RoomCategoryItem> GetHotelRooms() => new()
    {
        new RoomCategoryItem
        {
            DisplayOrder = 1,
            Code = "STANDARD",
            Badge = "STANDARD",
            Name = "Standard City View",
            VietnameseTitle = "Tiêu chuẩn hướng phố",
            FloorRange = "Tầng 3 – 7",
            TotalRooms = 10,
            AvailableRooms = 10,
            AreaSqm = 22,
            CapacityText = "2 người lớn",
            MaxGuests = 2,
            BedConfig = "1 giường đôi 1m8",
            ViewDescription = "Hướng phố thoáng sáng, cửa sổ lớn",
            PricePerNight = 800_000,
            PriceRangeText = "700.000đ – 900.000đ",
            VisualTheme = "suite-visual-1",
            IconClass = "bi-building",
            Highlights = new()
            {
                "Cửa sổ lớn đón sáng tự nhiên",
                "Smart TV 43 inch, điều hòa 2 chiều",
                "Tủ lạnh mini, két sắt, ấm siêu tốc",
                "Phòng tắm đứng vách kính, máy sấy tóc"
            }
        },
        new RoomCategoryItem
        {
            DisplayOrder = 2,
            Code = "SUPERIOR",
            Badge = "SUPERIOR",
            Name = "Superior City View",
            VietnameseTitle = "Hạng trên hướng phố",
            FloorRange = "Tầng 3 – 7",
            TotalRooms = 10,
            AvailableRooms = 10,
            AreaSqm = 24,
            CapacityText = "2 người lớn + 1 trẻ em",
            MaxGuests = 3,
            BedConfig = "1 giường đôi 1m8 + 1 giường phụ 1m4 cho trẻ em",
            ViewDescription = "Mặt thoáng hướng phố, cửa sổ rộng / ban công nhỏ",
            PricePerNight = 980_000,
            PriceRangeText = "850.000đ – 1.100.000đ",
            VisualTheme = "suite-visual-1",
            IconClass = "bi-window-sidebar",
            Highlights = new()
            {
                "Cửa sổ rộng hoặc ban công nhỏ thoáng gió",
                "Bàn làm việc riêng & ghế thư giãn",
                "Smart TV 43 inch, minibar, két sắt",
                "Phòng tắm đứng vách kính đầy đủ tiện nghi"
            }
        },
        new RoomCategoryItem
        {
            DisplayOrder = 3,
            Code = "DELUXE",
            Badge = "DELUXE • BÁN CHẠY",
            Name = "Deluxe Partial Ocean View",
            VietnameseTitle = "Cao cấp hướng biển xéo",
            FloorRange = "Tầng 3 – 7",
            TotalRooms = 20,
            AvailableRooms = 20,
            AreaSqm = 26,
            CapacityText = "2 người lớn + 1 trẻ em",
            MaxGuests = 3,
            BedConfig = "1 giường đôi 1m8 + 1 giường phụ 1m4 cho trẻ em",
            ViewDescription = "Ban công riêng có bàn ghế ngắm biển",
            PricePerNight = 1_200_000,
            PriceRangeText = "1.050.000đ – 1.350.000đ",
            VisualTheme = "suite-visual-2",
            IconClass = "bi-tsunami",
            Highlights = new()
            {
                "Ban công riêng bố trí bàn ghế ngắm biển",
                "Smart TV 50 inch, minibar, két sắt",
                "Bàn trang điểm / làm việc, tủ áo lớn",
                "Phòng tắm đứng vách kính rộng rãi"
            }
        },
        new RoomCategoryItem
        {
            DisplayOrder = 4,
            Code = "PREMIER",
            Badge = "PREMIER OCEAN",
            Name = "Premier Ocean Front",
            VietnameseTitle = "Hạng sang trực diện biển",
            FloorRange = "Tầng 3 – 7",
            TotalRooms = 15,
            AvailableRooms = 15,
            AreaSqm = 30,
            CapacityText = "2 người lớn + 1 trẻ em",
            MaxGuests = 3,
            BedConfig = "1 giường King 2m + 1 giường phụ 1m4 cho trẻ em",
            ViewDescription = "Mặt tiền trực diện biển, ban công lớn",
            PricePerNight = 1_480_000,
            PriceRangeText = "1.300.000đ – 1.650.000đ",
            VisualTheme = "suite-visual-2",
            IconClass = "bi-sunrise",
            Highlights = new()
            {
                "Ban công lớn nhìn thẳng trực diện ra biển",
                "Sofa nhỏ đọc sách cạnh cửa kính lớn",
                "Smart TV 55 inch, áo choàng tắm cao cấp",
                "Phòng tắm đứng + bồn rửa mặt đá sang trọng"
            }
        },
        new RoomCategoryItem
        {
            DisplayOrder = 5,
            Code = "SUITE",
            Badge = "VIP SUITE",
            Name = "Ocean Front Family / VIP Suite",
            VietnameseTitle = "Phòng gia đình / VIP góc biển",
            FloorRange = "Tầng 3 – 7 (Căn góc)",
            TotalRooms = 5,
            AvailableRooms = 5,
            AreaSqm = 42,
            CapacityText = "4 người lớn",
            MaxGuests = 4,
            BedConfig = "2 giường đôi 1m8 + sofa giường 1m4",
            ViewDescription = "Vị trí góc 2 mặt thoáng, ban công panorama ôm trọn biển",
            PricePerNight = 2_150_000,
            PriceRangeText = "1.800.000đ – 2.500.000đ",
            VisualTheme = "suite-visual-3",
            IconClass = "bi-gem",
            Highlights = new()
            {
                "Ban công góc panorama 2 mặt thoáng hướng biển",
                "Bồn tắm nằm cạnh cửa sổ ngắm biển",
                "Khu tiếp khách riêng có sofa lớn & bàn trà",
                "Smart TV 65 inch, máy pha cà phê viên nén"
            }
        }
    };

    public static List<RoomCategoryItem> GetIndividualHotelRooms()
    {
        var categories = GetHotelRooms();
        var individualRooms = new List<RoomCategoryItem>();

        foreach (var category in categories)
        {
            var roomSlots = category.Code switch
            {
                "STANDARD" => new[] { 1, 2 },
                "SUPERIOR" => new[] { 3, 4 },
                "DELUXE" => new[] { 5, 6, 7, 8 },
                "PREMIER" => new[] { 9, 10, 11 },
                "SUITE" => new[] { 12 },
                _ => Array.Empty<int>()
            };

            var fourGuestRoomCount = category.Code switch
            {
                "STANDARD" => 2,
                "SUPERIOR" => 2,
                "DELUXE" => 3,
                "PREMIER" => 8,
                _ => 0
            };

            var singleRoomCount = category.Code switch
            {
                "STANDARD" => 3,
                "SUPERIOR" => 2,
                "DELUXE" => 2,
                "PREMIER" => 1,
                _ => 0
            };

            var twoGuestRoomCount = category.Code switch
            {
                "SUPERIOR" => 3,
                "DELUXE" => 6,
                "PREMIER" => 2,
                _ => 0
            };

            var familyRoomCount = category.Code switch
            {
                "SUPERIOR" => 1,
                "DELUXE" => 2,
                "PREMIER" => 1,
                "SUITE" => 5,
                _ => 0
            };

            var roomIndex = 0;
            for (var floor = 3; floor <= 7; floor++)
            {
                foreach (var slot in roomSlots)
                {
                    roomIndex++;
                    var roomNumber = floor * 100 + slot;
                    var isFourGuestRoom = roomIndex <= fourGuestRoomCount;
                    var isSingleRoom = !isFourGuestRoom && roomIndex <= fourGuestRoomCount + singleRoomCount;
                    var isTwoGuestRoom = !isFourGuestRoom
                        && !isSingleRoom
                        && ((category.Code == "STANDARD" && roomIndex > fourGuestRoomCount + singleRoomCount)
                            || roomIndex <= fourGuestRoomCount + singleRoomCount + twoGuestRoomCount);
                    var isFamilyRoom = roomIndex > fourGuestRoomCount + singleRoomCount + twoGuestRoomCount
                        && roomIndex <= fourGuestRoomCount + singleRoomCount + twoGuestRoomCount + familyRoomCount;
                    var fourGuestPrice = category.Code switch
                    {
                        "STANDARD" => 900_000m,
                        "SUPERIOR" => 1_100_000m,
                        "DELUXE" => 1_350_000m,
                        "PREMIER" => 1_700_000m,
                        _ => category.PricePerNight
                    };
                    var familyPrice = category.Code switch
                    {
                        "SUPERIOR" => 1_450_000m,
                        "DELUXE" => 1_650_000m,
                        "PREMIER" => 1_950_000m,
                        "SUITE" => 2_450_000m,
                        _ => category.PricePerNight
                    };
                    var singlePrice = category.Code switch
                    {
                        "STANDARD" => 650_000m,
                        "SUPERIOR" => 800_000m,
                        "DELUXE" => 1_000_000m,
                        "PREMIER" => 1_300_000m,
                        _ => category.PricePerNight
                    };
                    var fourGuestPriceRange = category.Code switch
                    {
                        "STANDARD" => "900.000đ – 1.000.000đ",
                        "SUPERIOR" => "1.100.000đ – 1.300.000đ",
                        "DELUXE" => "1.350.000đ – 1.550.000đ",
                        "PREMIER" => "1.700.000đ – 1.950.000đ",
                        _ => category.PriceRangeText
                    };
                    var familyPriceRange = category.Code switch
                    {
                        "SUPERIOR" => "1.400.000đ – 1.600.000đ",
                        "DELUXE" => "1.600.000đ – 1.850.000đ",
                        "PREMIER" => "1.900.000đ – 2.200.000đ",
                        "SUITE" => "2.300.000đ – 2.800.000đ",
                        _ => category.PriceRangeText
                    };
                    var singlePriceRange = category.Code switch
                    {
                        "STANDARD" => "650.000đ – 750.000đ",
                        "SUPERIOR" => "800.000đ – 900.000đ",
                        "DELUXE" => "1.000.000đ – 1.150.000đ",
                        "PREMIER" => "1.300.000đ – 1.450.000đ",
                        _ => category.PriceRangeText
                    };
                    var fourGuestBedConfig = category.Code switch
                    {
                        "STANDARD" => "2 giường đôi 1m8, phù hợp gia đình",
                        "SUPERIOR" => "2 giường đôi 1m8, phù hợp gia đình",
                        "DELUXE" => "2 giường đôi 1m8, ban công hướng biển",
                        "PREMIER" => "2 giường King 2m, ban công trực diện biển",
                        _ => category.BedConfig
                    };
                    var familyBedConfig = category.Code switch
                    {
                        "SUPERIOR" => "2 giường đôi 1m8 + giường phụ 1m4 (tối đa 5 khách)",
                        "DELUXE" => "2 giường đôi 1m8 + sofa giường 1m4 (tối đa 5 khách)",
                        "PREMIER" => "2 giường đôi 2m + sofa giường 1m4 (tối đa 5 khách)",
                        "SUITE" => "2 giường đôi 1m8 + sofa giường 1m4 (tối đa 6 khách)",
                        _ => category.BedConfig
                    };
                    var singleBedConfig = category.Code switch
                    {
                        "STANDARD" => "1 giường đơn 1m4",
                        "SUPERIOR" => "1 giường đôi 1m8",
                        "DELUXE" => "1 giường Queen 1m8",
                        "PREMIER" => "1 giường King 2m",
                        _ => category.BedConfig
                    };
                    var twoGuestBedConfig = category.Code switch
                    {
                        "STANDARD" => roomIndex % 2 == 0 ? "2 giường đơn 1m4" : "1 giường đôi 1m8",
                        "SUPERIOR" => roomIndex % 2 == 0 ? "2 giường đơn 1m4" : "1 giường đôi 1m8",
                        "DELUXE" => roomIndex % 2 == 0 ? "2 giường đơn 1m4" : "1 giường đôi 1m8",
                        "PREMIER" => roomIndex % 2 == 0 ? "2 giường đơn 1m4" : "1 giường đôi 2m",
                        _ => category.BedConfig
                    };
                    var priceStep = category.Code switch
                    {
                        "STANDARD" => 25_000m,
                        "SUPERIOR" => 40_000m,
                        "DELUXE" => 60_000m,
                        "PREMIER" => 80_000m,
                        _ => 100_000m
                    };
                    var areaPriceTier = roomIndex % 3 - 1;
                    var baseRoomPrice = isFamilyRoom
                        ? familyPrice
                        : isFourGuestRoom
                            ? fourGuestPrice
                            : isSingleRoom ? singlePrice : category.PricePerNight;
                    var floorPriceAdjustment = (floor - 3) * 20_000m;
                    var roomPrice = baseRoomPrice + areaPriceTier * priceStep + floorPriceAdjustment;
                    var guestAreaAdjustment = isSingleRoom ? -4 : isFamilyRoom ? 4 : isFourGuestRoom ? 2 : 0;
                    var roomArea = Math.Max(16, category.AreaSqm + guestAreaAdjustment + areaPriceTier * 2);

                    var individualRoom = new RoomCategoryItem
                    {
                        DisplayOrder = category.DisplayOrder * 1000 + roomNumber,
                        Code = category.Code,
                        Badge = isFamilyRoom
                            ? $"{category.Badge} • GIA ĐÌNH"
                            : isSingleRoom ? $"{category.Badge} • PHÒNG ĐƠN" : category.Badge,
                        Name = category.Name,
                        VietnameseTitle = category.VietnameseTitle,
                        FloorRange = category.FloorRange,
                        TotalRooms = category.TotalRooms,
                        AvailableRooms = category.AvailableRooms,
                        RoomNumber = roomNumber.ToString(),
                        Floor = floor,
                        IsAvailable = true,
                        AreaSqm = roomArea,
                        CapacityText = isFamilyRoom
                            ? category.Code == "SUITE" ? "6 khách (phòng gia đình)" : "5 khách (phòng gia đình)"
                            : isFourGuestRoom
                                ? "4 người"
                                : isSingleRoom
                                ? "1 người lớn (phòng đơn)"
                                : isTwoGuestRoom ? "2 người" : category.CapacityText,
                        MaxGuests = isFamilyRoom
                            ? category.Code == "SUITE" ? 6 : 5
                            : isFourGuestRoom ? 4 : isSingleRoom ? 1 : isTwoGuestRoom ? 2 : category.MaxGuests,
                        IsFamilyRoom = isFamilyRoom,
                        BedConfig = isFamilyRoom
                            ? familyBedConfig
                            : isFourGuestRoom
                                ? fourGuestBedConfig
                                : isSingleRoom
                                    ? singleBedConfig
                                    : isTwoGuestRoom ? twoGuestBedConfig : category.BedConfig,
                        ViewDescription = category.ViewDescription,
                        PricePerNight = roomPrice,
                        PriceRangeText = isFamilyRoom
                            ? familyPriceRange
                            : isFourGuestRoom
                                ? fourGuestPriceRange
                                : isSingleRoom ? singlePriceRange : category.PriceRangeText,
                        VisualTheme = category.VisualTheme,
                        IconClass = category.IconClass,
                        BedroomCount = category.Code == "SUITE" ? 2 : 1,
                        HasKitchen = category.Code == "SUITE",
                        HasTV = true,
                        HasWashingMachine = category.Code == "SUITE",
                        HasRangeHood = category.Code == "SUITE",
                        BathroomCount = category.Code == "SUITE" ? 2 : 1,
                        Highlights = new List<string>(category.Highlights)
                    };
                    individualRoom.BedCount = CountBeds(individualRoom.BedConfig);
                    individualRoom.InventoryItems = BuildInventoryItems(individualRoom);
                    individualRooms.Add(individualRoom);
                }
            }
        }

        return individualRooms;
    }

    private static List<RoomInventoryItem> BuildInventoryItems(RoomCategoryItem room)
    {
        var beds = room.BedConfig.Contains("2 giường", StringComparison.OrdinalIgnoreCase) ? 2 : 1;
        var isSuite = room.Code == "SUITE";
        var isFamily = room.IsFamilyRoom;
        var drinkware = room.MaxGuests;

        var items = new List<RoomInventoryItem>
        {
            new("Phòng ngủ", "Giường theo cấu hình phòng", beds, "cái"),
            new("Phòng ngủ", "Đệm", beds, "cái"),
            new("Phòng ngủ", "Bộ chăn ga", beds, "bộ"),
            new("Phòng ngủ", "Gối", room.MaxGuests * 2, "cái"),
            new("Phòng ngủ", "Tủ đầu giường", beds, "cái"),
            new("Phòng ngủ", "Tủ quần áo", 1, "cái"),
            new("Phòng ngủ", "Móc treo quần áo", isFamily ? 12 : 8, "cái"),
            new("Phòng ngủ", "Bàn làm việc / trang điểm", 1, "cái"),
            new("Phòng ngủ", "Ghế", isSuite ? 2 : 1, "cái"),
            new("Phòng ngủ", "Kệ để hành lý", 1, "cái"),
            new("Phòng ngủ", "Gương toàn thân", 1, "cái"),
            new("Phòng ngủ", "Rèm cửa", 2, "bộ"),
            new("Phòng ngủ", "Đèn ngủ", Math.Max(2, beds * 2), "cái"),
            new("Phòng ngủ", "Thùng rác", 1, "cái"),
            new("Điện tử & điện", "Smart TV", 1, "cái"),
            new("Điện tử & điện", "Điều hòa", 1, "cái"),
            new("Điện tử & điện", "Điều khiển TV", 1, "cái"),
            new("Điện tử & điện", "Điều khiển điều hòa", 1, "cái"),
            new("Điện tử & điện", "Tủ lạnh mini", 1, "cái"),
            new("Điện tử & điện", "Két sắt điện tử", 1, "cái"),
            new("Điện tử & điện", "Ấm siêu tốc", 1, "cái"),
            new("Điện tử & điện", "Điện thoại bàn", 1, "cái"),
            new("Đồ dùng phục vụ khách", "Cốc uống nước", drinkware, "cái"),
            new("Đồ dùng phục vụ khách", "Ly uống trà / cà phê", drinkware, "cái"),
            new("Đồ dùng phục vụ khách", "Khay trà", 1, "cái"),
            new("Đồ dùng phục vụ khách", "Chai nước suối bổ sung mỗi ngày", 2, "chai/ngày"),
            new("Phòng tắm", "Bồn cầu", room.BathroomCount, "cái"),
            new("Phòng tắm", "Bồn rửa mặt", isSuite ? 2 : 1, "cái"),
            new("Phòng tắm", "Vòi sen và bộ trộn nước", room.BathroomCount, "bộ"),
            new("Phòng tắm", "Gương phòng tắm", room.BathroomCount, "cái"),
            new("Phòng tắm", "Máy sấy tóc", 1, "cái"),
            new("Phòng tắm", "Khăn tắm", room.MaxGuests + 1, "cái"),
            new("Phòng tắm", "Khăn mặt", room.MaxGuests + 1, "cái"),
            new("Phòng tắm", "Khăn tay", 2, "cái"),
            new("Phòng tắm", "Thảm chân", 1, "cái"),
            new("Phòng tắm", "Cốc đánh răng", drinkware, "cái"),
            new("Phòng tắm", "Bộ amenities (xà phòng, dầu gội, sữa tắm)", room.MaxGuests, "bộ"),
            new("Phòng tắm", "Giấy vệ sinh dự phòng", 2, "cuộn"),
            new("Phòng tắm", "Thùng rác phòng tắm", 1, "cái"),
            new("An toàn & tiện ích", "Khóa cửa thẻ từ", 1, "bộ"),
            new("An toàn & tiện ích", "Mắt thần cửa", 1, "cái"),
            new("An toàn & tiện ích", "Đầu báo khói", 1, "cái"),
            new("An toàn & tiện ích", "Đầu phun chữa cháy tự động", 1, "cái"),
            new("An toàn & tiện ích", "Sơ đồ thoát hiểm", 1, "tờ")
        };

        if (room.Code != "STANDARD")
        {
            items.Add(new("Ban công", "Bàn ban công", 1, "cái"));
            items.Add(new("Ban công", "Ghế ban công", 2, "cái"));
        }

        if (isFamily)
        {
            items.Add(new("Phòng ngủ", "Sofa giường / giường phụ", 1, "cái"));
        }

        if (isSuite)
        {
            items.Add(new("Phòng bếp", "Bếp nấu", 1, "bộ"));
            items.Add(new("Phòng bếp", "Máy hút mùi", 1, "cái"));
            items.Add(new("Phòng bếp", "Chậu rửa và vòi nước", 1, "bộ"));
            items.Add(new("Phòng bếp", "Tủ lạnh", 1, "cái"));
            items.Add(new("Phòng bếp", "Lò vi sóng", 1, "cái"));
            items.Add(new("Giặt ủi", "Máy giặt", 1, "cái"));
            items.Add(new("Phòng tắm", "Bồn tắm nằm", 1, "cái"));
            items.Add(new("Điện tử & điện", "Máy pha cà phê", 1, "cái"));
            items.Add(new("Phòng khách", "Sofa tiếp khách", 1, "bộ"));
            items.Add(new("Phòng khách", "Bàn trà", 1, "cái"));
        }

        return items;
    }

    private static int CountBeds(string bedConfig) => bedConfig
        .Split('+', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
        .Where(part => part.Contains("giường", StringComparison.OrdinalIgnoreCase))
        .Sum(part =>
        {
            var firstWord = part.Split(' ', StringSplitOptions.RemoveEmptyEntries)[0];
            return int.TryParse(firstWord, out var count) ? count : 1;
        });
}

public class RoomCategoryItem
{
    public int DisplayOrder { get; set; }
    public string Code { get; set; } = "";
    public string Badge { get; set; } = "";
    public string Name { get; set; } = "";
    public string VietnameseTitle { get; set; } = "";
    public string FloorRange { get; set; } = "";
    public int TotalRooms { get; set; }
    public int AvailableRooms { get; set; }
    public string RoomNumber { get; set; } = "";
    public int Floor { get; set; }
    public bool IsAvailable { get; set; }
    public bool IsFamilyRoom { get; set; }
    public int AreaSqm { get; set; }
    public string CapacityText { get; set; } = "";
    public int MaxGuests { get; set; }
    public int BedroomCount { get; set; } = 1;
    public int BedCount { get; set; }
    public int BathroomCount { get; set; } = 1;
    public bool HasKitchen { get; set; }
    public bool HasTV { get; set; }
    public bool HasWashingMachine { get; set; }
    public bool HasRangeHood { get; set; }
    public string BedConfig { get; set; } = "";
    public string ViewDescription { get; set; } = "";
    public decimal PricePerNight { get; set; }
    public string PriceRangeText { get; set; } = "";
    public string VisualTheme { get; set; } = "suite-visual-1";
    public string IconClass { get; set; } = "bi-door-open";
    public List<string> Highlights { get; set; } = new();
    public List<RoomInventoryItem> InventoryItems { get; set; } = new();
}

public record RoomInventoryItem(string Category, string Name, int Quantity, string Unit);
