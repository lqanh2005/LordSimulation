using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Máy chuyển bước của tutorial ván mới (Docs/superpowers/specs/2026-12-18-tutorial-design.md).
/// PlayerContain tự thêm. Chạy khi GamePlayController.TutorialStarted; kiểm điều kiện bước hiện tại mỗi 0,25s
/// thời gian thực, bước đã qua không quay lại. Vẽ chỉ dẫn qua TutorialOverlay.
/// </summary>
public class TutorialDirector : MonoBehaviour
{
    private const float CheckInterval = 0.25f;
    private const float ArrivalTimeout = 8f;
    private const float ArrivalMinTime = 4f;   // dân được xếp nhà ngay nhưng còn đang đi bộ từ Cổng vào
    private const int FamilySize = 3;

    // Bước con GateFamily: 0 = nút Cổng, 1..GateParts = phần chỉ đọc, rồi thành viên (bấm Xem),
    // chi tiết thành viên (bấm Quay lại), thuế nhập thành, phán quyết
    private static readonly int GateMembersSub = TutorialSteps.GateParts.Length + 1;
    private static readonly int GateDetailSub = GateMembersSub + 1;
    private static readonly int GateTaxSub = GateDetailSub + 1;

    public TutorialStepID Current { get; private set; } = TutorialStepID.Intro;
    /// <summary>Bước con trong GateFamily (xem GateMembersSub...) và Hud.</summary>
    public int SubIndex { get; private set; }
    /// <summary>Đã bắt đầu và chưa kết thúc.</summary>
    public bool Running => _running;

    private PlayerContain _contain;
    private PlacementManager _placement;
    private BuildMenuController _menu;
    private GridController _grid;
    private TutorialOverlay _overlay;

    private bool _running;
    private bool _residentsSpawned;
    private int _familyId;
    private float _nextCheck;
    private float _stepStartTime;
    private string _shownKey;
    private readonly List<(RectTransform rect, HUDStatType type)> _hudStats = new List<(RectTransform rect, HUDStatType type)>();

    public void Init(PlayerContain contain)
    {
        _contain = contain;
    }

    private void Update()
    {
        if (!_running)
        {
            GamePlayController gameplay = GamePlayController.Instance;
            if (Current == TutorialStepID.Intro && TutorialState.Active && gameplay != null && gameplay.TutorialStarted)
                Begin();
            return;
        }

        if (Time.unscaledTime < _nextCheck)
            return;
        _nextCheck = Time.unscaledTime + CheckInterval;

        Advance();
        if (_running)
            Render();
    }

    private void Begin()
    {
        _running = true;
        _placement = FindFirstObjectByType<PlacementManager>();
        _menu = FindFirstObjectByType<BuildMenuController>(FindObjectsInactive.Include);
        _grid = FindFirstObjectByType<GridController>();
        _overlay = PopupManager.Get<TutorialOverlay>();
        if (_overlay != null)
        {
            _overlay.NextClicked += Next;
            _overlay.SkipClicked += Skip;
        }
        EnterStep(TutorialStepID.Intro);
        Render();
    }

    // ==========================================
    // CHUYỂN BƯỚC
    // ==========================================

    /// <summary>Nút "Tiếp" (bước chỉ đọc).</summary>
    public void Next()
    {
        if (!_running)
            return;
        switch (Current)
        {
            case TutorialStepID.Intro:
                EnterStep(TutorialStepID.Tents);
                break;
            case TutorialStepID.GateFamily:
                // Thành viên / chi tiết thành viên chờ bấm Xem / Quay lại, không có nút Tiếp
                if ((SubIndex >= 1 && SubIndex < GateMembersSub) || SubIndex == GateTaxSub)
                    SubIndex++;
                break;
            case TutorialStepID.Hud:
                SubIndex++;
                if (SubIndex >= _hudStats.Count)
                    EnterStep(TutorialStepID.Outro);
                break;
            case TutorialStepID.Outro:
                Finish();
                return;
        }
        Advance();
        if (_running)
            Render();
    }

    /// <summary>Nút "Bỏ qua hướng dẫn": hỏi lại rồi kết thúc.</summary>
    public void Skip()
    {
        ConfirmDialog.Ask(new ConfirmDialog.Content
        {
            header = "Hướng dẫn",
            headline = TutorialSteps.SkipHeadline,
            message = TutorialSteps.SkipMessage,
            confirmLabel = "Bỏ qua"
        }, SkipImmediate);
    }

