using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Cửa sổ Thông báo theo Mockup_Notifications (720x760): dòng "TRỰC BAN · N thông báo mới · Tháng · Mùa",
/// thẻ nổi bật cho thông báo khẩn / cảnh báo mới nhất chưa xem, các dòng còn lại có vạch màu theo mức
/// (đỏ = khẩn cấp, vàng = cảnh báo, xanh = thông tin), icon theo nội dung, tiêu đề + mô tả + thời gian.
/// Mục có hành động bấm vào sẽ tới nơi liên quan. Dòng nhân bản từ rowTemplate / featuredTemplate trong prefab.
/// </summary>
public class NoticeWindow : BasePopup
{
    private static readonly Color StripeCritical = new Color32(0xC0, 0x45, 0x2A, 0xFF);
    private static readonly Color StripeWarning = new Color32(0xC9, 0x95, 0x45, 0xFF);
    private static readonly Color StripeInfo = new Color32(0x43, 0x8C, 0x50, 0xFF);
    private static readonly Color StripeRead = new Color32(0x9A, 0xA4, 0x92, 0xFF);

    // Icon theo từ khoá trong nội dung (thứ tự khớp mảng topicIcons trong prefab); không khớp -> icon theo mức
    private static readonly string[][] TopicKeys =
    {
        new[] { "lương thực", "đói", "khẩu phần", "mất mùa", "được mùa" },   // 0 lương thực
        new[] { "nước", "khát", "giếng" },                                     // 1 nước
        new[] { "dịch", "bệnh", "sốt", "cách ly", "chướng khí", "thi thể", "xác" }, // 2 y tế
        new[] { "cổng", "di cư", "tị nạn", "gia đình", "thương nhân" },        // 3 người
        new[] { "than", "lạnh", "bão", "chết cóng", "sưởi", "cháy" },          // 4 lạnh / lửa
        new[] { "nghiên cứu" },                                                 // 5 nghiên cứu
        new[] { "vàng", "lương", "thuế", "nợ", "thị trường", "giá" },          // 6 tiền
        new[] { "kho", "lưu" },                                                 // 7 kho / lưu
        new[] { "bạo loạn", "đình công", "thiết quân" },                      // 8 bạo loạn
    };

    [Header("Thông báo")]
    [SerializeField] private Button btnClose;
    [SerializeField] private RectTransform content;
    [SerializeField] private Button rowTemplate;          // tắt sẵn: Stripe, Icon, Txt_Title, Txt_Desc, Txt_Time
    [SerializeField] private Button featuredTemplate;     // tắt sẵn: như trên + Txt_Caption
    [SerializeField] private TextMeshProUGUI txtEmpty;
    [SerializeField] private TextMeshProUGUI txtUnread;
    [SerializeField] private TextMeshProUGUI txtDate;
    [SerializeField] private Sprite rowUnread;            // nền kem (chưa xem)
    [SerializeField] private Sprite rowRead;              // nền xám xanh (đã xem)
    [SerializeField] private Sprite[] topicIcons;         // theo TopicKeys
    [SerializeField] private Sprite iconCritical;
    [SerializeField] private Sprite iconWarning;
    [SerializeField] private Sprite iconInfo;

    private readonly List<GameObject> _rows = new List<GameObject>();
    private int _seenSerial;   // thông báo có serial lớn hơn = "mới"

    public static void RefreshIfOpen()
    {
        NoticeWindow popup = PopupManager.Find<NoticeWindow>();
        if (popup != null && popup.IsOpen)
            popup.Rebuild();
    }

    protected override void Awake()
    {
        base.Awake();
        if (btnClose != null)
            btnClose.onClick.AddListener(Hide);
        if (rowTemplate != null)
            rowTemplate.gameObject.SetActive(false);
        if (featuredTemplate != null)
            featuredTemplate.gameObject.SetActive(false);
    }

    public override void Show()
    {
        base.Show();
        Rebuild();
    }

    public override void Hide()
    {
        // Đóng cửa sổ = đã xem hết
        IReadOnlyList<NotificationFeed.HistoryEntry> history = NotificationFeed.Instance != null ? NotificationFeed.Instance.History : null;
        if (history != null && history.Count > 0)
            _seenSerial = Mathf.Max(_seenSerial, history[0].serial);
        base.Hide();
    }

    private static GlobalSystemManager Global =>
        GamePlayController.Instance != null && GamePlayController.Instance.playerContain != null
            ? GamePlayController.Instance.playerContain.globalSystemManager
            : null;

    private void Rebuild()
    {
        foreach (GameObject row in _rows)
            Destroy(row);
        _rows.Clear();

        IReadOnlyList<NotificationFeed.HistoryEntry> history = NotificationFeed.Instance != null
            ? NotificationFeed.Instance.History
            : null;
        int count = history != null ? history.Count : 0;
        txtEmpty.gameObject.SetActive(count == 0);

        int unread = 0;
        for (int i = 0; i < count; i++)
            if (history[i].serial > _seenSerial) unread++;
        txtUnread.text = unread > 0 ? $"{unread} thông báo mới" : "Không có thông báo mới";

        GlobalSystemManager g = Global;
        int year = 0, month = 0;
        if (g != null)
        {
            year = g.GetGlobalDataRef().currentYear;
            month = g.GetGlobalDataRef().currentMonth;
        }
        txtDate.text = year > 0 ? $"Tháng {month} · Mùa {SeasonName(month)}, Năm {year}" : string.Empty;

        for (int i = 0; i < count; i++)
        {
            NotificationFeed.HistoryEntry entry = history[i];
            bool isNew = entry.serial > _seenSerial;
            // Thẻ nổi bật: thông báo mới nhất nếu còn mới và là khẩn cấp / cảnh báo
            bool featured = i == 0 && isNew && entry.level != NoticeLevel.Info && featuredTemplate != null;
            Button row = Instantiate(featured ? featuredTemplate : rowTemplate, content);
            row.name = "Notice_" + i;
            row.gameObject.SetActive(true);
            Fill(row.transform, entry, isNew, featured, year, month);

            if (entry.onClick != null)
            {
                System.Action action = entry.onClick;
                row.onClick.AddListener(() =>
                {
                    Hide();
                    action();
                });
            }
            else
            {
                row.targetGraphic.raycastTarget = false;   // không bấm được, giữ màu thường
            }
            _rows.Add(row.gameObject);
        }
    }

