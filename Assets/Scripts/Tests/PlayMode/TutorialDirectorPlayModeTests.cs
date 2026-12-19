#if UNITY_INCLUDE_TESTS && UNITY_EDITOR
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// ===== Tutorial: máy chuyển bước 8 bước (TutorialDirector) =====
public class PM_TutorialDirectorTests : GameSessionFixture
{
    protected override void BeforeLoad() => TutorialState.ForceNextRun = true;

    [TearDown]
    public void Cleanup()
    {
        PlayerPrefs.DeleteKey(TutorialRules.PrefDone);
        TutorialState.Clear();
    }

    private TutorialDirector Director => Object.FindFirstObjectByType<TutorialDirector>();
    private GridController Grid => Object.FindFirstObjectByType<GridController>();

    private IEnumerator WaitStep(TutorialStepID step, float seconds = 3f)
    {
        float until = Time.realtimeSinceStartup + seconds;
        while ((Director == null || !Director.Running || Director.Current != step) && Time.realtimeSinceStartup < until)
            yield return null;
        Assert.IsNotNull(Director, "Không có TutorialDirector");
        Assert.AreEqual(step, Director.Current, $"Chưa tới bước {step}");
    }

    private IEnumerator WaitPastStep(TutorialStepID step, float seconds = 3f)
    {
        float until = Time.realtimeSinceStartup + seconds;
        while (Director.Current <= step && Time.realtimeSinceStartup < until)
            yield return null;
        Assert.Greater(Director.Current, step, $"Chưa qua bước {step}");
    }

    /// <summary>Đường dọc từ ô kề Cổng lên trên + Lều hai bên đường. Trả số Lều đặt được.</summary>
    private int BuildRoadAndTents(int tents)
    {
        Vector2Int gate = Grid.GateCell;
        int placed = 0;
        for (int y = 0; y < 6; y++)
        {
            var road = new Vector2Int(gate.x, y);
            if (Placement.CheckAreaAvailable(road, 1))
                Placement.PlaceAt(road, BuildingType.Road);
            foreach (int dx in new[] { 1, -1 })
            {
                var cell = new Vector2Int(gate.x + dx, y);
                if (placed < tents && Placement.CheckAreaAvailable(cell, 1) && Placement.PlaceAt(cell, BuildingType.Tent))
                    placed++;
            }
            if (placed >= tents)
                break;
        }
        return placed;
    }

    private IEnumerator DriveToGateFamily()
    {
        yield return WaitStep(TutorialStepID.Intro);
        Director.Next();
        Assert.AreEqual(2, BuildRoadAndTents(2), "Không đặt được 2 Lều cạnh đường từ Cổng");
        yield return WaitPastStep(TutorialStepID.Arrival, 12f);
        PlaceAnywhere(BuildingType.Campfire);
        PlaceAnywhere(BuildingType.Farm);
        PlaceAnywhere(BuildingType.LumberCamp);
        PlaceAnywhere(BuildingType.Mine);
        yield return WaitStep(TutorialStepID.GateFamily);
    }

    [UnityTest]
    public IEnumerator TD01_BatDau_OIntro()
    {
        yield return WaitStep(TutorialStepID.Intro);
        Director.Next();
        Assert.AreEqual(TutorialStepID.Tents, Director.Current);
    }

    [UnityTest]
    public IEnumerator TD02_HaiLeu_SangGateRoad()
    {
        yield return WaitStep(TutorialStepID.Intro);
        Director.Next();
        PlaceAnywhere(BuildingType.Tent);
        yield return new WaitForSecondsRealtime(0.5f);
        Assert.AreEqual(TutorialStepID.Tents, Director.Current, "Một Lều chưa đủ");
        PlaceAnywhere(BuildingType.Tent);
        yield return WaitStep(TutorialStepID.GateRoad);
    }

    [UnityTest]
    public IEnumerator TD03_DuongNoiCong_SinhDan()
    {
        yield return WaitStep(TutorialStepID.Intro);
        Director.Next();
        Assert.AreEqual(2, BuildRoadAndTents(2));
        yield return WaitPastStep(TutorialStepID.GateRoad);
        Assert.AreEqual(5, CountAliveResidents(), "Dân khởi đầu đã vào");
        Assert.AreEqual(5, Data.totalPopulation);
    }

