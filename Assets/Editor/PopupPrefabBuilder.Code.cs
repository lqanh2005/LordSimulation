using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Dựng prefab cho các popup trước đây vẽ bằng code lúc chạy. Bố cục giữ nguyên toạ độ cũ (mockup 1920x1080),
/// dùng UIWidgets / RuntimeUIKit để lấy sprite + font từ UISkin.
/// </summary>
public static partial class PopupPrefabBuilder
{
    [MenuItem("Tools/LordSimulation/Popups/1. Build Code Popup Prefabs")]
    public static void BuildCodePopups()
    {
        if (UISkin.Instance == null)
        {
            Debug.LogError("[Popups] Chưa có UISkin - chạy Tools/LordSimulation/UI Skin/2. Create Or Update Skin Asset trước.");
            return;
        }

        EnsureFolder();
        InTempScene(() =>
        {
            Save(BuildStorage());
            Save(BuildTreasury());
            Save(BuildNotice());
            Save(BuildConfirm());
            Save(BuildEmergency());
            Save(BuildSaveLoad());
            Save(BuildSettings());
            Save(BuildMerchant());
            Save(BuildBuildingInfo());
            Save(BuildResidentInfo());
            Save(BuildFarmCrop());
            Save(BuildTutorialOverlay());
            Save(BuildImmigration());
            Save(BuildMail());
            Save(BuildLetter());
        });
        AssetDatabase.SaveAssets();
        Debug.Log("[Popups] Đã dựng 15 popup prefab ở " + Folder);
    }

    private static UISkin Skin => UISkin.Instance;

    // ==========================================
    // KHO
    // ==========================================

    /// <summary>Chỉ dựng lại cửa sổ Kho (vd. khi thêm loại tài nguyên), không đụng các popup khác.</summary>
    [MenuItem("Tools/LordSimulation/Popups/Rebuild Storage Window")]
    public static void RebuildStorageWindow()
    {
        if (UISkin.Instance == null)
            return;
        EnsureFolder();
        InTempScene(() => Save(BuildStorage()));
    }

    private static StorageWindow BuildStorage()
    {
        StorageWindow popup = NewPopup<StorageWindow>(OrderWindow);
        const float rowTop = 150f, rowHeight = 58f, width = 720f;
        string[] names = StorageWindow.Names;
        float height = rowTop + names.Length * rowHeight + 40f;
        UIWidgets.Window w = UIWidgets.CreateWindow(popup.transform, "Root", new Vector2(width, height), "Kho", Noop, 48f);

        void Header(string text, float x, float colWidth, TextAlignmentOptions align)
        {
            TextMeshProUGUI t = UIWidgets.Text(w.frame, "Head_" + text, text, 15f, UISkin.Muted, align);
            UIWidgets.TopLeft(t.rectTransform, x, 112f, colWidth, 28f);
        }
        Header("Tài nguyên", 60f, 220f, TextAlignmentOptions.Left);
        Header("Tồn kho", 290f, 120f, TextAlignmentOptions.Right);
        Header("Tháng trước", 420f, 120f, TextAlignmentOptions.Right);
        Header("Giá", 560f, 110f, TextAlignmentOptions.Right);

        // Cùng thứ tự với StorageWindow.Names
        Sprite[] icons = { Skin.resWood, Skin.resStone, Skin.resFood, Skin.resCoal, Ui("V2/Icons/herb.png"), Skin.resMedicine, Skin.resGold };
        var stock = new Object[names.Length];
        var net = new Object[names.Length];
        var price = new Object[names.Length];
        for (int i = 0; i < names.Length; i++)
        {
            RectTransform row = UIWidgets.Box(w.frame, "Row_" + i);
            UIWidgets.TopLeft(row, 44f, rowTop + i * rowHeight, width - 88f, rowHeight - 8f);

            RectTransform icon = UIWidgets.Rect(row, "Icon");
            icon.anchorMin = icon.anchorMax = new Vector2(0f, 0.5f);
            icon.pivot = new Vector2(0.5f, 0.5f);
            icon.anchoredPosition = new Vector2(30f, 0f);
            icon.sizeDelta = new Vector2(30f, 30f);
            UISkin.SetIcon(UIWidgets.Image(icon, null, Color.white), icons[i]);

            Cell(row, "Txt_Name", names[i], 56f, 180f, TextAlignmentOptions.Left);
            stock[i] = Cell(row, "Txt_Stock", "", 246f - 44f, 120f, TextAlignmentOptions.Right);
            net[i] = Cell(row, "Txt_Net", "", 376f - 44f, 120f, TextAlignmentOptions.Right);
            price[i] = Cell(row, "Txt_Price", "", 516f - 44f, 110f, TextAlignmentOptions.Right);
        }

        SetRootWindow(popup, w.overlay.gameObject, w.frame);
        SetRef(popup, "btnClose", CloseButtonOf(w.frame));
        SetRefs(popup, "txtStock", stock);
        SetRefs(popup, "txtNet", net);
        SetRefs(popup, "txtPrice", price);
        return popup;
    }

