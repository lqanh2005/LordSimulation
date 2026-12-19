using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Click trái vào công trình -> popup hiện trạng thái, số cư dân / công nhân, chọn cây (Nông trại / vườn thuốc)
/// và nút phá dỡ (bấm 2 lần để xác nhận). Popup cố định ở góc trái, dưới cột thông báo.
/// Bố cục theo Mockup_BuildingInfo (rộng 400): tên công trình trên dải tiêu đề, ảnh + vai trò + nhóm,
/// mục "Thông tin chung" (Loại, Trạng thái), "Hoạt động hiện tại" (Kết nối, Sản lượng, Cư dân, Công nhân), "Ghi chú".
/// Prefab: Popups/BuildingInfoPopup.prefab (sinh sẵn đầu màn chơi để nghe click vào công trình).
/// </summary>
public class BuildingInfoPopup : BasePopup
{
    private const float RefreshInterval = 0.25f;

    [Header("Công trình")]
    [SerializeField] private Button btnClose;
    [SerializeField] private RectTransform header;          // dải tiêu đề (tên công trình viết hoa)
    [SerializeField] private TextMeshProUGUI txtHeader;
    [SerializeField] private TextMeshProUGUI txtTitle;     // vai trò ("Cung cấp nước sạch")
    [SerializeField] private TextMeshProUGUI txtSubtitle;
    [SerializeField] private TextMeshProUGUI txtBody;
    [SerializeField] private Image imgPreview;
    [SerializeField] private RectTransform previewBox;
    [SerializeField] private InfoRow rowType, rowStatus, rowRoad, rowOutput, rowResidents, rowWorkers, rowCrop;
    [SerializeField] private GameObject cropButtons;
    [SerializeField] private Image btnRice;
    [SerializeField] private Image btnDrug;
    [SerializeField] private Image btnToggle;
    [SerializeField] private Image btnDemolish;
    [SerializeField] private TextMeshProUGUI txtToggle;
    [SerializeField] private TextMeshProUGUI txtDemolish;
    [SerializeField] private Sprite slabLight;
    [SerializeField] private Sprite slabGreen;
    [SerializeField] private Sprite slabRed;

    private PlacementManager _placement;
    private readonly StringBuilder _sb = new StringBuilder(256);

    private ushort _buildingId;
    private ushort _pendingClickId;
    private int _pendingClickFrame = -1;
    private int _openedFrame = -1;
    private bool _clickedOutside;
    private bool _confirmDemolish;
    private float _nextRefresh;

    protected override void Awake()
    {
        base.Awake();
        if (btnClose != null) btnClose.onClick.AddListener(Hide);
        btnToggle.GetComponent<Button>().onClick.AddListener(OnToggleClicked);
        btnDemolish.GetComponent<Button>().onClick.AddListener(OnDemolishClicked);
        if (btnRice != null) btnRice.GetComponent<Button>().onClick.AddListener(() => Plant(CropType.Rice));
        if (btnDrug != null) btnDrug.GetComponent<Button>().onClick.AddListener(() => Plant(CropType.Drug));
    }

    public static string GetBuildingName(PlacementManager placement, BuildingType type)
    {
        BuildingConfig config = placement != null && placement.database != null ? placement.database.GetConfig(type) : null;
        return config != null && !string.IsNullOrEmpty(config.displayName)
            ? config.displayName
            : ResearchCatalog.GetBuildingName(type);
    }

    private void OnEnable()
    {
        GameEvents.Listen(EventID.BuildingClicked, OnBuildingClicked);
        GameEvents.Listen(EventID.LoadCompleted, OnLoadCompleted);
    }

    private void OnDisable()
    {
        GameEvents.Unlisten(EventID.BuildingClicked, OnBuildingClicked);
        GameEvents.Unlisten(EventID.LoadCompleted, OnLoadCompleted);
    }

    private void OnLoadCompleted(object param) => Hide();

    private void OnBuildingClicked(object param)
    {
        if (!(param is ushort id))
            return;

        // Chờ tới LateUpdate: công trình thường luôn được ưu tiên (popup cư dân tự nhường),
        // riêng ô đường mà click trúng cư dân đang đi trên đó thì nhường popup cư dân
        _pendingClickId = id;
        _pendingClickFrame = Time.frameCount;
    }

