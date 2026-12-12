namespace HotelManagement.Data;

/// <summary>
/// Supplies a distinct Unsplash room photo for each of the hotel's 60 physical rooms.
/// The IDs are stable so reseeding does not change the room gallery URLs.
/// </summary>
public static class RoomPhotoCatalog
{
    private static readonly string[] PhotoIds =
    [
        "1566665797739-1674de7a421a",
        "1611892440504-42a792e24d32",
        "1590490360182-c33d57733427",
        "1618773928121-c32242e63f39",
        "1595576508898-0ad5c879a061",
        "1582719508461-905c673771fd",
        "1566073771259-6a8506099945",
        "1542314831-068cd1dbfeeb",
        "1571896349842-33c89424de2d",
        "1596394516093-501ba68a0ba6",
        "1584132967334-10e028bd69f7",
        "1596436889106-be35e843f974",
        "1563911302283-d2bc129e7570",
        "1598300056393-4aac492f4344",
        "1602002418082-a4443e081dd1",
        "1578683010236-d716f9a3f461",
        "1561501900-3701fa6a0864",
        "1564501049412-61c2a3083791",
        "1592229505726-ca121723b8ef",
        "1520250497591-112f2f40a3f4",
        "1512917774080-9991f1c4c750",
        "1535827841776-24afc1e255ac",
        "1522708323590-d24dbb6b0267",
        "1505693416388-ac5ce068fe85",
        "1616594039964-ae9021a400a0",
        "1600607687939-ce8a6c25118c",
        "1600607687920-4e2a09cf159d",
        "1600566753086-00f18fb6b3ea",
        "1600566753190-17f0baa2a6c3",
        "1618220179428-22790b461013",
        "1616486029423-aaa4789e8c9a",
        "1618221195710-dd6b41faaea6",
        "1600210492486-724fe5c67fb0",
        "1615874959474-d609969a20ed",
        "1616486338812-3dadae4b4ace",
        "1586023492125-27b2c045efd7",
        "1554995207-c18c203602cb",
        "1524758631624-e2822e304c36",
        "1591088398332-8a7791972843",
        "1593696140826-c58b021acf8b",
        "1600566752355-35792bedcfea",
        "1598928506311-c55ded91a20c",
        "1552321554-5fefe8c9ef14",
        "1564078516393-cf04bd966897",
        "1596178065887-1198b6148b2b",
        "1606115915090-be18fea23ec7",
        "1590381105924-c72589b9ef3f",
        "1551882547-ff40c63fe5fa",
        "1513694203232-719a280e022f",
        "1560185008-b033106af5c3",
        "1511818966892-d7d671e672a2",
        "1790419683322-b08a7050c424",
        "1776500587913-6e55907a738e",
        "1790774888351-e3ee5deaf4f0",
        "1789121274510-8cafb2787337",
        "1741506131058-533fcf894483",
        "1673687782286-674e29c9bf9e",
        "1743410973740-153f463a74e0",
        "1713762523087-41019a875741",
        "1652161854125-1f5289c13eac",
    ];

    public static (string Url, string AltText) GetForRoomNumber(string roomNumber)
    {
        if (!int.TryParse(roomNumber, out var number))
            throw new ArgumentException("Room number must be numeric.", nameof(roomNumber));

        var floor = number / 100;
        var slot = number % 100;
        var index = (floor - 3) * 12 + slot - 1;
        if ((uint)index >= (uint)PhotoIds.Length)
            throw new ArgumentOutOfRangeException(nameof(roomNumber), "Room number is outside the catalog.");

        return (
            $"https://images.unsplash.com/photo-{PhotoIds[index]}?auto=format&fit=crop&w=1400&q=85",
            $"Ảnh phòng {roomNumber}");
    }
}
