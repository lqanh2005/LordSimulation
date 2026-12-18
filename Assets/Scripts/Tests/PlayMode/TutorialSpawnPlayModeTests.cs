#if UNITY_INCLUDE_TESTS && UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// ===== Tutorial: ván mới chạy tutorial - dân khởi đầu vào từ Cổng, gia đình tutorial =====
public class PM_TutorialSpawnTests : GameSessionFixture
{
    protected override void BeforeLoad() => TutorialState.ForceNextRun = true;

    [TearDown]
    public void ClearTutorial() => TutorialState.Clear();

    [UnityTest]
    public IEnumerator TS01_Tutorial_KhongCoDanLucDau()
    {
        yield return null;
        Assert.IsTrue(TutorialState.Active, "Tutorial phải đang chạy");
        Assert.IsTrue(TutorialState.FreezeMonth && TutorialState.FreeBuild);
        Assert.IsFalse(TutorialState.ForceNextRun, "Cờ ép chỉ dùng một lần");
        Assert.AreEqual(0, CountAliveResidents(), "Dân khởi đầu chưa sinh");
        Assert.AreEqual(0, Data.totalPopulation);
        Assert.AreEqual(TutorialRules.FrozenMonthProgress, Data.timeTickProgress, 0.0001f, "Đứng ở 9h sáng");
    }

    [UnityTest]
    public IEnumerator TS02_SpawnTaiCong_HinhXuatHienGanCong()
    {
        GridController grid = Object.FindFirstObjectByType<GridController>();
        Vector3 gate = grid.GridToWorld(grid.GateCell.x, grid.GateCell.y);

        Contain.residentManager.SpawnStartingResidents(grid.GateCell);
        yield return null;

        Assert.AreEqual(5, CountAliveResidents());
        var visuals = Contain.residentManager.ActiveVisuals;
        Assert.Greater(visuals.Count, 0, "Có hình cư dân");
        for (int i = 0; i < visuals.Count; i++)
        {
            Vector3 p = visuals[i].transform.position;
            Assert.Less(Vector2.Distance(p, gate), 1.0f, $"Cư dân {i} xuất hiện ở Cổng");
        }
    }

    [UnityTest]
    public IEnumerator TS03_GiaDinhTutorial_KhoeManh()
    {
        var im = Contain.immigrationManager;
        int before = im.waitingCount;
        int added = im.EnqueueTutorialFamily(3);
        yield return null;

        Assert.AreEqual(3, added);
        Assert.AreEqual(before + 3, im.waitingCount);
        int family = im.waitingApplicants[before].familyID;
        for (int i = before; i < before + 3; i++)
        {
            ResidentData r = im.waitingApplicants[i];
            Assert.AreEqual(family, r.familyID, "Cùng một gia đình");
            Assert.AreEqual(HealthStatus.Healthy, r.healthStatus);
            Assert.AreEqual(DiseaseType.None, r.diseaseType);
        }
    }
}

// Mở thẳng scene (mode Auto) không chạy tutorial - test cũ giữ nguyên
public class PM_TutorialOffTests : GameSessionFixture
{
    [UnityTest]
    public IEnumerator TS04_KhongTutorial_Co5Dan()
    {
        yield return null;
        Assert.IsFalse(TutorialState.Active);
        Assert.AreEqual(5, CountAliveResidents());
    }
}
#endif
