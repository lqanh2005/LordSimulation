using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Cửa sổ Ngân khố (GDD v0.3 mục 6.4) theo bố cục Mockup_Tax (778x570): dải đường dẫn, danh sách bên trái
/// (Mức lương / Thuế thu nhập / Hộ thiếu tiền ăn / Dòng tiền tháng trước), bên phải là mức hiện tại với nút − / +
/// hoặc báo cáo dòng tiền. Thuế thu nhập cần Tòa thị chính (= Tax Office). Đổi mức lương / thuế có hiệu lực từ tháng sau.
/// Mở bằng cách bấm vào số Vàng trên HUD. Prefab: Popups/TreasuryWindow.prefab.
/// </summary>
public class TreasuryWindow : BasePopup
{
    private enum Lever { Wage = 0, IncomeTax = 1, Feed = 2, Report = 3 }

    private static readonly string[] LeverNames = { "Mức lương", "Thuế thu nhập", "Hộ thiếu tiền ăn", "Dòng tiền tháng trước" };
    private static readonly Color ItemNormal = new Color32(0xFB, 0xFA, 0xF2, 0xFF);
    private static readonly Color ItemSelected = new Color32(0xBF, 0xD3, 0xB4, 0xFF);

    [Header("Ngân khố")]
    [SerializeField] private Button btnClose;
    [SerializeField] private TextMeshProUGUI txtBreadcrumb;
    [SerializeField] private Button[] items;            // theo thứ tự enum Lever

    [Header("Đòn bẩy")]
    [SerializeField] private GameObject leverPanel;
    [SerializeField] private Image imgLeverIcon;
    [SerializeField] private Sprite[] leverIcons;      // theo thứ tự enum Lever
    [SerializeField] private TextMeshProUGUI txtLeverLabel;
    [SerializeField] private TextMeshProUGUI txtLeverValue;
    [SerializeField] private TextMeshProUGUI txtLeverSub;
    [SerializeField] private Button btnMinus;
    [SerializeField] private Button btnPlus;
    [SerializeField] private TextMeshProUGUI txtRange;
    [SerializeField] private TextMeshProUGUI txtHint;

    [Header("Báo cáo")]
    [SerializeField] private GameObject reportPanel;
    [SerializeField] private TextMeshProUGUI txtReport;

    private Lever _selected = Lever.Wage;

    /// <summary>Mở cửa sổ (dùng làm hành động của thông báo).</summary>
    public static void Open() => PopupManager.Show<TreasuryWindow>();

    public static void RefreshIfOpen()
    {
        TreasuryWindow popup = PopupManager.Find<TreasuryWindow>();
        if (popup != null && popup.IsOpen)
            popup.Refresh();
    }

    protected override void Awake()
    {
        base.Awake();
        if (btnClose != null) btnClose.onClick.AddListener(Hide);
        if (btnMinus != null) btnMinus.onClick.AddListener(() => Step(-1));
        if (btnPlus != null) btnPlus.onClick.AddListener(() => Step(+1));
        for (int i = 0; items != null && i < items.Length; i++)
        {
            Lever lever = (Lever)i;
            items[i].onClick.AddListener(() => Select(lever));
        }
    }

    public override void Show()
    {
        base.Show();
        Refresh();
    }

    private static GlobalSystemManager Global =>
        GamePlayController.Instance != null && GamePlayController.Instance.playerContain != null
            ? GamePlayController.Instance.playerContain.globalSystemManager
            : null;

    private void Select(Lever lever)
    {
        _selected = lever;
        Refresh();
    }

    /// <summary>Nút − / +: đổi mức của đòn bẩy đang chọn một bậc (không vòng lại).</summary>
    private void Step(int delta)
    {
        GlobalSystemManager g = Global;
        if (g == null) return;
        ref GlobalSystemData d = ref g.GetGlobalDataRef();
        switch (_selected)
        {
            case Lever.Wage:
                g.SetPendingWage((WageLevel)Mathf.Clamp((int)d.pendingWageLevel + delta, 0, 4));
                break;
            case Lever.IncomeTax:
                g.SetPendingIncomeTax((EntryTaxLevel)Mathf.Clamp((int)d.pendingIncomeTaxLevel + delta, 0, 4));
                break;
            case Lever.Feed:
                g.SetFeedPolicy(delta > 0 ? FeedPolicy.CutRations : FeedPolicy.Subsidize);
                break;
        }
        Refresh();
    }

