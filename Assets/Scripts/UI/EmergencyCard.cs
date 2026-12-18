using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Thẻ thông báo có lựa chọn (GDD v0.3 mục 14.3 + 9.4): chuyện gì đang xảy ra, 2–3 lựa chọn kèm giá ngay,
/// "Không làm gì", và thời gian còn lại để quyết định. Không chặn màn hình (thời gian vẫn trôi).
/// Mỗi lựa chọn nhân bản từ optionTemplate trong prefab Popups/EmergencyCard.prefab.
/// </summary>
public class EmergencyCard : BasePopup
{
    [Header("Thẻ lệnh khẩn cấp")]
    [SerializeField] private TextMeshProUGUI txtTitle;
    [SerializeField] private TextMeshProUGUI txtBody;
    [SerializeField] private TextMeshProUGUI txtTimer;
    [SerializeField] private RectTransform options;
    [SerializeField] private Button optionTemplate;   // tắt sẵn

    private readonly List<GameObject> _buttons = new List<GameObject>();

    public static void Open()
    {
        if (EmergencyOrders.State.openEvent == EmergencyEvent.None)
            return;
        PopupManager.Show<EmergencyCard>();
    }

    public static void Close() => PopupManager.Hide<EmergencyCard>();

    protected override void Awake()
    {
        base.Awake();
        if (optionTemplate != null)
            optionTemplate.gameObject.SetActive(false);
    }

    public override void Show()
    {
        EmergencyEvent e = EmergencyOrders.State.openEvent;
        if (e == EmergencyEvent.None)
            return;
        base.Show();
        Rebuild(e);
    }

    private void Rebuild(EmergencyEvent e)
    {
        foreach (GameObject b in _buttons)
            Destroy(b);
        _buttons.Clear();

        txtTitle.text = EmergencyOrders.GetTitle(e);
        txtBody.text = EmergencyOrders.GetDescription(e);

        EmergencyOption[] opts = EmergencyOrders.GetOptions(e);
        float y = 0f;
        foreach (EmergencyOption o in opts)
        {
            EmergencyOrder order = o.order;
            string text = $"<b>{o.label}</b>\n<size=85%><color=#2F7A3E>Được: {o.gain}</color>\n<color=#B8432C>Giá ngay: {o.cost}</color>"
                + (string.IsNullOrEmpty(o.hint) ? "" : $"\n<i>{o.hint}</i>") + "</size>";
            AddButton(text, y, 96f, () => EmergencyOrders.Choose(order));
            y += 104f;
        }
        if (!EmergencyOrders.IsFollowUp(e))
            AddButton("<b>Không làm gì</b>", y, 44f, () => EmergencyOrders.Choose(EmergencyOrder.None));
    }

    private void AddButton(string text, float y, float height, UnityEngine.Events.UnityAction onClick)
    {
        Button button = Instantiate(optionTemplate, options);
        button.name = "Option";
        button.gameObject.SetActive(true);
        RectTransform rt = (RectTransform)button.transform;
        rt.anchoredPosition = new Vector2(0f, -y);
        rt.sizeDelta = new Vector2(rt.sizeDelta.x, height);
        button.GetComponentInChildren<TMP_Text>(true).text = text;
        button.onClick.AddListener(onClick);
        _buttons.Add(button.gameObject);
    }

    // Cập nhật "thời gian còn lại" của thẻ (tới hết tháng thì tự động Không làm gì)
    private void Update()
    {
        if (txtTimer == null || !IsOpen)
            return;
        GlobalSystemManager g = GamePlayController.Instance != null && GamePlayController.Instance.playerContain != null
            ? GamePlayController.Instance.playerContain.globalSystemManager
            : null;
        if (g == null)
            return;
        float left = Mathf.Clamp01(1f - g.GetGlobalDataRef().timeTickProgress);
        float seconds = g.SpeedMultiplier > 0f ? left * g.RealSecondsPerMonth / g.SpeedMultiplier : float.PositiveInfinity;
        txtTimer.text = float.IsInfinity(seconds)
            ? "Thời gian đang dừng - hết tháng mà chưa chọn sẽ tính là Không làm gì"
            : $"Còn khoảng {Mathf.CeilToInt(seconds)} giây (hết tháng) để quyết định";
    }
}
