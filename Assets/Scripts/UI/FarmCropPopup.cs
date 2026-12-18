using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Popup nhỏ ở góc trái (dưới cột thông báo) khi click Farm: chọn trồng Lúa hoặc Cây thuốc.
/// Prefab: Popups/FarmCropPopup.prefab (sinh sẵn đầu màn chơi để nghe click vào công trình).
/// </summary>
public class FarmCropPopup : BasePopup
{
    [Header("Nông trại")]
    [SerializeField] private Button btnClose;
    [SerializeField] private TextMeshProUGUI title;
    [SerializeField] private TextMeshProUGUI status;
    [SerializeField] private Image riceButton;
    [SerializeField] private Image drugButton;
    [SerializeField] private Image pauseButton;
    [SerializeField] private TextMeshProUGUI pauseLabel;

    private PlacementManager placement;

    private ushort farmId;
    private int openedFrame = -1;
    private bool clickedOutside;

    protected override void Awake()
    {
        base.Awake();
        if (btnClose != null) btnClose.onClick.AddListener(Hide);
        riceButton.GetComponent<Button>().onClick.AddListener(() => Plant(CropType.Rice));
        drugButton.GetComponent<Button>().onClick.AddListener(() => Plant(CropType.Drug));
        pauseButton.GetComponent<Button>().onClick.AddListener(TogglePause);
    }

    private void OnEnable()
    {
        GameEvents.Listen(EventID.BuildingClicked, OnBuildingClicked);
        GameEvents.Listen(EventID.MonthChanged, OnMonthChanged);
    }

    private void OnDisable()
    {
        GameEvents.Unlisten(EventID.BuildingClicked, OnBuildingClicked);
        GameEvents.Unlisten(EventID.MonthChanged, OnMonthChanged);
    }

    private void Update()
    {
        if (!IsOpen)
            return;

        Mouse mouse = Mouse.current;
        bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        if (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame) && !overUI)
            clickedOutside = true;

        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            Hide();
    }

    private void LateUpdate()
    {
        if (!IsOpen)
            return;

        // Click ra ngoài (không trúng Farm khác), chuyển sang chế độ xây / phá, hoặc Farm đã bị phá -> đóng
        if ((clickedOutside && openedFrame != Time.frameCount)
            || (placement != null && (placement.isPlacing || placement.IsDemolishing))
            || !TryGetFarm(farmId, out _))
        {
            Hide();
            return;
        }

        clickedOutside = false;
    }

    private void OnBuildingClicked(object param)
    {
        if (!(param is ushort id) || !TryGetFarm(id, out _))
            return;

        farmId = id;
        openedFrame = Time.frameCount;
        clickedOutside = false;
        Show();
        Refresh();
    }

    private void OnMonthChanged(object param)
    {
        if (IsOpen)
            Refresh();
    }

    private void Plant(CropType crop)
    {
        if (!TryGetFarm(farmId, out int index))
            return;

        ref BuildingData farm = ref placement.buildingManager.GetBuildingRef(index);
        if (farm.cropType == crop)
            return;

        FarmCropRules.Plant(ref farm, crop);
        placement.RefreshFarmVisual(farmId);
        GameEvents.Post(EventID.FarmCropChanged, farmId);
        Refresh();
    }

    private bool TryGetFarm(ushort id, out int index)
    {
        index = -1;
        if (placement == null)
            placement = FindFirstObjectByType<PlacementManager>();
        if (placement == null || placement.buildingManager == null)
            return false;

        index = placement.buildingManager.FindBuildingIndexById(id);
        return index >= 0 && FarmCropRules.HasCropSlot(placement.buildingManager.GetBuildingRef(index).buildingType);
    }

    private void Refresh()
    {
        if (!TryGetFarm(farmId, out int index))
        {
            Hide();
            return;
        }

        ref BuildingData farm = ref placement.buildingManager.GetBuildingRef(index);
        title.text = $"Nông trại #{farm.buildingID}";

        string crop;
        if (BuildingRules.IsUnderConstruction(in farm))
            crop = farm.cropType == CropType.None
                ? "Đang xây - chọn cây để trồng khi xong"
                : $"Đang xây - sẽ trồng {FarmCropRules.GetCropName(farm.cropType)}";
        else if (farm.cropType == CropType.None)
            crop = "Đất trống - chọn cây để trồng";
        else
            crop = $"{FarmCropRules.GetCropName(farm.cropType)} - giai đoạn {farm.cropStage + 1}/{FarmCropRules.StageCount}";

        // Trạng thái + lý do ngừng, dùng chung luật với popup công trình (GDD 7.2)
        GlobalSystemManager global = HUDLocator.ResolveGlobalSystem(null);
        GlobalSystemData globalData = global != null ? global.GetGlobalDataRef() : default;
        bool connected = RoadNetwork.IsConnected(placement.buildingManager, farm.buildingID);
        BuildingStatusLevel level = BuildingStatusRules.Evaluate(in farm, in globalData, connected, out string reason);
        string color = level switch
        {
            BuildingStatusLevel.Ok => "#5CCB6A",
            BuildingStatusLevel.Limited => "#F0C24B",
            _ => "#E86A5A"
        };

        var sb = new System.Text.StringBuilder(160);
        sb.Append(crop).Append('\n');
        sb.Append("<color=").Append(color).Append("><b>").Append(reason).Append("</b></color>\n");
        if (farm.maxWorkers > 0)
            sb.Append("Nông dân: ").Append(farm.currentWorkers).Append('/').Append(farm.maxWorkers).Append('\n');
        string output = BuildingStatusRules.DescribeOutput(in farm);
        if (!string.IsNullOrEmpty(output))
            sb.Append("<size=88%>").Append(output).Append("</size>");
        status.text = sb.ToString();

        bool canToggle = !BuildingRules.IsUnderConstruction(in farm);
        pauseButton.gameObject.SetActive(canToggle);
        pauseLabel.text = farm.isOperational ? "Tạm dừng" : "Chạy lại";
        RuntimeUIKit.SetButtonStyle(pauseButton, farm.isOperational ? RuntimeUIKit.ButtonStyle.Normal : RuntimeUIKit.ButtonStyle.Active);

        RuntimeUIKit.SetButtonStyle(riceButton, farm.cropType == CropType.Rice ? RuntimeUIKit.ButtonStyle.Active : RuntimeUIKit.ButtonStyle.Normal);
        RuntimeUIKit.SetButtonStyle(drugButton, farm.cropType == CropType.Drug ? RuntimeUIKit.ButtonStyle.Active : RuntimeUIKit.ButtonStyle.Normal);
    }

    private void TogglePause()
    {
        if (!TryGetFarm(farmId, out int index))
            return;

        ref BuildingData farm = ref placement.buildingManager.GetBuildingRef(index);
        if (BuildingRules.IsUnderConstruction(in farm))
            return;

        farm.isOperational = !farm.isOperational;
        RequestResidentReassign();   // Thợ rời đi / quay lại làm ngay, không đợi sang tháng
        NotificationFeed.Show($"Nông trại #{farm.buildingID} {(farm.isOperational ? "hoạt động trở lại" : "đã tạm dừng")}",
            NoticeLevel.Info, "toggle:" + farm.buildingID);
        Refresh();
    }

    private static void RequestResidentReassign()
    {
        PlayerContain contain = GamePlayController.Instance != null ? GamePlayController.Instance.playerContain : null;
        if (contain != null && contain.residentManager != null)
            contain.residentManager.RequestReassign();
    }
}
