using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Dựng prefab: Cài đặt, Thương nhân, popup thông tin (công trình / cư dân / nông trại), Hướng dẫn, Cổng.</summary>
public static partial class PopupPrefabBuilder
{
    // ==========================================
    // THƯƠNG NHÂN
    // ==========================================

    private static MerchantPopup BuildMerchant()
    {
        MerchantPopup popup = NewPopup<MerchantPopup>(OrderWindow);

        RectTransform panel = RuntimeUIKit.CreatePanel(popup.transform, "Root", 560f);
        panel.pivot = new Vector2(0.5f, 0.5f);
        panel.anchoredPosition = Vector2.zero;
        TextMeshProUGUI title = RuntimeUIKit.CreateHeader(panel, Noop);
        title.text = "Thương nhân tại Cổng";
        TextMeshProUGUI summary = RuntimeUIKit.CreateText(panel, "Summary", 15f, FontStyles.Normal, TextAlignmentOptions.Left);

        ResourceType[] goods = MerchantManager.TradeGoods;
        int[] lots = MerchantPopup.LotSizes;
        var infos = new Object[goods.Length];
        var buttons = new Object[goods.Length * lots.Length * 2];
        for (int i = 0; i < goods.Length; i++)
        {
            GameObject box = new GameObject("Row_" + goods[i], typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
            box.layer = LayerMask.NameToLayer("UI");
            box.transform.SetParent(panel, false);
            UISkin.SetSliced(box.GetComponent<Image>(), Skin.boxGold, Color.white);
            VerticalLayoutGroup v = box.GetComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(14, 14, 10, 12);
            v.spacing = 4f;
            v.childControlWidth = v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;

            infos[i] = RuntimeUIKit.CreateText(box.transform, "Info", 16f, FontStyles.Normal, TextAlignmentOptions.Left);

            RectTransform row = RuntimeUIKit.CreateRow(box.transform, "Buttons", 32f);
            int b = i * lots.Length * 2;
            foreach (int lot in lots)
                buttons[b++] = RuntimeUIKit.CreateButton(row, "Buy" + lot, $"Mua {lot}", Noop).GetComponent<Button>();
            foreach (int lot in lots)
                buttons[b++] = RuntimeUIKit.CreateButton(row, "Sell" + lot, $"Bán {lot}", Noop).GetComponent<Button>();
        }

        TextMeshProUGUI status = RuntimeUIKit.CreateText(panel, "Status", 15f, FontStyles.Italic, TextAlignmentOptions.Center);
        status.gameObject.AddComponent<LayoutElement>().preferredHeight = 22f;

        SetRootWindow(popup, panel.gameObject, panel);
        SetRef(popup, "btnClose", panel.Find("Header/Close").GetComponent<Button>());
        SetRef(popup, "txtTitle", title);
        SetRef(popup, "txtSummary", summary);
        SetRef(popup, "txtStatus", status);
        SetRefs(popup, "rowInfos", infos);
        SetRefs(popup, "rowButtons", buttons);
        return popup;
    }

    // ==========================================
    // POPUP THÔNG TIN (góc trái, dưới cột thông báo)
    // ==========================================

    private static BuildingInfoPopup BuildBuildingInfo()
    {
        // Mockup_BuildingInfo: rộng 400, cao theo nội dung, neo góc trái dưới cột thông báo
        BuildingInfoPopup popup = NewPopup<BuildingInfoPopup>(OrderInfo);
        const float width = 400f, headerH = 52f;

        GameObject panelGo = new GameObject("Root", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        panelGo.layer = LayerMask.NameToLayer("UI");
        RectTransform panel = (RectTransform)panelGo.transform;
        panel.SetParent(popup.transform, false);
        panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0f, 1f);
        panel.anchoredPosition = new Vector2(RuntimeUIKit.InfoPopupLeft, -RuntimeUIKit.InfoPopupTop + 40f);
        panel.sizeDelta = new Vector2(width, 600f);
        Image frame = panelGo.GetComponent<Image>();
        UISkin.SetSliced(frame, Skin.popupFrame, Color.white, 2f);
        frame.raycastTarget = true;
        VerticalLayoutGroup layout = panelGo.GetComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(22, 22, (int)headerH + 22, 22);
        layout.spacing = 6f;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        panelGo.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // ---- Dải tiêu đề: tên công trình viết hoa + nút đóng (nằm ngoài layout) ----
        RectTransform header = UIWidgets.Rect(panel, "Header");
        header.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        header.anchorMin = new Vector2(0f, 1f);
        header.anchorMax = new Vector2(1f, 1f);
        header.pivot = new Vector2(0.5f, 1f);
        header.offsetMin = new Vector2(6f, -6f - headerH);
        header.offsetMax = new Vector2(-6f, -6f);
        TextMeshProUGUI headerText = UIWidgets.Text(header, "Txt_Title", "CÔNG TRÌNH", 22f, UISkin.OnAccent, TextAlignmentOptions.Left, true);
        UIWidgets.HeaderBar(header, headerText, headerH * 0.5f, width - 12f, headerH, 0f);
        RectTransform closeRt = UIWidgets.Rect(header, "Btn_Close");
        closeRt.anchorMin = closeRt.anchorMax = new Vector2(1f, 0.5f);
        closeRt.pivot = new Vector2(0.5f, 0.5f);
        closeRt.anchoredPosition = new Vector2(-26f, 0f);
        closeRt.sizeDelta = new Vector2(34f, 34f);
        Image closeImg = UIWidgets.Image(closeRt, null, Color.white, true);
        UISkin.SetIcon(closeImg, Skin.closeIcon);
        Button close = closeRt.gameObject.AddComponent<Button>();
        UISkin.SetButtonTint(close);

        // ---- Ảnh + vai trò + nhóm ----
        RectTransform top = UIWidgets.Rect(panel, "Top");
        LayoutElement topLayout = top.gameObject.AddComponent<LayoutElement>();
        topLayout.minHeight = topLayout.preferredHeight = 104f;
        RectTransform previewBox = UIWidgets.Box(top, "PreviewBox");
        previewBox.anchorMin = previewBox.anchorMax = previewBox.pivot = new Vector2(0f, 0.5f);
        previewBox.anchoredPosition = Vector2.zero;
        previewBox.sizeDelta = new Vector2(124f, 100f);
        RectTransform previewImg = UIWidgets.Rect(previewBox, "Img_Preview");
        UIWidgets.Stretch(previewImg, 10f);
        Image preview = UIWidgets.Image(previewImg, null, Color.white);
        preview.preserveAspect = true;

        RectTransform info = UIWidgets.Rect(top, "Info");
        info.anchorMin = new Vector2(0f, 0f);
        info.anchorMax = new Vector2(1f, 1f);
        info.offsetMin = new Vector2(138f, 0f);
        info.offsetMax = Vector2.zero;
        Column(info, 6f, TextAnchor.MiddleLeft);
        TextMeshProUGUI title = FlowText(info, "Txt_Role", "", 18f, UISkin.Cream, TextAlignmentOptions.Left, true);
        title.fontStyle = FontStyles.Bold;
        TextMeshProUGUI subtitle = FlowText(info, "Txt_Subtitle", "", 13f, UISkin.Tan, TextAlignmentOptions.Left);

        const float rowHeight = 34f;
        InfoSection(panel, "Section_General", "THÔNG TIN CHUNG", Ui("V2/Icons/book.png"));
        var rowType = InfoRow(panel, "Loại", rowHeight);
        var rowStatus = InfoRow(panel, "Trạng thái", rowHeight);
        InfoSection(panel, "Section_Activity", "HOẠT ĐỘNG HIỆN TẠI", Ui("V2/Icons/gear.png"));
        var rowRoad = InfoRow(panel, "Kết nối", rowHeight);
        var rowOutput = InfoRow(panel, "Sản lượng", rowHeight);
        var rowResidents = InfoRow(panel, "Cư dân", rowHeight);
        var rowWorkers = InfoRow(panel, "Công nhân", rowHeight);
        InfoSection(panel, "Section_Note", "GHI CHÚ", Ui("V2/Icons/book.png"));

        TextMeshProUGUI body = FlowText(panel, "Body", "", 14f, UISkin.Cream, TextAlignmentOptions.TopLeft);
        body.lineSpacing = 6f;
        body.margin = new Vector4(2f, 2f, 0f, 6f);

        RectTransform buttons = UIWidgets.Rect(panel, "Buttons");
        LayoutElement buttonsLayout = buttons.gameObject.AddComponent<LayoutElement>();
        buttonsLayout.minHeight = buttonsLayout.preferredHeight = 54f;
        HorizontalLayoutGroup row = buttons.gameObject.AddComponent<HorizontalLayoutGroup>();
        row.spacing = 12f;
        row.childControlWidth = row.childControlHeight = true;
        row.childForceExpandWidth = row.childForceExpandHeight = true;
        Button toggle = IconButton(buttons, "Toggle", "Tạm dừng", null, SlabLight, false, 18f, out _, out TextMeshProUGUI toggleLabel);
        Button demolish = IconButton(buttons, "Demolish", "Phá dỡ", null, SlabLight, false, 18f, out _, out TextMeshProUGUI demolishLabel);

        SetRootWindow(popup, panelGo, panel);
        SetRef(popup, "btnClose", close);
        SetRef(popup, "header", header);
        SetRef(popup, "txtHeader", headerText);
        SetRef(popup, "txtTitle", title);
        SetRef(popup, "txtSubtitle", subtitle);
        SetRef(popup, "txtBody", body);
        SetRef(popup, "imgPreview", preview);
        SetRef(popup, "previewBox", previewBox);
        SetRef(popup, "btnToggle", toggle.targetGraphic);
        SetRef(popup, "btnDemolish", demolish.targetGraphic);
        SetRef(popup, "txtToggle", toggleLabel);
        SetRef(popup, "txtDemolish", demolishLabel);
        SetRef(popup, "slabLight", SlabLight);
        SetRef(popup, "slabGreen", SlabGreen);
        SetRef(popup, "slabRed", SlabRed);
        string[] fields = { "rowType", "rowStatus", "rowRoad", "rowOutput", "rowResidents", "rowWorkers" };
        var rows = new[] { rowType, rowStatus, rowRoad, rowOutput, rowResidents, rowWorkers };
        for (int i = 0; i < rows.Length; i++)
        {
            SetRef(popup, fields[i] + ".root", rows[i].Item1);
            SetRef(popup, fields[i] + ".value", rows[i].Item2);
            SetRef(popup, fields[i] + ".layout", rows[i].Item3);
            SetFloat(popup, fields[i] + ".minHeight", rowHeight);
        }
        return popup;
    }

    /// <summary>Tiêu đề mục: dải Section_title (nền xanh nhạt, vạch trái) + icon + chữ hoa đậm.</summary>
    private static void InfoSection(Transform parent, string name, string text, Sprite icon)
    {
        RectTransform root = UIWidgets.Rect(parent, name);
        LayoutElement le = root.gameObject.AddComponent<LayoutElement>();
        le.minHeight = le.preferredHeight = 36f;
        RectTransform band = UIWidgets.Rect(root, "Band");
        UIWidgets.Stretch(band);
        band.offsetMin = new Vector2(0f, 2f);
        band.offsetMax = new Vector2(0f, -1f);
        UIWidgets.Image(band, Ui("V2/Parts/Section_title.png"), Color.white);
        RectTransform iconRt = UIWidgets.Rect(root, "Icon");
        AnchorMiddle(iconRt, 10f, 26f);
        iconRt.sizeDelta = new Vector2(26f, 26f);
        UISkin.SetIcon(iconRt.gameObject.AddComponent<Image>(), icon);
        TextMeshProUGUI t = UIWidgets.Text(root, "Txt", text, 15f, new Color32(0x3D, 0x4F, 0x38, 0xFF), TextAlignmentOptions.Left, true);
        t.fontStyle = FontStyles.Bold;
        AnchorMiddle(t.rectTransform, 44f, 300f);
    }

    /// <summary>Một dòng "Khoá ........ Giá trị đậm" có vạch ngăn dưới.</summary>
    private static (GameObject, TextMeshProUGUI, LayoutElement) InfoRow(Transform parent, string key, float height)
    {
        RectTransform root = UIWidgets.Rect(parent, "Row_" + key);
        LayoutElement layout = root.gameObject.AddComponent<LayoutElement>();
        layout.minHeight = height;
        layout.preferredHeight = height;

        TextMeshProUGUI k = UIWidgets.Text(root, "Txt_Key", key, 16f, UISkin.Tan, TextAlignmentOptions.Left);
        RectTransform kr = k.rectTransform;
        kr.anchorMin = Vector2.zero;
        kr.anchorMax = new Vector2(0.42f, 1f);
        kr.offsetMin = new Vector2(2f, 0f);
        kr.offsetMax = Vector2.zero;

        TextMeshProUGUI value = UIWidgets.Text(root, "Txt_Value", "", 16f, UISkin.Cream, TextAlignmentOptions.Right, true);
        value.fontStyle = FontStyles.Bold;
        value.richText = true;
        value.textWrappingMode = TextWrappingModes.Normal;
        value.overflowMode = TextOverflowModes.Overflow;
        RectTransform vr = value.rectTransform;
        vr.anchorMin = new Vector2(0.36f, 0f);
        vr.anchorMax = Vector2.one;
        vr.offsetMin = vr.offsetMax = Vector2.zero;

        RectTransform line = UIWidgets.Rect(root, "Line");
        line.anchorMin = Vector2.zero;
        line.anchorMax = new Vector2(1f, 0f);
        line.pivot = new Vector2(0.5f, 0f);
        line.sizeDelta = new Vector2(0f, 1f);
        UIWidgets.Image(line, null, new Color32(0xD6, 0xDB, 0xCC, 0xFF));
        return (root.gameObject, value, layout);
    }

    private static ResidentInfoPopup BuildResidentInfo()
    {
        ResidentInfoPopup popup = NewPopup<ResidentInfoPopup>(OrderInfo);
        RectTransform panel = RuntimeUIKit.CreatePanel(popup.transform, "Root", RuntimeUIKit.InfoPopupWidth);
        TextMeshProUGUI title = RuntimeUIKit.CreateHeader(panel, Noop);
        TextMeshProUGUI body = RuntimeUIKit.CreateText(panel, "Body", 16f, FontStyles.Normal, TextAlignmentOptions.TopLeft);
        body.lineSpacing = 4f;
        RuntimeUIKit.SetupInfoPopup(panel);

        SetRootWindow(popup, panel.gameObject, panel);
        SetRef(popup, "btnClose", panel.Find("Header/Close").GetComponent<Button>());
        SetRef(popup, "txtTitle", title);
        SetRef(popup, "txtBody", body);
        return popup;
    }

    private static FarmCropPopup BuildFarmCrop()
    {
        FarmCropPopup popup = NewPopup<FarmCropPopup>(OrderInfo);

        GameObject panelGo = new GameObject("Root", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
        panelGo.layer = LayerMask.NameToLayer("UI");
        RectTransform panel = (RectTransform)panelGo.transform;
        panel.SetParent(popup.transform, false);
        panel.sizeDelta = new Vector2(RuntimeUIKit.InfoPopupWidth, 230f);
        RuntimeUIKit.StylePanel(panelGo.GetComponent<Image>());

        VerticalLayoutGroup layout = panelGo.GetComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(18, 18, 14, 18);
        layout.spacing = 6f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        TextMeshProUGUI title = RuntimeUIKit.CreateHeader(panel, Noop);
        TextMeshProUGUI status = RuntimeUIKit.CreateText(panel, "Status", 16f, FontStyles.Normal, TextAlignmentOptions.Left);
        status.gameObject.AddComponent<LayoutElement>().preferredHeight = 104f;

        RectTransform buttons = RuntimeUIKit.CreateRow(panel, "Buttons", 36f);
        Image rice = RuntimeUIKit.CreateButton(buttons, "Rice", "Trồng lúa", Noop);
        Image drug = RuntimeUIKit.CreateButton(buttons, "Drug", "Trồng thuốc", Noop);
        RectTransform controls = RuntimeUIKit.CreateRow(panel, "Controls", 30f);
        Image pause = RuntimeUIKit.CreateButton(controls, "Pause", "Tạm dừng", Noop);

        RuntimeUIKit.SetupInfoPopup(panel);

        SetRootWindow(popup, panelGo, panel);
        SetRef(popup, "btnClose", panel.Find("Header/Close").GetComponent<Button>());
        SetRef(popup, "title", title);
        SetRef(popup, "status", status);
        SetRef(popup, "riceButton", rice);
        SetRef(popup, "drugButton", drug);
        SetRef(popup, "pauseButton", pause);
        SetRef(popup, "pauseLabel", pause.GetComponentInChildren<TextMeshProUGUI>());
        return popup;
    }

    // ==========================================
    // HƯỚNG DẪN (lớp phủ chỉ dẫn của tutorial ván mới, trên cả Cổng)
    // ==========================================

    /// <summary>Chỉ dựng lại lớp phủ tutorial, không đụng các popup khác.</summary>
    [MenuItem("Tools/LordSimulation/Popups/Rebuild Tutorial Overlay")]
    public static void RebuildTutorialOverlay()
    {
        if (UISkin.Instance == null)
            return;
        EnsureFolder();
        InTempScene(() => Save(BuildTutorialOverlay()));
        AddressablesSetup.SetupPopupGroup();
    }

    private static TutorialOverlay BuildTutorialOverlay()
    {
        TutorialOverlay popup = NewPopup<TutorialOverlay>(OrderTutorial);

        // Root phủ cả màn, pivot giữa: toạ độ local của root = anchoredPosition của con (anchor giữa)
        RectTransform root = UIWidgets.Rect(popup.transform, "Root");
        UIWidgets.Stretch(root);

        Color dim = new Color(0.05f, 0.06f, 0.04f, 0.62f);
        Image Dim(string name)
        {
            RectTransform rt = UIWidgets.Rect(root, name);
            UIWidgets.Center(rt, 10f, 10f);
            Image image = UIWidgets.Image(rt, null, dim, true);
            image.type = Image.Type.Simple;
            return image;
        }
        Image top = Dim("Dim_Top"), bottom = Dim("Dim_Bottom"), left = Dim("Dim_Left"), right = Dim("Dim_Right");

        // Viền lỗ: khung xanh sáng (boxGoldBright), giữa trong suốt nhờ fillCenter = false
        RectTransform hole = UIWidgets.Rect(root, "HoleFrame");
        UIWidgets.Center(hole, 100f, 40f);
        Image holeImage = UIWidgets.Image(hole, Skin != null ? Skin.boxGoldBright : null, UISkin.Warning, false);
        holeImage.fillCenter = false;

        // Mũi tên chỉ xuống đích (chevron của skin, tô vàng)
        RectTransform arrow = UIWidgets.Rect(root, "Arrow");
        UIWidgets.Center(arrow, 56f, 56f);
        Image arrowImage = arrow.gameObject.AddComponent<Image>();
        arrowImage.sprite = Skin != null ? Skin.chevronDown : null;
        arrowImage.color = UISkin.Warning;
        arrowImage.preserveAspect = true;
        arrowImage.raycastTarget = false;

        // Khung chữ: rộng cố định, cao theo nội dung
        RectTransform bubble = UIWidgets.Rect(root, "Bubble");
        UIWidgets.Center(bubble, 540f, 200f);
        Image bubbleBg = bubble.gameObject.AddComponent<Image>();
        RuntimeUIKit.StylePanel(bubbleBg);
        bubbleBg.raycastTarget = true;
        VerticalLayoutGroup col = bubble.gameObject.AddComponent<VerticalLayoutGroup>();
        col.padding = new RectOffset(28, 28, 22, 22);
        col.spacing = 12f;
        col.childControlWidth = col.childControlHeight = true;
        col.childForceExpandWidth = true;
        col.childForceExpandHeight = false;
        ContentSizeFitter fit = bubble.gameObject.AddComponent<ContentSizeFitter>();
        fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        TMPro.TextMeshProUGUI title = FlowText(bubble, "Txt_Title", "Hướng dẫn", 22f, UISkin.GoldBright, TMPro.TextAlignmentOptions.Left, true);
        title.fontStyle = TMPro.FontStyles.Bold;
        TMPro.TextMeshProUGUI body = FlowText(bubble, "Txt_Body", "", 18f, UISkin.Cream, TMPro.TextAlignmentOptions.TopLeft);

        RectTransform buttons = UIWidgets.Rect(bubble, "Buttons");
        HorizontalLayoutGroup row = buttons.gameObject.AddComponent<HorizontalLayoutGroup>();
        row.spacing = 14f;
        row.childAlignment = TextAnchor.MiddleRight;
        row.childControlWidth = row.childControlHeight = true;
        row.childForceExpandWidth = row.childForceExpandHeight = false;
        buttons.gameObject.AddComponent<LayoutElement>().preferredHeight = 48f;

        Button skip = IconButton(buttons, "Btn_Skip", "Bỏ qua hướng dẫn", null, SlabLight, false, 16f, out _, out _);
        skip.gameObject.AddComponent<LayoutElement>().preferredWidth = 210f;
        Button next = IconButton(buttons, "Btn_Next", "Tiếp", null, SlabGreen, true, 18f, out _, out TMPro.TextMeshProUGUI nextLabel);
        next.gameObject.AddComponent<LayoutElement>().preferredWidth = 190f;

        SetRootWindow(popup, root.gameObject, bubble);
        SetRef(popup, "dimTop", top);
        SetRef(popup, "dimBottom", bottom);
        SetRef(popup, "dimLeft", left);
        SetRef(popup, "dimRight", right);
        SetRef(popup, "holeFrame", hole);
        SetRef(popup, "arrow", arrow);
        SetRef(popup, "bubble", bubble);
        SetRef(popup, "txtTitle", title);
        SetRef(popup, "txtBody", body);
        SetRef(popup, "btnNext", next);
        SetRef(popup, "txtNext", nextLabel);
        SetRef(popup, "btnSkip", skip);
        return popup;
    }

    // ==========================================
    // CỔNG (Gate_Mockup 1920x1080, che cả HUD)
    // ==========================================

    private static ImmigrationPopupUI BuildImmigration()
    {
        ImmigrationPopupUI popup = NewPopup<ImmigrationPopupUI>(OrderGate);

        // Nền cổng thành phủ kín; ảnh nền 1920x1080 nạp riêng khi mở (GameAssets.GateBackgroundKey)
        RectTransform screen = UIWidgets.Rect(popup.transform, "GateScreen");
        UIWidgets.Stretch(screen);
        Image background = UIWidgets.Image(screen, null, new Color(0.08f, 0.08f, 0.1f, 1f), true);
        background.type = Image.Type.Simple;
        UIPopupAnim.Attach(screen.gameObject, null);

        // Bố cục theo ảnh mẫu Cổng 18/12/2026 (thẻ trái 450, thẻ phải 804, cao 660)
        const float cardTop = 200f, cardHeight = 660f;
        const float leftX = 318f, leftW = 450f;
        const float rightX = 798f, rightW = 804f;
        const float pad = 30f;
        float rowW = rightW - pad * 2f;

        // Góc trái trên: thuế nhập thành (bấm để đổi, có hiệu lực từ tháng sau - GDD 6.4) + nhật ký Kiểm soát viên
        Button taxButton = UIWidgets.BoxButton(screen, "Btn_EntryTax", "", 17f, null, false);
        UIWidgets.TopLeft((RectTransform)taxButton.transform, 40f, 34f, 380f, 46f);

        TextMeshProUGUI autoLog = UIWidgets.Text(screen, "Txt_AutoLog", "", 15f, UISkin.OnAccent, TextAlignmentOptions.TopLeft, false);
        autoLog.textWrappingMode = TextWrappingModes.Normal;
        UIWidgets.TopLeft(autoLog.rectTransform, 40f, 96f, 260f, 520f);
        autoLog.fontStyle = FontStyles.Bold;
        autoLog.outlineWidth = 0.18f;
        autoLog.outlineColor = new Color32(0x20, 0x24, 0x1C, 0xFF);

        // Góc phải trên thẻ hồ sơ: "← Quay về thành"
        Button back = IconButton(screen, "Btn_Back", "Quay về thành", Ui("V2/Icons/back.png"), SlabLight, false, 17f, out _, out _);
        RectTransform backRt = (RectTransform)back.transform;
        backRt.anchorMin = backRt.anchorMax = backRt.pivot = new Vector2(0f, 1f);
        backRt.anchoredPosition = new Vector2(rightX + rightW - 200f, -(cardTop - 62f));
        backRt.sizeDelta = new Vector2(200f, 46f);

        // ---- Thẻ trái: người di cư ----
        RectTransform left = GateCard(screen, "PersonCard", leftX, cardTop, leftW, cardHeight, "Người di cư",
            Ui("V2/Icons/people.png"), out Button leftClose);
        RectTransform portraitFrame = UIWidgets.Rect(left, "PortraitFrame");
        UIWidgets.TopLeft(portraitFrame, 26f, 84f, leftW - 52f, 476f);
        UIWidgets.Image(portraitFrame, Skin.boxGold, new Color32(0xE4, 0xEA, 0xDD, 0xFF)).raycastTarget = false;
        RectTransform mask = UIWidgets.Rect(portraitFrame, "Mask");
        UIWidgets.Stretch(mask, 6f);
        mask.gameObject.AddComponent<RectMask2D>();
        RectTransform portraitRt = UIWidgets.Rect(mask, "Portrait");
        portraitRt.anchorMin = portraitRt.anchorMax = new Vector2(0.5f, 0f);
        portraitRt.pivot = new Vector2(0.5f, 0f);
        // Ảnh nhân vật có nhiều viền trong suốt -> phóng to rồi cắt bằng mask của khung
        portraitRt.anchoredPosition = new Vector2(0f, -220f);
        portraitRt.sizeDelta = new Vector2(690f, 892f);
        Image portrait = portraitRt.gameObject.AddComponent<Image>();
        portrait.sprite = Skin.portraitAdult;
        portrait.preserveAspect = true;
        portrait.raycastTarget = false;

        TextMeshProUGUI queue = UIWidgets.Text(left, "Txt_Queue", "", 17f, UISkin.Cream, TextAlignmentOptions.Left, true);
        queue.fontStyle = FontStyles.Bold;
        UIWidgets.TopLeft(queue.rectTransform, 30f, 568f, leftW - 60f, 30f);

        Button queueListButton = IconButton(left, "Btn_QueueList", "Danh sách hàng chờ", Ui("V2/Icons/people.png"), SlabLight, false, 16f, out _, out _);
        UIWidgets.TopLeft((RectTransform)queueListButton.transform, 26f, 604f, leftW - 52f, 42f);

        // Danh sách hàng chờ: phủ lên khung chân dung, mỗi gia đình một dòng (nhân bản Row_Template lúc chạy)
        RectTransform listPanel = UIWidgets.Rect(left, "QueueListPanel");
        UIWidgets.TopLeft(listPanel, 26f, 84f, leftW - 52f, 476f);
        UIWidgets.Image(listPanel, Skin.boxGold, new Color32(0xF4, 0xF6, 0xEE, 0xFF), true);
        TextMeshProUGUI listTitle = UIWidgets.Text(listPanel, "Txt_Title", "Danh sách hàng chờ", 17f, UISkin.Cream, TextAlignmentOptions.Left, true);
        listTitle.fontStyle = FontStyles.Bold;
        UIWidgets.TopLeft(listTitle.rectTransform, 16f, 8f, leftW - 84f, 32f);
        RectTransform listContent = UIWidgets.ScrollList(listPanel, "List", 6f, new RectOffset(10, 10, 4, 10), out RectTransform viewport);
        viewport.anchorMin = Vector2.zero;
        viewport.anchorMax = Vector2.one;
        viewport.offsetMin = new Vector2(0f, 6f);
        viewport.offsetMax = new Vector2(0f, -44f);
        Button rowTemplate = UIWidgets.BoxButton(listContent, "Row_Template", "", 15f, null, false);
        rowTemplate.gameObject.AddComponent<LayoutElement>().preferredHeight = 40f;
        TextMeshProUGUI rowTemplateLabel = rowTemplate.GetComponentInChildren<TextMeshProUGUI>();
        rowTemplateLabel.alignment = TextAlignmentOptions.Left;
        rowTemplateLabel.margin = new Vector4(14f, 0f, 10f, 0f);
        rowTemplateLabel.richText = true;
        listPanel.gameObject.SetActive(false);

        // ---- Thẻ phải: hồ sơ ----
        RectTransform info = GateCard(screen, "InfoPanel", rightX, cardTop, rightW, cardHeight, "Hồ sơ người di cư",
            Ui("V2/Icons/book.png"), out Button rightClose);
        TextMeshProUGUI name = UIWidgets.Text(info, "Txt_Name", "", 30f, UISkin.Cream, TextAlignmentOptions.Center, true);
        name.fontStyle = FontStyles.Bold;
        UIWidgets.TopLeft(name.rectTransform, pad, 72f, rowW, 44f);

        // Dải xanh nhạt "Hồ sơ cấp N • Duyệt thủ công"
        RectTransform band = UIWidgets.Rect(info, "Band");
        UIWidgets.TopLeft(band, pad, 122f, rowW, 34f);
        UIWidgets.Image(band, Skin.fillWhite, new Color32(0xDD, 0xEB, 0xD5, 0xFF)).pixelsPerUnitMultiplier = 8f;
        TextMeshProUGUI bandText = UIWidgets.Text(band, "Txt_Band", "", 15f, new Color32(0x2F, 0x7A, 0x3E, 0xFF), TextAlignmentOptions.Center, false);
        bandText.fontStyle = FontStyles.Bold;
        UIWidgets.Stretch(bandText.rectTransform);

        Sprite rowBg = Skin.boxGold;
        float rowTop = ImmigrationPopupUI.RowsTop;
        float rowH = ImmigrationPopupUI.MaxRowStride - ImmigrationPopupUI.RowGap;

        // Dòng thông tin: nền thẻ, icon, nhãn trái, giá trị đậm phải (cao theo dòng - script xếp lại khi chạy)
        int infoCount = ImmigrationPopupUI.MaxInfoRows;
        var infoRows = new Object[infoCount];
        var labels = new Object[infoCount];
        var values = new Object[infoCount];
        var rowIcons = new Object[infoCount];
        for (int i = 0; i < infoCount; i++)
        {
            RectTransform row = UIWidgets.Rect(info, "InfoRow_" + i);
            UIWidgets.TopLeft(row, pad, rowTop + i * ImmigrationPopupUI.MaxRowStride, rowW, rowH);
            UIWidgets.Image(row, rowBg, Color.white).raycastTarget = false;
            Image icon = RowIcon(row, 12f, 26f);
            TextMeshProUGUI label = UIWidgets.Text(row, "Label", "", 16f, UISkin.Cream, TextAlignmentOptions.Left, false);
            StretchY(label.rectTransform, 50f, 240f);
            TextMeshProUGUI value = UIWidgets.Text(row, "Value", "", 16f, UISkin.Cream, TextAlignmentOptions.Right, false);
            value.fontStyle = FontStyles.Bold;
            value.richText = true;
            StretchYRight(value.rectTransform, 290f, 16f);
            infoRows[i] = row;
            labels[i] = label;
            values[i] = value;
            rowIcons[i] = icon;
        }

        TextMeshProUGUI membersHeader = UIWidgets.Text(info, "Txt_Members", "Thành viên", 16f, UISkin.Cream, TextAlignmentOptions.Left, true);
        membersHeader.fontStyle = FontStyles.Bold;
        UIWidgets.TopLeft(membersHeader.rectTransform, pad + 4f, rowTop + infoCount * ImmigrationPopupUI.MaxRowStride, 300f, 26f);

        // Dòng thành viên: icon, tên đậm, "Người lớn · 8t · Nông dân", nút "Xem"
        int memberCount = ImmigrationPopupUI.MaxMembers;
        var memberRows = new Object[memberCount];
        var memberBgs = new Object[memberCount];
        var memberNames = new Object[memberCount];
        var memberInfos = new Object[memberCount];
        var memberViews = new Object[memberCount];
        Sprite people = Ui("V2/Icons/people.png");
        Sprite eye = Ui("V2/Icons/eye.png");
        for (int i = 0; i < memberCount; i++)
        {
            RectTransform row = UIWidgets.Rect(info, "MemberRow_" + i);
            UIWidgets.TopLeft(row, pad, rowTop + (infoCount + i) * ImmigrationPopupUI.MaxRowStride + 30f, rowW, rowH);
            Image bg = UIWidgets.Image(row, rowBg, Color.white);
            bg.raycastTarget = false;
            Image icon = RowIcon(row, 12f, 26f);
            icon.sprite = people;
            TextMeshProUGUI memberName = UIWidgets.Text(row, "Name", "", 16f, UISkin.Cream, TextAlignmentOptions.Left, false);
            memberName.fontStyle = FontStyles.Bold;
            StretchY(memberName.rectTransform, 50f, 150f);
            TextMeshProUGUI memberInfo = UIWidgets.Text(row, "Info", "", 14f, UISkin.Cream, TextAlignmentOptions.Left, false);
            memberInfo.richText = true;
            memberInfo.textWrappingMode = TextWrappingModes.NoWrap;
            memberInfo.overflowMode = TextOverflowModes.Ellipsis;
            StretchY(memberInfo.rectTransform, 206f, rowW - 206f - 130f);
            Button view = IconButton(row, "Btn_View", "Xem", eye, SlabLight, false, 15f, out _, out TextMeshProUGUI viewLabel);
            // Dòng có thể bị thu thấp khi gia đình đông (5 người + 5 dòng thông tin) -> bỏ đệm trên/dưới, chữ không bị cắt
            view.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(8, 8, 0, 0);
            viewLabel.overflowMode = TextOverflowModes.Overflow;
            RectTransform viewRt = (RectTransform)view.transform;
            viewRt.anchorMin = new Vector2(1f, 0f);
            viewRt.anchorMax = new Vector2(1f, 1f);
            viewRt.pivot = new Vector2(1f, 0.5f);
            viewRt.sizeDelta = new Vector2(108f, -8f);
            viewRt.anchoredPosition = new Vector2(-10f, 0f);
            memberRows[i] = row;
            memberBgs[i] = bg;
            memberNames[i] = memberName;
            memberInfos[i] = memberInfo;
            memberViews[i] = view;
        }

        TextMeshProUGUI suggestion = UIWidgets.Text(info, "Txt_Suggestion", "", 16f, UISkin.Cream, TextAlignmentOptions.TopLeft, false);
        suggestion.textWrappingMode = TextWrappingModes.Normal;
        suggestion.overflowMode = TextOverflowModes.Overflow;
        suggestion.richText = true;
        UIWidgets.TopLeft(suggestion.rectTransform, pad + 4f, ImmigrationPopupUI.RowsBottom + 6f, rowW - 8f, 56f);

        // Ba nút quyết định ở đáy thẻ hồ sơ: Từ chối (đỏ) - Cách ly (vàng) - Cho vào (xanh), mỗi nút có icon
        const float btnY = 630f, btnW = 244f, btnH = 46f;
        float gap = (rowW - btnW * 3f) / 2f;
        Button deny = DecisionButton(info, "Btn_Deny", "Từ chối", Ui("V2/Icons/x.png"), pad + btnW * 0.5f, btnY, btnW, btnH, Skin.gateDeny, true);
        Button quarantine = DecisionButton(info, "Btn_Quarantine", "Cách ly", Ui("V2/Icons/shield.png"), pad + btnW * 1.5f + gap, btnY, btnW, btnH, Skin.gateQuarantine, false);
        Button accept = DecisionButton(info, "Btn_Accept", "Cho vào", Ui("V2/Icons/check.png"), pad + btnW * 2.5f + gap * 2f, btnY, btnW, btnH, Skin.gateAccept, true);

        // ---- Khung chi tiết thành viên (bấm "Xem"): lớp tối phủ màn Cổng + thẻ 760x480 giữa thẻ hồ sơ ----
        RectTransform detail = UIWidgets.Rect(screen, "MemberDetail");
        UIWidgets.Stretch(detail);
        UIWidgets.Image(detail, null, new Color(0f, 0f, 0f, 0.45f), true);   // chặn bấm xuống dưới
        const float detailW = 760f, detailH = 480f;
        RectTransform detailCard = UIWidgets.Rect(detail, "Card");
        UIWidgets.TopLeft(detailCard, rightX + (rightW - detailW) * 0.5f, cardTop + (cardHeight - detailH) * 0.5f, detailW, detailH);
        UIWidgets.Image(detailCard, Skin.popupFrame, Color.white, true).pixelsPerUnitMultiplier = 2f;
        TextMeshProUGUI detailTitle = UIWidgets.Text(detailCard, "Txt_Title", "Thành viên", 24f, UISkin.OnAccent, TextAlignmentOptions.Left, true);
        UIWidgets.HeaderBar(detailCard, detailTitle, 38f, detailW, 54f, 6f, Ui("V2/Icons/people.png"), detailW - 90f);
        // Tên thành viên đổi lúc chạy -> khung chữ rộng hết dải xanh, không cắt "..."
        detailTitle.overflowMode = TextOverflowModes.Overflow;
        detailTitle.rectTransform.sizeDelta = new Vector2(detailW - 200f, detailTitle.rectTransform.sizeDelta.y);

        RectTransform detailCloseRt = UIWidgets.Rect(detailCard, "Btn_Close");
        detailCloseRt.anchorMin = detailCloseRt.anchorMax = Vector2.one;
        detailCloseRt.pivot = new Vector2(0.5f, 0.5f);
        detailCloseRt.anchoredPosition = new Vector2(-38f, -38f);
        detailCloseRt.sizeDelta = new Vector2(34f, 34f);
        Image detailCloseImg = UIWidgets.Image(detailCloseRt, null, Color.white, true);
        UISkin.SetIcon(detailCloseImg, Skin.closeIcon);
        Button detailClose = detailCloseRt.gameObject.AddComponent<Button>();
        UISkin.SetButtonTint(detailClose);

        // Chân dung bên trái (người lớn / trẻ em), cắt bằng mask như thẻ người di cư
        RectTransform avatarFrame = UIWidgets.Rect(detailCard, "AvatarFrame");
        UIWidgets.TopLeft(avatarFrame, 30f, 100f, 160f, 232f);
        UIWidgets.Image(avatarFrame, Skin.boxGold, new Color32(0xE4, 0xEA, 0xDD, 0xFF)).raycastTarget = false;
        RectTransform avatarMask = UIWidgets.Rect(avatarFrame, "Mask");
        UIWidgets.Stretch(avatarMask, 5f);
        avatarMask.gameObject.AddComponent<RectMask2D>();
        RectTransform avatarRt = UIWidgets.Rect(avatarMask, "Portrait");
        avatarRt.anchorMin = avatarRt.anchorMax = new Vector2(0.5f, 0f);
        avatarRt.pivot = new Vector2(0.5f, 0f);
        avatarRt.anchoredPosition = new Vector2(0f, -108f);
        avatarRt.sizeDelta = new Vector2(330f, 427f);
        Image detailPortrait = avatarRt.gameObject.AddComponent<Image>();
        detailPortrait.sprite = Skin.portraitAdult;
        detailPortrait.preserveAspect = true;
        detailPortrait.raycastTarget = false;

        // Bốn dòng: Tên, Giai đoạn / tuổi, Nghề nghiệp, Ghi chú sức khỏe
        string[] detailLabels = { "Tên", "Giai đoạn / tuổi", "Nghề nghiệp", "Ghi chú sức khỏe" };
        var detailValues = new Object[detailLabels.Length];
        const float detailRowX = 210f, detailRowTop = 100f, detailRowStride = 58f, detailRowH = 50f;
        float detailRowW = detailW - detailRowX - 30f;
        for (int i = 0; i < detailLabels.Length; i++)
        {
            RectTransform row = UIWidgets.Rect(detailCard, "DetailRow_" + i);
            UIWidgets.TopLeft(row, detailRowX, detailRowTop + i * detailRowStride, detailRowW, detailRowH);
            UIWidgets.Image(row, rowBg, Color.white).raycastTarget = false;
            TextMeshProUGUI label = UIWidgets.Text(row, "Label", detailLabels[i], 17f, UISkin.Cream, TextAlignmentOptions.Left, false);
            StretchY(label.rectTransform, 18f, 200f);
            TextMeshProUGUI value = UIWidgets.Text(row, "Value", "", 17f, UISkin.Cream, TextAlignmentOptions.Right, false);
            value.fontStyle = FontStyles.Bold;
            value.richText = true;
            StretchYRight(value.rectTransform, 210f, 18f);
            detailValues[i] = value;
        }

        TextMeshProUGUI detailNote = UIWidgets.Text(detailCard, "Txt_Note", "Quyết định nhập thành áp dụng cả gia đình.", 15f,
            UISkin.Muted, TextAlignmentOptions.Left, false);
        UIWidgets.TopLeft(detailNote.rectTransform, 34f, 350f, detailW - 68f, 28f);

        Button detailBack = IconButton(detailCard, "Btn_Back", "Quay lại hồ sơ", Ui("V2/Icons/back.png"), SlabLight, false, 18f, out _, out _);
        HorizontalLayoutGroup backLayout = detailBack.GetComponent<HorizontalLayoutGroup>();
        backLayout.childAlignment = TextAnchor.MiddleLeft;
        backLayout.padding = new RectOffset(20, 12, 4, 6);
        UIWidgets.TopLeft((RectTransform)detailBack.transform, 30f, 392f, detailW - 60f, 50f);
        detail.gameObject.SetActive(false);

        SetRootWindow(popup, screen.gameObject, info);
        SetRef(popup, "memberDetailPanel", detail.gameObject);
        SetRef(popup, "detailTitle", detailTitle);
        SetRefs(popup, "detailValues", detailValues);
        SetRef(popup, "detailPortrait", detailPortrait);
        SetRefs(popup, "detailCloseButtons", new Object[] { detailClose, detailBack });
        SetRef(popup, "titleText", name);
        SetRef(popup, "bandText", bandText);
        SetRef(popup, "bodyText", suggestion);
        SetRef(popup, "queueText", queue);
        SetRef(popup, "entryTaxButton", taxButton);
        SetRef(popup, "entryTaxLabel", taxButton.GetComponentInChildren<TextMeshProUGUI>());
        SetRef(popup, "autoLogText", autoLog);
        SetRef(popup, "acceptButton", accept);
        SetRef(popup, "denyButton", deny);
        SetRef(popup, "quarantineButton", quarantine);
        SetRef(popup, "closeButton", back);
        SetRefs(popup, "extraCloseButtons", new Object[] { leftClose, rightClose });
        SetRef(popup, "portrait", portrait);
        SetRef(popup, "background", background);
        SetRefs(popup, "infoRows", infoRows);
        SetRefs(popup, "rowLabels", labels);
        SetRefs(popup, "rowValues", values);
        SetRefs(popup, "rowIcons", rowIcons);
        SetRefs(popup, "rowIconSprites", new Object[]
        {
            Ui("V2/Icons/people.png"), Ui("V2/Icons/map.png"), Ui("V2/Icons/521524.png"),
            Ui("V2/Icons/sun.png"), Ui("V2/Icons/bell.png"),
            // Người đi một mình: Giai đoạn / tuổi, Nghề nghiệp, Ghi chú sức khỏe
            Ui("V2/Icons/people.png"), Ui("V2/Icons/hammer.png"), Ui("V2/Icons/med.png"),
        });
        SetRef(popup, "membersHeader", membersHeader);
        SetRefs(popup, "memberRows", memberRows);
        SetRefs(popup, "memberBgs", memberBgs);
        SetRefs(popup, "memberNames", memberNames);
        SetRefs(popup, "memberInfos", memberInfos);
        SetRefs(popup, "memberViewButtons", memberViews);
        SetRef(popup, "queueListButton", queueListButton);
        SetRef(popup, "queueListPanel", listPanel.gameObject);
        SetRef(popup, "queueListContent", listContent);
        SetRef(popup, "queueRowTemplate", rowTemplate);
        return popup;
    }

    /// <summary>Chỉ dựng lại màn Cổng (không đụng các popup khác).</summary>
    [MenuItem("Tools/LordSimulation/Popups/Rebuild Gate Popup")]
    public static void RebuildGatePopup()
    {
        if (UISkin.Instance == null)
            return;
        EnsureFolder();
        InTempScene(() => Save(BuildImmigration()));
    }

    /// <summary>Thẻ nền sáng có dải tiêu đề xanh + icon trước tiêu đề + nút X đỏ bên phải.</summary>
    private static RectTransform GateCard(RectTransform parent, string name, float x, float y, float w, float h, string title,
        Sprite icon, out Button close)
    {
        RectTransform card = UIWidgets.Rect(parent, name);
        UIWidgets.TopLeft(card, x, y, w, h);
        Image img = UIWidgets.Image(card, Skin.popupFrame, Color.white, true);
        img.pixelsPerUnitMultiplier = 2f;
        TextMeshProUGUI txt = UIWidgets.Text(card, "Txt_Title", title, 24f, UISkin.OnAccent, TextAlignmentOptions.Left, true);
        UIWidgets.HeaderBar(card, txt, 38f, w, 54f, 6f, icon);

        RectTransform closeRt = UIWidgets.Rect(card, "Btn_Close");
        closeRt.anchorMin = closeRt.anchorMax = Vector2.one;
        closeRt.pivot = new Vector2(0.5f, 0.5f);
        closeRt.anchoredPosition = new Vector2(-38f, -38f);
        closeRt.sizeDelta = new Vector2(34f, 34f);
        Image closeImg = UIWidgets.Image(closeRt, null, Color.white, true);
        UISkin.SetIcon(closeImg, Skin.closeIcon);
        close = closeRt.gameObject.AddComponent<Button>();
        UISkin.SetButtonTint(close);
        return card;
    }

    /// <summary>Icon đầu dòng, neo trái giữa theo chiều dọc.</summary>
    private static Image RowIcon(RectTransform row, float x, float size)
    {
        RectTransform rt = UIWidgets.Rect(row, "Icon");
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
        rt.pivot = new Vector2(0f, 0.5f);
        rt.anchoredPosition = new Vector2(x, 0f);
        rt.sizeDelta = new Vector2(size, size);
        Image img = rt.gameObject.AddComponent<Image>();
        img.preserveAspect = true;
        img.raycastTarget = false;
        return img;
    }

    /// <summary>Chữ cao theo dòng (neo trái), bắt đầu ở x, rộng width.</summary>
    private static void StretchY(RectTransform rt, float x, float width)
    {
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 0.5f);
        rt.anchoredPosition = new Vector2(x, 0f);
        rt.sizeDelta = new Vector2(width, 0f);
    }

    /// <summary>Chữ cao theo dòng, từ x tới cách mép phải rightInset.</summary>
    private static void StretchYRight(RectTransform rt, float x, float rightInset)
    {
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.offsetMin = new Vector2(x, 0f);
        rt.offsetMax = new Vector2(-rightInset, 0f);
    }

    private static Button DecisionButton(RectTransform parent, string name, string label, Sprite icon,
        float centerX, float centerY, float width, float height, Sprite sprite, bool whiteText)
    {
        Button button = IconButton(parent, name, label, icon, sprite, whiteText, 19f, out _, out _);
        RectTransform rt = (RectTransform)button.transform;
        // Pivot giữa để phóng to khi được gợi ý mà không lệch vị trí
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(centerX, -centerY);
        rt.sizeDelta = new Vector2(width, height);
        return button;
    }
}
