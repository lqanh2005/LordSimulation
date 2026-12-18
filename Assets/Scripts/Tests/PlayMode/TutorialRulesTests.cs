#if UNITY_INCLUDE_TESTS && UNITY_EDITOR
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

// ===== Tutorial: logic thuần (không nạp scene) =====
public class TutorialRulesTests
{
    [TearDown]
    public void Cleanup() => TutorialState.Clear();

    [Test]
    public void ShouldRun_NewGameChuaXong_True()
    {
        Assert.IsTrue(TutorialRules.ShouldRun(GameStartMode.NewGame, false, false));
        Assert.IsFalse(TutorialRules.ShouldRun(GameStartMode.NewGame, true, false), "Đã xong thì không chạy lại");
        Assert.IsFalse(TutorialRules.ShouldRun(GameStartMode.Auto, false, false), "Mở thẳng scene / test cũ không chạy");
        Assert.IsTrue(TutorialRules.ShouldRun(GameStartMode.Auto, true, true), "ForceNextRun luôn chạy");
    }

    private static HashSet<Vector2Int> Cells(params (int x, int y)[] cells)
    {
        var set = new HashSet<Vector2Int>();
        foreach (var c in cells)
            set.Add(new Vector2Int(c.x, c.y));
        return set;
    }

    [Test]
    public void IsGateLinked_DuongThang_True()
    {
        var road = Cells((2, 0), (2, 1), (2, 2));
        Assert.IsTrue(TutorialRules.IsGateLinked(road, new Vector2Int(2, -1), new RectInt(3, 2, 1, 1)));
    }

    [Test]
    public void IsGateLinked_DutDoan_False()
    {
        var road = Cells((2, 0), (2, 2));
        Assert.IsFalse(TutorialRules.IsGateLinked(road, new Vector2Int(2, -1), new RectInt(3, 2, 1, 1)));
    }

    [Test]
    public void IsGateLinked_ChiCheo_False()
    {
        var road = Cells((2, 0), (3, 1));
        Assert.IsFalse(TutorialRules.IsGateLinked(road, new Vector2Int(2, -1), new RectInt(4, 1, 1, 1)));
    }

    [Test]
    public void IsGateLinked_KhongDuongKeCong_False()
    {
        var road = Cells((5, 0), (5, 1));
        Assert.IsFalse(TutorialRules.IsGateLinked(road, new Vector2Int(2, -1), new RectInt(6, 1, 1, 1)));
    }

    [Test]
    public void BlocksGateEntry_LeuTrenOKeCong_True()
    {
        var gate = new Vector2Int(16, -1);
        Assert.IsTrue(TutorialRules.BlocksGateEntry(gate, new Vector2Int(16, 0), Vector2Int.one, BuildingType.Tent));
        Assert.IsTrue(TutorialRules.BlocksGateEntry(gate, new Vector2Int(14, 0), new Vector2Int(3, 3), BuildingType.Farm), "Footprint lớn phủ ô kề Cổng");
        Assert.IsFalse(TutorialRules.BlocksGateEntry(gate, new Vector2Int(16, 0), Vector2Int.one, BuildingType.Road), "Đường thì được");
        Assert.IsFalse(TutorialRules.BlocksGateEntry(gate, new Vector2Int(17, 0), Vector2Int.one, BuildingType.Tent), "Ô bên cạnh thì được");
    }

    [Test]
    public void Clear_TatHetCo()
    {
        TutorialState.Active = TutorialState.FreezeMonth = TutorialState.FreeBuild = TutorialState.ForceNextRun = true;
        TutorialState.Clear();
        Assert.IsFalse(TutorialState.Active || TutorialState.FreezeMonth || TutorialState.FreeBuild || TutorialState.ForceNextRun);
    }
}
#endif
