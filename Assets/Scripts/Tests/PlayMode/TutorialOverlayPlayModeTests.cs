#if UNITY_INCLUDE_TESTS && UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

// ===== Tutorial: lớp phủ chỉ dẫn (lỗ khoét sáng, chế độ bản đồ, nút Tiếp) =====
public class PM_TutorialOverlayTests : GameSessionFixture
{
    private TutorialOverlay _overlay;

    private IEnumerator OpenOverlay()
    {
        PopupManager.Show<TutorialOverlay>();
        float until = Time.realtimeSinceStartup + 5f;
        while ((_overlay = PopupManager.Find<TutorialOverlay>()) == null && Time.realtimeSinceStartup < until)
            yield return null;
        Assert.IsNotNull(_overlay, "Không nạp được TutorialOverlay");
        yield return null;
    }

    [TearDown]
    public void CloseOverlay()
    {
        if (_overlay != null)
            _overlay.HideImmediate();
    }

    [UnityTest]
    public IEnumerator TO01_UiOnly_LoKhopDich()
    {
        yield return OpenOverlay();
        var target = new Rect(100f, 100f, 200f, 50f);
        _overlay.ShowStep("Hướng dẫn", "Bấm vào đây", TutorialOverlayMode.UiOnly, () => target, false);
        yield return null;
        yield return null;

        Rect hole = TutorialTargets.ScreenRect((RectTransform)_overlay.transform.Find("Root/HoleFrame"));
        // Lỗ bao đích, nới thêm một viền nhỏ (HolePadding 6 đơn vị canvas, tối đa ~12px ở màn lớn)
        Assert.LessOrEqual(hole.xMin, target.xMin + 1f);
        Assert.LessOrEqual(hole.yMin, target.yMin + 1f);
        Assert.GreaterOrEqual(hole.xMax, target.xMax - 1f);
        Assert.GreaterOrEqual(hole.yMax, target.yMax - 1f);
        Assert.AreEqual(target.width, hole.width, 26f);
        Assert.AreEqual(target.height, hole.height, 26f);
        Assert.IsFalse(_overlay.transform.Find("Root/Bubble/Buttons/Btn_Next").gameObject.activeSelf, "Không có nút Tiếp");
        Assert.IsTrue(_overlay.transform.Find("Root/Dim_Top").GetComponent<Image>().raycastTarget, "Tấm tối chặn bấm");
    }

    [UnityTest]
    public IEnumerator TO02_Map_KhongChanRaycast()
    {
        yield return OpenOverlay();
        _overlay.ShowStep("Hướng dẫn", "Đặt công trình", TutorialOverlayMode.Map, () => new Rect(500f, 400f, 1f, 1f), false);
        yield return null;

        Transform bubble = _overlay.transform.Find("Root/Bubble");
        foreach (Graphic g in _overlay.GetComponentsInChildren<Graphic>(false))
        {
            if (g.transform.IsChildOf(bubble))
                continue;
            Assert.IsFalse(g.raycastTarget && g.enabled && g.gameObject.activeInHierarchy, $"{g.name} không được chặn chuột ở chế độ bản đồ");
        }
    }

    [UnityTest]
    public IEnumerator TO03_Next_BanSuKien()
    {
        yield return OpenOverlay();
        int clicks = 0;
        _overlay.NextClicked += () => clicks++;
        _overlay.ShowStep("Hướng dẫn", "Đọc rồi bấm Tiếp", TutorialOverlayMode.Message, null, true);
        yield return null;

        Button next = _overlay.transform.Find("Root/Bubble/Buttons/Btn_Next").GetComponent<Button>();
        Assert.IsTrue(next.gameObject.activeInHierarchy);
        next.onClick.Invoke();
        Assert.AreEqual(1, clicks);
    }
}
#endif
