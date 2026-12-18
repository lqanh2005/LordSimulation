using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Hộp thư (Mockup_Mail 780x648) và Nội dung thư (Mockup_Letter 680x560).</summary>
public static partial class PopupPrefabBuilder
{
    private static readonly Color PaperColor = new Color32(0xF8, 0xF5, 0xEA, 0xFF);
    private static readonly Color SectionInk = new Color32(0x4E, 0x5E, 0x48, 0xFF);

    private static MailWindow BuildMail()
    {
        MailWindow popup = NewPopup<MailWindow>(OrderWindow);
        Sprite envelope = Ui("V2/Icons/mail.png");
        UIWidgets.Window w = UIWidgets.CreateWindow(popup.transform, "Root", new Vector2(780f, 648f), "HỘP THƯ", Noop, 46f,
            icon: envelope);

        // Dải "THƯ ĐẾN" + số thư chưa đọc
        RectTransform bar = UIWidgets.Rect(w.frame, "InboxBar");
        UIWidgets.TopLeft(bar, 34f, 92f, 712f, 38f);
        UIWidgets.Image(bar, Skin.fillWhite, new Color32(0xD5, 0xDE, 0xCD, 0xFF));
        TextMeshProUGUI inbox = UIWidgets.Text(bar, "Txt_Inbox", "THƯ ĐẾN", 15f, SectionInk, TextAlignmentOptions.Left);
        UIWidgets.TopLeft(inbox.rectTransform, 14f, 0f, 300f, 38f);
        TextMeshProUGUI unread = UIWidgets.Text(bar, "Txt_Unread", "", 14f, UISkin.Cream, TextAlignmentOptions.Right);
        UIWidgets.TopLeft(unread.rectTransform, 400f, 0f, 298f, 38f);

        // Thẻ thư mới nhất
        RectTransform card = UIWidgets.Box(w.frame, "Featured");
        UIWidgets.TopLeft(card, 34f, 146f, 712f, 176f);
        card.GetComponent<Image>().color = PaperColor;
        RectTransform iconRt = UIWidgets.Rect(card, "Icon");
        UIWidgets.TopLeft(iconRt, 22f, 46f, 76f, 66f);
        UISkin.SetIcon(iconRt.gameObject.AddComponent<Image>(), envelope);
        TextMeshProUGUI caption = UIWidgets.Text(card, "Txt_Caption", "THƯ MỚI", 13f, UISkin.Negative, TextAlignmentOptions.Left, true);
        UIWidgets.TopLeft(caption.rectTransform, 118f, 20f, 560f, 20f);
        TextMeshProUGUI title = UIWidgets.Text(card, "Txt_Title", "", 26f, UISkin.Cream, TextAlignmentOptions.Left, true);
        title.overflowMode = TextOverflowModes.Overflow;
        UIWidgets.TopLeft(title.rectTransform, 118f, 42f, 560f, 40f);
        TextMeshProUGUI from = UIWidgets.Text(card, "Txt_From", "", 15f, UISkin.Tan, TextAlignmentOptions.Left);
        UIWidgets.TopLeft(from.rectTransform, 118f, 88f, 420f, 24f);
        Button read = UIWidgets.BoxButton(card, "Btn_Read", "Đọc thư", 18f, null);
        UIWidgets.TopLeft((RectTransform)read.transform, 548f, 116f, 142f, 44f);
        read.GetComponentInChildren<TextMeshProUGUI>().overflowMode = TextOverflowModes.Overflow;

        // "THƯ KHÁC" + danh sách
        RectTransform others = UIWidgets.Rect(w.frame, "Others");
        UIWidgets.TopLeft(others, 34f, 336f, 712f, 290f);
        TextMeshProUGUI otherLabel = UIWidgets.Text(others, "Txt_Label", "THƯ KHÁC", 16f, SectionInk, TextAlignmentOptions.Left);
        UIWidgets.TopLeft(otherLabel.rectTransform, 0f, 0f, 300f, 28f);
        RectTransform line = UIWidgets.Rect(others, "Line");
        UIWidgets.TopLeft(line, 0f, 32f, 712f, 2f);
        UIWidgets.Image(line, null, new Color32(0xB9, 0xC3, 0xAF, 0xFF));
        RectTransform content = UIWidgets.ScrollList(others, "List", 10f, new RectOffset(0, 0, 0, 8), out RectTransform viewport);
        UIWidgets.TopLeft(viewport, 0f, 46f, 712f, 244f);

        RectTransform row = UIWidgets.Rect(content, "Row_Template");
        row.gameObject.AddComponent<LayoutElement>().preferredHeight = 62f;
        Image rowBg = UIWidgets.Image(row, Ui("V2/Parts/Frame_582.png"), Color.white, true);
        Button rowButton = row.gameObject.AddComponent<Button>();
        rowButton.targetGraphic = rowBg;
        UISkin.SetButtonTint(rowButton);
        RectTransform rowIcon = UIWidgets.Rect(row, "Icon");
        AnchorMiddle(rowIcon, 14f, 36f);
        rowIcon.sizeDelta = new Vector2(36f, 31f);
        UISkin.SetIcon(rowIcon.gameObject.AddComponent<Image>(), envelope);
        TextMeshProUGUI rowTitle = UIWidgets.Text(row, "Txt_Title", "", 17f, UISkin.Cream, TextAlignmentOptions.Left);
        UIWidgets.TopLeft(rowTitle.rectTransform, 64f, 8f, 600f, 26f);
        TextMeshProUGUI rowFrom = UIWidgets.Text(row, "Txt_From", "", 13f, UISkin.Tan, TextAlignmentOptions.Left);
        UIWidgets.TopLeft(rowFrom.rectTransform, 64f, 34f, 600f, 20f);
        row.gameObject.SetActive(false);

        TextMeshProUGUI empty = UIWidgets.Text(w.frame, "Txt_Empty", "Chưa có thư nào.", 16f, UISkin.Muted);
        UIWidgets.TopLeft(empty.rectTransform, 34f, 300f, 712f, 30f);

        SetRootWindow(popup, w.overlay.gameObject, w.frame);
        SetRef(popup, "btnClose", CloseButtonOf(w.frame));
        SetRef(popup, "txtUnread", unread);
        SetRef(popup, "featuredCard", card.gameObject);
        SetRef(popup, "txtFeaturedCaption", caption);
        SetRef(popup, "txtFeaturedTitle", title);
        SetRef(popup, "txtFeaturedFrom", from);
        SetRef(popup, "btnRead", read);
        SetRef(popup, "otherSection", others.gameObject);
        SetRef(popup, "content", content);
        SetRef(popup, "rowTemplate", rowButton);
        SetRef(popup, "txtEmpty", empty);
        SetRef(popup, "rowUnread", Ui("V2/Parts/Frame_582.png"));
        SetRef(popup, "rowRead", Ui("V2/Parts/Frame_579.png"));
        return popup;
    }

