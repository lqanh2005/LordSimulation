using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class EdictRuleCardView : MonoBehaviour
{
    [SerializeField] private TMP_Text txtTitle;
    [SerializeField] private TMP_Text txtLinks;
    [SerializeField] private TMP_Text txtDetails;
    [SerializeField] private Button btnToggle;
    [SerializeField] private Image imgToggleTrack;
    [SerializeField] private RectTransform toggleKnob;
    [SerializeField] private Button btnDelete;
    [SerializeField] private LayoutElement layoutElement;

    [Header("Kích Thước")]
    [SerializeField] private float headerHeight = 58f;
    [SerializeField] private float bottomPadding = 14f;
    [SerializeField] private float knobPadding = 3f;

    [Header("Màu")]
    [SerializeField] private Color toggleOnColor = new Color32(0x7C, 0xB0, 0x7F, 0xFF);
    [SerializeField] private Color toggleOffColor = new Color32(0xA8, 0xA8, 0xA8, 0xFF);
    [SerializeField] private Color activeTextColor = new Color32(0x33, 0x33, 0x33, 0xFF);
    [SerializeField] private Color inactiveTextColor = new Color32(0x80, 0x80, 0x80, 0xFF);

    public event Action<ushort> ToggleRequested;
    public event Action<ushort> DeleteRequested;
    /// <summary>Đổi thứ tự ưu tiên: -1 = lên trên, +1 = xuống dưới.</summary>
    public event Action<ushort, int> MoveRequested;

    public ushort RuleId { get; private set; }

    private Button btnUp;
    private Button btnDown;

    private const float MoveButtonGap = 6f;

    private void Awake()
    {
        if (btnToggle != null) btnToggle.onClick.AddListener(() => ToggleRequested?.Invoke(RuleId));
        if (btnDelete != null) btnDelete.onClick.AddListener(() => DeleteRequested?.Invoke(RuleId));
        CreateMoveButtons();
    }

    /// <summary>
    /// Nút ↑ / ↓ dựng lúc chạy, cùng cỡ nút Xoá, đặt ngay bên trái nút Bật/Tắt (thẻ chỉ rộng ~430px, bên phải
    /// nút Xoá không còn chỗ); tên sắc lệnh được thu hẹp lại cho vừa. GDD: sắc lệnh xét trên → dưới,
    /// người chơi phải đổi được thứ tự ưu tiên mà không cần xoá đi tạo lại.
    /// </summary>
    private void CreateMoveButtons()
    {
        if (btnDelete == null || btnUp != null)
            return;

        RectTransform del = (RectTransform)btnDelete.transform;
        RectTransform anchor = btnToggle != null ? (RectTransform)btnToggle.transform : del;
        float w = del.sizeDelta.x;
        float downX = anchor.anchoredPosition.x - anchor.sizeDelta.x * anchor.pivot.x - 8f - w;   // mép trái nút Bật/Tắt
        float upX = downX - MoveButtonGap - w;
        btnUp = CreateMoveButton("Btn_Up", "↑", del, anchor, upX, -1);
        btnDown = CreateMoveButton("Btn_Down", "↓", del, anchor, downX, 1);

        if (txtTitle != null)
        {
            RectTransform title = txtTitle.rectTransform;
            float titleLeft = title.anchoredPosition.x - title.sizeDelta.x * title.pivot.x;
            float maxWidth = upX - 8f - titleLeft;
            if (title.sizeDelta.x > maxWidth && maxWidth > 0f)
            {
                title.sizeDelta = new Vector2(maxWidth, title.sizeDelta.y);
                title.anchoredPosition = new Vector2(titleLeft + maxWidth * title.pivot.x, title.anchoredPosition.y);
            }
            if (!txtTitle.enableAutoSizing)
            {
                txtTitle.fontSizeMax = txtTitle.fontSize;
                txtTitle.fontSizeMin = Mathf.Max(10f, txtTitle.fontSize * 0.75f);
                txtTitle.enableAutoSizing = true;
            }
        }
    }

    private Button CreateMoveButton(string name, string label, RectTransform reference, RectTransform row, float x, int delta)
    {
        // Thẻ nhân bản từ thẻ đã có nút -> dùng lại (listener lúc chạy không được nhân bản nên gắn lại)
        Transform existing = reference.parent.Find(name);
        if (existing != null && existing.TryGetComponent(out Button reused))
        {
            reused.onClick.RemoveAllListeners();
            reused.onClick.AddListener(() => MoveRequested?.Invoke(RuleId, delta));
            return reused;
        }

        Image image = RuntimeUIKit.CreateButton(reference.parent, name, label, () => MoveRequested?.Invoke(RuleId, delta));
        RectTransform rt = image.rectTransform;
        rt.anchorMin = row.anchorMin;
        rt.anchorMax = row.anchorMax;
        rt.pivot = new Vector2(0f, row.pivot.y);
        rt.sizeDelta = reference.sizeDelta;
        rt.anchoredPosition = new Vector2(x, row.anchoredPosition.y);

        TMP_Text text = image.GetComponentInChildren<TMP_Text>();
        if (text != null)
            text.fontSize = Mathf.Max(12f, reference.sizeDelta.y * 0.6f);
        return image.GetComponent<Button>();
    }

    public void Bind(ushort ruleId, string title, bool isActive, string links, string details)
    {
        Bind(ruleId, title, isActive, links, details, false, false);
    }

    public void Bind(ushort ruleId, string title, bool isActive, string links, string details, bool canMoveUp, bool canMoveDown)
    {
        CreateMoveButtons();
        if (btnUp != null) btnUp.interactable = canMoveUp;
        if (btnDown != null) btnDown.interactable = canMoveDown;

        RuleId = ruleId;

        if (txtTitle != null) txtTitle.text = title;
        if (txtLinks != null) txtLinks.text = links;
        if (txtDetails != null) txtDetails.text = details;

        SetActiveVisual(isActive);

        if (layoutElement != null)
        {
            float linksHeight = txtLinks != null ? txtLinks.preferredHeight : 0f;
            float detailsHeight = txtDetails != null ? txtDetails.preferredHeight : 0f;
            layoutElement.preferredHeight = headerHeight + Mathf.Max(linksHeight, detailsHeight) + bottomPadding;
        }
    }

    private void SetActiveVisual(bool isActive)
    {
        UISkin skin = UISkin.Instance;
        bool skinned = skin != null && skin.toggleOn != null && imgToggleTrack != null;
        if (skinned)
        {
            // Sprite On/Off của mockup đã có sẵn núm -> ẩn núm rời
            UISkin.SetIcon(imgToggleTrack, isActive ? skin.toggleOn : skin.toggleOff);
            if (toggleKnob != null)
                toggleKnob.gameObject.SetActive(false);
        }
        else if (imgToggleTrack != null)
            imgToggleTrack.color = isActive ? toggleOnColor : toggleOffColor;

        if (toggleKnob != null && !skinned)
        {
            Vector2 anchor = new Vector2(isActive ? 1f : 0f, 0.5f);
            toggleKnob.anchorMin = anchor;
            toggleKnob.anchorMax = anchor;
            toggleKnob.pivot = anchor;
            toggleKnob.anchoredPosition = new Vector2(isActive ? -knobPadding : knobPadding, 0f);
        }

        Color textColor = isActive ? activeTextColor : inactiveTextColor;
        if (txtTitle != null) txtTitle.color = textColor;
        if (txtLinks != null) txtLinks.color = textColor;
        if (txtDetails != null) txtDetails.color = textColor;
    }
}
