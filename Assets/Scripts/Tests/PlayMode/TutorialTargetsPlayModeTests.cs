#if UNITY_INCLUDE_TESTS && UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// ===== Tutorial: tra nút / ô HUD / thẻ xây dựng cho lớp phủ =====
public class PM_TutorialTargetsTests : GameSessionFixture
{
    [UnityTest]
    public IEnumerator TT01_FindOption_SauKhiMoNhom()
    {
        var menu = Object.FindFirstObjectByType<BuildMenuController>(FindObjectsInactive.Include);
        Assert.IsNotNull(menu);
        int tentGroup = menu.FindCategoryOf(BuildingType.Tent);
        Assert.GreaterOrEqual(tentGroup, 0, "Lều phải thuộc một nhóm");
        Assert.IsNotNull(menu.GetCategoryButton(tentGroup), "Có nút nhóm");

        menu.Close();
        yield return null;
        Assert.IsNull(menu.FindOption(BuildingType.Tent), "Nhóm chưa mở thì không có thẻ");

        menu.Open(tentGroup);
        yield return null;
        Assert.AreEqual(tentGroup, menu.OpenCategory);
        Assert.IsNotNull(menu.FindOption(BuildingType.Tent), "Mở nhóm thì có thẻ Lều");
        Assert.IsNull(menu.FindOption(BuildingType.Mine), "Mỏ ở nhóm khác");
        menu.Close();
    }

    [UnityTest]
    public IEnumerator TT02_HudStats_CoDanSo_SapTheoX()
    {
        yield return null;
        var stats = TutorialTargets.HudStats();
        Assert.Greater(stats.Count, 0);
        Assert.IsTrue(stats.Exists(s => s.type == HUDStatType.Population), "Có ô Dân số");
        for (int i = 1; i < stats.Count; i++)
        {
            bool sameRow = Mathf.Abs(TutorialTargets.ScreenRect(stats[i].rect).y - TutorialTargets.ScreenRect(stats[i - 1].rect).y) < 1f;
            if (sameRow)
                Assert.GreaterOrEqual(TutorialTargets.ScreenRect(stats[i].rect).x, TutorialTargets.ScreenRect(stats[i - 1].rect).x, "Cùng hàng thì trái sang phải");
        }
    }

    [UnityTest]
    public IEnumerator TT04_PopupCong_CoDuCacPhan()
    {
        SetSingleApplicant(HealthyApplicant());
        UIActions.OpenGate();
        float until = Time.realtimeSinceStartup + 5f;
        while (!PopupManager.IsOpen<ImmigrationPopupUI>() && Time.realtimeSinceStartup < until)
            yield return null;
        for (int i = 0; i < 10; i++)
            yield return null;

        var gate = PopupManager.Find<ImmigrationPopupUI>();
        Assert.IsNotNull(gate, "Popup Cổng chưa mở");
        Transform root = gate.transform;
        Assert.IsTrue(TutorialTargets.UnionRect(root, TutorialTargets.GatePortrait).HasValue, "Chân dung");
        Assert.IsTrue(TutorialTargets.UnionRect(root, TutorialTargets.GateHeader).HasValue, "Tên hộ + dải hồ sơ");
        Assert.IsTrue(TutorialTargets.UnionRect(root, TutorialTargets.GateInfoRows).HasValue, "Dòng thông tin");
        Assert.IsTrue(TutorialTargets.UnionRect(root, TutorialTargets.GateEntryTax).HasValue, "Thuế nhập thành");
        Assert.IsTrue(TutorialTargets.UnionRect(root, TutorialTargets.GateVerdict).HasValue, "Ba nút phán quyết");
        PopupManager.Hide<ImmigrationPopupUI>();
    }

    [UnityTest]
    public IEnumerator TT05_RevealOption_TheLuaTraiNamTrongKhungNhin()
    {
        var menu = Object.FindFirstObjectByType<BuildMenuController>(FindObjectsInactive.Include);
        menu.Open(menu.FindCategoryOf(BuildingType.Campfire));
        yield return null;
        menu.RevealOption(BuildingType.Campfire);
        yield return null;
        yield return null;

        Rect card = TutorialTargets.ScreenRect(menu.FindOption(BuildingType.Campfire));
        Rect view = TutorialTargets.ScreenRect(menu.OptionsViewport);
        Assert.GreaterOrEqual(card.xMin, view.xMin - 1f, "Thẻ không bị cắt bên trái");
        Assert.LessOrEqual(card.xMax, view.xMax + 1f, "Thẻ không bị cắt bên phải");
        menu.Close();
    }

    [UnityTest]
    public IEnumerator TT03_GateHudButton_KhacNull()
    {
        yield return null;
        RectTransform gate = TutorialTargets.GateHudButton();
        Assert.IsNotNull(gate);
        Rect r = TutorialTargets.ScreenRect(gate);
        Assert.Greater(r.width, 0f);
        Assert.Greater(r.height, 0f);
    }
}
#endif
