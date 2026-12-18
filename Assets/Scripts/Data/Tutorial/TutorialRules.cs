using System.Collections.Generic;
using UnityEngine;

/// <summary>Logic thuần của tutorial ván mới (không phụ thuộc scene).</summary>
public static class TutorialRules
{
    public const string PrefDone = "tutorial.done";

    /// <summary>Tiến độ tháng khi đóng băng: 0,125 = 9h sáng (DayCycle.GetHour = 6 + progress × 24).</summary>
    public const float FrozenMonthProgress = 0.125f;

    private static readonly Vector2Int[] Dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
    private static readonly Queue<Vector2Int> Frontier = new Queue<Vector2Int>();
    private static readonly HashSet<Vector2Int> Reached = new HashSet<Vector2Int>();

    /// <summary>Chỉ chạy ở Ván mới (bấm từ menu) khi chưa hoàn thành, hoặc khi bị ép (test).</summary>
    public static bool ShouldRun(GameStartMode mode, bool prefDone, bool forceNextRun) =>
        forceNextRun || (mode == GameStartMode.NewGame && !prefDone);

    /// <summary>
    /// Có chuỗi ô đường liền 4 hướng từ một ô đường kề Cổng tới một ô đường kề footprint không.
    /// Chỉ dùng cho tutorial - luật RoadNetwork (trung tâm = Tòa thị chính) không đổi.
    /// </summary>
    public static bool IsGateLinked(HashSet<Vector2Int> roadCells, Vector2Int gateCell, RectInt footprint)
    {
        if (roadCells == null || roadCells.Count == 0)
            return false;

        Frontier.Clear();
        Reached.Clear();
        for (int i = 0; i < Dirs.Length; i++)
        {
            Vector2Int start = gateCell + Dirs[i];
            if (roadCells.Contains(start) && Reached.Add(start))
                Frontier.Enqueue(start);
        }

        while (Frontier.Count > 0)
        {
            Vector2Int cell = Frontier.Dequeue();
            for (int i = 0; i < Dirs.Length; i++)
            {
                Vector2Int next = cell + Dirs[i];
                if (footprint.Contains(next))
                    return true;
                if (roadCells.Contains(next) && Reached.Add(next))
                    Frontier.Enqueue(next);
            }
        }
        return false;
    }

    /// <summary>
    /// Công trình (không phải Đường) phủ lên ô kề Cổng -> chặn mất chỗ bắt đầu Đường của bước 2, tutorial không cho đặt.
    /// </summary>
    public static bool BlocksGateEntry(Vector2Int gateCell, Vector2Int origin, Vector2Int size, BuildingType type)
    {
        if (type == BuildingType.Road)
            return false;
        var footprint = new RectInt(origin.x, origin.y, size.x, size.y);
        for (int i = 0; i < Dirs.Length; i++)
            if (footprint.Contains(gateCell + Dirs[i]))
                return true;
        return false;
    }

    /// <summary>Ô của mọi công trình Đường đang tồn tại.</summary>
    public static HashSet<Vector2Int> CollectRoadCells(BuildingManager buildings)
    {
        var cells = new HashSet<Vector2Int>();
        if (buildings == null)
            return cells;
        for (int i = 0; i < buildings.activeCount; i++)
        {
            ref BuildingData b = ref buildings.GetBuildingRef(i);
            if (b.isAllocated && b.buildingType == BuildingType.Road && b.buildingState != BuildingState.Destroyed)
                cells.Add(new Vector2Int(b.coordX, b.coordY));
        }
        return cells;
    }

    /// <summary>Footprint của công trình dạng RectInt (ô lưới).</summary>
    public static RectInt Footprint(in BuildingData b)
    {
        Vector2Int size = BuildingRules.GetFootprint(in b);
        return new RectInt(b.coordX, b.coordY, size.x, size.y);
    }
}
