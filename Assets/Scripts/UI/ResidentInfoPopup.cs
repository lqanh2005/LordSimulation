using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Click trái vào cư dân -> popup cố định ở góc trái (dưới cột thông báo) hiện tên, tuổi, nghề, sức khỏe, hạnh phúc, nhà, nơi làm.
/// Prefab: Popups/ResidentInfoPopup.prefab (sinh sẵn đầu màn chơi để bắt click vào cư dân).
/// </summary>
public class ResidentInfoPopup : BasePopup
{
    private const float RefreshInterval = 0.25f;

    /// <summary>Frame gần nhất click trúng cư dân — popup công trình bỏ qua click này.</summary>
    public static int LastPickFrame { get; private set; } = -1;

    [Header("Cư dân")]
    [SerializeField] private Button btnClose;
    [SerializeField] private TextMeshProUGUI txtTitle;
    [SerializeField] private TextMeshProUGUI txtBody;

    private PlacementManager _placement;
    private ResidentManager _residents;
    private readonly StringBuilder _sb = new StringBuilder(256);

    private ResidentBase _target;
    private int _targetResidentId = -1;
    private float _nextRefresh;

    protected override void Awake()
    {
        base.Awake();
        if (btnClose != null)
            btnClose.onClick.AddListener(Hide);
    }

    private void Start()
    {
        if (_placement == null)
            _placement = FindFirstObjectByType<PlacementManager>();
    }

    private void OnEnable()
    {
        GameEvents.Listen(EventID.LoadCompleted, OnLoadCompleted);
    }

    private void OnDisable()
    {
        GameEvents.Unlisten(EventID.LoadCompleted, OnLoadCompleted);
    }

