using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Hộp thoại theo mockup V2 (Assets/UI/V2/Mockup):
///  - Kiểu gọn: Mockup_Alert (dải vàng "Cảnh báo", tam giác + tiêu đề đỏ + nội dung), Mockup_Restore (Khôi phục,
///    nút Đóng + nút đỏ), Mockup_RuleDone (dấu tích xanh, chỉ có nút X).
///  - Kiểu có hình minh hoạ: Mockup_Overwrite (Lưu đè, nút đỏ "Ghi đè"), Mockup_LoadConfirm (Tải, nút xanh).
/// Canvas riêng có sortingOrder cao nhất trong các popup nên luôn nằm trên cùng. Prefab: Popups/ConfirmDialog.prefab.
/// </summary>
public class ConfirmDialog : BasePopup
{
    public enum Icon { Alert, Save, Load, Restore, Success }

    /// <summary>Nội dung một lần mở hộp thoại.</summary>
    public struct Content
    {
        public Icon icon;
        public string header;        // chữ trên dải tiêu đề
        public string caption;       // dòng nhỏ đỏ viết hoa phía trên tiêu đề (chỉ kiểu có hình)
        public string headline;      // tiêu đề lớn
        public string message;       // nội dung
        public string confirmLabel;  // null = chỉ có nút đóng
        public bool danger;          // nút xác nhận màu đỏ
        public bool rich;            // kiểu có hình minh hoạ
    }

    private static readonly Vector2 SizeSimple = new Vector2(466f, 280f);
    private static readonly Vector2 SizeCompact = new Vector2(416f, 236f);
    private static readonly Vector2 SizeRich = new Vector2(676f, 415f);
    public const float HeaderY = 46f;

    [Header("Dải tiêu đề")]
    [SerializeField] private TextMeshProUGUI txtHeader;
    [SerializeField] private Sprite ribbonGreen;
    [SerializeField] private Sprite ribbonAmber;

    [Header("Kiểu gọn")]
    [SerializeField] private GameObject simpleBody;
    [SerializeField] private Image imgIcon;
    [SerializeField] private TextMeshProUGUI txtHeadline;
    [SerializeField] private TextMeshProUGUI txtMessage;

    [Header("Kiểu có hình")]
    [SerializeField] private GameObject richBody;
    [SerializeField] private Image imgArt;
    [SerializeField] private TextMeshProUGUI txtCaption;
    [SerializeField] private TextMeshProUGUI txtRichHeadline;
    [SerializeField] private TextMeshProUGUI txtRichMessage;

    [Header("Nút")]
    [SerializeField] private GameObject buttonRow;
    [SerializeField] private Button btnConfirm;
    [SerializeField] private Button btnClose;      // nút "Đóng" ở đáy
    [SerializeField] private Button btnCloseX;     // nút X trên dải tiêu đề
    [SerializeField] private TextMeshProUGUI txtConfirm;
    [SerializeField] private Image imgConfirmIcon;
    [SerializeField] private Sprite slabGreen;     // nền nút xác nhận thường
    [SerializeField] private Sprite slabRed;       // nền nút xác nhận nguy hiểm (Ghi đè, Khôi phục)

    [Header("Hình (thứ tự theo enum Icon)")]
    [SerializeField] private Sprite[] headerIcons;   // icon nhỏ trước chữ trên dải tiêu đề
    [SerializeField] private Sprite[] bodyIcons;     // icon / hình minh hoạ lớn trong thân

    private Action _onConfirm;
    private bool _isAlert;

    /// <summary>Cảnh báo một nút (dải vàng): tiêu đề đỏ + nội dung. onClose chạy khi đóng.</summary>
    public static void Alert(string headline, string message, Action onClose = null)
    {
        Open(new Content { icon = Icon.Alert, header = "Cảnh báo", headline = headline, message = message }, onClose);
    }

