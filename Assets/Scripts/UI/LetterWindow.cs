using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Nội dung thư theo Mockup_Letter (680x560): tờ giấy có "NGƯỜI GỬI · THÁNG", tiêu đề đỏ, gạch vàng, nội dung,
/// tên người gửi + ‹ 01 / 04 › + con dấu; nút "Về hộp thư". Mở thư nào thì thư đó thành đã đọc.
/// Prefab: Popups/LetterWindow.prefab.
/// </summary>
public class LetterWindow : BasePopup
{
    [Header("Thư")]
    [SerializeField] private Button btnClose;
    [SerializeField] private Button btnBack;
    [SerializeField] private TextMeshProUGUI txtCaption;
    [SerializeField] private TextMeshProUGUI txtTitle;
    [SerializeField] private TextMeshProUGUI txtBody;
    [SerializeField] private TextMeshProUGUI txtSender;
    [SerializeField] private TextMeshProUGUI txtPage;
    [SerializeField] private Button btnPrev;
    [SerializeField] private Button btnNext;

    private int _index;

    public static void Open(Letter letter)
    {
        LetterWindow window = PopupManager.Get<LetterWindow>();
        if (window == null || letter == null)
            return;
        IReadOnlyList<Letter> letters = MailBox.Letters;
        int index = 0;
        for (int i = 0; i < letters.Count; i++)
        {
            if (letters[i] == letter) { index = i; break; }
        }
        window._index = index;
        window.Show();
    }

    protected override void Awake()
    {
        base.Awake();
        if (btnClose != null) btnClose.onClick.AddListener(Hide);
        if (btnBack != null) btnBack.onClick.AddListener(BackToMailbox);
        if (btnPrev != null) btnPrev.onClick.AddListener(() => Page(-1));
        if (btnNext != null) btnNext.onClick.AddListener(() => Page(+1));
    }

    public override void Show()
    {
        base.Show();
        Refresh();
    }

    private void Page(int delta)
    {
        _index = Mathf.Clamp(_index + delta, 0, Mathf.Max(0, MailBox.Letters.Count - 1));
        Refresh();
    }

    private void Refresh()
    {
        IReadOnlyList<Letter> letters = MailBox.Letters;
        if (letters.Count == 0)
        {
            Hide();
            return;
        }
        _index = Mathf.Clamp(_index, 0, letters.Count - 1);
        Letter letter = letters[_index];

        txtCaption.text = $"{letter.sender} · {letter.DateLabel}".ToUpperInvariant();
        txtTitle.text = letter.title;
        txtBody.text = letter.body;
        txtSender.text = letter.sender;
        txtPage.text = $"{_index + 1:00} / {letters.Count:00}";
        btnPrev.interactable = _index > 0;
        btnNext.interactable = _index < letters.Count - 1;
        MailBox.MarkRead(letter);
    }

    private void BackToMailbox()
    {
        Hide();
        PopupManager.Show<MailWindow>();
    }
}
