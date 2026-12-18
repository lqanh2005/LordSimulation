using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TopBarHUDController : MonoBehaviour
{
    [Header("Tham Chiếu Hệ Thống Toàn Cầu")]
    [SerializeField] private GlobalSystemManager globalSystemManager;

    [Header("Thời Gian & Mùa (Góc Trái TopBar)")]
    [SerializeField] private TMP_Text txtDateAndSeason;    // "Năm 1 - T3 (Mùa Xuân)"
    [SerializeField] private Image imgSeasonIcon;          // Icon Mùa Xuân/Hạ/Thu/Đông
    [SerializeField] private Sprite iconSpring;            // Icon Mùa Xuân
    [SerializeField] private Sprite iconSummer;            // Icon Mùa Hạ
    [SerializeField] private Sprite iconAutumn;            // Icon Mùa Thu
    [SerializeField] private Sprite iconWinter;            // Icon Mùa Đông

    [Header("Kho Tài Nguyên (Góc Phải TopBar)")]
    [SerializeField] private TMP_Text txtGold;             // Vàng (Gold)
    [SerializeField] private TMP_Text txtFood;             // Lương thực (Food)
    [SerializeField] private TMP_Text txtCoal;             // Than (Coal)
    [SerializeField] private TMP_Text txtWood;             // Gỗ (Wood)
    [SerializeField] private TMP_Text txtIron;             // Sắt (Iron)
    [SerializeField] private TMP_Text txtMedicine;         // Thuốc men (Medicine)

    [Header("Sản Lượng Tháng Trước (+12/th)")]
    [SerializeField] private TMP_Text txtGoldRate;
    [SerializeField] private TMP_Text txtFoodRate;
    [SerializeField] private TMP_Text txtCoalRate;
    [SerializeField] private TMP_Text txtWoodRate;
    [SerializeField] private TMP_Text txtIronRate;
    [SerializeField] private TMP_Text txtMedicineRate;
    [SerializeField] private Color rateColor = new Color32(0x4C, 0xAF, 0x50, 0xFF);
    [SerializeField] private Color zeroRateColor = new Color32(0x9A, 0x9A, 0x9A, 0xFF);
    [SerializeField] private Color negativeRateColor = new Color32(0xE0, 0x4B, 0x4B, 0xFF);

    [Header("Chỉ Số Dân Sinh (Ở Giữa TopBar)")]
    [SerializeField] private TMP_Text txtPopulation;       // "Dân: 120"
    [SerializeField] private TMP_Text txtHappiness;        // "Vui: 75%"
    [SerializeField] private TMP_Text txtInfection;        // "Dịch bệnh: 3%"
    [SerializeField] private TMP_Text txtReputation;       // Uy tín: 0..100, mốc 50 (ảnh hưởng quy mô đợt di cư)

    [Header("Thanh Đo Bạo Loạn")]
    [SerializeField] private Image imgRiotFill;            // Image Type = Filled
    [SerializeField] private Slider sliderRiot;            // Dùng thay Image nếu thích
    [SerializeField] private TMP_Text txtRiot;             // "Bạo loạn: 35%"
    [SerializeField] private Gradient riotGradient = CreateDefaultRiotGradient();
    [SerializeField, Range(0f, 100f)] private float riotWarningThreshold = 70f;

    private void Start()
    {
        globalSystemManager = HUDLocator.ResolveGlobalSystem(globalSystemManager);

        // GDD v0.3 mục 6.4: bấm vào số Vàng để mở Ngân khố (mức lương, thuế thu nhập, cấp phát / cắt khẩu phần)
        if (txtGold != null && txtGold.GetComponent<Button>() == null)
        {
            txtGold.raycastTarget = true;
            Button goldButton = txtGold.gameObject.AddComponent<Button>();
            goldButton.transition = Selectable.Transition.None;
            goldButton.onClick.AddListener(PopupManager.Toggle<TreasuryWindow>);
        }

        if (globalSystemManager != null)
        {
            GameEvents.Unlisten(EventID.MonthChanged, OnMonthChanged);
            GameEvents.Unlisten(EventID.ResourcesChanged, OnResourcesChanged);
            GameEvents.Unlisten(EventID.PopulationChanged, OnResourcesChanged);
            GameEvents.Listen(EventID.MonthChanged, OnMonthChanged);
            GameEvents.Listen(EventID.ResourcesChanged, OnResourcesChanged);
            // Dân số / bệnh / hạnh phúc đổi không kèm tài nguyên (có người vào thành, chết...)
            GameEvents.Listen(EventID.PopulationChanged, OnResourcesChanged);

            RefreshAllUI();
        }
        else
        {
            Debug.LogWarning("[TopBarHUDController] Không tìm thấy GlobalSystemManager trong Scene!");
        }
    }

    private void OnDestroy()
    {
        GameEvents.Unlisten(EventID.MonthChanged, OnMonthChanged);
        GameEvents.Unlisten(EventID.ResourcesChanged, OnResourcesChanged);
        GameEvents.Unlisten(EventID.PopulationChanged, OnResourcesChanged);
    }

    private void OnMonthChanged(object param)
    {
        MonthChangedPayload payload = (MonthChangedPayload)param;
        HandleMonthChanged(payload.year, payload.month, payload.season);
        TreasuryWindow.RefreshIfOpen();
    }

    private void OnResourcesChanged(object param)
    {
        UpdateResourceDisplay();
    }

    private void HandleMonthChanged(int year, byte month, SeasonType season)
    {
        string seasonName = season switch
        {
            SeasonType.Spring => "Xuân",
            SeasonType.Summer => "Hạ",
            SeasonType.Autumn => "Thu",
            SeasonType.Winter => "Đông",
            _ => ""
        };

        if (txtDateAndSeason != null)
        {
            txtDateAndSeason.text = $"Năm {year} - Th.{month} ({seasonName})";
        }

        // Cập nhật Sprite Icon Mùa tương ứng
        if (imgSeasonIcon != null)
        {
            imgSeasonIcon.sprite = season switch
            {
                SeasonType.Spring => iconSpring,
                SeasonType.Summer => iconSummer,
                SeasonType.Autumn => iconAutumn,
                SeasonType.Winter => iconWinter,
                _ => null
            };
        }
    }

    // ==========================================
    // LÀM MỚI TOÀN BỘ TOPBAR
    // ==========================================

    public void RefreshAllUI()
    {
        if (globalSystemManager == null) return;

        ref GlobalSystemData data = ref globalSystemManager.GetGlobalDataRef();

        // 1. Cập nhật ngày tháng và icon mùa
        HandleMonthChanged(data.currentYear, data.currentMonth, data.CurrentSeason);

        // 2. Cập nhật tài nguyên, dân sinh & bạo loạn
        UpdateResourceDisplay();
    }

    private void UpdateResourceDisplay()
    {
        if (globalSystemManager == null) return;

        ref GlobalSystemData data = ref globalSystemManager.GetGlobalDataRef();

        // Cập nhật các kho tài nguyên (Format 1.5K, 2M)
        if (txtGold != null) txtGold.text = FormatNumber(data.treasuryGold);
        if (txtFood != null) txtFood.text = FormatNumber(data.stockFood);
        if (txtCoal != null) txtCoal.text = FormatNumber(data.stockCoal);
        if (txtWood != null) txtWood.text = FormatNumber(data.stockWood);
        if (txtIron != null) txtIron.text = FormatNumber(data.stockIron);
        if (txtMedicine != null) txtMedicine.text = FormatNumber(data.stockMedicine);

        // Thay đổi ròng tháng trước (thu − chi): dương xanh, âm đỏ
        ResourceAmounts net = globalSystemManager.LastMonthNet;
        UpdateRate(txtGoldRate, net.gold);
        UpdateRate(txtFoodRate, net.food);
        UpdateRate(txtCoalRate, net.coal);
        UpdateRate(txtWoodRate, net.wood);
        UpdateRate(txtIronRate, net.iron);
        UpdateRate(txtMedicineRate, net.medicine);

        // Cập nhật chỉ số dân sinh
        // "12/60" = dân số / sức chứa các nhà đang ở được (mockup HUD V2)
        if (txtPopulation != null)
            txtPopulation.text = $"{FormatNumber(data.totalPopulation)}/{FormatNumber(GetHousingCapacity(data.totalPopulation))}";
        if (txtHappiness != null) txtHappiness.text = $"{data.overallHappiness:F0}%";
        if (txtInfection != null)
        {
            float infectedPercent = data.totalPopulation > 0 ? data.totalInfected * 100f / data.totalPopulation : 0f;
            txtInfection.text = $"{infectedPercent:F0}%";
        }

        UpdateRiotMeter(data.riotRiskMeter);
        UpdateReputation(data.reputation);
    }

    /// <summary>
    /// Tổng chỗ ở của các nhà đã xây xong + nối đường, quy theo tỉ lệ mẫu đại diện / dân số thật
    /// để cùng đơn vị với dân số trên HUD.
    /// </summary>
    public static int GetHousingCapacity(int population)
    {
        PlayerContain contain = GamePlayController.Instance != null ? GamePlayController.Instance.playerContain : null;
        if (contain == null || contain.buildingManager == null)
            return 0;

        BuildingManager buildings = contain.buildingManager;
        int capacity = 0;
        for (int i = 0; i < buildings.activeCount; i++)
        {
            ref BuildingData b = ref buildings.GetBuildingRef(i);
            if (ResidentAssignmentRules.IsNormalHousing(b.buildingType) && ResidentAssignmentRules.IsBuildingAcceptingResidents(in b))
                capacity += EmergencyOrders.GetHousingCapacity(in b);
        }

        int aliveSample = 0;
        ResidentManager residents = contain.residentManager;
        if (residents != null)
        {
            for (int i = 0; i < residents.activeCount; i++)
                if (residents.GetResidentRef(i).isAlive) aliveSample++;
        }
        float scale = aliveSample > 0 && population > aliveSample ? (float)population / aliveSample : 1f;
        return Mathf.RoundToInt(capacity * scale);
    }

    // Sức chứa nhà đổi khi xây xong / phá nhà mà không kèm sự kiện tài nguyên -> làm mới định kỳ
    private float _nextHousingRefresh;
    private void Update()
    {
        if (globalSystemManager == null || Time.unscaledTime < _nextHousingRefresh)
            return;
        _nextHousingRefresh = Time.unscaledTime + 1f;
        UpdateResourceDisplay();
    }

    private void UpdateReputation(float reputation)
    {
        if (txtReputation == null) return;

        // Reputation 0–100, mốc 50 (GDD 9.6)
        int value = Mathf.RoundToInt(reputation);
        string color = value >= 60 ? "#2F7A3E" : value < 40 ? "#B8432C" : "#332111";   // đậm cho nền sáng (skin V2)
        txtReputation.text = $"<color={color}>{value}</color>";
    }

    private void UpdateRate(TMP_Text text, int amount)
    {
        if (text == null) return;

        if (amount > 0)
        {
            text.text = $"+{FormatNumber(amount)}/th";
            text.color = rateColor;
        }
        else if (amount < 0)
        {
            text.text = $"-{FormatNumber(-amount)}/th";
            text.color = negativeRateColor;
        }
        else
        {
            text.text = "0/th";
            text.color = zeroRateColor;
        }
    }

    private void UpdateRiotMeter(float riotRisk)
    {
        float percent = Mathf.Clamp(riotRisk, 0f, 100f);
        float normalized = percent / 100f;
        Color color = riotGradient != null ? riotGradient.Evaluate(normalized) : Color.white;

        if (imgRiotFill != null)
        {
            imgRiotFill.fillAmount = normalized;
            imgRiotFill.color = color;
        }

        if (sliderRiot != null)
        {
            sliderRiot.minValue = 0f;
            sliderRiot.maxValue = 1f;
            sliderRiot.SetValueWithoutNotify(normalized);

            if (sliderRiot.fillRect != null && sliderRiot.fillRect.TryGetComponent(out Image fill))
            {
                fill.color = color;
            }
        }

        if (txtRiot != null)
        {
            string value = $"{percent:F0}%";
            txtRiot.text = percent >= riotWarningThreshold
                ? $"<color=#{ColorUtility.ToHtmlStringRGB(color)}>{value}</color>"
                : value;
        }
    }

    private static Gradient CreateDefaultRiotGradient()
    {
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(0.30f, 0.80f, 0.35f), 0f),
                new GradientColorKey(new Color(0.95f, 0.80f, 0.20f), 0.5f),
                new GradientColorKey(new Color(0.90f, 0.25f, 0.20f), 1f)
            },
            new[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(1f, 1f)
            });
        return gradient;
    }

    // ==========================================
    // HÀM FORMAT SỐ (1.5K, 2M theo yêu cầu PM)
    // ==========================================
    public static string FormatNumber(int value)
    {
        long abs = Math.Abs((long)value);
        string sign = value < 0 ? "-" : string.Empty;

        if (abs >= 999_950)
        {
            return sign + (abs / 1_000_000f).ToString("0.#", CultureInfo.InvariantCulture) + "M";
        }
        if (abs >= 1_000)
        {
            return sign + (abs / 1_000f).ToString("0.#", CultureInfo.InvariantCulture) + "K";
        }
        return value.ToString(CultureInfo.InvariantCulture);
    }
}
