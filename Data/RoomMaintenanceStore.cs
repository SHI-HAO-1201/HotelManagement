namespace HotelManagement.Data;

/// <summary>Tracks room and inventory maintenance for the current application instance.</summary>
public sealed class RoomMaintenanceStore
{
    private readonly object _sync = new();
    private readonly HashSet<int> _roomNumbers = new();
    private readonly HashSet<string> _inventoryItems = new(StringComparer.OrdinalIgnoreCase);

    public HashSet<int> GetRoomNumbers()
    {
        lock (_sync)
            return new HashSet<int>(_roomNumbers);
    }

    public bool SetMaintenance(int roomNumber, bool underMaintenance)
    {
        lock (_sync)
        {
            return underMaintenance
                ? _roomNumbers.Add(roomNumber)
                : _roomNumbers.Remove(roomNumber);
        }
    }

    public bool IsInventoryItemUnderMaintenance(int roomNumber, string category, string itemName)
    {
        lock (_sync)
            return _inventoryItems.Contains(BuildItemKey(roomNumber, category, itemName));
    }

    public void SetInventoryItemUnderMaintenance(int roomNumber, string category, string itemName, bool needsMaintenance)
    {
        var key = BuildItemKey(roomNumber, category, itemName);
        lock (_sync)
        {
            if (needsMaintenance)
                _inventoryItems.Add(key);
            else
                _inventoryItems.Remove(key);
        }
    }

    private static string BuildItemKey(int roomNumber, string category, string itemName) =>
        $"{roomNumber}|{category.Trim()}|{itemName.Trim()}";
}