    [UnityTest]
    public IEnumerator TD03b_DanToi_HienItNhat4Giay()
    {
        yield return WaitStep(TutorialStepID.Intro);
        Director.Next();
        BuildRoadAndTents(2);
        yield return WaitStep(TutorialStepID.Arrival);
        yield return new WaitForSecondsRealtime(3f);
        Assert.AreEqual(TutorialStepID.Arrival, Director.Current, "Cho người chơi thấy dân đi từ Cổng vào");
        yield return WaitPastStep(TutorialStepID.Arrival, 7f);
    }

    [UnityTest]
    public IEnumerator TD04_PhaLeu_KhongQuayLai()
    {
        yield return WaitStep(TutorialStepID.Intro);
        Director.Next();
        BuildRoadAndTents(2);
        yield return WaitPastStep(TutorialStepID.GateRoad);
        TutorialStepID reached = Director.Current;

        ushort tent = 0;
        var bm = Contain.buildingManager;
        for (int i = 0; i < bm.activeCount; i++)
            if (bm.GetBuildingRef(i).buildingType == BuildingType.Tent) { tent = bm.GetBuildingRef(i).buildingID; break; }
        Assert.IsTrue(Placement.DemolishBuilding(tent));
        yield return new WaitForSecondsRealtime(0.6f);

        Assert.GreaterOrEqual(Director.Current, reached, "Không lùi bước");
        Assert.AreEqual(5, CountAliveResidents(), "Dân vẫn còn");
    }

    [UnityTest]
    public IEnumerator TD05_XayTruoc_TuQua()
    {
        yield return WaitStep(TutorialStepID.Intro);
        Director.Next();
        PlaceAnywhere(BuildingType.Campfire);
        PlaceAnywhere(BuildingType.Farm);
        BuildRoadAndTents(2);
        yield return WaitPastStep(TutorialStepID.Arrival, 12f);
        yield return WaitStep(TutorialStepID.LumberCamp, 1f);
    }

    [UnityTest]
    public IEnumerator TD06_TuChoiGiaDinh_BoQua6i()
    {
        yield return DriveToGateFamily();
        Assert.Greater(Contain.immigrationManager.waitingCount, 0, "Có gia đình chờ");
        Contain.immigrationManager.DenyCurrent();
        yield return WaitStep(TutorialStepID.Hud);
    }

    private IEnumerator WaitSub(int sub, float seconds = 2f)
    {
        float until = Time.realtimeSinceStartup + seconds;
        while (Director.SubIndex != sub && Time.realtimeSinceStartup < until)
            yield return null;
        Assert.AreEqual(sub, Director.SubIndex, $"Chưa tới bước con {sub}");
    }

    [UnityTest]
    public IEnumerator TD06b_XemThanhVien_LaBuocHopLe_QuayLaiThiTiep()
    {
        yield return DriveToGateFamily();
        UIActions.OpenGate();
        yield return WaitSub(1);
        for (int i = 0; i < TutorialSteps.GateParts.Length; i++)
            Director.Next();
        int members = TutorialSteps.GateParts.Length + 1;
        Assert.AreEqual(members, Director.SubIndex, "Tới phần thành viên");

        Director.Next();
        Assert.AreEqual(members, Director.SubIndex, "Phần thành viên phải bấm Xem, không có Tiếp");

        Transform root = PopupManager.Find<ImmigrationPopupUI>().transform;
        TutorialTargets.Find(root, "MemberRow_0/Btn_View").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
        yield return WaitSub(members + 1);
        Assert.IsTrue(PopupManager.Find<ImmigrationPopupUI>().MemberDetailOpen);

        Transform detail = TutorialTargets.Find(root, TutorialTargets.GateMemberDetailPanel);
        TutorialTargets.Find(detail, "Btn_Back").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
        yield return WaitSub(members + 2);   // Thuế nhập thành
        Director.Next();
        Assert.AreEqual(members + 3, Director.SubIndex, "Tới phán quyết");
        Assert.IsFalse(PopupManager.Find<ImmigrationPopupUI>().MemberDetailOpen, "Khung chi tiết không che nút phán quyết");
    }

    [UnityTest]
    public IEnumerator TD07_ChoVao_Sang6i()
    {
        yield return DriveToGateFamily();
        Contain.immigrationManager.AcceptCurrent();
        yield return WaitStep(TutorialStepID.HouseFamily);
        PlaceAnywhere(BuildingType.Tent);
        yield return WaitStep(TutorialStepID.Hud, 5f);
    }

