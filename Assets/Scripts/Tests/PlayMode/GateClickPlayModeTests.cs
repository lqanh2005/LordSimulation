#if UNITY_INCLUDE_TESTS && UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

// PlayMode – bấm Cổng thành trên bản đồ mở màn kiểm duyệt.
public class PM_GateClickTests : GameSessionFixture
{
    private Mouse _mouse;
    private InputSettings.BackgroundBehavior _background;
    private InputSettings.EditorInputBehaviorInPlayMode _editorInput;

    [SetUp]
    public void AddMouse()
    {
        _background = InputSystem.settings.backgroundBehavior;
        _editorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        _mouse = InputSystem.AddDevice<Mouse>("TestMouse");
        _mouse.MakeCurrent();
    }

    [TearDown]
    public void RemoveMouse()
    {
        InputSystem.RemoveDevice(_mouse);
        InputSystem.settings.backgroundBehavior = _background;
        InputSystem.settings.editorInputBehaviorInPlayMode = _editorInput;
    }

    private IEnumerator MoveTo(Vector3 world, bool pressed)
    {
        Vector2 screen = Camera.main.WorldToScreenPoint(world);
        var state = new MouseState { position = screen };
        InputSystem.QueueStateEvent(_mouse, pressed ? state.WithButton(MouseButton.Left) : state);
        yield return null;
        _mouse.MakeCurrent();
        yield return null;
    }

    private static IEnumerator FocusGate()
    {
        Transform gate = Object.FindFirstObjectByType<ImmigrationGate>().transform;
        Camera.main.orthographicSize = 3.5f;
        Camera.main.transform.position = new Vector3(gate.position.x, gate.position.y + 0.5f, -10f);
        yield return null;
        yield return null;
    }

    [UnityTest]
    public IEnumerator GC01_ReChuotVaBamCong_MoKiemDuyet()
    {
        yield return FocusGate();
        var ui = PopupManager.Get<ImmigrationPopupUI>();
        Assert.IsFalse(ui.IsOpen, "Màn Cổng không được mở sẵn khi vào scene");

        SpriteRenderer door = Object.FindFirstObjectByType<ImmigrationGate>().GetComponentInChildren<SpriteRenderer>();
        Vector3 point = door.bounds.center;
        yield return MoveTo(point, false);
        Assert.IsTrue(ImmigrationGate.IsPointerOver, "Rê chuột vào cổng phải nhận ra");
        Assert.AreNotEqual(Color.white, door.color, "Cổng phải sáng lên khi rê chuột");

        yield return MoveTo(point, true);
        yield return MoveTo(point, false);
        Assert.IsTrue(ui.IsOpen, "Bấm cổng phải mở màn kiểm duyệt");
        Assert.AreEqual(Color.white, door.color, "Mở màn kiểm duyệt rồi thì thôi sáng");
    }

    [UnityTest]
    public IEnumerator GC02_DangDatCongTrinh_HoacBamNgoai_KhongMo()
    {
        yield return FocusGate();
        var ui = PopupManager.Get<ImmigrationPopupUI>();
        Transform gate = Object.FindFirstObjectByType<ImmigrationGate>().transform;

        Vector3 outside = gate.position + new Vector3(-1.5f, 1.5f, 0f);
        yield return MoveTo(outside, true);
        yield return MoveTo(outside, false);
        Assert.IsFalse(ui.IsOpen, "Bấm ngoài cổng không được mở");

        Placement.BeginPlacement(BuildingType.House);
        Vector3 point = gate.GetComponentInChildren<SpriteRenderer>().bounds.center;
        yield return MoveTo(point, true);
        yield return MoveTo(point, false);
        Assert.IsFalse(ui.IsOpen, "Đang đặt công trình thì bấm cổng không được mở");
    }

    [UnityTest]
    public IEnumerator GC03_DanDiCuChoVao_XuatHienOCong()
    {
        SetSingleApplicant(HealthyApplicant());
        Contain.immigrationManager.AcceptCurrent();
        int index = NewestResidentIndex();
        yield return null;

        ResidentBase view = null;
        foreach (ResidentBase v in Object.FindObjectsByType<ResidentBase>(FindObjectsSortMode.None))
            if (v.isActiveAndEnabled && v.DataIndex == index)
                view = v;
        Assert.IsNotNull(view, "Dân mới có hình");

        GridController grid = Object.FindFirstObjectByType<GridController>();
        Vector3 gate = grid.GridToWorld(grid.GateCell.x, grid.GateCell.y);
        Vector2 offset = view.transform.position - gate;
        Assert.Less(offset.magnitude, 1f, "Dân di cư phải đi vào từ Cổng, không hiện giữa làng");
    }

    [UnityTest]
    public IEnumerator GC04_DanChet_NamLaiVoiTuTheChet()
    {
        SetSingleApplicant(HealthyApplicant());
        Contain.immigrationManager.AcceptCurrent();
        int index = NewestResidentIndex();
        yield return null;

        ResidentBase view = null;
        foreach (ResidentBase v in Object.FindObjectsByType<ResidentBase>(FindObjectsSortMode.None))
            if (v.isActiveAndEnabled && v.DataIndex == index)
                view = v;
        Assert.IsNotNull(view);
        Vector3 where = view.transform.position;

        Contain.residentManager.allResidents[index].isAlive = false;
        Contain.residentManager.NotifyPopulationChanged();
        yield return null;

        Assert.IsTrue(view.gameObject.activeInHierarchy, "Xác nằm lại, không biến mất ngay");
        Assert.IsFalse(view.IsBound, "Xác tách khỏi dữ liệu cư dân");
        Assert.AreEqual(where, view.transform.position);
        var art = UnityEditor.AssetDatabase.LoadAssetAtPath<ResidentArt>("Assets/Data/ResidentArt.asset");
        ResidentArt.Character c = art.For(AgeGroupType.Adult, GenderType.Male);
        ResidentArt.Character f = art.For(AgeGroupType.Adult, GenderType.Female);
        Sprite pose = view.BodyRenderer.sprite;
        Assert.IsTrue(System.Array.IndexOf(c.die, pose) >= 0 || System.Array.IndexOf(f.die, pose) >= 0
            || System.Array.IndexOf(art.kid.die, pose) >= 0 || System.Array.IndexOf(art.elderly.die, pose) >= 0,
            "Hình là một tư thế chết");
    }
}
#endif