    private static TextMeshProUGUI Cell(RectTransform row, string name, string text, float x, float width, TextAlignmentOptions align)
    {
        TextMeshProUGUI t = UIWidgets.Text(row, name, text, 18f, UISkin.Cream, align);
        t.richText = true;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        RectTransform rt = t.rectTransform;
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 0.5f);
        rt.anchoredPosition = new Vector2(x, 0f);
        rt.sizeDelta = new Vector2(width, 0f);
        return t;
    }

    // ==========================================
    // NGÂN KHỐ
    // ==========================================

    private static TreasuryWindow BuildTreasury()
    {
        // Mockup_Tax 778x570: đường dẫn, danh sách trái, chi tiết phải
        TreasuryWindow popup = NewPopup<TreasuryWindow>(OrderWindow);
        UIWidgets.Window w = UIWidgets.CreateWindow(popup.transform, "Root", new Vector2(778f, 570f), "NGÂN KHỐ", Noop, 46f,
            icon: Ui("V2/Icons/book.png"));

        TextMeshProUGUI breadcrumb = Breadcrumb(w.frame, 34f, 92f, 712f);

        // ---- Trái: danh sách đòn bẩy ----
        RectTransform left = UIWidgets.Rect(w.frame, "LeverList");
        UIWidgets.TopLeft(left, 34f, 144f, 260f, 384f);
        UIWidgets.Image(left, Skin.boxGold, new Color32(0xDC, 0xE3, 0xD4, 0xFF));
        TextMeshProUGUI listTitle = UIWidgets.Text(left, "Txt_Title", "Đòn bẩy", 16f, UISkin.Cream, TextAlignmentOptions.Left);
        UIWidgets.TopLeft(listTitle.rectTransform, 12f, 12f, 230f, 26f);

        string[] names = { "Mức lương", "Thuế thu nhập", "Hộ thiếu tiền ăn", "Dòng tiền tháng trước" };
        Sprite[] icons = { Ui("V2/Icons/people.png"), Ui("V2/Icons/121234.png"), Ui("V2/Icons/food.png"), Ui("V2/Icons/chart.png") };
        var items = new Object[names.Length];
        for (int i = 0; i < names.Length; i++)
        {
            RectTransform item = UIWidgets.Rect(left, "Item_" + i);
            UIWidgets.TopLeft(item, 12f, 50f + i * 62f, 236f, 50f);
            Image bg = UIWidgets.Image(item, Skin.boxGold, Color.white, true);
            Button button = item.gameObject.AddComponent<Button>();
            button.targetGraphic = bg;
            UISkin.SetButtonTint(button);
            RectTransform iconRt = UIWidgets.Rect(item, "Icon");
            AnchorMiddle(iconRt, 10f, 32f);
            iconRt.sizeDelta = new Vector2(32f, 32f);
            UISkin.SetIcon(iconRt.gameObject.AddComponent<Image>(), icons[i]);
            TextMeshProUGUI label = UIWidgets.Text(item, "Label", names[i], 16f, UISkin.Cream, TextAlignmentOptions.Left);
            AnchorMiddle(label.rectTransform, 52f, 178f);
            items[i] = button;
        }

        // ---- Phải: mức hiện tại ----
        RectTransform right = UIWidgets.Box(w.frame, "Detail");
        UIWidgets.TopLeft(right, 310f, 144f, 436f, 384f);

        RectTransform lever = UIWidgets.Rect(right, "LeverPanel");
        UIWidgets.Stretch(lever);
        RectTransform leverIconRt = UIWidgets.Rect(lever, "Icon");
        leverIconRt.anchorMin = leverIconRt.anchorMax = new Vector2(0.5f, 1f);
        leverIconRt.pivot = new Vector2(0.5f, 0.5f);
        leverIconRt.anchoredPosition = new Vector2(0f, -66f);
        leverIconRt.sizeDelta = new Vector2(76f, 76f);
        Image leverIcon = leverIconRt.gameObject.AddComponent<Image>();
        UISkin.SetIcon(leverIcon, Ui("V2/Icons/241414.png"));
        leverIcon.raycastTarget = false;

        TextMeshProUGUI leverLabel = CenterText(lever, "Txt_Label", "", 18f, UISkin.Cream, false, -128f, 30f);
        TextMeshProUGUI leverValue = CenterText(lever, "Txt_Value", "", 38f, UISkin.Cream, true, -174f, 60f);
        leverValue.fontStyle = FontStyles.Bold;
        leverValue.overflowMode = TextOverflowModes.Overflow;
        TextMeshProUGUI leverSub = CenterText(lever, "Txt_Sub", "", 14f, UISkin.Tan, false, -222f, 40f);
        leverSub.textWrappingMode = TextWrappingModes.Normal;
        leverSub.overflowMode = TextOverflowModes.Overflow;

        Button minus = UIWidgets.BoxButton(lever, "Btn_Minus", "−", 26f, null);
        Button plus = UIWidgets.BoxButton(lever, "Btn_Plus", "+", 26f, null);
        foreach ((Button b, float x) in new[] { (minus, -142f), (plus, 142f) })
        {
            RectTransform rt = (RectTransform)b.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, -282f);
            rt.sizeDelta = new Vector2(62f, 42f);
            TextMeshProUGUI sign = b.GetComponentInChildren<TextMeshProUGUI>();
            sign.overflowMode = TextOverflowModes.Overflow;   // ô chữ thấp hơn dòng chữ 26pt -> không được cắt
            UIWidgets.Stretch(sign.rectTransform);
        }
        TextMeshProUGUI range = CenterText(lever, "Txt_Range", "", 14f, UISkin.Cream, false, -282f, 30f);
        range.rectTransform.sizeDelta = new Vector2(200f, 30f);

        RectTransform hintLine = UIWidgets.Rect(lever, "Line");
        hintLine.anchorMin = hintLine.anchorMax = new Vector2(0.5f, 1f);
        hintLine.pivot = new Vector2(0.5f, 0.5f);
        hintLine.anchoredPosition = new Vector2(0f, -322f);
        hintLine.sizeDelta = new Vector2(380f, 1f);
        UIWidgets.Image(hintLine, null, new Color32(0xC9, 0xD1, 0xBF, 0xFF));
        TextMeshProUGUI hint = CenterText(lever, "Txt_Hint", "", 13f, UISkin.Tan, false, -348f, 40f);
        hint.textWrappingMode = TextWrappingModes.Normal;
        hint.rectTransform.sizeDelta = new Vector2(390f, 40f);

        // ---- Phải: báo cáo dòng tiền ----
        RectTransform reportPanel = UIWidgets.Rect(right, "ReportPanel");
        UIWidgets.Stretch(reportPanel);
        TextMeshProUGUI report = UIWidgets.Text(reportPanel, "Txt_Report", "", 15f, UISkin.Cream, TextAlignmentOptions.TopLeft);
        report.textWrappingMode = TextWrappingModes.Normal;
        report.overflowMode = TextOverflowModes.Overflow;
        report.lineSpacing = 6f;
        UIWidgets.Stretch(report.rectTransform, 22f);
        reportPanel.gameObject.SetActive(false);

        SetRootWindow(popup, w.overlay.gameObject, w.frame);
        SetRef(popup, "btnClose", CloseButtonOf(w.frame));
        SetRef(popup, "txtBreadcrumb", breadcrumb);
        SetRefs(popup, "items", items);
        SetRef(popup, "leverPanel", lever.gameObject);
        SetRef(popup, "imgLeverIcon", leverIcon);
        SetRefs(popup, "leverIcons", new Object[] { Ui("V2/Icons/241414.png"), Ui("V2/Icons/121234.png"), Ui("V2/Icons/food.png"), Ui("V2/Icons/chart.png") });
        SetRef(popup, "txtLeverLabel", leverLabel);
        SetRef(popup, "txtLeverValue", leverValue);
        SetRef(popup, "txtLeverSub", leverSub);
        SetRef(popup, "btnMinus", minus);
        SetRef(popup, "btnPlus", plus);
        SetRef(popup, "txtRange", range);
        SetRef(popup, "txtHint", hint);
        SetRef(popup, "reportPanel", reportPanel.gameObject);
        SetRef(popup, "txtReport", report);
        return popup;
    }

    /// <summary>Dải đường dẫn xanh nhạt chữ hoa nhỏ ("SỔ THU CHI / ..."), mockup Thuế / Sắc lệnh / Thông báo.</summary>
    private static TextMeshProUGUI Breadcrumb(RectTransform parent, float x, float y, float width)
    {
        RectTransform bar = UIWidgets.Rect(parent, "Breadcrumb");
        UIWidgets.TopLeft(bar, x, y, width, 36f);
        UIWidgets.Image(bar, Skin.fillWhite, new Color32(0xD5, 0xDE, 0xCD, 0xFF));
        TextMeshProUGUI text = UIWidgets.Text(bar, "Txt", "", 13f, new Color32(0x4E, 0x5E, 0x48, 0xFF), TextAlignmentOptions.Left);
        UIWidgets.Stretch(text.rectTransform);
        text.rectTransform.offsetMin = new Vector2(14f, 0f);
        text.rectTransform.offsetMax = new Vector2(-14f, 0f);
        return text;
    }

    /// <summary>Chữ căn giữa ngang, tâm cách mép trên y (y âm).</summary>
    private static TextMeshProUGUI CenterText(RectTransform parent, string name, string text, float size, Color color, bool title, float y, float height)
    {
        TextMeshProUGUI t = UIWidgets.Text(parent, name, text, size, color, TextAlignmentOptions.Center, title);
        RectTransform rt = t.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0f, y);
        rt.sizeDelta = new Vector2(400f, height);
        return t;
    }

    // ==========================================
    // THÔNG BÁO
    // ==========================================

    private static NoticeWindow BuildNotice()
    {
        // Mockup_Notifications 720x760
        NoticeWindow popup = NewPopup<NoticeWindow>(OrderWindow);
        UIWidgets.Window w = UIWidgets.CreateWindow(popup.transform, "Root", new Vector2(720f, 760f), "THÔNG BÁO", Noop, 46f,
            icon: Ui("V2/Icons/bell.png"));

        // Dòng trạng thái: chip "● TRỰC BAN" + số thông báo mới + ngày trong trò chơi
        RectTransform chip = UIWidgets.Rect(w.frame, "Chip");
        UIWidgets.TopLeft(chip, 34f, 92f, 102f, 26f);
        UIWidgets.Image(chip, Skin.fillWhite, new Color32(0x58, 0x66, 0x50, 0xFF));
        TextMeshProUGUI chipText = UIWidgets.Text(chip, "Txt", "<color=#E9B95C>●</color> TRỰC BAN", 12f, new Color32(0xED, 0xF0, 0xE3, 0xFF));
        UIWidgets.Stretch(chipText.rectTransform);
        TextMeshProUGUI unread = UIWidgets.Text(w.frame, "Txt_Unread", "", 16f, UISkin.Cream, TextAlignmentOptions.Left);
        UIWidgets.TopLeft(unread.rectTransform, 148f, 90f, 260f, 30f);
        TextMeshProUGUI date = UIWidgets.Text(w.frame, "Txt_Date", "", 14f, UISkin.Tan, TextAlignmentOptions.Right);
        UIWidgets.TopLeft(date.rectTransform, 400f, 90f, 286f, 30f);

        RectTransform listBox = UIWidgets.Rect(w.frame, "ListBox");
        UIWidgets.TopLeft(listBox, 28f, 132f, 664f, 600f);
        UIWidgets.Image(listBox, Skin.boxGold, new Color32(0xDC, 0xE3, 0xD4, 0xFF));
        RectTransform content = UIWidgets.ScrollList(listBox, "List", 12f, new RectOffset(0, 0, 12, 12), out RectTransform viewport);
        UIWidgets.Stretch(viewport);
        viewport.offsetMin = new Vector2(12f, 4f);
        viewport.offsetMax = new Vector2(-12f, -4f);

        Button row = NoticeRow(content, "Row_Template", 74f, Ui("V2/Parts/Frame_582.png"), false);
        Button featured = NoticeRow(content, "Featured_Template", 120f, Ui("V2/Parts/Frame_594.png"), true);

        TextMeshProUGUI empty = UIWidgets.Text(w.frame, "Txt_Empty", "Chưa có thông báo nào.", 16f, UISkin.Muted);
        UIWidgets.TopLeft(empty.rectTransform, 28f, 300f, 664f, 30f);

        SetRootWindow(popup, w.overlay.gameObject, w.frame);
        SetRef(popup, "btnClose", CloseButtonOf(w.frame));
        SetRef(popup, "content", content);
        SetRef(popup, "rowTemplate", row);
        SetRef(popup, "featuredTemplate", featured);
        SetRef(popup, "txtEmpty", empty);
        SetRef(popup, "txtUnread", unread);
        SetRef(popup, "txtDate", date);
        SetRef(popup, "rowUnread", Ui("V2/Parts/Frame_582.png"));
        SetRef(popup, "rowRead", Ui("V2/Parts/Frame_579.png"));
        // Theo NoticeWindow.TopicKeys: lương thực, nước, y tế, người, lạnh/lửa, nghiên cứu, tiền, kho, bạo loạn
        SetRefs(popup, "topicIcons", new Object[]
        {
            Ui("V2/Icons/food.png"), Ui("V2/Icons/well.png"), Ui("V2/Icons/Group_49.png"), Ui("V2/Icons/Group_48.png"),
            Ui("V2/Icons/fire.png"), Ui("V2/Icons/Group_47.png"), Ui("V2/Icons/121234.png"), Ui("V2/Icons/12412.png"),
            Ui("V2/Icons/flag.png"),
        });
        SetRef(popup, "iconCritical", Ui("V2/Icons/warning.png"));
        SetRef(popup, "iconWarning", Ui("V2/Icons/bell.png"));
        SetRef(popup, "iconInfo", Ui("V2/Icons/check.png"));
        return popup;
    }

    /// <summary>Mẫu một dòng thông báo: nền giấy, vạch màu trái, icon, cột chữ (tiêu đề + mô tả), giờ góc phải dưới.</summary>
    private static Button NoticeRow(RectTransform content, string name, float height, Sprite background, bool featured)
    {
        RectTransform row = UIWidgets.Rect(content, name);
        row.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
        Image bg = UIWidgets.Image(row, background, Color.white, true);
        Button button = row.gameObject.AddComponent<Button>();
        button.targetGraphic = bg;
        UISkin.SetButtonTint(button);

        RectTransform stripe = UIWidgets.Rect(row, "Stripe");
        stripe.anchorMin = new Vector2(0f, 0f);
        stripe.anchorMax = new Vector2(0f, 1f);
        stripe.pivot = new Vector2(0f, 0.5f);
        stripe.offsetMin = new Vector2(2f, 2f);
        stripe.offsetMax = new Vector2(7f, -2f);
        UIWidgets.Image(stripe, null, Color.white);

        float textX;
        if (featured)
        {
            RectTransform iconBox = UIWidgets.Rect(row, "IconBox");
            AnchorMiddle(iconBox, 18f, 94f);
            iconBox.sizeDelta = new Vector2(94f, 88f);
            UIWidgets.Image(iconBox, Skin.boxGold, new Color32(0xEA, 0xD9, 0xB5, 0xFF));
            RectTransform iconRt = UIWidgets.Rect(iconBox, "Icon");
            UIWidgets.Center(iconRt, 56f, 56f);
            Image icon = iconRt.gameObject.AddComponent<Image>();
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            textX = 128f;
        }
        else
        {
            RectTransform iconRt = UIWidgets.Rect(row, "Icon");
            AnchorMiddle(iconRt, 20f, 44f);
            iconRt.sizeDelta = new Vector2(44f, 44f);
            Image icon = iconRt.gameObject.AddComponent<Image>();
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            textX = 80f;
        }

        RectTransform column = UIWidgets.Rect(row, "Text");
        UIWidgets.Stretch(column);
        column.offsetMin = new Vector2(textX, 8f);
        column.offsetMax = new Vector2(-110f, -8f);
        Column(column, featured ? 4f : 2f, TextAnchor.MiddleLeft);
        if (featured)
        {
            TextMeshProUGUI caption = FlowText(column, "Txt_Caption", "", 12f, UISkin.Negative, TextAlignmentOptions.Left, true);
            caption.fontStyle = FontStyles.Bold;
        }
        TextMeshProUGUI title = FlowText(column, "Txt_Title", "", featured ? 23f : 17f, UISkin.Cream, TextAlignmentOptions.Left);
        TextMeshProUGUI desc = FlowText(column, "Txt_Desc", "", featured ? 15f : 14f, UISkin.Tan, TextAlignmentOptions.Left);

        TextMeshProUGUI time = UIWidgets.Text(row, "Txt_Time", "", 12f, UISkin.Tan, TextAlignmentOptions.BottomRight);
        RectTransform tr = time.rectTransform;
        tr.anchorMin = tr.anchorMax = tr.pivot = new Vector2(1f, 0f);
        tr.anchoredPosition = new Vector2(-14f, 8f);
        tr.sizeDelta = new Vector2(120f, 20f);

        row.gameObject.SetActive(false);
        return button;
    }

    // ==========================================
    // HỘP THOẠI XÁC NHẬN
    // ==========================================

    private static ConfirmDialog BuildConfirm()
    {
        ConfirmDialog popup = NewPopup<ConfirmDialog>(OrderDialog);

        // Khung dựng ở cỡ lớn nhất (có hình minh hoạ 676x415); ConfirmDialog đổi cỡ khi mở
        UIWidgets.Window w = UIWidgets.CreateWindow(popup.transform, "Root", new Vector2(676f, 415f), "Xác nhận", Noop,
            ConfirmDialog.HeaderY);
        RectTransform frame = w.frame;

        // ---- Thân gọn (Cảnh báo / Khôi phục / Đã kích hoạt): icon, tiêu đề, nội dung căn giữa ----
        RectTransform simple = UIWidgets.Rect(frame, "SimpleBody");
        UIWidgets.Stretch(simple);
        simple.offsetMin = new Vector2(24f, 78f);
        simple.offsetMax = new Vector2(-24f, -84f);
        Column(simple, 8f, TextAnchor.MiddleCenter);
        Image icon = LayoutIcon(simple, "Icon", Ui("V2/Icons/warning.png"), 40f);
        TextMeshProUGUI headline = FlowText(simple, "Txt_Headline", "", 26f, UISkin.Negative, TextAlignmentOptions.Center, true);
        headline.fontStyle = FontStyles.Bold;
        TextMeshProUGUI message = FlowText(simple, "Txt_Message", "", 18f, UISkin.Cream, TextAlignmentOptions.Center);
        message.lineSpacing = 18f;

        // ---- Thân có hình (Lưu đè / Tải): hộp viền, hình minh hoạ trái, chữ phải ----
        RectTransform rich = UIWidgets.Box(frame, "RichBody");
        UIWidgets.Stretch(rich);
        rich.offsetMin = new Vector2(34f, 100f);
        rich.offsetMax = new Vector2(-34f, -96f);

        RectTransform artBox = UIWidgets.Rect(rich, "ArtBox");
        artBox.anchorMin = new Vector2(0f, 0f);
        artBox.anchorMax = new Vector2(0f, 1f);
        artBox.pivot = new Vector2(0f, 0.5f);
        artBox.offsetMin = new Vector2(12f, 12f);
        artBox.offsetMax = new Vector2(232f, -12f);
        UIWidgets.Image(artBox, Skin.fillWhite, new Color32(0xDC, 0xE3, 0xD4, 0xFF));
        RectTransform artRt = UIWidgets.Rect(artBox, "Art");
        UIWidgets.Center(artRt, 104f, 104f);
        Image art = artRt.gameObject.AddComponent<Image>();
        UISkin.SetIcon(art, Ui("V2/Icons/warning.png"));
        art.raycastTarget = false;

        RectTransform divider = UIWidgets.Rect(rich, "Divider");
        divider.anchorMin = new Vector2(0f, 0f);
        divider.anchorMax = new Vector2(0f, 1f);
        divider.offsetMin = new Vector2(248f, 14f);
        divider.offsetMax = new Vector2(250f, -14f);
        UIWidgets.Image(divider, null, new Color32(0xC9, 0xD1, 0xBF, 0xFF));

        RectTransform textCol = UIWidgets.Rect(rich, "Text");
        UIWidgets.Stretch(textCol);
        textCol.offsetMin = new Vector2(270f, 14f);
        textCol.offsetMax = new Vector2(-20f, -14f);
        Column(textCol, 10f, TextAnchor.MiddleLeft);
        TextMeshProUGUI caption = FlowText(textCol, "Txt_Caption", "", 14f, UISkin.Negative, TextAlignmentOptions.Left, true);
        caption.fontStyle = FontStyles.Bold;
        TextMeshProUGUI richHeadline = FlowText(textCol, "Txt_Headline", "", 24f, UISkin.Cream, TextAlignmentOptions.Left, true);
        richHeadline.fontStyle = FontStyles.Bold;
        TextMeshProUGUI richMessage = FlowText(textCol, "Txt_Message", "", 17f, UISkin.Cream, TextAlignmentOptions.Left);
        richMessage.lineSpacing = 18f;
        rich.gameObject.SetActive(false);

        // ---- Hàng nút: "× Đóng" (kem) + "✓ <hành động>" (xanh / đỏ) ----
        RectTransform buttons = UIWidgets.Rect(frame, "Buttons");
        buttons.anchorMin = new Vector2(0f, 0f);
        buttons.anchorMax = new Vector2(1f, 0f);
        buttons.pivot = new Vector2(0.5f, 0f);
        buttons.anchoredPosition = Vector2.zero;
        buttons.sizeDelta = new Vector2(0f, 90f);
        Button close = IconButton(buttons, "Btn_Close", "Đóng", Ui("V2/Icons/12123.png"), SlabLight, false, 20f, out _, out _);
        Button confirm = IconButton(buttons, "Btn_Confirm", "Xác nhận", Ui("V2/Parts/Frame_659.png"), SlabGreen, true, 20f,
            out Image confirmIcon, out TextMeshProUGUI confirmLabel);
        foreach (Button b in new[] { close, confirm })
        {
            RectTransform rt = (RectTransform)b.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 24f);
            rt.sizeDelta = new Vector2(290f, 52f);
        }

        // Icon theo enum ConfirmDialog.Icon: Alert, Save (lưu đè), Load, Restore, Success
        Sprite warning = Ui("V2/Icons/warning.png");
        Sprite floppy = Ui("V2/Icons/Frame_644.png");
        Object[] headerIcons = { warning, warning, floppy, null, null };
        Object[] bodyIcons = { warning, warning, floppy, Ui("V2/Icons/reset.png"), Ui("V2/Icons/check.png") };

        SetRootWindow(popup, w.overlay.gameObject, frame);
        SetRef(popup, "txtHeader", w.title);
        SetRef(popup, "ribbonGreen", Skin.headerRibbon);
        SetRef(popup, "ribbonAmber", Ui("Generated/V2/Header_Ribbon_Amber.png"));
        SetRef(popup, "simpleBody", simple.gameObject);
        SetRef(popup, "imgIcon", icon);
        SetRef(popup, "txtHeadline", headline);
        SetRef(popup, "txtMessage", message);
        SetRef(popup, "richBody", rich.gameObject);
        SetRef(popup, "imgArt", art);
        SetRef(popup, "txtCaption", caption);
        SetRef(popup, "txtRichHeadline", richHeadline);
        SetRef(popup, "txtRichMessage", richMessage);
        SetRef(popup, "buttonRow", buttons.gameObject);
        SetRef(popup, "btnConfirm", confirm);
        SetRef(popup, "btnClose", close);
        SetRef(popup, "btnCloseX", CloseButtonOf(frame));
        SetRef(popup, "txtConfirm", confirmLabel);
        SetRef(popup, "imgConfirmIcon", confirmIcon);
        SetRef(popup, "slabGreen", SlabGreen);
        SetRef(popup, "slabRed", SlabRed);
        SetRefs(popup, "headerIcons", headerIcons);
        SetRefs(popup, "bodyIcons", bodyIcons);
        return popup;
    }

    // ==========================================
    // THẺ LỆNH KHẨN CẤP (không chặn màn hình)
    // ==========================================

    private static EmergencyCard BuildEmergency()
    {
        EmergencyCard popup = NewPopup<EmergencyCard>(OrderCard);

        RectTransform card = UIWidgets.Box(popup.transform, "Root", true);
        card.anchorMin = card.anchorMax = card.pivot = new Vector2(1f, 0.5f);
        card.anchoredPosition = new Vector2(-24f, 40f);
        card.sizeDelta = new Vector2(440f, 560f);
        card.GetComponent<Image>().raycastTarget = true;
        UIPopupAnim.Attach(card.gameObject, card);

        TextMeshProUGUI title = UIWidgets.Text(card, "Txt_Title", "", 22f, UISkin.GoldBright, TextAlignmentOptions.Left, true);
        UIWidgets.TopLeft(title.rectTransform, 20f, 14f, 400f, 32f);
        TextMeshProUGUI body = UIWidgets.Text(card, "Txt_Body", "", 15f, UISkin.Cream, TextAlignmentOptions.TopLeft);
        body.textWrappingMode = TextWrappingModes.Normal;
        UIWidgets.TopLeft(body.rectTransform, 20f, 50f, 400f, 60f);
        RectTransform options = UIWidgets.Rect(card, "Options");
        UIWidgets.TopLeft(options, 20f, 116f, 400f, 400f);
        TextMeshProUGUI timer = UIWidgets.Text(card, "Txt_Timer", "", 14f, UISkin.Muted, TextAlignmentOptions.Left);
        UIWidgets.TopLeft(timer.rectTransform, 20f, 528f, 400f, 24f);

        Button option = UIWidgets.BoxButton(options, "Option_Template", "", 15f, null, false);
        UIWidgets.TopLeft((RectTransform)option.transform, 0f, 0f, 400f, 96f);
        TextMeshProUGUI label = option.GetComponentInChildren<TextMeshProUGUI>();
        label.alignment = TextAlignmentOptions.Left;
        label.textWrappingMode = TextWrappingModes.Normal;
        option.gameObject.SetActive(false);

        SetRootWindow(popup, card.gameObject, card);
        SetRef(popup, "txtTitle", title);
        SetRef(popup, "txtBody", body);
        SetRef(popup, "txtTimer", timer);
        SetRef(popup, "options", options);
        SetRef(popup, "optionTemplate", option);
        return popup;
    }

    // ==========================================
    // LƯU / TẢI (mockup 1276x622)
    // ==========================================

    private static SaveLoadWindow BuildSaveLoad()
    {
        SaveLoadWindow popup = NewPopup<SaveLoadWindow>(OrderWindow + 20);
        const float width = 1000f, height = 620f;
        Sprite floppy = Ui("V2/Icons/Frame_644.png");
        UIWidgets.Window w = UIWidgets.CreateWindow(popup.transform, "Root", new Vector2(width, height), "LƯU TRÒ CHƠI", Noop, 46f,
            icon: floppy);
        // Dải tiêu đề rộng cố định: chữ đổi giữa LƯU / TẢI TRÒ CHƠI lúc mở
        UIWidgets.HeaderBar(w.frame, w.title, 46f, width, 62f, 6f, floppy, 380f);

        SectionLabel(w.frame, "Txt_Slots", "Chọn ô lưu", 34f, 92f, 400f);
        int count = SaveLoadManager.SlotCount;
        var buttons = new Object[count];
        var infos = new Object[count];
        var icons = new Object[count];
        for (int i = 0; i < count; i++)
        {
            RectTransform row = UIWidgets.Box(w.frame, "Slot_" + (i + 1));
            UIWidgets.TopLeft(row, 34f, 132f + i * 69f, 490f, 60f);
            row.GetComponent<Image>().raycastTarget = true;
            Button button = row.gameObject.AddComponent<Button>();
            UISkin.SetButtonTint(button);

            RectTransform iconRt = UIWidgets.Rect(row, "Icon");
            AnchorMiddle(iconRt, 14f, 36f);
            iconRt.sizeDelta = new Vector2(36f, 36f);
            Image icon = iconRt.gameObject.AddComponent<Image>();
            UISkin.SetIcon(icon, floppy);
            icon.raycastTarget = false;

            TextMeshProUGUI name = UIWidgets.Text(row, "Txt_Slot", $"Ô {i + 1:00}", 21f, UISkin.Cream, TextAlignmentOptions.Left);
            AnchorMiddle(name.rectTransform, 62f, 90f);
            TextMeshProUGUI info = UIWidgets.Text(row, "Txt_Info", "", 15f, UISkin.Cream, TextAlignmentOptions.Left);
            info.textWrappingMode = TextWrappingModes.NoWrap;
            info.overflowMode = TextOverflowModes.Overflow;
            info.lineSpacing = 6f;
            AnchorMiddle(info.rectTransform, 170f, 310f);
            info.rectTransform.sizeDelta = new Vector2(310f, 50f);
            buttons[i] = button;
            infos[i] = info;
            icons[i] = icon;
        }

        SectionLabel(w.frame, "Txt_Info", "Thông tin bản lưu", 564f, 92f, 400f);
        RectTransform preview = UIWidgets.Box(w.frame, "Thumbnail");
        UIWidgets.TopLeft(preview, 564f, 132f, 402f, 222f);
        RectTransform previewFill = UIWidgets.Rect(preview, "Fill");
        UIWidgets.Stretch(previewFill, 5f);
        UIWidgets.Image(previewFill, Skin.fillWhite, new Color32(0xDC, 0xE3, 0xD4, 0xFF));
        TextMeshProUGUI previewText = UIWidgets.Text(preview, "Txt_Preview", "", 18f, UISkin.Cream);
        previewText.textWrappingMode = TextWrappingModes.Normal;
        previewText.lineSpacing = 8f;
        UIWidgets.Stretch(previewText.rectTransform, 12f);

        TextMeshProUGUI selectedTitle = UIWidgets.Text(w.frame, "Txt_Selected", "", 21f, UISkin.Cream, TextAlignmentOptions.Left);
        UIWidgets.TopLeft(selectedTitle.rectTransform, 564f, 366f, 402f, 34f);
        RectTransform line = UIWidgets.Rect(w.frame, "Line");
        UIWidgets.TopLeft(line, 564f, 404f, 402f, 2f);
        UIWidgets.Image(line, null, new Color32(0xC9, 0xD1, 0xBF, 0xFF));

        string[] keys = { "Ngày trong trò chơi", "Dân số", "Lưu gần nhất" };
        var values = new Object[keys.Length];
        for (int i = 0; i < keys.Length; i++)
        {
            float y = 418f + i * 27f;
            TextMeshProUGUI k = UIWidgets.Text(w.frame, "Key_" + i, keys[i], 14f, UISkin.Tan, TextAlignmentOptions.Left);
            UIWidgets.TopLeft(k.rectTransform, 564f, y, 200f, 24f);
            TextMeshProUGUI v = UIWidgets.Text(w.frame, "Value_" + i, "-", 15f, UISkin.Cream, TextAlignmentOptions.Right);
            UIWidgets.TopLeft(v.rectTransform, 766f, y, 200f, 24f);
            values[i] = v;
        }

        Button action = IconButton(w.frame, "Btn_Action", "Lưu trò chơi", Ui("V2/Parts/Frame_659.png"), SlabGreen, true, 20f,
            out _, out TextMeshProUGUI actionLabel);
        UIWidgets.TopLeft((RectTransform)action.transform, 564f, 514f, 402f, 54f);

        SetRootWindow(popup, w.overlay.gameObject, w.frame);
        SetRef(popup, "btnClose", CloseButtonOf(w.frame));
        SetRef(popup, "txtTitle", w.title);
        SetRefs(popup, "slotButtons", buttons);
        SetRefs(popup, "slotInfos", infos);
        SetRefs(popup, "slotIcons", icons);
        SetRef(popup, "txtPreview", previewText);
        SetRef(popup, "txtSelectedTitle", selectedTitle);
        SetRefs(popup, "infoValues", values);
        SetRef(popup, "btnAction", action);
        SetRef(popup, "txtAction", actionLabel);
        return popup;
    }

    /// <summary>Nhãn mục nhỏ màu xanh xám ("Chọn ô lưu", "Thông tin bản lưu").</summary>
    private static TextMeshProUGUI SectionLabel(RectTransform parent, string name, string text, float x, float y, float width)
    {
        TextMeshProUGUI t = UIWidgets.Text(parent, name, text, 19f, new Color32(0x4E, 0x5E, 0x48, 0xFF), TextAlignmentOptions.Left);
        UIWidgets.TopLeft(t.rectTransform, x, y, width, 30f);
        return t;
    }

    /// <summary>Chữ căn giữa dọc theo hàng, cách mép trái x, rộng width.</summary>
    private static void AnchorMiddle(RectTransform rt, float x, float width)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
        rt.pivot = new Vector2(0f, 0.5f);
        rt.anchoredPosition = new Vector2(x, 0f);
        rt.sizeDelta = new Vector2(width, 30f);
    }
}
