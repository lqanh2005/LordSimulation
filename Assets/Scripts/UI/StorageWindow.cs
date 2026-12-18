using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Cửa sổ Kho (nút "Kho" cột phải HUD V2): mỗi tài nguyên một dòng - tồn kho, thay đổi ròng tháng trước
/// (`GlobalSystemManager.LastMonthNet`) và giá thị trường hiện tại (`MarketSystem`). Esc đóng (GameHotkeys).
/// Prefab: Assets/Prefabs/UI/Popups/StorageWindow.prefab (dựng bằng PopupPrefabBuilder).
/// </summary>
public class StorageWindow : BasePopup
{
    public static readonly string[] Names = { "Gỗ", "Sắt", "Lương thực", "Than", "Thảo dược", "Thuốc men", "Vàng" };
    private static readonly ResourceType[] Types =
        { ResourceType.Wood, ResourceType.Iron, ResourceType.Food, ResourceType.Coal, ResourceType.Herb, ResourceType.Medicine, ResourceType.None };

    [Header("Kho")]
    [SerializeField] private Button btnClose;
    [SerializeField] private TextMeshProUGUI[] txtStock;
    [SerializeField] private TextMeshProUGUI[] txtNet;
    [SerializeField] private TextMeshProUGUI[] txtPrice;

    protected override void Awake()
    {
        base.Awake();
        if (btnClose != null)
            btnClose.onClick.AddListener(Hide);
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

    private void Refresh()
    {
        GlobalSystemManager g = Global;
        if (g == null || txtStock == null)
            return;
        ref GlobalSystemData d = ref g.GetGlobalDataRef();
        ResourceAmounts net = g.LastMonthNet;

        int[] stocks = { d.stockWood, d.stockIron, d.stockFood, d.stockCoal, d.stockHerb, d.stockMedicine, d.treasuryGold };
        int[] nets = { net.wood, net.iron, net.food, net.coal, net.herb, net.medicine, net.gold };
        int count = Mathf.Min(Names.Length, Mathf.Min(txtStock.Length, Mathf.Min(txtNet.Length, txtPrice.Length)));
        for (int i = 0; i < count; i++)
        {
            txtStock[i].text = stocks[i].ToString("N0");
            txtNet[i].text = nets[i] > 0 ? $"<color=#2F7A3E>+{nets[i]:N0}</color>"
                : nets[i] < 0 ? $"<color=#B8432C>{nets[i]:N0}</color>"
                : "<color=#7A7468>0</color>";
            txtPrice[i].text = Types[i] == ResourceType.None ? "-" : DescribePrice(Types[i], in d);
        }
    }

    /// <summary>"3,0 ▲50%" - giá hiện tại và chênh so với giá gốc (khan hiếm / sự kiện thị trường).</summary>
    private static string DescribePrice(ResourceType type, in GlobalSystemData d)
    {
        float price = MarketSystem.GetPrice(type, in d);
        float pct = (price / MarketSystem.GetBasePrice(type) - 1f) * 100f;
        string trend = Mathf.Abs(pct) < 1f ? "" : pct > 0f ? $" <color=#B8432C>▲{pct:0}%</color>" : $" <color=#2F7A3E>▼{-pct:0}%</color>";
        return $"{price:0.0}{trend}";
    }
}
