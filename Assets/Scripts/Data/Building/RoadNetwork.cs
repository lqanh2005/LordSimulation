using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// GDD 3.3.1 Road Connectivity: "Building phải có kết nối logistics tới Road Network / Storage để hoạt động."
///
/// Luật đang áp dụng:
/// - Trung tâm (hub) là Tòa thị chính — kho trung tâm của thành.
/// - MỌI công trình cần nối đường (trừ Đường, Tòa thị chính, Lửa trại, trang trí — xem <see cref="RequiresRoad"/>):
///   nhà không nối thì không ai vào ở, chỗ làm / Phòng khám / Trường / Trạm cách ly không nhận người,
///   công trình sản xuất không ra hàng, Giếng không cấp nước (<see cref="IsLinked(in BuildingData)"/>).
/// - Một công trình được nối nếu chạm trực tiếp Tòa thị chính, hoặc chạm một ô đường thuộc mạng đường
///   nối liền (4 hướng) tới Tòa thị chính.
/// - Trước khi có Tòa thị chính đã xây xong (khu định cư sơ khai) thì mọi công trình coi như đã nối
///   và cư dân còn được đi trên cỏ; có Tòa thị chính rồi thì cư dân CHỈ đi trên đường (<see cref="RoadOnlyMovement"/>).
/// Kết quả được cache, tính lại khi có công trình được đặt / phá / tải save (MarkDirty).
/// </summary>
public static class RoadNetwork
{
    private static readonly HashSet<ushort> Connected = new HashSet<ushort>();
    private static readonly HashSet<Vector2Int> RoadCells = new HashSet<Vector2Int>();
    private static readonly HashSet<Vector2Int> Reached = new HashSet<Vector2Int>();
    private static readonly Queue<Vector2Int> Frontier = new Queue<Vector2Int>();
    private static readonly Vector2Int[] Dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

    private static bool _dirty = true;
    private static bool _hasHub;
    private static int _lastCount = -1;

    /// <summary>Có thể tắt yêu cầu nối đường (vd. để test cân bằng).</summary>
    public static bool Enabled = true;

    public static bool HasHub => _hasHub;

    // Mảng công trình của ván đang chơi (BuildingManager tự gắn) — để tra nối đường mà không cần truyền mảng
    private static BuildingManager _bound;

    public static void Bind(BuildingManager manager)
    {
        _bound = manager;
        MarkDirty();
    }

    public static void Unbind(BuildingManager manager)
    {
        if (_bound == manager)
            _bound = null;
    }

    /// <summary>Tăng mỗi lần mạng đường đổi (đặt / phá / tải save) — PlacementManager dùng để ghép lại hình ô đường.</summary>
    public static int Version { get; private set; }

    public static void MarkDirty()
    {
        _dirty = true;
        Version++;
    }