    public void SkipImmediate()
    {
        if (_running)
            Finish();
    }

    /// <summary>Chuyển liên tiếp khi bước hiện tại đã thoả (vd. đã xây trước công trình của bước sau).</summary>
    private void Advance()
    {
        for (int guard = 0; guard < 16 && _running; guard++)
        {
            TutorialStepID next = Evaluate();
            if (next == Current)
                return;
            if (next == TutorialStepID.Done)
            {
                Finish();
                return;
            }
            EnterStep(next);
        }
    }

    /// <summary>Bước kế tiếp nếu bước hiện tại xong; chưa xong thì trả Current (có thể cập nhật SubIndex).</summary>
    private TutorialStepID Evaluate()
    {
        switch (Current)
        {
            case TutorialStepID.Tents:
                return Count(BuildingType.Tent) >= 2 ? TutorialStepID.GateRoad : Current;
            case TutorialStepID.GateRoad:
                if (!AllTentsLinked())
                    return Current;
                SpawnResidents(true);
                return TutorialStepID.Arrival;
            case TutorialStepID.Arrival:
            {
                float shown = Time.unscaledTime - _stepStartTime;
                return shown >= ArrivalTimeout || (shown >= ArrivalMinTime && StartersHoused())
                    ? TutorialStepID.Campfire : Current;
            }
            case TutorialStepID.Campfire:
                return Count(BuildingType.Campfire) >= 1 ? TutorialStepID.Farm : Current;
            case TutorialStepID.Farm:
                return Count(BuildingType.Farm) >= 1 ? TutorialStepID.LumberCamp : Current;
            case TutorialStepID.LumberCamp:
                return Count(BuildingType.LumberCamp) >= 1 ? TutorialStepID.Mine : Current;
            case TutorialStepID.Mine:
                return Count(BuildingType.Mine) >= 1 ? TutorialStepID.GateFamily : Current;
            case TutorialStepID.GateFamily:
                return EvaluateGateFamily();
            case TutorialStepID.HouseFamily:
                return FamilyHoused() ? TutorialStepID.Hud : Current;
            default:
                return Current;
        }
    }

    private TutorialStepID EvaluateGateFamily()
    {
        if (!FamilyWaiting())
        {
            PopupManager.Hide<ImmigrationPopupUI>();
            return FamilyAdmitted() ? TutorialStepID.HouseFamily : TutorialStepID.Hud;
        }

        bool gateOpen = PopupManager.IsOpen<ImmigrationPopupUI>();
        if (!gateOpen)
        {
            SubIndex = 0;
            return Current;
        }
        if (SubIndex == 0)
            SubIndex = 1;

        bool detailOpen = MemberDetailOpen();
        if (SubIndex == GateMembersSub && detailOpen)
            SubIndex = GateDetailSub;
        else if (SubIndex == GateDetailSub && !detailOpen)
            SubIndex = GateTaxSub;
        return Current;
    }

    private void EnterStep(TutorialStepID step)
    {
        Current = step;
        SubIndex = 0;
        _stepStartTime = Time.unscaledTime;
        _shownKey = null;

        // Bước công trình trước đã xong: bỏ công trình đang cầm
        if (_placement != null && _placement.isPlacing)
            _placement.CancelPlacement();

        switch (step)
        {
            case TutorialStepID.GateRoad:
                FocusCamera(_grid != null ? _grid.GateCell : Vector2Int.zero);
                break;
            case TutorialStepID.GateFamily:
                EnqueueFamily();
                break;
            case TutorialStepID.Hud:
                _hudStats.Clear();
                _hudStats.AddRange(TutorialTargets.HudStats());
                if (_hudStats.Count == 0)
                    Current = TutorialStepID.Outro;
                break;
        }
    }

