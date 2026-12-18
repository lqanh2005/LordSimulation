using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Cửa sổ mua / bán Lương thực, Than, Gỗ theo lô với thương nhân ở Cổng. Prefab: Popups/MerchantPopup.prefab
/// (mỗi hàng của MerchantManager.TradeGoods một dòng, 4 nút Mua 10 / Mua 50 / Bán 10 / Bán 50).
/// Nút mở trên HUD là MerchantHudButton (chỉ hiện khi thương nhân đang ở Cổng).
/// </summary>
public class MerchantPopup : BasePopup
{
    public static readonly int[] LotSizes = { 10, 50 };

    [Header("Thương nhân")]
    [SerializeField] private Button btnClose;
    [SerializeField] private TextMeshProUGUI txtTitle;
    [SerializeField] private TextMeshProUGUI txtSummary;
    [SerializeField] private TextMeshProUGUI txtStatus;
    [SerializeField] private TextMeshProUGUI[] rowInfos;      // theo MerchantManager.TradeGoods
    [SerializeField] private Button[] rowButtons;              // dòng i: [i*4 + 0..1] = Mua theo LotSizes, [i*4 + 2..3] = Bán

    private MerchantManager _merchant;

    protected override void Awake()
    {
        base.Awake();
        if (btnClose != null)
            btnClose.onClick.AddListener(Hide);

        int perRow = LotSizes.Length * 2;
        for (int i = 0; i < rowInfos.Length && i < MerchantManager.TradeGoods.Length; i++)
        {
            ResourceType type = MerchantManager.TradeGoods[i];
            for (int k = 0; k < LotSizes.Length; k++)
            {
                int amount = LotSizes[k];
                rowButtons[i * perRow + k].onClick.AddListener(() => DoBuy(type, amount));
                rowButtons[i * perRow + LotSizes.Length + k].onClick.AddListener(() => DoSell(type, amount));
            }
        }
    }

    private void OnEnable()
    {
        GameEvents.Listen(EventID.MerchantLeft, OnMerchantChanged);
        GameEvents.Listen(EventID.MerchantTraded, OnMerchantChanged);
        GameEvents.Listen(EventID.ResourcesChanged, OnMerchantChanged);
        GameEvents.Listen(EventID.MonthChanged, OnMerchantChanged);
    }

    private void OnDisable()
    {
        GameEvents.Unlisten(EventID.MerchantLeft, OnMerchantChanged);
        GameEvents.Unlisten(EventID.MerchantTraded, OnMerchantChanged);
        GameEvents.Unlisten(EventID.ResourcesChanged, OnMerchantChanged);
        GameEvents.Unlisten(EventID.MonthChanged, OnMerchantChanged);
    }

    private void OnMerchantChanged(object param) => Refresh();

    public override void Show()
    {
        MerchantManager merchant = ResolveMerchant();
        if (merchant == null || !merchant.IsPresent)
        {
            NotificationFeed.Show("Hiện không có thương nhân ở Cổng", NoticeLevel.Info, "merchant-none");
            return;
        }

        txtStatus.text = string.Empty;
        base.Show();
        Refresh();
    }

    // ==========================================
    // CẬP NHẬT
    // ==========================================

    private void Refresh()
    {
        if (!IsOpen)
            return;
        MerchantManager merchant = ResolveMerchant();
        if (merchant == null || !merchant.IsPresent)
        {
            Hide();
            return;
        }

        txtTitle.text = "Thương nhân tại Cổng";
        txtSummary.text = $"Vàng của bạn: <b>{merchant.GetPlayerGold()}</b>   ·   Vàng thương nhân: <b>{merchant.Budget}</b>   ·   Ở lại: <b>{merchant.MonthsLeft} tháng</b>";

        for (int i = 0; i < rowInfos.Length && i < MerchantManager.TradeGoods.Length; i++)
        {
            ResourceType type = MerchantManager.TradeGoods[i];
            rowInfos[i].text =
                $"<b>{MerchantManager.GetResourceName(type)}</b>   Kho: {merchant.GetPlayerStock(type)}   ·   Thương nhân có: {merchant.GetMerchantStock(type)}\n" +
                $"<size=14>Mua <color=#B8432C>{merchant.GetBuyPrice(type)}</color> vàng/đv   ·   Bán <color=#2F7A3E>{merchant.GetSellPrice(type)}</color> vàng/đv</size>";
        }
    }

    private void DoBuy(ResourceType type, int amount)
    {
        MerchantManager merchant = ResolveMerchant();
        if (merchant == null)
            return;

        int price = merchant.GetBuyPrice(type);
        int qty = merchant.Buy(type, amount, out string error);
        SetStatus(qty > 0
            ? $"Đã mua {qty} {MerchantManager.GetResourceName(type)} (-{qty * price} vàng)"
            : error, qty > 0);
    }

    private void DoSell(ResourceType type, int amount)
    {
        MerchantManager merchant = ResolveMerchant();
        if (merchant == null)
            return;

        int price = merchant.GetSellPrice(type);
        int qty = merchant.Sell(type, amount, out string error);
        SetStatus(qty > 0
            ? $"Đã bán {qty} {MerchantManager.GetResourceName(type)} (+{qty * price} vàng)"
            : error, qty > 0);
    }

    private void SetStatus(string message, bool success)
    {
        txtStatus.text = string.IsNullOrEmpty(message) ? string.Empty
            : $"<color={(success ? "#2F7A3E" : "#B8432C")}>{message}</color>";
    }

    public static MerchantManager FindMerchant()
    {
        PlayerContain contain = FindFirstObjectByType<PlayerContain>();
        return contain != null ? contain.merchantManager : FindFirstObjectByType<MerchantManager>();
    }

    private MerchantManager ResolveMerchant()
    {
        if (_merchant == null)
            _merchant = FindMerchant();
        return _merchant;
    }
}