    // Project tắt Domain Reload: không giữ mạng đường của lần Play trước
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Connected.Clear();
        _dirty = true;
        _hasHub = false;
        _lastCount = -1;
        _bound = null;
        Enabled = true;
    }

    /// <summary>Công trình phải nối đường mới hoạt động / nhận người.</summary>
    public static bool RequiresRoad(BuildingType type) =>
        type != BuildingType.None
        && type != BuildingType.Road
        && type != BuildingType.CityHall
        && type != BuildingType.Campfire      // chỗ vô gia cư tụ tập, dựng tạm ở đâu cũng được
        && type != BuildingType.Furnace       // Lò sưởi: bản nâng cấp của Lửa trại
        && !BuildingEffectRules.IsDecoration(type);

    /// <summary>
    /// Đã có Tòa thị chính xây xong -> cư dân chỉ được đi trên đường (và trong công trình xuất phát / đích).
    /// </summary>
    public static bool RoadOnlyMovement
    {
        get
        {
            if (!Enabled || _bound == null)
                return false;
            EnsureUpToDate(_bound.allBuildings, _bound.activeCount);
            return _hasHub;
        }
    }

    /// <summary>Tra nối đường theo mảng công trình đã gắn (O(1) sau lần dựng cache). Chưa gắn = coi như đã nối.</summary>
    public static bool IsLinked(in BuildingData b)
    {
        if (!Enabled || _bound == null || !RequiresRoad(b.buildingType))
            return true;
        EnsureUpToDate(_bound.allBuildings, _bound.activeCount);
        return !_hasHub || Connected.Contains(b.buildingID);
    }

    /// <summary>Như <see cref="IsLinked(in BuildingData)"/> nhưng với mảng công trình truyền vào.</summary>
    public static bool IsLinked(BuildingData[] buildings, int count, in BuildingData b)
    {
        if (!Enabled || buildings == null || !RequiresRoad(b.buildingType))
            return true;
        EnsureUpToDate(buildings, count);
        return !_hasHub || Connected.Contains(b.buildingID);
    }

    public static bool IsConnected(BuildingManager manager, ushort buildingId)
    {
        if (manager == null)
            return true;
        return IsConnected(manager.allBuildings, manager.activeCount, buildingId);
    }

    public static bool IsConnected(BuildingData[] buildings, int count, ushort buildingId)
    {
        if (!Enabled || buildings == null)
            return true;

        EnsureUpToDate(buildings, count);
        if (!_hasHub)
            return true;

        for (int i = 0; i < count; i++)
        {
            if (buildings[i].buildingID != buildingId)
                continue;
            return !RequiresRoad(buildings[i].buildingType) || Connected.Contains(buildingId);
        }
        return true;
    }

    private static void EnsureUpToDate(BuildingData[] buildings, int count)
    {
        if (!_dirty && count == _lastCount)
            return;

        _dirty = false;
        _lastCount = count;
        Rebuild(buildings, count);
    }

    private static void Rebuild(BuildingData[] buildings, int count)
    {
        Connected.Clear();
        RoadCells.Clear();
        Reached.Clear();
        Frontier.Clear();
        _hasHub = false;

        for (int i = 0; i < count; i++)
        {
            ref BuildingData b = ref buildings[i];
            if (!b.isAllocated || b.buildingState == BuildingState.Destroyed)
                continue;
            if (b.buildingType == BuildingType.Road)
                RoadCells.Add(new Vector2Int(b.coordX, b.coordY));
            else if (IsActiveHub(in b))
                _hasHub = true;
        }

        if (!_hasHub)
            return;

        // 1. Mọi ô đường chạm Tòa thị chính là điểm xuất phát
        for (int i = 0; i < count; i++)
        {
            ref BuildingData b = ref buildings[i];
            if (!IsActiveHub(in b))
                continue;

            ForEachRingCell(in b, cell =>
            {
                if (RoadCells.Contains(cell) && Reached.Add(cell))
                    Frontier.Enqueue(cell);
            });
        }

        // 2. Loang theo 4 hướng trên các ô đường
        while (Frontier.Count > 0)
        {
            Vector2Int cell = Frontier.Dequeue();
            foreach (Vector2Int d in Dirs)
            {
                Vector2Int next = cell + d;
                if (RoadCells.Contains(next) && Reached.Add(next))
                    Frontier.Enqueue(next);
            }
        }

        // 3. Công trình chạm ô đường đã nối, hoặc chạm thẳng Tòa thị chính
        for (int i = 0; i < count; i++)
        {
            ref BuildingData b = ref buildings[i];
            if (!b.isAllocated || !RequiresRoad(b.buildingType))
                continue;

            bool linked = false;
            ForEachRingCell(in b, cell =>
            {
                if (!linked && (Reached.Contains(cell) || IsHubCell(buildings, count, cell)))
                    linked = true;
            });
            if (linked)
                Connected.Add(b.buildingID);
        }
    }

    /// <summary>
    /// Tòa thị chính chỉ thành trung tâm khi đã xây xong — đang xây thì luật nối đường chưa áp dụng
    /// (khớp với thông báo "từ giờ phải nối đường" hiện lúc xây xong).
    /// </summary>
    private static bool IsActiveHub(in BuildingData b) =>
        b.buildingType == BuildingType.CityHall
        && b.isAllocated
        && b.buildingState == BuildingState.Active;

    /// <summary>Các ô kề 4 hướng bao quanh footprint của công trình.</summary>
    private static void ForEachRingCell(in BuildingData b, System.Action<Vector2Int> visit)
    {
        Vector2Int origin = new Vector2Int(b.coordX, b.coordY);
        Vector2Int size = BuildingRules.GetFootprint(in b);
        for (int x = 0; x < size.x; x++)
        {
            visit(new Vector2Int(origin.x + x, origin.y - 1));
            visit(new Vector2Int(origin.x + x, origin.y + size.y));
        }
        for (int y = 0; y < size.y; y++)
        {
            visit(new Vector2Int(origin.x - 1, origin.y + y));
            visit(new Vector2Int(origin.x + size.x, origin.y + y));
        }
    }

    private static bool IsHubCell(BuildingData[] buildings, int count, Vector2Int cell)
    {
        for (int i = 0; i < count; i++)
        {
            ref BuildingData b = ref buildings[i];
            if (!IsActiveHub(in b))
                continue;

            Vector2Int size = BuildingRules.GetFootprint(in b);
            if (cell.x >= b.coordX && cell.x < b.coordX + size.x && cell.y >= b.coordY && cell.y < b.coordY + size.y)
                return true;
        }
        return false;
    }
}