    [UnityTest]
    public IEnumerator TD08_BoQua_KhoiPhucVan()
    {
        yield return WaitStep(TutorialStepID.Intro);
        Director.Next();
        Director.SkipImmediate();
        yield return null;

        Assert.AreEqual(TutorialStepID.Done, Director.Current);
        Assert.AreEqual(5, CountAliveResidents(), "Bỏ qua thì dân khởi đầu vẫn có");
        Assert.IsFalse(TutorialState.Active || TutorialState.FreezeMonth || TutorialState.FreeBuild);
        Assert.AreEqual(1, PlayerPrefs.GetInt(TutorialRules.PrefDone, 0));

        yield return new WaitForSecondsRealtime(2f);
        Assert.Greater(Data.timeTickProgress, TutorialRules.FrozenMonthProgress, "Tháng chạy lại");
    }

    private SaveLoadManager CreateTempSave(out string dir, out GameObject go)
    {
        dir = Path.Combine(Application.temporaryCachePath, "TutorialFinishSave");
        if (Directory.Exists(dir))
            Directory.Delete(dir, true);
        Directory.CreateDirectory(dir);
        SaveLoadManager.DirectoryOverride = dir;
        go = new GameObject("TestSaveLoad");
        var sl = go.AddComponent<SaveLoadManager>();
        sl.Init();
        sl.SetActiveSlot(0);
        return sl;
    }

    private static void DropTempSave(string dir, GameObject go)
    {
        SaveLoadManager.DirectoryOverride = null;
        Object.Destroy(go);
        if (Directory.Exists(dir))
            Directory.Delete(dir, true);
    }

    [UnityTest]
    public IEnumerator TD10_XongTutorial_TuLuu_TiepTucCoCongTrinh()
    {
        var sl = CreateTempSave(out string dir, out GameObject go);
        try
        {
            yield return DriveToGateFamily();
            Contain.immigrationManager.DenyCurrent();
            yield return WaitStep(TutorialStepID.Hud);
            for (int guard = 0; guard < 30 && Director.Current != TutorialStepID.Outro; guard++)
            {
                Director.Next();
                yield return null;
            }
            Assert.IsFalse(sl.HasSaveFile(), "Chưa xong thì chưa lưu");
            Director.Next();
            yield return null;

            Assert.IsTrue(sl.HasSaveFile(), "Xong hướng dẫn phải tự lưu để Tiếp tục mở đúng ván");
            int buildings = Contain.buildingManager.activeCount;
            Assert.Greater(buildings, 0);

            // Giả lập "Tiếp tục": làm bẩn rồi nạp lại bản lưu
            Data.treasuryGold = 1;
            Assert.IsTrue(sl.LoadGame(), "Nạp được bản lưu sau tutorial");
            yield return null;
            Assert.AreEqual(buildings, Contain.buildingManager.activeCount, "Công trình xây trong tutorial còn nguyên");
            Assert.AreEqual(5, CountAliveResidents());
        }
        finally
        {
            DropTempSave(dir, go);
        }
    }

    [UnityTest]
    public IEnumerator TD11_BoQua_CungTuLuu()
    {
        var sl = CreateTempSave(out string dir, out GameObject go);
        try
        {
            yield return WaitStep(TutorialStepID.Intro);
            Director.Next();
            PlaceAnywhere(BuildingType.Tent);
            Director.SkipImmediate();
            yield return null;
            Assert.IsTrue(sl.HasSaveFile(), "Bỏ qua hướng dẫn cũng lưu ván");
        }
        finally
        {
            DropTempSave(dir, go);
        }
    }

    [UnityTest]
    public IEnumerator TD09_HetTutorial_ThangChay()
    {
        yield return DriveToGateFamily();
        Contain.immigrationManager.DenyCurrent();
        yield return WaitStep(TutorialStepID.Hud);
        for (int guard = 0; guard < 30 && Director.Current == TutorialStepID.Hud; guard++)
        {
            Director.Next();
            yield return null;
        }
        Assert.AreEqual(TutorialStepID.Outro, Director.Current);
        Director.Next();
        Assert.AreEqual(TutorialStepID.Done, Director.Current);
        Assert.IsFalse(TutorialState.FreezeMonth);
    }
}
#endif