    /// <summary>Cảnh báo cũ một dòng: dòng đầu làm tiêu đề, phần còn lại làm nội dung.</summary>
    public static void Alert(string message, Action onClose = null)
    {
        string text = message ?? string.Empty;
        int cut = text.IndexOf('\n');
        if (cut > 0)
            Alert(text.Substring(0, cut), text.Substring(cut + 1), onClose);
        else
            Alert(text, null, onClose);
    }

    /// <summary>Báo xong việc (dấu tích xanh, Mockup_RuleDone).</summary>
    public static void Success(string message)
    {
        Open(new Content { icon = Icon.Success, header = "XÁC NHẬN", message = message }, null);
    }

    /// <summary>Hỏi xác nhận: "Đóng" huỷ, nút còn lại chạy onConfirm.</summary>
    public static void Ask(in Content content, Action onConfirm) => Open(content, onConfirm);

    /// <summary>Mẫu sẵn: ghi đè ô lưu (Mockup_Overwrite).</summary>
    public static void AskOverwrite(int slot, Action onConfirm)
    {
        Ask(new Content
        {
            icon = Icon.Save, rich = true, danger = true,
            header = "XÁC NHẬN LƯU ĐÈ",
            caption = "Cảnh báo / Dữ liệu",
            headline = "Bản lưu cũ sẽ bị ghi đè",
            message = $"Tiến trình trong ô {slot + 1:00} sẽ bị thay thế.",
            confirmLabel = "Ghi đè",
        }, onConfirm);
    }

    /// <summary>Mẫu sẵn: tải bản lưu (Mockup_LoadConfirm).</summary>
    public static void AskLoad(Action onConfirm)
    {
        Ask(new Content
        {
            icon = Icon.Load, rich = true,
            header = "TẢI TRÒ CHƠI",
            headline = "Xác nhận tải trò chơi",
            message = "Tiến trình hiện tại chưa lưu sẽ bị mất.",
            confirmLabel = "Tải trò chơi",
        }, onConfirm);
    }

    /// <summary>Mẫu sẵn: khôi phục mặc định (Mockup_Restore).</summary>
    public static void AskRestore(Action onConfirm)
    {
        Ask(new Content
        {
            icon = Icon.Restore, danger = true,
            header = "Khôi phục",
            headline = "Xác nhận khôi phục mặc định",
            confirmLabel = "Khôi phục",
        }, onConfirm);
    }

    private static void Open(in Content content, Action action)
    {
        ConfirmDialog dialog = PopupManager.Get<ConfirmDialog>();
        if (dialog != null)
            dialog.OpenInternal(content, action);
    }

    protected override void Awake()
    {
        base.Awake();
        if (btnClose != null) btnClose.onClick.AddListener(OnClose);
        if (btnCloseX != null) btnCloseX.onClick.AddListener(OnClose);
        if (btnConfirm != null) btnConfirm.onClick.AddListener(OnConfirm);
    }

    public override void Hide()
    {
        base.Hide();
        _onConfirm = null;
    }

