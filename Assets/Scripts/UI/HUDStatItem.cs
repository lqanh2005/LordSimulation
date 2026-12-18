using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Loại chỉ số / tài nguyên một ô HUD hiển thị.</summary>
public enum HUDStatType : byte
{
    // Chỉ số thành (CityStatusPanel)
    Population = 0,
    Infection = 1,
    Reputation = 2,
    Riot = 3,
    Happiness = 4,

    // Tài nguyên (ResourcesPanel)
    Food = 10,
    Wood = 11,
    Coal = 12,
    Gold = 13,
    Herb = 14,
    Medicine = 15,
    Iron = 16,
}

/// <summary>
/// Một ô trên HUD (GameplayHUD/CityStatusPanel/Row_* và ResourcesPanel/Res_*): tự cập nhật chữ Txt_Value theo loại
/// đã chọn, nghe ResourcesChanged / PopulationChanged / MonthChanged và làm mới mỗi giây (sức chứa nhà đổi khi xây xong).
/// Bấm ô tài nguyên mở Kho, ô Vàng mở Ngân khố. Txt_Rate (nếu bật) hiện thay đổi ròng tháng trước.
/// </summary>
public class HUDStatItem : MonoBehaviour
{
    [SerializeField] private HUDStatType type;
    [Tooltip("Để trống = tự tìm con tên Txt_Value")]
    [SerializeField] private TMP_Text txtValue;
    [Tooltip("Dòng \"+12/th\" (thay đổi tháng trước); để trống hoặc tắt object = không hiện")]
    [SerializeField] private TMP_Text txtRate;

    private const string Green = "#2F7A3E";   // tông đậm cho nền kem (skin V2)
    private const string Red = "#B8432C";
    private const string Amber = "#9A6A12";
    private const float RiotWarning = 70f;     // Bạo loạn >= 70 -> Critical (GDD)

    private GlobalSystemManager _global;
    private float _nextRefresh;

    public HUDStatType Type => type;

    public void Setup(HUDStatType statType)
    {
        type = statType;
        Refresh();
    }

    public static bool IsResource(HUDStatType t) => t >= HUDStatType.Food;

    private void Awake()
    {
        if (txtValue == null)
        {
            Transform t = transform.Find("Txt_Value");
            if (t != null) txtValue = t.GetComponent<TMP_Text>();
        }
        if (txtRate == null)
        {
            Transform t = transform.Find("Txt_Rate");
            if (t != null) txtRate = t.GetComponent<TMP_Text>();
        }
        SetupClick();
    }

    private void OnEnable()
    {
        GameEvents.Listen(EventID.ResourcesChanged, OnChanged);
        GameEvents.Listen(EventID.PopulationChanged, OnChanged);
        GameEvents.Listen(EventID.MonthChanged, OnChanged);
        _nextRefresh = 0f;
    }

    private void OnDisable()
    {
        GameEvents.Unlisten(EventID.ResourcesChanged, OnChanged);
        GameEvents.Unlisten(EventID.PopulationChanged, OnChanged);
        GameEvents.Unlisten(EventID.MonthChanged, OnChanged);
    }

    private void OnChanged(object _) => Refresh();

    private void Update()
    {
        if (Time.unscaledTime < _nextRefresh)
            return;
        _nextRefresh = Time.unscaledTime + 1f;
        Refresh();
    }

    /// <summary>Ô tài nguyên bấm mở Kho; ô Vàng mở Ngân khố (mức lương, thuế thu nhập - GDD v0.3 mục 6.4).</summary>
    private void SetupClick()
    {
        if (!IsResource(type) || GetComponent<Button>() != null)
            return;
        Image bg = GetComponent<Image>();
        if (bg != null) bg.raycastTarget = true;
        Button button = gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        if (type == HUDStatType.Gold)
            button.onClick.AddListener(PopupManager.Toggle<TreasuryWindow>);
        else
            button.onClick.AddListener(PopupManager.Toggle<StorageWindow>);
    }

    public void Refresh()
    {
        if (txtValue == null)
            return;
        if (_global == null)
            _global = HUDLocator.ResolveGlobalSystem(null);
        if (_global == null)
            return;

        ref GlobalSystemData d = ref _global.GetGlobalDataRef();
        txtValue.text = FormatValue(type, in d);

        if (txtRate != null && txtRate.gameObject.activeSelf && IsResource(type))
            txtRate.text = FormatRate(GetNet(type, _global.LastMonthNet));
    }

    public static string FormatValue(HUDStatType t, in GlobalSystemData d)
    {
        switch (t)
        {
            case HUDStatType.Population:
                // "12/60" = dân số / sức chứa các nhà đang ở được
                return $"{TopBarHUDController.FormatNumber(d.totalPopulation)}/{TopBarHUDController.FormatNumber(TopBarHUDController.GetHousingCapacity(d.totalPopulation))}";
            case HUDStatType.Infection:
            {
                float pct = d.totalPopulation > 0 ? d.totalInfected * 100f / d.totalPopulation : 0f;
                string text = $"{pct:F0}%";
                return d.totalInfected >= 3 ? $"<color={Red}>{text}</color>" : text;   // >= 3 Infected = dịch bùng phát
            }
            case HUDStatType.Reputation:
            {
                int value = Mathf.RoundToInt(d.reputation);   // 0-100, mốc 50
                return value >= 60 ? $"<color={Green}>{value}</color>"
                    : value < 40 ? $"<color={Red}>{value}</color>"
                    : value.ToString();
            }
            case HUDStatType.Riot:
            {
                float pct = Mathf.Clamp(d.riotRiskMeter, 0f, 100f);
                string text = $"{pct:F0}%";
                return pct >= RiotWarning ? $"<color={Red}>{text}</color>"
                    : pct >= 40f ? $"<color={Amber}>{text}</color>"
                    : text;
            }
            case HUDStatType.Happiness:
            {
                string text = $"{d.overallHappiness:F0}%";
                return d.overallHappiness < 30f ? $"<color={Red}>{text}</color>" : text;
            }
            default:
                return TopBarHUDController.FormatNumber(GetStock(t, in d));
        }
    }

    public static int GetStock(HUDStatType t, in GlobalSystemData d) => t switch
    {
        HUDStatType.Food => d.stockFood,
        HUDStatType.Wood => d.stockWood,
        HUDStatType.Coal => d.stockCoal,
        HUDStatType.Gold => d.treasuryGold,
        HUDStatType.Herb => d.stockHerb,
        HUDStatType.Medicine => d.stockMedicine,
        HUDStatType.Iron => d.stockIron,
        _ => 0
    };

    private static int GetNet(HUDStatType t, ResourceAmounts net) => t switch
    {
        HUDStatType.Food => net.food,
        HUDStatType.Wood => net.wood,
        HUDStatType.Coal => net.coal,
        HUDStatType.Gold => net.gold,
        HUDStatType.Herb => net.herb,
        HUDStatType.Medicine => net.medicine,
        HUDStatType.Iron => net.iron,
        _ => 0
    };

    private static string FormatRate(int amount) =>
        amount > 0 ? $"<color={Green}>+{TopBarHUDController.FormatNumber(amount)}/th</color>"
        : amount < 0 ? $"<color={Red}>-{TopBarHUDController.FormatNumber(-amount)}/th</color>"
        : "<color=#7A7468>0/th</color>";
}