    private void OnLoadCompleted(object param) => Hide();

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame && IsOpen)
            Hide();

        Mouse mouse = Mouse.current;
        if (mouse == null || !mouse.leftButton.wasPressedThisFrame || RuntimeUIKit.IsPointerOverUI())
            return;
        if (_placement != null && (_placement.isPlacing || _placement.IsDemolishing))
            return;

        // Ưu tiên nhà / công trình: click trúng ô có công trình (trừ đường) thì để popup công trình xử lý
        // (Cổng thành cũng vậy)
        if (ImmigrationGate.IsPointerOver || (_placement != null && _placement.GetSolidBuildingIdUnderMouse() != 0))
        {
            if (IsOpen)
                Hide();
            return;
        }

        ResidentBase picked = PickResident(mouse.position.ReadValue());
        if (picked != null)
        {
            LastPickFrame = Time.frameCount;
            Open(picked);
        }
        else if (IsOpen)
        {
            Hide();
        }
    }

    private void LateUpdate()
    {
        if (!IsOpen)
            return;

        if (!ValidateTarget() || (_placement != null && (_placement.isPlacing || _placement.IsDemolishing)))
        {
            Hide();
            return;
        }

        if (Time.unscaledTime >= _nextRefresh)
            Refresh();
    }

    // ==========================================
    // CHỌN CƯ DÂN
    // ==========================================

    private ResidentBase PickResident(Vector2 screen)
    {
        ResidentManager manager = ResolveResidents();
        Camera cam = Camera.main;
        if (manager == null || cam == null)
            return null;

        Ray ray = cam.ScreenPointToRay(screen);
        Plane plane = new Plane(Vector3.forward, Vector3.zero);
        if (!plane.Raycast(ray, out float enter))
            return null;
        Vector3 world = ray.GetPoint(enter);

        ResidentBase best = null;
        int bestOrder = int.MinValue;
        var visuals = manager.ActiveVisuals;
        for (int i = 0; i < visuals.Count; i++)
        {
            ResidentBase v = visuals[i];
            if (v == null || !v.IsBound || !v.gameObject.activeInHierarchy || v.IsIndoors)
                continue;   // Đang ngủ trong nhà: không bấm chọn được (click sẽ rơi vào ngôi nhà)

            SpriteRenderer sr = v.BodyRenderer;
            if (sr == null || sr.sprite == null)
                continue;

            Bounds b = sr.bounds;
            if (world.x < b.min.x || world.x > b.max.x || world.y < b.min.y || world.y > b.max.y)
                continue;

            // Ưu tiên cư dân đứng trước (sorting order cao hơn)
            if (sr.sortingOrder > bestOrder)
            {
                bestOrder = sr.sortingOrder;
                best = v;
            }
        }

        return best;
    }

    private bool ValidateTarget()
    {
        ResidentManager manager = ResolveResidents();
        if (_target == null || manager == null || !_target.IsBound || !_target.gameObject.activeInHierarchy)
            return false;
        if ((uint)_target.DataIndex >= (uint)manager.activeCount)
            return false;

        ref ResidentData data = ref manager.GetResidentRef(_target.DataIndex);
        // View có thể bị pool tái dùng cho cư dân khác
        return data.isAlive && data.residentID == _targetResidentId;
    }

    // ==========================================
    // HIỂN THỊ
    // ==========================================

    private void Open(ResidentBase view)
    {
        ResidentManager manager = ResolveResidents();
        if (manager == null)
            return;

        _target = view;
        _targetResidentId = manager.GetResidentRef(view.DataIndex).residentID;
        Show();
        Refresh();
        LayoutRebuilder.ForceRebuildLayoutImmediate(window);
    }

    public override void Hide()
    {
        _target = null;
        _targetResidentId = -1;
        base.Hide();
    }

    private void Refresh()
    {
        _nextRefresh = Time.unscaledTime + RefreshInterval;
        if (!ValidateTarget())
            return;

        ref ResidentData r = ref ResolveResidents().GetResidentRef(_target.DataIndex);
        txtTitle.text = NameDatabase.GetFullName(r.firstNameID, r.lastNameID);

        _sb.Clear();
        _sb.Append("Tuổi: <b>").Append(r.age).Append("</b> (").Append(GetAgeGroupName(r.GetAgeGroup())).Append(") · ")
           .Append(r.gender == GenderType.Male ? "Nam" : "Nữ").Append('\n');
        _sb.Append("Nghề: <b>").Append(GetProfessionName(r.professionType)).Append("</b>\n");
        _sb.Append("Sức khỏe: ").Append(DescribeHealth(in r)).Append('\n');
        _sb.Append("Hạnh phúc: ").Append(ColorPercent(r.happiness)).Append('\n');
        _sb.Append("Nhà ở: ").Append(DescribeBuilding(r.assignedHouseID, "<color=#B8432C>Vô gia cư</color>")).Append('\n');
        bool isClerk = GamePlayController.Instance != null && GamePlayController.Instance.playerContain != null
            && GamePlayController.Instance.playerContain.globalSystemManager != null
            && GamePlayController.Instance.playerContain.globalSystemManager.GetGlobalDataRef().gateClerkResidentID == r.residentID;
        _sb.Append("Nơi làm: ").Append(isClerk ? "Kiểm soát viên Cổng" : DescribeBuilding(r.assignedWorkID, "Không có")).Append('\n');
        if (r.familyID != 0)
            _sb.Append("Gia đình: Nhà ").Append(NameDatabase.GetLastName(r.lastNameID)).Append('\n');
        // GDD 14.2: người vào qua sắc lệnh — rule nào đã cho họ vào
        _sb.Append("Vào thành: ").Append(r.processedByRule > 0 ? $"sắc lệnh ưu tiên {r.processedByRule} (Kiểm soát viên Cổng)" : "duyệt thủ công / có sẵn").Append('\n');

        if (r.hungerMonths > 0 || r.coldMonths > 0 || r.thirstMonths > 0)
        {
            _sb.Append("<color=#B8432C>");
            bool first = true;
            AppendNeed(ref first, "Đói", r.hungerMonths);
            AppendNeed(ref first, "Khát", r.thirstMonths);
            AppendNeed(ref first, "Lạnh", r.coldMonths);
            _sb.Append("</color>\n");
        }

        _sb.Append("<size=88%>Sức mạnh ").Append(r.strength)
           .Append(" · Bền ").Append(r.endurance)
           .Append(" · Trí ").Append(r.intellect).Append("</size>");

        txtBody.text = _sb.ToString();
    }

    private void AppendNeed(ref bool first, string label, byte months)
    {
        if (months == 0)
            return;
        if (!first)
            _sb.Append(" · ");
        _sb.Append(label).Append(' ').Append(months).Append(" tháng");
        first = false;
    }

    private string DescribeHealth(in ResidentData r)
    {
        switch (r.healthStatus)
        {
            case HealthStatus.Incubating:
                return "<color=#9A6A12>Ủ bệnh</color>";
            case HealthStatus.ActiveInfected:
                return $"<color=#B8432C>Đang bệnh - {GetDiseaseName(r.diseaseType)} ({r.bodyTemperature:0.0}°C)</color>";
            case HealthStatus.Treated:
                return "<color=#2F6FA8>Đang điều trị</color>";
            default:
                return "<color=#2F7A3E>Khỏe mạnh</color>";
        }
    }

    private string DescribeBuilding(short buildingId, string none)
    {
        if (buildingId < 0)
            return none;

        BuildingManager buildings = _placement != null ? _placement.buildingManager : null;
        int index = buildings != null ? buildings.FindBuildingIndexById((ushort)buildingId) : -1;
        if (index < 0)
            return none;

        BuildingType type = buildings.GetBuildingRef(index).buildingType;
        return $"{BuildingInfoPopup.GetBuildingName(_placement, type)} #{buildingId}";
    }

    private static string ColorPercent(float value01)
    {
        int pct = Mathf.RoundToInt(Mathf.Clamp01(value01) * 100f);
        string color = pct >= 60 ? "#5CCB6A" : pct >= 30 ? "#F0C24B" : "#E86A5A";
        return $"<color={color}><b>{pct}%</b></color>";
    }

    public static string GetProfessionName(ProfessionType type) => type switch
    {
        ProfessionType.Farmer => "Nông dân",
        ProfessionType.Miner => "Thợ mỏ",
        ProfessionType.Lumberjack => "Tiều phu",
        ProfessionType.Craftsman => "Thợ thủ công",
        ProfessionType.Doctor => "Thầy thuốc",
        ProfessionType.Student => "Học sinh",
        ProfessionType.Teacher => "Giáo viên",
        ProfessionType.Guard => "Lính gác",
        _ => "Không nghề"
    };

    public static string GetDiseaseName(DiseaseType type) => type switch
    {
        DiseaseType.RedFever => "Sốt đỏ",
        DiseaseType.LungParasite => "Ký sinh phổi",
        DiseaseType.BloodPoison => "Nhiễm độc máu",
        _ => "Không rõ"
    };

    private static string GetAgeGroupName(AgeGroupType group) => group switch
    {
        AgeGroupType.Child => "Trẻ em",
        AgeGroupType.Elderly => "Người già",
        _ => "Người lớn"
    };

    private ResidentManager ResolveResidents()
    {
        if (_residents == null)
        {
            PlayerContain contain = FindFirstObjectByType<PlayerContain>();
            _residents = contain != null ? contain.residentManager : FindFirstObjectByType<ResidentManager>();
        }
        return _residents;
    }
}