    private void Finish()
    {
        _running = false;
        SpawnResidents(false);
        TutorialState.Active = TutorialState.FreezeMonth = TutorialState.FreeBuild = false;
        PlayerPrefs.SetInt(TutorialRules.PrefDone, 1);
        PlayerPrefs.Save();
        Current = TutorialStepID.Done;

        if (_overlay != null)
        {
            _overlay.NextClicked -= Next;
            _overlay.SkipClicked -= Skip;
            _overlay.Hide();
        }
        GlobalSystemManager global = _contain != null ? _contain.globalSystemManager : null;
        if (global != null)
            global.SetGameSpeed(GameSpeed.Speed1x);
        // Thẻ xây dựng hiện lại giá thật
        if (_menu != null && _menu.IsOpen)
            _menu.Open(_menu.OpenCategory);

        // Lưu ngay: trong lúc hướng dẫn không lưu được, thoát game mà chưa lưu thì "Tiếp tục" mở bản lưu cũ
        SaveLoadManager saveLoad = GameController.Instance != null && GameController.Instance.saveLoadManager != null
            ? GameController.Instance.saveLoadManager
            : FindFirstObjectByType<SaveLoadManager>();
        if (saveLoad != null)
            saveLoad.SaveGame();
    }

    private void OnDestroy()
    {
        if (_overlay != null)
        {
            _overlay.NextClicked -= Next;
            _overlay.SkipClicked -= Skip;
        }
        // Rời màn chơi giữa tutorial: tắt cờ, không đánh dấu đã xong (ván mới sau chạy lại).
        // Không đụng ForceNextRun: test bật nó trước khi nạp scene mới, lúc scene cũ đang bị huỷ.
        if (_running)
            TutorialState.Active = TutorialState.FreezeMonth = TutorialState.FreeBuild = false;
    }

    // ==========================================
    // VẼ CHỈ DẪN
    // ==========================================

    private void Render()
    {
        if (_overlay == null)
            return;

        // Menu Tạm dừng / Cài đặt / Lưu nằm dưới lớp phủ -> tạm ẩn để bấm được
        if (PopupManager.IsOpen<PauseMenuController>() || PopupManager.IsOpen<SettingsPopup>()
            || PopupManager.IsOpen<SaveLoadWindow>())
        {
            if (_overlay.IsOpen)
                _overlay.HideImmediate();
            _shownKey = null;
            return;
        }

        string title = TutorialSteps.Title(Current);
        switch (Current)
        {
            case TutorialStepID.Intro:
                Show("intro", title, TutorialSteps.Intro, TutorialOverlayMode.Message, null, true, "Bắt đầu");
                break;
            case TutorialStepID.Tents:
            case TutorialStepID.Campfire:
            case TutorialStepID.Farm:
            case TutorialStepID.LumberCamp:
            case TutorialStepID.Mine:
            case TutorialStepID.HouseFamily:
                RenderBuild(title, Current == TutorialStepID.HouseFamily || Current == TutorialStepID.Tents
                    ? BuildingType.Tent : TypeOf(Current), null);
                break;
            case TutorialStepID.GateRoad:
                RenderBuild(title, BuildingType.Road, GateTarget);
                break;
            case TutorialStepID.Arrival:
                Show("arrival", title, TutorialSteps.Arrival, TutorialOverlayMode.Map, GateTarget, false);
                break;
            case TutorialStepID.GateFamily:
                RenderGate(title);
                break;
            case TutorialStepID.Hud:
                if (SubIndex < _hudStats.Count)
                {
                    RectTransform rt = _hudStats[SubIndex].rect;
                    Show("hud" + SubIndex, title, TutorialSteps.Hud(_hudStats[SubIndex].type), TutorialOverlayMode.UiOnly,
                        () => rt != null ? TutorialTargets.ScreenRect(rt) : (Rect?)null, true);
                }
                break;
            case TutorialStepID.Outro:
                Show("outro", title, TutorialSteps.Outro, TutorialOverlayMode.Message, null, true, "Bắt đầu cai trị");
                break;
        }
    }

    private static BuildingType TypeOf(TutorialStepID step) => step switch
    {
        TutorialStepID.Campfire => BuildingType.Campfire,
        TutorialStepID.Farm => BuildingType.Farm,
        TutorialStepID.LumberCamp => BuildingType.LumberCamp,
        TutorialStepID.Mine => BuildingType.Mine,
        _ => BuildingType.Tent
    };