    private void Refresh()
    {
        GlobalSystemManager g = Global;
        if (g == null || txtLeverValue == null)
            return;
        ref GlobalSystemData d = ref g.GetGlobalDataRef();

        for (int i = 0; items != null && i < items.Length; i++)
            ((Image)items[i].targetGraphic).color = i == (int)_selected ? ItemSelected : ItemNormal;
        txtBreadcrumb.text = "SỔ THU CHI / " + LeverNames[(int)_selected].ToUpperInvariant();

        bool report = _selected == Lever.Report;
        leverPanel.SetActive(!report);
        reportPanel.SetActive(report);
        if (report)
        {
            txtReport.text = BuildReport(in d);
            return;
        }

        if (leverIcons != null && (int)_selected < leverIcons.Length)
            imgLeverIcon.sprite = leverIcons[(int)_selected];
        txtLeverLabel.text = LeverNames[(int)_selected] + " hiện tại";

        const string pendingColor = "#9A6A12";
        switch (_selected)
        {
            case Lever.Wage:
            {
                txtLeverValue.text = EconomyRules.WageLabel(d.wageLevel);
                string sub = $"×{EconomyRules.GetWageMultiplier(d.wageLevel):0.##} lương theo nghề";
                if (d.pendingWageLevel != d.wageLevel)
                    sub += $"\n<color={pendingColor}>→ {EconomyRules.WageLabel(d.pendingWageLevel)} từ tháng sau</color>";
                txtLeverSub.text = sub;
                txtRange.text = $"{EconomyRules.WageLabel(WageLevel.VeryLow)} - {EconomyRules.WageLabel(WageLevel.VeryHigh)}";
                txtHint.text = "Lương cao: dân vui, làm tốt hơn nhưng thành tốn hơn.";
                SetSteppers((int)d.pendingWageLevel, 4);
                break;
            }
            case Lever.IncomeTax:
            {
                txtLeverValue.text = StabilityRules.EntryTaxLabel(d.incomeTaxLevel);
                string sub = $"{StabilityRules.GetEntryTaxPercent(d.incomeTaxLevel):0}% lương";
                if (d.pendingIncomeTaxLevel != d.incomeTaxLevel)
                    sub += $"\n<color={pendingColor}>→ {StabilityRules.EntryTaxLabel(d.pendingIncomeTaxLevel)} từ tháng sau</color>";
                txtLeverSub.text = sub;
                txtRange.text = $"{StabilityRules.EntryTaxLabel(EntryTaxLevel.Exempt)} - {StabilityRules.EntryTaxLabel(EntryTaxLevel.Harsh)}";
                txtHint.text = g.CurrentBuildingEffects.hasTaxOffice
                    ? "Thuế cao hơn: thu nhiều vàng nhưng dân bất mãn, hộ dễ thiếu tiền."
                    : "<color=#B8432C>Chưa thu được - cần xây Tòa thị chính.</color>";
                SetSteppers((int)d.pendingIncomeTaxLevel, 4);
                break;
            }
            default:
            {
                bool subsidize = d.feedPolicy == FeedPolicy.Subsidize;
                txtLeverValue.text = subsidize ? "Cấp phát" : "<color=#B8432C>Cắt khẩu phần</color>";
                txtLeverSub.text = subsidize ? "Vẫn cho ăn, thành chịu lỗ" : "Hộ thiếu tiền bị đói";
                txtRange.text = "Cấp phát - Cắt khẩu phần";
                txtHint.text = "Áp dụng khi hộ không đủ tiền ăn / sưởi sau khi đã tiêu hết Tài sản.";
                SetSteppers(subsidize ? 0 : 1, 1);
                break;
            }
        }
    }

    private void SetSteppers(int value, int max)
    {
        btnMinus.interactable = value > 0;
        btnPlus.interactable = value < max;
    }

    private static string BuildReport(in GlobalSystemData d)
    {
        EconomyReport r = EconomySystem.LastReport;
        var sb = new System.Text.StringBuilder(768);
        // GDD 6.6: giá thả nổi theo thị trường + sự kiện; người chơi không tự đặt giá
        sb.Append("<b>Giá thị trường</b> (vàng/đơn vị)\n");
        sb.Append(MarketSystem.DescribePrice(ResourceType.Food, in d)).Append("   ")
          .Append(MarketSystem.DescribePrice(ResourceType.Coal, in d)).Append("   ")
          .Append(MarketSystem.DescribePrice(ResourceType.Wood, in d)).Append('\n');
        if (d.marketActiveEvent != MarketEventType.None)
            sb.Append("<color=#9A6A12>").Append(MarketSystem.EventLabel(d.marketActiveEvent)).Append(": còn ").Append(d.marketActiveMonths).Append(" tháng</color>\n");
        if (d.marketPendingEvent != MarketEventType.None && d.marketPendingInMonths <= 1)
            sb.Append("<color=#9A6A12>Sắp tới: ").Append(MarketSystem.EventLabel(d.marketPendingEvent)).Append("</color>\n");
        if (d.blizzardForecast)
            sb.Append("<color=#B8432C>Dự báo bão tuyết tháng sau: than, gỗ ×2</color>\n");
        sb.Append("Tiền ăn ").Append(EconomySystem.LastFoodFee.ToString("0.#")).Append("/người · sưởi ")
          .Append(EconomySystem.LastHeatFee.ToString("0.#")).Append("/người (mùa đông)\n\n");
        sb.Append("<b>Tháng trước</b>\n");
        sb.Append("Trả lương: <color=#B8432C>−").Append(r.wagesPaid).Append("</color>");
        if (r.wagesPaid < r.wagesDue) sb.Append(" / cần ").Append(r.wagesDue);
        sb.Append('\n');
        sb.Append("Thuế thu nhập: <color=#2F7A3E>+").Append(r.incomeTax).Append("</color>\n");
        sb.Append("Hộ trả tiền ăn + sưởi: <color=#2F7A3E>+").Append(r.householdFees).Append("</color>\n");
        if (r.subsidy > 0) sb.Append("Cấp phát cho hộ thiếu tiền: <color=#B8432C>−").Append(r.subsidy).Append("</color>\n");
        sb.Append("Kho vàng thay đổi: ").Append(r.netGold >= 0 ? "<color=#2F7A3E>+" : "<color=#B8432C>").Append(r.netGold).Append("</color>\n");
        if (r.totalDebt > 0) sb.Append("<color=#B8432C>Nợ lương còn lại: ").Append(r.totalDebt).Append(" vàng</color>\n");
        if (r.strikers > 0) sb.Append("<color=#B8432C>Đang đình công: ").Append(Mathf.RoundToInt(r.strikeRate * 100f)).Append("% lao động</color>\n");
        if (r.cutHouseholds > 0) sb.Append("<color=#B8432C>Hộ bị cắt khẩu phần: ").Append(r.cutHouseholds).Append("</color>\n");
        sb.Append("\n<size=85%><i>Lương ròng dân để dành thành Tài sản.</i></size>");
        return sb.ToString();
    }
}