    private void Fill(Transform row, in NotificationFeed.HistoryEntry entry, bool isNew, bool featured, int year, int month)
    {
        Split(entry.message, out string tag, out string title, out string desc);
        if (entry.onClick != null)
            title += "  ›";

        Color stripe = !isNew ? StripeRead
            : entry.level == NoticeLevel.Critical ? StripeCritical
            : entry.level == NoticeLevel.Warning ? StripeWarning
            : StripeInfo;
        SetImage(row, "Stripe", null, stripe);
        if (!featured)
        {
            Image bg = row.GetComponent<Image>();
            if (bg != null && rowUnread != null && rowRead != null)
                bg.sprite = isNew ? rowUnread : rowRead;
        }

        SetImage(row, "Icon", PickIcon(entry.message, entry.level), Color.white);
        SetText(row, "Txt_Title", title, featured || entry.level == NoticeLevel.Critical && isNew ? StripeCritical : UISkin.Cream);
        SetText(row, "Txt_Desc", desc, null);
        SetText(row, "Txt_Time", When(entry.year, entry.month, year, month), null);
        if (featured)
        {
            string caption = entry.level == NoticeLevel.Critical ? "KHẨN CẤP" : "CẢNH BÁO";
            if (!string.IsNullOrEmpty(tag))
                caption += " / " + tag.ToUpperInvariant();
            SetText(row, "Txt_Caption", caption, null);
        }
    }

    /// <summary>"[Tin thị trường] A: B" -> tag "Tin thị trường", tiêu đề "A", mô tả "B". Tách ở ": " hoặc " - " đầu tiên.</summary>
    private static void Split(string message, out string tag, out string title, out string desc)
    {
        string text = message ?? string.Empty;
        tag = null;
        if (text.StartsWith("[") && text.IndexOf(']') > 1)
        {
            int close = text.IndexOf(']');
            tag = text.Substring(1, close - 1);
            text = text.Substring(close + 1).TrimStart();
        }

        int cut = text.IndexOf(": ", System.StringComparison.Ordinal);
        int dash = text.IndexOf(" - ", System.StringComparison.Ordinal);
        if (cut < 0 || (dash >= 0 && dash < cut))
            cut = dash;
        if (cut > 0)
        {
            title = text.Substring(0, cut).Trim();
            desc = text.Substring(cut + (text[cut] == ':' ? 1 : 2)).Trim();
            if (desc.Length > 0)
                desc = char.ToUpper(desc[0]) + desc.Substring(1);
        }
        else
        {
            title = text;
            desc = string.Empty;
        }
    }

    private Sprite PickIcon(string message, NoticeLevel level)
    {
        string lower = (message ?? string.Empty).ToLowerInvariant();
        for (int t = 0; t < TopicKeys.Length && topicIcons != null && t < topicIcons.Length; t++)
        {
            foreach (string key in TopicKeys[t])
            {
                if (lower.Contains(key) && topicIcons[t] != null)
                    return topicIcons[t];
            }
        }
        return level == NoticeLevel.Critical ? iconCritical : level == NoticeLevel.Warning ? iconWarning : iconInfo;
    }

    private static string When(int entryYear, int entryMonth, int year, int month)
    {
        if (entryYear <= 0)
            return string.Empty;
        int ago = (year - entryYear) * 12 + (month - entryMonth);
        return ago <= 0 ? "Tháng này" : ago == 1 ? "Tháng trước" : $"Tháng {entryMonth}, Năm {entryYear}";
    }

    private static string SeasonName(int month) => (month - 1) switch
    {
        >= 0 and <= 2 => "Xuân",
        >= 3 and <= 5 => "Hạ",
        >= 6 and <= 8 => "Thu",
        _ => "Đông"
    };

    /// <summary>Con theo tên: trực tiếp, trong cột chữ "Text" hoặc trong hộp icon "IconBox".</summary>
    private static Transform FindPart(Transform row, string child) =>
        row.Find(child) ?? row.Find("Text/" + child) ?? row.Find("IconBox/" + child);

    private static void SetImage(Transform row, string child, Sprite sprite, Color color)
    {
        Transform t = FindPart(row, child);
        if (t == null || !t.TryGetComponent(out Image image))
            return;
        if (sprite != null)
            image.sprite = sprite;
        image.color = color;
    }

    private static void SetText(Transform row, string child, string value, Color? color)
    {
        Transform t = FindPart(row, child);
        if (t == null || !t.TryGetComponent(out TMP_Text text))
            return;
        text.text = value ?? string.Empty;
        if (color.HasValue)
            text.color = color.Value;
        text.gameObject.SetActive(!string.IsNullOrEmpty(value));
    }
}
