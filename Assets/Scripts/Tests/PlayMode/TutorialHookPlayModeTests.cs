#if UNITY_INCLUDE_TESTS && UNITY_EDITOR
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// ===== Tutorial: điểm nối vào game (đóng băng tháng, xây miễn phí, chặn lưu, tốc độ) =====
public class PM_TutorialHookTests : GameSessionFixture
{
    [TearDown]
    public void ClearTutorial() => TutorialState.Clear();

    [UnityTest]
    public IEnumerator TH01_FreezeMonth_ThangKhongTroi()
    {
        TutorialState.FreezeMonth = true;
        Data.timeTickProgress = TutorialRules.FrozenMonthProgress;
        GlobalSystem.SetGameSpeed(GameSpeed.Speed3x);
        byte month = Data.currentMonth;

        float until = Time.realtimeSinceStartup + 3f;
        while (Time.realtimeSinceStartup < until)
            yield return null;

        Assert.AreEqual(month, Data.currentMonth, "Tháng không được đổi");
        Assert.AreEqual(TutorialRules.FrozenMonthProgress, Data.timeTickProgress, 0.0001f, "Tiến độ tháng đứng yên");
    }

    [UnityTest]
    public IEnumerator TH02_FreeBuild_KhongTonGo_XongNgay()
    {
        TutorialState.FreeBuild = true;
        Data.stockWood = 5000;
        Data.treasuryGold = 5000;
        ushort id = PlaceAnywhere(BuildingType.Mine);
        Assert.AreNotEqual(0, id, "Không đặt được Mỏ");
        yield return null;

        Assert.AreEqual(BuildingState.Active, BuildingById(id).buildingState, "Xây xong ngay");
        Assert.AreEqual(5000, Data.stockWood, "Không tốn gỗ");
        Assert.AreEqual(5000, Data.treasuryGold, "Không tốn vàng");
    }

    [UnityTest]
    public IEnumerator TH02b_FreeBuild_KhongDuGoVanXayDuoc()
    {
        TutorialState.FreeBuild = true;
        Data.stockWood = 0;
        Data.treasuryGold = 0;
        BuildingConfig config = Placement.database.GetConfig(BuildingType.Mine);
        Assert.IsTrue(Placement.CanAfford(config, out _, out _), "Miễn phí thì luôn đủ");
        yield return null;
    }

    [UnityTest]
    public IEnumerator TH03_TatFreeBuild_TonGoBinhThuong()
    {
        Data.stockWood = 5000;
        Data.treasuryGold = 5000;
        int cost = Placement.database.GetConfig(BuildingType.Mine).costWood;
        ushort id = PlaceAnywhere(BuildingType.Mine);
        Assert.AreNotEqual(0, id);
        yield return null;

        Assert.AreEqual(5000 - cost, Data.stockWood);
        Assert.AreEqual(BuildingState.Constructing, BuildingById(id).buildingState);
    }

    [UnityTest]
    public IEnumerator TH04_Active_ChanLuu()
    {
        string dir = Path.Combine(Application.temporaryCachePath, "TutorialSaveTest");
        Directory.CreateDirectory(dir);
        SaveLoadManager.DirectoryOverride = dir;
        var go = new GameObject("TestSaveLoad");
        try
        {
            var sl = go.AddComponent<SaveLoadManager>();
            sl.Init();
            sl.SetActiveSlot(0);

            bool saved = false;
            System.Action<object> onSaved = _ => saved = true;
            GameEvents.Listen(EventID.SaveCompleted, onSaved);

            TutorialState.Active = true;
            sl.SaveGame();
            for (int i = 0; i < 10; i++)
                yield return null;

            GameEvents.Unlisten(EventID.SaveCompleted, onSaved);
            Assert.IsFalse(saved, "Đang tutorial thì không lưu");
            Assert.IsFalse(sl.HasSaveFile(), "Không có file lưu");
        }
        finally
        {
            SaveLoadManager.DirectoryOverride = null;
            Object.Destroy(go);
            if (Directory.Exists(dir))
                Directory.Delete(dir, true);
        }
    }

    [UnityTest]
    public IEnumerator TH07_Active_ChanTaiBanLuu()
    {
        string dir = Path.Combine(Application.temporaryCachePath, "TutorialLoadTest");
        Directory.CreateDirectory(dir);
        SaveLoadManager.DirectoryOverride = dir;
        var go = new GameObject("TestSaveLoad");
        try
        {
            var sl = go.AddComponent<SaveLoadManager>();
            sl.Init();
            sl.SetActiveSlot(0);
            Data.treasuryGold = 111;
            sl.SaveGame();
            yield return null;
            Assert.IsTrue(sl.HasSaveFile());

            TutorialState.Active = true;
            Data.treasuryGold = 999;
            Assert.IsFalse(sl.LoadGame(), "Đang tutorial thì không tải bản lưu");
            yield return null;
            Assert.AreEqual(999, Data.treasuryGold, "Ván đang chơi giữ nguyên");
        }
        finally
        {
            SaveLoadManager.DirectoryOverride = null;
            Object.Destroy(go);
            if (Directory.Exists(dir))
                Directory.Delete(dir, true);
        }
    }

    [UnityTest]
    public IEnumerator TH08_Active_KhongDatLeuLenOKeCong()
    {
        TutorialState.Active = TutorialState.FreeBuild = true;
        GridController grid = Object.FindFirstObjectByType<GridController>();
        var entry = new Vector2Int(grid.GateCell.x, grid.GateCell.y + 1);
        yield return null;
        Assert.IsFalse(Placement.PlaceAt(entry, BuildingType.Tent), "Ô sát Cổng để dành cho Đường");
        Assert.IsTrue(Placement.PlaceAt(entry, BuildingType.Road), "Đường thì đặt được");
    }

    [UnityTest]
    public IEnumerator TH05_MenuTamDung_KhongKetDung()
    {
        TutorialState.Active = TutorialState.FreezeMonth = true;
        Data.timeTickProgress = TutorialRules.FrozenMonthProgress;
        GlobalSystem.SetGameSpeed(GameSpeed.Speed1x);

        Gameplay.Pause();
        yield return null;
        Gameplay.Resume();
        yield return null;

        Assert.AreNotEqual(GameSpeed.Pause, Data.currentGameSpeed, "Đóng menu Tạm dừng thì chạy lại");
        Assert.AreEqual(1, Data.currentMonth);
    }

    [UnityTest]
    public IEnumerator TH06_Active_NutTocDoBiChan()
    {
        TutorialState.Active = true;
        GlobalSystem.SetGameSpeed(GameSpeed.Speed1x);
        var hud = Object.FindFirstObjectByType<GameSpeedHUDController>();
        Assert.IsNotNull(hud, "Không thấy HUD tốc độ");
        hud.SetSpeed(GameSpeed.Speed3x);
        yield return null;
        Assert.AreEqual(GameSpeed.Speed1x, Data.currentGameSpeed, "Đang tutorial thì không đổi tốc độ");
    }
}
#endif