    /// <summary>Ba pha: chưa mở nhóm -> nút nhóm; mở rồi -> thẻ công trình; đang cầm -> đặt trên bản đồ.</summary>
    private void RenderBuild(string title, BuildingType type, Func<Rect?> mapTarget)
    {
        if (_placement != null && _placement.isPlacing && _placement.currentSelectedType == type)
        {
            Show($"{Current}-place", title, TutorialSteps.Place(Current), TutorialOverlayMode.Map, mapTarget, false);
            return;
        }

        string name = BuildingName(type);
        int group = _menu != null ? _menu.FindCategoryOf(type) : -1;
        if (_menu != null && group >= 0 && _menu.OpenCategory == group)
        {
            _menu.RevealOption(type);   // thẻ có thể nằm ngoài khung cuộn (vd. Lửa trại là thẻ thứ 7 của Hạ tầng)
            Show($"{Current}-pick", title, TutorialSteps.PickOption(name), TutorialOverlayMode.UiOnly,
                () => Rect(_menu.FindOption(type)), false);
            return;
        }

        string category = group >= 0 ? _menu.GetCategoryLabel(group) : "";
        Show($"{Current}-group", title, TutorialSteps.OpenCategory(name, category, group + 1), TutorialOverlayMode.UiOnly,
            () => Rect(group >= 0 ? _menu.GetCategoryButton(group) : null), false);
    }

    private void RenderGate(string title)
    {
        if (SubIndex == 0)
        {
            Show("gate0", title, TutorialSteps.GateButton, TutorialOverlayMode.UiOnly,
                () => Rect(TutorialTargets.GateHudButton()), false);
            return;
        }

        ImmigrationPopupUI gate = PopupManager.Find<ImmigrationPopupUI>();
        Transform root = gate != null ? gate.transform : null;

        // Khung chi tiết phủ cả hồ sơ: đang mở thì chỉ dẫn quay lại, bất kể bước con nào
        if (MemberDetailOpen())
        {
            Transform detail = TutorialTargets.Find(root, TutorialTargets.GateMemberDetailPanel);
            Show("gate-detail", title, TutorialSteps.GateMemberDetail, TutorialOverlayMode.UiOnly,
                () => TutorialTargets.UnionRect(detail, TutorialTargets.GateMemberDetailCard), false);
            return;
        }

        string[][] parts = { TutorialTargets.GatePortrait, TutorialTargets.GateHeader, TutorialTargets.GateInfoRows };
        int part = SubIndex - 1;
        if (part < parts.Length)
        {
            string[] names = parts[part];
            Show("gate" + SubIndex, title, TutorialSteps.GateParts[part], TutorialOverlayMode.UiOnly,
                () => TutorialTargets.UnionRect(root, names), true);
            return;
        }
        if (SubIndex <= GateDetailSub)   // chi tiết đã đóng nhưng chưa kịp chuyển bước con: vẫn chờ bấm Xem
        {
            Show("gate-members", title, TutorialSteps.GateMembers, TutorialOverlayMode.UiOnly,
                () => TutorialTargets.UnionRect(root, TutorialTargets.GateMembers), false);
            return;
        }
        if (SubIndex == GateTaxSub)
        {
            Show("gate-tax", title, TutorialSteps.GateEntryTax, TutorialOverlayMode.UiOnly,
                () => TutorialTargets.UnionRect(root, TutorialTargets.GateEntryTax), true);
            return;
        }
        Show("gate-verdict", title, TutorialSteps.GateVerdict, TutorialOverlayMode.UiOnly,
            () => TutorialTargets.UnionRect(root, TutorialTargets.GateVerdict), false);
    }

    private void Show(string key, string title, string body, TutorialOverlayMode mode, Func<Rect?> target, bool next,
        string nextLabel = null)
    {
        if (key == _shownKey && _overlay.IsOpen)
            return;
        _shownKey = key;
        _overlay.ShowStep(title, body, mode, target, next);
        if (nextLabel != null)
            _overlay.SetPrimaryLabel(nextLabel);
    }

    private static Rect? Rect(RectTransform rt) =>
        rt != null && rt.gameObject.activeInHierarchy ? TutorialTargets.ScreenRect(rt) : (Rect?)null;

    /// <summary>Ô trong lưới ngay sát Cổng (đầu đường cần kéo).</summary>
    private Rect? GateTarget()
    {
        if (_grid == null)
            return null;
        Vector2 p = TutorialTargets.CellToScreen(GateEntryCell());
        return new Rect(p.x - 1f, p.y - 1f, 2f, 2f);
    }