    private void Update()
    {
        if (!IsOpen)
            return;

        Mouse mouse = Mouse.current;
        if (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame)
            && !RuntimeUIKit.IsPointerOverUI())
            _clickedOutside = true;

        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            Hide();
    }

    private void LateUpdate()
    {
        if (_pendingClickFrame == Time.frameCount)
        {
            _pendingClickFrame = -1;
            if (ResidentInfoPopup.LastPickFrame != Time.frameCount)
                TryOpen(_pendingClickId);
        }

        if (!IsOpen)
            return;

        if ((_clickedOutside && _openedFrame != Time.frameCount)
            || (_placement != null && (_placement.isPlacing || _placement.IsDemolishing))
            || !TryGetBuilding(_buildingId, out _))
        {
            Hide();
            return;
        }

        _clickedOutside = false;
        if (Time.unscaledTime >= _nextRefresh)
            Refresh();
    }

    private void TryOpen(ushort id)
    {
        if (!TryGetBuilding(id, out int index))
            return;

        if (_buildingId != id)
            _confirmDemolish = false;

        _buildingId = id;
        _openedFrame = Time.frameCount;
        _clickedOutside = false;
        Show();
        Refresh();
        LayoutRebuilder.ForceRebuildLayoutImmediate(window);
    }

    public override void Hide()
    {
        _confirmDemolish = false;
        base.Hide();
    }

    private void Refresh()
    {
        _nextRefresh = Time.unscaledTime + RefreshInterval;
        if (!TryGetBuilding(_buildingId, out int index))
            return;

        ref BuildingData b = ref _placement.buildingManager.GetBuildingRef(index);
        string category = BuildMenuController.GetCategoryLabel(b.buildingType);
        string name = GetBuildingName(_placement, b.buildingType).ToUpperInvariant();
        if (txtHeader != null && txtHeader.text != name)
        {
            txtHeader.text = name;
            // Dải xanh co giãn theo tên (UIWidgets.HeaderBar dựng lại phần đã có)
            UIWidgets.HeaderBar(header, txtHeader, header.rect.height * 0.5f, header.rect.width, header.rect.height, 0f);
        }
        txtTitle.text = GetRole(b.buildingType);
        txtSubtitle.text = string.IsNullOrEmpty(category)
            ? $"#{b.buildingID}"
            : $"Công trình {category.ToLowerInvariant()} · #{b.buildingID}";
        SetPreview(b.buildingType);

        GlobalSystemManager global = HUDLocator.ResolveGlobalSystem(null);
        GlobalSystemData globalData = global != null ? global.GetGlobalDataRef() : default;
        bool connected = RoadNetwork.IsConnected(_placement.buildingManager, b.buildingID);
        BuildingStatusLevel level = BuildingStatusRules.Evaluate(in b, in globalData, connected, out string reason);
        string color = level switch
        {
            BuildingStatusLevel.Ok => Good,
            BuildingStatusLevel.Limited => Mid,
            _ => Bad
        };

        rowType.Set(category);
        rowStatus.Set($"<color={color}>{reason}</color>");
        rowRoad.Set(RoadNetwork.RequiresRoad(b.buildingType)
            ? (connected ? $"<color={Good}>Có</color>" : $"<color={Bad}>Chưa nối đường</color>")
            : null);
        rowOutput.Set(BuildingStatusRules.DescribeOutput(in b));
        rowResidents.Set(b.maxOccupancy > 0 ? FormatRatio(b.currentOccupancy, b.maxOccupancy) : null);
        rowWorkers.Set(b.maxWorkers > 0 ? FormatRatio(b.currentWorkers, b.maxWorkers) : null);
        RefreshCrop(in b);

        _sb.Clear();
        // GDD 3.7: Trạm gác / Phòng khám thu gom thi thể -> cho người chơi thấy tác dụng
        if (CrisisManager.IsCollector(b.buildingType))
        {
            PlayerContain contain = FindFirstObjectByType<PlayerContain>();
            CrisisManager crisis = contain != null ? contain.crisisManager : null;
            if (crisis != null)
                _sb.Append(crisis.DescribeCollection(in b)).Append('\n');
        }

        // Giếng nước: cho thấy sức cấp nước của cả thành
        if (b.buildingType == BuildingType.WaterWell && global != null)
        {
            int capacity = global.CurrentWaterCapacity;
            int population = globalData.totalPopulation;
            string waterColor = population > capacity ? Bad : Good;
            _sb.Append("Cấp nước cho ").Append(WaterRules.WellWaterCapacity).Append(" người\n");
            _sb.Append("Nước toàn thành: <color=").Append(waterColor).Append('>')
               .Append(population).Append('/').Append(capacity).Append(" người</color>\n");
        }

        if (b.maxOccupancy == 0 && b.maxWorkers == 0)
            _sb.Append("<color=#7A7468>Công trình hỗ trợ, không cần người</color>\n");

        bool canDemolish = _placement.CanDemolish(b.buildingID);
        if (canDemolish)
        {
            _placement.GetDemolishRefund(in b, out int wood, out int gold);
            _sb.Append("<size=88%><color=#7A7468>Phá dỡ hoàn lại: ").Append(wood).Append(" gỗ, ").Append(gold).Append(" vàng</color></size>");
        }
        else
        {
            _sb.Append("<size=88%><color=#7A7468>Không thể phá công trình này</color></size>");
        }

        txtBody.text = _sb.ToString();

        bool canToggle = BuildingStatusRules.CanToggle(b.buildingType) && !BuildingRules.IsUnderConstruction(in b);
        btnToggle.gameObject.SetActive(canToggle);
        txtToggle.text = b.isOperational ? "Tạm dừng" : "Chạy lại";
        SetSlab(btnToggle, b.isOperational ? slabLight : slabGreen, !b.isOperational);

        btnDemolish.gameObject.SetActive(canDemolish);
        SetSlab(btnDemolish, _confirmDemolish ? slabRed : slabLight, _confirmDemolish);
        txtDemolish.text = _confirmDemolish ? "Xác nhận phá?" : "Phá dỡ";
    }

    /// <summary>Nông trại / vườn thuốc: cây đang trồng + giai đoạn, nút chọn cây (cây đang trồng tô xanh).</summary>
    private void RefreshCrop(in BuildingData b)
    {
        bool hasCrop = FarmCropRules.HasCropSlot(b.buildingType);
        if (cropButtons != null)
            cropButtons.SetActive(hasCrop);
        if (!hasCrop)
        {
            rowCrop?.Set(null);
            return;
        }

        string crop;
        if (BuildingRules.IsUnderConstruction(in b))
            crop = b.cropType == CropType.None
                ? "Chọn cây để trồng khi xây xong"
                : $"Sẽ trồng {FarmCropRules.GetCropName(b.cropType)}";
        else if (b.cropType == CropType.None)
            crop = $"<color={Bad}>Đất trống - chọn cây</color>";
        else
            crop = $"{FarmCropRules.GetCropName(b.cropType)} · giai đoạn {b.cropStage + 1}/{FarmCropRules.StageCount}";
        rowCrop?.Set(crop);

        if (btnRice != null)
            SetSlab(btnRice, b.cropType == CropType.Rice ? slabGreen : slabLight, b.cropType == CropType.Rice);
        if (btnDrug != null)
            SetSlab(btnDrug, b.cropType == CropType.Drug ? slabGreen : slabLight, b.cropType == CropType.Drug);
    }

    private void Plant(CropType crop)
    {
        if (!TryGetBuilding(_buildingId, out int index))
            return;

        ref BuildingData farm = ref _placement.buildingManager.GetBuildingRef(index);
        if (!FarmCropRules.HasCropSlot(farm.buildingType) || farm.cropType == crop)
            return;

        FarmCropRules.Plant(ref farm, crop);
        _placement.RefreshFarmVisual(farm.buildingID);
        GameEvents.Post(EventID.FarmCropChanged, farm.buildingID);
        Refresh();
    }

    /// <summary>Nền nút dạng phiến (mockup V2); nền xanh / đỏ thì chữ trắng.</summary>
    private static void SetSlab(Image image, Sprite sprite, bool accent)
    {
        if (sprite != null)
            UISkin.SetSliced(image, sprite, Color.white);
        UISkin.SetLabelOnAccent(image, accent);
    }

    /// <summary>Một dòng vai trò của công trình (dòng đậm cạnh ảnh, Mockup_BuildingInfo).</summary>
    public static string GetRole(BuildingType type) => type switch
    {
        BuildingType.House => "Chỗ ở cho dân",
        BuildingType.LargeHouse => "Chỗ ở rộng cho nhiều hộ",
        BuildingType.Tent => "Chỗ ở tạm, lạnh vào mùa đông",
        BuildingType.QuarantineWard => "Cách ly người mới tới",
        BuildingType.Farm => "Trồng lương thực",
        BuildingType.HerbFarm => "Trồng cây thuốc",
        BuildingType.Mine => "Khai thác than",
        BuildingType.Clinic => "Chữa bệnh, bào chế thuốc từ thảo dược",
        BuildingType.Furnace => "Đốt than sưởi ấm mùa đông, ưu tiên người vô gia cư",
        BuildingType.Forge => "Luyện sắt (đốt than)",
        BuildingType.School => "Dạy học, tăng điểm nghiên cứu",
        BuildingType.GuardPost => "Canh gác, thu gom thi thể",
        BuildingType.LumberCamp => "Khai thác gỗ",
        BuildingType.CityHall => "Trung tâm hành chính, thu thuế",
        BuildingType.WaterWell => "Cung cấp nước sạch",
        BuildingType.CoalStore => "Đốt gỗ ra than",
        BuildingType.Campfire => "Đốt gỗ sưởi ấm mùa đông, người vô gia cư tụ tập ban đêm",
        BuildingType.CoalCart => "Trang trí",
        BuildingType.Road => "Đường đi",
        _ => string.Empty
    };

    /// <summary>GDD 7.2 Enable / Disable: tạm dừng thì công nhân rời đi ở tháng sau, không sản xuất.</summary>
    private void OnToggleClicked()
    {
        if (!TryGetBuilding(_buildingId, out int index))
            return;

        ref BuildingData b = ref _placement.buildingManager.GetBuildingRef(index);
        if (!BuildingStatusRules.CanToggle(b.buildingType) || BuildingRules.IsUnderConstruction(in b))
            return;

        b.isOperational = !b.isOperational;
        RequestResidentReassign();   // Thợ rời đi / quay lại làm ngay, không đợi sang tháng
        NotificationFeed.Show(
            $"{GetBuildingName(_placement, b.buildingType)} #{b.buildingID} {(b.isOperational ? "hoạt động trở lại" : "đã tạm dừng")}",
            NoticeLevel.Info, "toggle:" + b.buildingID);
        Refresh();
    }

    private void OnDemolishClicked()
    {
        if (!_confirmDemolish)
        {
            _confirmDemolish = true;
            Refresh();
            return;
        }

        ushort id = _buildingId;
        Hide();
        if (_placement != null)
            _placement.DemolishBuilding(id);
    }

    // Màu chữ đậm cho nền kem (skin V2)
    private const string Good = "#2F7A3E";
    private const string Mid = "#9A6A12";
    private const string Bad = "#B8432C";

    private static string FormatRatio(int current, int max)
    {
        string color = current >= max ? Good : current == 0 ? Bad : Mid;
        return $"<color={color}><b>{current}/{max}</b></color>";
    }

    private BuildingType _previewType;
    private bool _hasPreviewType;

    private void SetPreview(BuildingType type)
    {
        if (_hasPreviewType && _previewType == type)
            return;
        _previewType = type;
        _hasPreviewType = true;

        BuildingConfig config = _placement != null && _placement.database != null ? _placement.database.GetConfig(type) : null;
        Sprite sprite = null;
        float bestArea = 0f;
        if (config != null && config.visualPrefab != null)
        {
            foreach (SpriteRenderer sr in config.visualPrefab.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (sr.sprite == null) continue;
                float area = sr.sprite.rect.width * sr.sprite.rect.height;
                if (area > bestArea) { bestArea = area; sprite = sr.sprite; }
            }
        }
        imgPreview.sprite = sprite;
        imgPreview.enabled = sprite != null;   // không có hình thì để khung trống như mockup
    }

    /// <summary>Một dòng "Khoá ........ Giá trị" có vạch ngăn dưới; giá trị null/rỗng thì ẩn dòng.</summary>
    [System.Serializable]
    private sealed class InfoRow
    {
        public GameObject root;
        public TextMeshProUGUI value;
        public LayoutElement layout;
        public float minHeight = 24f;

        public void Set(string text)
        {
            bool show = !string.IsNullOrEmpty(text);
            root.SetActive(show);
            if (!show)
                return;
            value.text = text;

            // Giá trị dài (lý do không hoạt động) xuống dòng -> nới chiều cao dòng
            float width = value.rectTransform.rect.width;
            if (width > 1f)
            {
                float needed = value.GetPreferredValues(text, width, 0f).y + minHeight * 0.45f;
                layout.preferredHeight = Mathf.Max(minHeight, needed);
            }
        }
    }

    private bool TryGetBuilding(ushort id, out int index)
    {
        index = -1;
        if (_placement == null)
            _placement = FindFirstObjectByType<PlacementManager>();
        if (_placement == null || _placement.buildingManager == null || id == 0)
            return false;

        index = _placement.buildingManager.FindBuildingIndexById(id);
        return index >= 0;
    }

    private static void RequestResidentReassign()
    {
        PlayerContain contain = GamePlayController.Instance != null ? GamePlayController.Instance.playerContain : null;
        if (contain != null && contain.residentManager != null)
            contain.residentManager.RequestReassign();
    }
}
