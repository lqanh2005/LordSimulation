using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Hộp thư theo Mockup_Mail (780x648): dải "THƯ ĐẾN · N thư chưa đọc", thẻ thư mới nhất chưa đọc (nút "Đọc thư"),
/// rồi danh sách "THƯ KHÁC". Bấm thư -> LetterWindow. Mở bằng nút phong thư góc phải trên HUD.
/// Prefab: Popups/MailWindow.prefab (dựng bằng PopupPrefabBuilder.Mail.cs).
/// </summary>
public class MailWindow : BasePopup
{
    [Header("Hộp thư")]
    [SerializeField] private Button btnClose;
    [SerializeField] private TextMeshProUGUI txtUnread;
    [SerializeField] private GameObject featuredCard;
    [SerializeField] private TextMeshProUGUI txtFeaturedCaption;
    [SerializeField] private TextMeshProUGUI txtFeaturedTitle;
    [SerializeField] private TextMeshProUGUI txtFeaturedFrom;
    [SerializeField] private Button btnRead;
    [SerializeField] private GameObject otherSection;     // nhãn "THƯ KHÁC" + danh sách
    [SerializeField] private RectTransform content;
    [SerializeField] private Button rowTemplate;          // tắt sẵn: Icon, Txt_Title, Txt_From
    [SerializeField] private TextMeshProUGUI txtEmpty;
    [SerializeField] private Sprite rowUnread;
    [SerializeField] private Sprite rowRead;

    private readonly List<GameObject> _rows = new List<GameObject>();
    private Letter _featured;

    protected override void Awake()
    {
        base.Awake();
        if (btnClose != null) btnClose.onClick.AddListener(Hide);
        if (btnRead != null) btnRead.onClick.AddListener(() => OpenLetter(_featured));
        if (rowTemplate != null) rowTemplate.gameObject.SetActive(false);
    }

    private void OnEnable() => MailBox.Changed += OnMailChanged;
    private void OnDisable() => MailBox.Changed -= OnMailChanged;

    private void OnMailChanged()
    {
        if (IsOpen)
            Rebuild();
    }

    public override void Show()
    {
        base.Show();
        Rebuild();
    }

    private void Rebuild()
    {
        foreach (GameObject row in _rows)
            Destroy(row);
        _rows.Clear();

        IReadOnlyList<Letter> letters = MailBox.Letters;
        int unread = MailBox.UnreadCount;
        txtUnread.text = unread > 0 ? $"{unread} thư chưa đọc" : "Đã đọc hết";
        txtEmpty.gameObject.SetActive(letters.Count == 0);

        // Thẻ lớn: thư mới nhất chưa đọc; đọc hết thì là thư gần nhất
        _featured = null;
        foreach (Letter l in letters)
        {
            if (!l.read) { _featured = l; break; }
        }
        bool newMail = _featured != null;
        if (_featured == null && letters.Count > 0)
            _featured = letters[0];

        featuredCard.SetActive(_featured != null);
        if (_featured != null)
        {
            txtFeaturedCaption.text = (newMail ? "THƯ MỚI / " : "THƯ GẦN NHẤT / ") + _featured.DateLabel.ToUpperInvariant();
            txtFeaturedTitle.text = _featured.title;
            txtFeaturedFrom.text = $"{_featured.sender} · {_featured.place}";
        }

        int others = 0;
        foreach (Letter letter in letters)
        {
            if (letter == _featured)
                continue;
            Button row = Instantiate(rowTemplate, content);
            row.name = "Letter_" + letter.id;
            row.gameObject.SetActive(true);
            SetText(row.transform, "Txt_Title", letter.title);
            SetText(row.transform, "Txt_From", $"{letter.sender} · {letter.DateLabel}");
            if (row.targetGraphic is Image bg && rowUnread != null && rowRead != null)
                bg.sprite = letter.read ? rowRead : rowUnread;
            Letter target = letter;
            row.onClick.AddListener(() => OpenLetter(target));
            _rows.Add(row.gameObject);
            others++;
        }
        if (otherSection != null)
            otherSection.SetActive(others > 0);
    }

    private static void SetText(Transform row, string child, string value)
    {
        Transform t = row.Find(child);
        if (t != null && t.TryGetComponent(out TMP_Text text))
            text.text = value;
    }

    private void OpenLetter(Letter letter)
    {
        if (letter == null)
            return;
        LetterWindow.Open(letter);
    }
}