    private Vector2Int GateEntryCell()
    {
        Vector2Int gate = _grid.GateCell;
        Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
        foreach (Vector2Int d in dirs)
            if (_grid.IsInside(gate.x + d.x, gate.y + d.y))
                return gate + d;
        return gate;
    }

    private string BuildingName(BuildingType type)
    {
        BuildingConfig config = _placement != null && _placement.database != null ? _placement.database.GetConfig(type) : null;
        return config != null && !string.IsNullOrEmpty(config.displayName) ? config.displayName : type.ToString();
    }

    private void FocusCamera(Vector2Int cell)
    {
        Camera cam = Camera.main;
        if (cam == null || _grid == null)
            return;
        Vector3 target = _grid.GridToWorld(cell.x, cell.y);
        target.y += 1.5f;   // Cổng ở mép dưới: đẩy tâm lên để thấy cả đường vào thành
        target.z = cam.transform.position.z;
        cam.transform.position = target;
    }

    // ==========================================
    // ĐIỀU KIỆN
    // ==========================================

    private int Count(BuildingType type)
    {
        BuildingManager bm = _contain != null ? _contain.buildingManager : null;
        if (bm == null)
            return 0;
        int n = 0;
        for (int i = 0; i < bm.activeCount; i++)
        {
            ref BuildingData b = ref bm.GetBuildingRef(i);
            if (b.isAllocated && b.buildingType == type && b.buildingState != BuildingState.Destroyed)
                n++;
        }
        return n;
    }

    private bool AllTentsLinked()
    {
        BuildingManager bm = _contain != null ? _contain.buildingManager : null;
        if (bm == null || _grid == null)
            return false;
        HashSet<Vector2Int> roads = TutorialRules.CollectRoadCells(bm);
        int tents = 0;
        for (int i = 0; i < bm.activeCount; i++)
        {
            ref BuildingData b = ref bm.GetBuildingRef(i);
            if (!b.isAllocated || b.buildingType != BuildingType.Tent || b.buildingState == BuildingState.Destroyed)
                continue;
            tents++;
            if (!TutorialRules.IsGateLinked(roads, _grid.GateCell, TutorialRules.Footprint(in b)))
                return false;
        }
        return tents > 0;
    }

    private void SpawnResidents(bool atGate)
    {
        if (_residentsSpawned || _contain == null || _contain.residentManager == null)
            return;
        _residentsSpawned = true;
        if (atGate && _grid != null)
            _contain.residentManager.SpawnStartingResidents(_grid.GateCell);
        else
            _contain.residentManager.SpawnStartingResidents();
    }

    private bool StartersHoused()
    {
        ResidentManager rm = _contain.residentManager;
        for (int i = 0; i < rm.activeCount; i++)
            if (rm.allResidents[i].isAlive && rm.allResidents[i].assignedHouseID < 0)
                return false;
        return true;
    }

    private void EnqueueFamily()
    {
        ImmigrationManager im = _contain != null ? _contain.immigrationManager : null;
        if (im == null)
            return;
        int added = im.EnqueueTutorialFamily(FamilySize);
        _familyId = added > 0 ? im.waitingApplicants[im.waitingCount - 1].familyID : 0;
    }

    private bool FamilyWaiting()
    {
        ImmigrationManager im = _contain.immigrationManager;
        for (int i = 0; i < im.waitingCount; i++)
            if (im.waitingApplicants[i].familyID == _familyId)
                return true;
        return false;
    }

    private static bool MemberDetailOpen()
    {
        ImmigrationPopupUI gate = PopupManager.Find<ImmigrationPopupUI>();
        return gate != null && gate.MemberDetailOpen;
    }

    private bool FamilyAdmitted()
    {
        ResidentManager rm = _contain.residentManager;
        for (int i = 0; i < rm.activeCount; i++)
            if (rm.allResidents[i].isAlive && rm.allResidents[i].familyID == _familyId)
                return true;
        return false;
    }

    private bool FamilyHoused()
    {
        ResidentManager rm = _contain.residentManager;
        for (int i = 0; i < rm.activeCount; i++)
        {
            ref ResidentData r = ref rm.allResidents[i];
            if (r.isAlive && r.familyID == _familyId && r.assignedHouseID < 0)
                return false;
        }
        return true;
    }
}