    private void OpenInternal(in Content c, Action action)
    {
        bool twoButtons = !string.IsNullOrEmpty(c.confirmLabel);
        _isAlert = !twoButtons;

        // Kích thước: có hình > gọn có nút / cảnh báo > chỉ báo xong
        Vector2 size = c.rich ? SizeRich : (c.icon == Icon.Success ? SizeCompact : SizeSimple);
        if (window != null)
            window.sizeDelta = size;

        // Dải tiêu đề (vàng cho Cảnh báo), dựng lại theo chữ mới
        if (txtHeader != null && window != null)
        {
            txtHeader.text = c.header ?? string.Empty;
            UIWidgets.HeaderBar(window, txtHeader, HeaderY, size.x, 62f, 6f, Pick(headerIcons, c.icon), 0f,
                c.icon == Icon.Alert ? ribbonAmber : ribbonGreen);
        }

        if (simpleBody != null)
        {
            simpleBody.SetActive(!c.rich);
            // Thân gọn nằm giữa dải tiêu đề và hàng nút (không có nút thì xuống sát đáy)
            ((RectTransform)simpleBody.transform).offsetMin = new Vector2(24f, twoButtons ? 78f : 26f);
        }
        if (richBody != null) richBody.SetActive(c.rich);

        if (c.rich)
        {
            SetSprite(imgArt, Pick(bodyIcons, c.icon));
            SetText(txtCaption, string.IsNullOrEmpty(c.caption) ? null : c.caption.ToUpperInvariant());
            SetText(txtRichHeadline, c.headline);
            if (txtRichHeadline != null)
                txtRichHeadline.color = c.danger ? UISkin.Negative : UISkin.Cream;
            SetText(txtRichMessage, c.message);
        }
        else
        {
            SetSprite(imgIcon, Pick(bodyIcons, c.icon));
            SetText(txtHeadline, c.headline);
            if (txtHeadline != null)
                txtHeadline.color = c.icon == Icon.Alert ? UISkin.Negative : UISkin.Cream;
            SetText(txtMessage, c.message);
        }

        // Báo xong việc: chỉ có nút X; cảnh báo: chỉ có nút X (mockup); hỏi: Đóng + hành động
        if (buttonRow != null)
            buttonRow.SetActive(twoButtons);
        if (twoButtons)
        {
            txtConfirm.text = c.confirmLabel;
            UISkin.SetSliced((Image)btnConfirm.targetGraphic, c.danger ? slabRed : slabGreen, Color.white);
            LayoutButtons(size.x, c.rich);
        }

        Show();
        _onConfirm = action;   // sau Show (Show không xoá), trước khi người chơi bấm
    }

    /// <summary>Hai nút chia đôi đáy hộp: kiểu có hình nút rộng 290, kiểu gọn 166.</summary>
    private void LayoutButtons(float width, bool rich)
    {
        float buttonW = rich ? 290f : 166f;
        float buttonH = rich ? 52f : 44f;
        float gap = rich ? 24f : 22f;
        Place((RectTransform)btnClose.transform, -(gap + buttonW) * 0.5f, buttonW, buttonH);
        Place((RectTransform)btnConfirm.transform, (gap + buttonW) * 0.5f, buttonW, buttonH);
        // Mockup: nút của hộp gọn chỉ có chữ (nhỏ hơn), hộp có hình có icon × / ✓
        foreach (Button b in new[] { btnClose, btnConfirm })
        {
            Transform icon = b.transform.Find("Icon");
            if (icon != null)
                icon.gameObject.SetActive(rich);
            TMP_Text label = b.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
                label.fontSize = rich ? 20f : 17f;
        }
    }

    private static void Place(RectTransform rt, float x, float w, float h)
    {
        rt.anchoredPosition = new Vector2(x, rt.anchoredPosition.y);
        rt.sizeDelta = new Vector2(w, h);
    }

    private static Sprite Pick(Sprite[] sprites, Icon icon)
    {
        int i = (int)icon;
        return sprites != null && i < sprites.Length ? sprites[i] : null;
    }

    private static void SetSprite(Image image, Sprite sprite)
    {
        if (image == null)
            return;
        image.sprite = sprite;
        image.enabled = sprite != null;
    }

    private static void SetText(TMP_Text text, string value)
    {
        if (text == null)
            return;
        text.text = value ?? string.Empty;
        text.gameObject.SetActive(!string.IsNullOrEmpty(value));
    }

    private void OnClose()
    {
        // Cảnh báo / báo xong: callback chạy khi đóng; hỏi xác nhận: Đóng = huỷ
        Action action = _onConfirm;
        bool isAlert = _isAlert;
        Hide();
        if (isAlert)
            action?.Invoke();
    }

    private void OnConfirm()
    {
        Action action = _onConfirm;
        Hide();
        action?.Invoke();
    }
}