    private static LetterWindow BuildLetter()
    {
        LetterWindow popup = NewPopup<LetterWindow>(OrderWindow + 10);
        UIWidgets.Window w = UIWidgets.CreateWindow(popup.transform, "Root", new Vector2(680f, 560f), "NỘI DUNG THƯ", Noop, 46f,
            icon: Ui("V2/Icons/mail.png"));

        // Tờ giấy + kẹp giấy ở mép trên
        RectTransform paper = UIWidgets.Box(w.frame, "Paper");
        UIWidgets.TopLeft(paper, 40f, 102f, 600f, 366f);
        paper.GetComponent<Image>().color = PaperColor;
        RectTransform clip = UIWidgets.Rect(paper, "Clip");
        clip.anchorMin = clip.anchorMax = new Vector2(0.5f, 1f);
        clip.pivot = new Vector2(0.5f, 0.5f);
        clip.anchoredPosition = Vector2.zero;
        clip.sizeDelta = new Vector2(104f, 20f);
        UIWidgets.Image(clip, Skin.fillWhite, new Color32(0x9A, 0xA4, 0x92, 0xFF));

        TextMeshProUGUI caption = UIWidgets.Text(paper, "Txt_Caption", "", 13f, UISkin.Tan, TextAlignmentOptions.Left);
        UIWidgets.TopLeft(caption.rectTransform, 26f, 28f, 548f, 20f);
        TextMeshProUGUI title = UIWidgets.Text(paper, "Txt_Title", "", 28f, UISkin.Negative, TextAlignmentOptions.Left, true);
        title.overflowMode = TextOverflowModes.Overflow;
        UIWidgets.TopLeft(title.rectTransform, 26f, 54f, 548f, 42f);
        RectTransform rule = UIWidgets.Rect(paper, "Rule");
        UIWidgets.TopLeft(rule, 26f, 104f, 548f, 2f);
        UIWidgets.Image(rule, null, new Color32(0xC9, 0xA1, 0x5A, 0xFF));
        TextMeshProUGUI body = UIWidgets.Text(paper, "Txt_Body", "", 15f, UISkin.Cream, TextAlignmentOptions.TopLeft);
        body.textWrappingMode = TextWrappingModes.Normal;
        body.overflowMode = TextOverflowModes.Overflow;
        body.lineSpacing = 12f;
        UIWidgets.TopLeft(body.rectTransform, 26f, 120f, 548f, 168f);

        TextMeshProUGUI sender = UIWidgets.Text(paper, "Txt_Sender", "", 15f, UISkin.Tan, TextAlignmentOptions.Left);
        UIWidgets.TopLeft(sender.rectTransform, 26f, 306f, 240f, 40f);
        Button prev = UIWidgets.BoxButton(paper, "Btn_Prev", "‹", 22f, null);
        UIWidgets.TopLeft((RectTransform)prev.transform, 286f, 306f, 42f, 40f);
        TextMeshProUGUI page = UIWidgets.Text(paper, "Txt_Page", "01 / 01", 14f, UISkin.Tan);
        UIWidgets.TopLeft(page.rectTransform, 332f, 306f, 92f, 40f);
        Button next = UIWidgets.BoxButton(paper, "Btn_Next", "›", 22f, null);
        UIWidgets.TopLeft((RectTransform)next.transform, 428f, 306f, 42f, 40f);
        foreach (Button b in new[] { prev, next })
        {
            TextMeshProUGUI sign = b.GetComponentInChildren<TextMeshProUGUI>();
            sign.overflowMode = TextOverflowModes.Overflow;
            UIWidgets.Stretch(sign.rectTransform);
        }
        RectTransform stamp = UIWidgets.Rect(paper, "Stamp");
        UIWidgets.TopLeft(stamp, 528f, 298f, 44f, 50f);
        UISkin.SetIcon(stamp.gameObject.AddComponent<Image>(), Ui("V2/Icons/1212412.png"));

        Button back = IconButton(w.frame, "Btn_Back", "Về hộp thư", Ui("V2/Icons/12123.png"), SlabLight, false, 17f, out _, out _);
        UIWidgets.TopLeft((RectTransform)back.transform, 40f, 484f, 194f, 48f);

        SetRootWindow(popup, w.overlay.gameObject, w.frame);
        SetRef(popup, "btnClose", CloseButtonOf(w.frame));
        SetRef(popup, "btnBack", back);
        SetRef(popup, "txtCaption", caption);
        SetRef(popup, "txtTitle", title);
        SetRef(popup, "txtBody", body);
        SetRef(popup, "txtSender", sender);
        SetRef(popup, "txtPage", page);
        SetRef(popup, "btnPrev", prev);
        SetRef(popup, "btnNext", next);
        return popup;
    }
}
