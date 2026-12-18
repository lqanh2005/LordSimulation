using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// HUD màn chơi theo mockup Gameplay V2 (1920x1080): khung thời gian + tốc độ góc trái trên, nút Cổng thành / Bản đồ,
/// cột thông báo, chỉ số + tài nguyên giữa trên, chuông / thư / cài đặt góc phải, thẻ Kho / Nghiên cứu / Thuế / Sắc lệnh
/// cột phải, thanh nhóm xây dựng đáy giữa và bảng "Xây dựng" cuộn ngang ngay trên nó.
/// Toạ độ trong file = góc trái trên theo mockup; chạy lại nhiều lần vẫn an toàn.
/// </summary>
public static partial class UISkinApplier
{
    private const float HudTop = 24f;
    private const float HudBarHeight = 62f;
    private const float CellHeight = 46f;
    private const float CellGap = 6f;

    // Chỉ số giữa trên: dân số rộng hơn vì ghi "dân/sức chứa"
    // Ảnh mẫu HUD (17/12/2026): ô trắng rộng, icon to bên trái, số căn giữa phần còn lại, không có dòng "/th"
    private const float StatCellWidth = 104f;
    private const float ResourceCellWidth = 100f;
    private static readonly Color ClockBarFill = new Color32(0xE0, 0xB0, 0x3A, 0xFF);   // thanh tiến độ tháng (vàng)

    private static readonly Color CellBorder = new Color32(0xC9, 0xD1, 0xBF, 0xFF);
    private static readonly Color TrackColor = new Color32(0xD5, 0xDB, 0xC9, 0xFF);
    private static readonly Color FooterColor = new Color32(0xE4, 0xEA, 0xDE, 0xFF);

    private static void StyleHudV2(Transform hud)
    {
        StyleTimePanel(hud);
        // Độ rộng khung theo số ô thật có trong scene (HUD có thể đã bỏ bớt ô, vd. chỉ còn 3 chỉ số)
        int statCount = CountChildren(R(hud, "CityStatusPanel"), StatusRows);
        int resourceCount = CountChildren(R(hud, "ResourcesPanel"), ResourceItems);
        float statsWidth = PanelWidth(statCount, StatCellWidth);
        float resourcesWidth = PanelWidth(resourceCount, ResourceCellWidth);
        float left = 960f - (statsWidth + 10f + resourcesWidth) * 0.5f;
        left = Mathf.Max(left, 402f);   // không đè khung thời gian (kết thúc ở x 388)
        StyleStatsPanel(hud, left, statsWidth);
        StyleResourcesV2(hud, left + statsWidth + 10f, resourcesWidth);
        StyleTopRightV2(hud);
        StyleQuickButtons(hud);
        StyleNotificationsV2(hud);
        StyleRightCards(hud);
        RectTransform bar = StyleBuildBarV2(hud);
        StyleBuildPanel(hud, bar);
    }

    // ------------------------------------------------------------------
    // Góc trái trên: "Mùa Xuân, Năm 1" / "Tháng 3" + thanh tiến độ mùa + Dừng x1 x2 x3
    // ------------------------------------------------------------------
    private static void StyleTimePanel(Transform hud)
    {
        RectTransform panel = R(hud, "SeasonClock");
        if (panel == null) return;
        PlaceTopLeft(panel, 22f, HudTop, 366f, HudBarHeight);
        UISkin.SetSliced(Img(panel), skin.popupFrame, Color.white, HudFramePpu);

        SetActive(panel, "RingRoot", false);

        // Dải xanh vát phải sau icon + chữ (ảnh mẫu), nút tốc độ nằm trên nền kem bên phải
        RectTransform band = Child(panel, "ClockBand");
        PlaceTopLeft(band, 6f, 6f, 190f, HudBarHeight - 12f);
        UISkin.SetSliced(Img(band), skin.headerRibbon, Color.white);
        Img(band).raycastTarget = false;
        band.SetAsFirstSibling();

        RectTransform icon = Child(panel, "Icon_Season");
        Place(icon, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(29f, -31f), new Vector2(34f, 34f));
        UISkin.SetIcon(Img(icon), skin.iconSun);
        Img(icon).raycastTarget = false;

        TMP_Text title = T(panel, "Txt_DayAndSeason");
        PlaceTopLeft(title.rectTransform, 52f, 9f, 128f, 22f);
        StyleTmp(title, 14f, UISkin.OnAccent, TextAlignmentOptions.Left);
        title.textWrappingMode = TextWrappingModes.NoWrap;
        title.text = "Mùa Xuân, Năm 1";

        TMP_Text month = Tmp(panel, "Txt_MonthAndYear", "Tháng 1");
        SetActive(panel, "Txt_MonthAndYear", true);
        PlaceTopLeft(month.rectTransform, 52f, 31f, 52f, 20f);
        StyleTmp(month, 12f, UISkin.OnAccent, TextAlignmentOptions.Left);
        month.textWrappingMode = TextWrappingModes.NoWrap;
        month.text = "Tháng 1";

        RectTransform barBg = Child(panel, "SeasonProgress");
        PlaceTopLeft(barBg, 102f, 37f, 74f, 7f);
        UISkin.SetSliced(Img(barBg), skin.fillWhite, Color.white, 6f);
        Img(barBg).raycastTarget = false;
        Image fill = Img(Child(barBg, "Fill"));
        fill.color = ClockBarFill;

        SeasonClockHUD clock = panel.GetComponent<SeasonClockHUD>();
        if (clock != null)
        {
            SetRef(clock, "txtMonthAndYear", null);
            SetRef(clock, "txtMonth", month);
        }

        // Nút tốc độ nằm trong cùng khung, bên phải chữ
        RectTransform group = R(hud, "SpeedControls");
        if (group == null) return;
        PlaceTopLeft(group, 202f, HudTop + 10f, 176f, 42f);
        Undo.SetSiblingIndex(group, panel.GetSiblingIndex() + 1, "Apply UI Skin");
        Img(group).color = Color.clear;
        Img(group).raycastTarget = false;

        RectTransform pause = R(group, "Btn_Pause");
        PlaceTopLeft(pause, 0f, 1f, 40f, 40f);
        SquareButton(pause, skin.iconPause, 14f, 20f);
        Hide(pause, "Label");

        RectTransform speedPanel = R(group, "SpeedPanel");
        PlaceTopLeft(speedPanel, 44f, 0f, 132f, 42f);
        Img(speedPanel).color = Color.clear;
        Img(speedPanel).raycastTarget = false;
        for (int i = 0; i < 3; i++)
        {
            RectTransform btn = R(speedPanel, "Btn_x" + (i + 1));
            if (btn == null) continue;
            Place(btn, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(i * 44f, 0f), new Vector2(40f, 40f));
            UISkin.SetSliced(btn.GetComponent<Image>(), i == 0 ? skin.squareButtonActive : skin.squareButton, Color.white);
            UISkin.SetButtonTint(btn.GetComponent<Button>());
            Label(btn, "Label", 15f, UISkin.Cream);
        }
    }

    // ------------------------------------------------------------------
    // Giữa trên: Dân số (dân/sức chứa) · Dịch bệnh · Hạnh phúc · Bạo loạn · Uy tín
    // ------------------------------------------------------------------
    private static int CountChildren(Transform panel, string[] names)
    {
        int n = 0;
        if (panel != null)
            foreach (string name in names)
                if (panel.Find(name) != null) n++;
        return n;
    }

    private static float PanelWidth(int cells, float cellWidth) =>
        cells <= 0 ? 0f : 16f + cells * cellWidth + (cells - 1) * CellGap;

    /// <summary>Khung có GridLayoutGroup (thêm tay trong scene) thì cấu hình grid cho khớp, không thì đặt tay.</summary>
    private static bool ConfigureGrid(RectTransform panel, float cellWidth)
    {
        GridLayoutGroup grid = panel.GetComponent<GridLayoutGroup>();
        if (grid == null)
            return false;
        Undo.RecordObject(grid, "Apply UI Skin");
        grid.cellSize = new Vector2(cellWidth, CellHeight);
        grid.spacing = new Vector2(CellGap, 0f);
        grid.padding = new RectOffset(8, 8, 8, 8);
        grid.childAlignment = TextAnchor.UpperLeft;
        grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
        grid.startAxis = GridLayoutGroup.Axis.Horizontal;
        grid.constraint = GridLayoutGroup.Constraint.FixedRowCount;
        grid.constraintCount = 1;
        EditorUtility.SetDirty(grid);
        return true;
    }

    private static void StyleStatsPanel(Transform hud, float left, float width)
    {
        RectTransform panel = R(hud, "CityStatusPanel");
        if (panel == null) return;
        PlaceTopCenter(panel, left, HudTop, width, HudBarHeight);
        UISkin.SetSliced(Img(panel), skin.popupFrame, Color.white, HudFramePpu);
        SetActive(panel, "Header", false);
        ConfigureGrid(panel, StatCellWidth);

        // Cùng thứ tự với StatusRows; icon chỉ gán khi ô chưa có (giữ icon đặt tay trong scene)
        Sprite[] icons = { skin.statPopulation, skin.statDisease, skin.statReputation, skin.statRiot, skin.statStability, skin.statReputation };
        // Số màu nâu; Bạo loạn / Uy tín / Dịch bệnh tự tô màu theo ngưỡng lúc chạy (HUDStatItem)
        Color[] valueColors = { UISkin.Cream, UISkin.Cream, UISkin.Cream, UISkin.Cream, UISkin.Cream, UISkin.Cream };
        float x = 8f;
        for (int i = 0; i < StatusRows.Length; i++)
        {
            RectTransform row = R(panel, StatusRows[i]);
            if (row == null) continue;
            float w = StatCellWidth;
            PlaceTopLeft(row, x, 8f, w, CellHeight);
            x += w + CellGap;
            Cell(row);

            RectTransform icon = R(row, "Icon");
            Place(icon, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(24f, 0f), new Vector2(32f, 32f));
            if (Img(icon).sprite == null)
                UISkin.SetIcon(Img(icon), icons[i]);
            Img(icon).raycastTarget = false;

            SetActive(row, "Txt_Label", false);

            TMP_Text value = T(row, "Txt_Value");
            Place(value.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(42f, 0f), new Vector2(w - 48f, 30f));
            StyleTmp(value, 17f, valueColors[i], TextAlignmentOptions.Center);
            value.textWrappingMode = TextWrappingModes.NoWrap;
            value.richText = true;
        }
    }

    // ------------------------------------------------------------------
    // Tài nguyên: icon + số (không còn dòng "/th" - theo ảnh mẫu HUD; thay đổi tháng xem ở cửa sổ Kho)
    // ------------------------------------------------------------------
    private static void StyleResourcesV2(Transform hud, float left, float width)
    {
        RectTransform panel = R(hud, "ResourcesPanel");
        if (panel == null) return;
        PlaceTopCenter(panel, left, HudTop, width, HudBarHeight);
        UISkin.SetSliced(Img(panel), skin.popupFrame, Color.white, HudFramePpu);
        ConfigureGrid(panel, ResourceCellWidth);

        foreach (Transform child in panel)
            if (child.name == "Separator" && child.gameObject.activeSelf)
            {
                Undo.RecordObject(child.gameObject, "Apply UI Skin");
                child.gameObject.SetActive(false);
            }

        // Cùng thứ tự với ResourceItems; icon chỉ gán khi ô chưa có (giữ icon đặt tay trong scene)
        Sprite[] icons = { skin.resFood, skin.resWood, skin.resCoal, skin.resGold, PopupPrefabBuilder.Ui("V2/Icons/herb.png"), skin.resMedicine, skin.resStone };
        TopBarHUDController bar = hud.GetComponent<TopBarHUDController>();
        int placed = 0;   // ô bị bỏ khỏi scene thì các ô sau dồn lên
        for (int i = 0; i < ResourceItems.Length; i++)
        {
            RectTransform item = R(panel, ResourceItems[i]);
            if (item == null) continue;
            PlaceTopLeft(item, 8f + placed++ * (ResourceCellWidth + CellGap), 8f, ResourceCellWidth, CellHeight);
            Cell(item);

            RectTransform icon = R(item, "Icon");
            Place(icon, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(24f, 0f), new Vector2(32f, 32f));
            if (Img(icon).sprite == null)
                UISkin.SetIcon(Img(icon), icons[i]);
            Img(icon).raycastTarget = false;

            SetActive(item, "Txt_Name", false);

            TMP_Text value = T(item, "Txt_Value");
            Place(value.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(42f, 0f), new Vector2(ResourceCellWidth - 48f, 30f));
            StyleTmp(value, 17f, UISkin.Cream, TextAlignmentOptions.Center);
            value.textWrappingMode = TextWrappingModes.NoWrap;

            // Ảnh mẫu không có dòng "/th" (thay đổi tháng xem ở cửa sổ Kho)
            SetActive(item, "Txt_Rate", false);
        }

        if (bar != null)
        {
            SetColor(bar, "rateColor", new Color32(0x2F, 0x7A, 0x3E, 0xFF));
            SetColor(bar, "negativeRateColor", new Color32(0xB8, 0x43, 0x2C, 0xFF));
            SetColor(bar, "zeroRateColor", UISkin.Muted);
        }
    }

    // ------------------------------------------------------------------
    // Góc phải trên: Thông báo · Thư · Cài đặt chung một khung
    // ------------------------------------------------------------------
    private static void StyleTopRightV2(Transform hud)
    {
        (string name, Sprite icon)[] buttons =
        {
            ("Thông báo", skin.iconNotice),
            ("Thư", skin.iconLetter),
            ("Cài đặt", skin.iconSetting)
        };

        RectTransform frame = Child(hud, "TopRightPanel");
        Place(frame, Vector2.one, Vector2.one, new Vector2(-25f, -HudTop), new Vector2(183f, HudBarHeight));
        UISkin.SetSliced(Img(frame), skin.popupFrame, Color.white, HudFramePpu);
        Img(frame).raycastTarget = true;

        int firstIndex = int.MaxValue;
        for (int i = 0; i < buttons.Length; i++)
        {
            RectTransform btn = R(hud, "Btn_" + buttons[i].name);
            if (btn == null) continue;
            firstIndex = Mathf.Min(firstIndex, btn.GetSiblingIndex());
            // Tâm nút theo mockup: x 1750 / 1804 / 1858, y 54
            Place(btn, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(1750f + i * 54f - 1920f, -(HudTop + HudBarHeight * 0.5f)), new Vector2(46f, 46f));
            SquareButton(btn, buttons[i].icon, 26f, 26f);
            SetActive(hud, "Label_" + buttons[i].name, false);
        }
        if (firstIndex != int.MaxValue && frame.GetSiblingIndex() > firstIndex)
            Undo.SetSiblingIndex(frame, firstIndex, "Apply UI Skin");
    }

    // ------------------------------------------------------------------
    // Dưới khung thời gian: [Cổng thành] [Bản đồ]
    // ------------------------------------------------------------------
    private static void StyleQuickButtons(Transform hud)
    {
        WideButton(hud, "Btn_Cống", "Cổng thành", skin.iconGate, 24f);
        WideButton(hud, "Btn_Bản đồ", "Bản đồ", skin.iconMap, 178f);
        SetActive(hud, "Label_Cống", false);
    }

    private static RectTransform WideButton(Transform hud, string name, string label, Sprite icon, float x)
    {
        RectTransform btn = EnsureButton(hud, name);
        PlaceTopLeft(btn, x, 102f, 140f, 40f);
        UISkin.SetSliced(Img(btn), skin.squareButton, Color.white);
        UISkin.SetButtonTint(btn.GetComponent<Button>());

        RectTransform iconRt = Child(btn, "Icon");
        Place(iconRt, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(26f, 0f), new Vector2(28f, 26f));
        UISkin.SetIcon(Img(iconRt), icon);
        Img(iconRt).raycastTarget = false;

        TMP_Text text = Tmp(btn, "Label", label);
        SetActive(btn, "Label", true);
        Undo.RecordObject(text, "Apply UI Skin");
        text.text = label;
        text.raycastTarget = false;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        Place(text.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(48f, 0f), new Vector2(88f, 30f));
        StyleTmp(text, 14f, UISkin.Cream, TextAlignmentOptions.Left);
        return btn;
    }

    // ------------------------------------------------------------------
    // Cột thông báo: thẻ trắng 306x40, vạch màu trái + icon + chữ + X
    // ------------------------------------------------------------------
    private static void StyleNotificationsV2(Transform hud)
    {
        RectTransform group = R(hud, "Notifications");
        if (group == null) return;
        PlaceTopLeft(group, 24f, 160f, 560f, 160f);

        Sprite closeX = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/V2/Icons/x.png");
        string[] notices = { "Notice_Reminder", "Notice_Warning" };
        Sprite[] icons = { skin.iconNotice, skin.alertIcon };
        Color[] accents = { UISkin.GoldBright, new Color32(0xD0, 0x8A, 0x2E, 0xFF) };
        for (int i = 0; i < notices.Length; i++)
        {
            RectTransform item = R(group, notices[i]);
            if (item == null) continue;
            PlaceTopLeft(item, 0f, i * 56f, 306f, 40f);
            UISkin.SetSliced(Img(item), skin.boxGold, Color.white);

            RectTransform accent = Child(item, "Accent");
            Undo.RecordObject(accent, "Apply UI Skin");
            accent.anchorMin = new Vector2(0f, 0f);
            accent.anchorMax = new Vector2(0f, 1f);
            accent.pivot = new Vector2(0f, 0.5f);
            accent.offsetMin = new Vector2(2f, 3f);
            accent.offsetMax = new Vector2(6f, -3f);
            UISkin.SetSliced(Img(accent), skin.fillWhite, accents[i], 8f);
            Img(accent).raycastTarget = false;

            RectTransform icon = Child(item, "Icon");
            SetActive(item, "Icon", true);
            Place(icon, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(28f, 0f), new Vector2(24f, 24f));
            UISkin.SetIcon(Img(icon), icons[i]);
            Img(icon).raycastTarget = false;

            TMP_Text text = T(item, "Txt_Message");
            Place(text.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(50f, 0f), new Vector2(306f - 90f, 30f));
            StyleTmp(text, 15f, UISkin.Cream, TextAlignmentOptions.Left);

            RectTransform close = R(item, "Btn_Close");
            if (close != null)
            {
                Place(close, new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-20f, 0f), new Vector2(18f, 18f));
                UISkin.SetIcon(close.GetComponent<Image>(), closeX != null ? closeX : skin.closeIcon);
                Hide(close, "Label");
            }
        }
    }

    // ------------------------------------------------------------------
    // Cột phải: thẻ 78x80 icon + chữ - Kho · Nghiên cứu · Thuế · Sắc lệnh
    // ------------------------------------------------------------------
    private static void StyleRightCards(Transform hud)
    {
        (string name, string label, Sprite icon)[] cards =
        {
            ("Kho", "Kho", skin.iconStorage),
            ("Nghiên cứu", "Nghiên cứu", skin.iconResearch),
            ("Thuế", "Thuế", skin.iconTax),
            ("Luật", "Sắc lệnh", skin.iconLaw)   // tên object giữ "Btn_Luật" (listener trong scene), chữ hiển thị "Sắc lệnh"
        };

        for (int i = 0; i < cards.Length; i++)
        {
            RectTransform btn = EnsureButton(hud, "Btn_" + cards[i].name);
            Place(btn, Vector2.one, Vector2.one, new Vector2(-25f, -(214f + i * 79f)), new Vector2(78f, 74f));
            UISkin.SetSliced(Img(btn), skin.squareButton, Color.white);
            UISkin.SetButtonTint(btn.GetComponent<Button>());

            RectTransform icon = Child(btn, "Icon");
            Place(icon, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -28f), new Vector2(32f, 32f));
            UISkin.SetIcon(Img(icon), cards[i].icon);
            Img(icon).raycastTarget = false;

            TMP_Text text = Tmp(btn, "Label", cards[i].label);
            SetActive(btn, "Label", true);
            Undo.RecordObject(text, "Apply UI Skin");
            text.text = cards[i].label;
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            Place(text.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 7f), new Vector2(76f, 18f));
            StyleTmp(text, 12f, UISkin.Cream, TextAlignmentOptions.Center);
            SetActive(hud, "Label_" + cards[i].name, false);
        }
    }

    // ------------------------------------------------------------------
    // Thanh nhóm xây dựng: thẻ 80x66, icon trên + chữ dưới trong thẻ
    // ------------------------------------------------------------------
    private static readonly string[] BuildLabels = { "Dân cư", "Sản xuất", "Nông nghiệp", "Hạ tầng", "Phá dỡ" };

    private static RectTransform StyleBuildBarV2(Transform hud)
    {
        RectTransform bar = R(hud, "BuildBar");
        if (bar == null) return null;

        foreach (string removed in RemovedBuildButtons)
        {
            RectTransform old = R(bar, "Btn_" + removed);
            if (old != null)
                Undo.DestroyObjectImmediate(old.gameObject);
        }

        const float cardW = 80f, cardH = 66f, gap = 6f, padX = 22f, padY = 13f;
        float width = padX * 2f + BuildButtons.Length * cardW + (BuildButtons.Length - 1) * gap;
        Place(bar, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 25f), new Vector2(width, cardH + padY * 2f));
        UISkin.SetSliced(Img(bar), skin.popupFrame, Color.white, HudFramePpu);

        Sprite[] icons = { skin.iconHouse, skin.iconProduct, skin.iconAgriculture, skin.iconInfrastructure, skin.deleteIcon };
        for (int i = 0; i < BuildButtons.Length; i++)
        {
            RectTransform btn = R(bar, "Btn_" + BuildButtons[i]);
            if (btn == null) continue;
            PlaceTopLeft(btn, padX + i * (cardW + gap), padY, cardW, cardH);
            SquareButton(btn, icons[i], 30f, 30f);
            RectTransform icon = Child(btn, "Icon");
            Place(icon, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -25f), new Vector2(30f, 30f));

            TMP_Text label = Tmp(btn, "Label", BuildLabels[i]);
            Undo.RecordObject(label, "Apply UI Skin");
            label.text = BuildLabels[i];
            label.raycastTarget = false;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Overflow;
            Place(label.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 5f), new Vector2(cardW - 2f, 16f));
            StyleTmp(label, 12f, UISkin.Cream, TextAlignmentOptions.Center);
            SetActive(btn, "Label", true);
        }

        BuildMenuController menu = bar.GetComponent<BuildMenuController>();
        if (menu != null)
            SetColor(menu, "demolishActiveColor", Color.white);
        return bar;
    }

    // ------------------------------------------------------------------
    // Bảng "Xây dựng": dải tiêu đề + thẻ công trình 182x172 cuộn ngang + thanh cuộn
    // ------------------------------------------------------------------
    private const float CardW = 182f, CardH = 172f;

    private static void StyleBuildPanel(Transform hud, RectTransform bar)
    {
        RectTransform options = R(hud, "BuildOptions");
        if (options == null || bar == null) return;

        // Bỏ lưới tự co cũ: bảng giờ có kích thước cố định, thẻ nằm trong vùng cuộn
        GridLayoutGroup grid = options.GetComponent<GridLayoutGroup>();
        if (grid != null) Undo.DestroyObjectImmediate(grid);
        ContentSizeFitter fitter = options.GetComponent<ContentSizeFitter>();
        if (fitter != null) Undo.DestroyObjectImmediate(fitter);

        const float width = 996f, height = 277f;
        Place(options, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, bar.anchoredPosition.y + bar.sizeDelta.y + 17f), new Vector2(width, height));
        UISkin.SetSliced(Img(options), skin.popupFrame, Color.white, 2f);

        // Dải tiêu đề (tên nhóm đang mở, BuildMenuController đổi lúc chạy)
        TMP_Text title = Tmp(options, "Txt_Title", "Xây dựng");
        Undo.RecordObject(title, "Apply UI Skin");
        StyleTmp(title, 17f, UISkin.OnAccent, TextAlignmentOptions.Left, true);
        title.text = "Xây dựng";
        UIWidgets.HeaderBar(options, title, 30f, width, 44f, 8f, skin.iconBuild, 210f);
        title.overflowMode = TextOverflowModes.Overflow;
        RegisterNew(options, "Header_Band");
        RegisterNew(options, "Header_Ribbon");
        RegisterNew(options, "Header_Skyline");
        RegisterNew(options, "Header_Icon");

        RectTransform close = EnsureButton(options, "Btn_Close");
        Place(close, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(-32f, -30f), new Vector2(30f, 30f));
        UISkin.SetIcon(Img(close), skin.closeIcon);
        UISkin.SetButtonTint(close.GetComponent<Button>());

        // Vùng cuộn ngang
        RectTransform scroll = Child(options, "Scroll");
        PlaceTopLeft(scroll, 12f, 64f, width - 24f, CardH + 12f);
        ScrollRect scrollRect = scroll.GetComponent<ScrollRect>();
        if (scrollRect == null) scrollRect = Undo.AddComponent<ScrollRect>(scroll.gameObject);

        RectTransform viewport = Child(scroll, "Viewport");
        Stretch(viewport);
        if (viewport.GetComponent<RectMask2D>() == null) Undo.AddComponent<RectMask2D>(viewport.gameObject);
        Image vpImage = Img(viewport);
        vpImage.color = Color.clear;   // nhận cuộn chuột / kéo

        RectTransform content = Child(viewport, "Content");
        Undo.RecordObject(content, "Apply UI Skin");
        content.anchorMin = new Vector2(0f, 0f);
        content.anchorMax = new Vector2(0f, 1f);
        content.pivot = new Vector2(0f, 0.5f);
        content.anchoredPosition = Vector2.zero;
        content.sizeDelta = new Vector2(CardW, 0f);
        HorizontalLayoutGroup row = content.GetComponent<HorizontalLayoutGroup>();
        if (row == null) row = Undo.AddComponent<HorizontalLayoutGroup>(content.gameObject);
        row.padding = new RectOffset(0, 0, 6, 6);
        row.spacing = 10f;
        row.childAlignment = TextAnchor.MiddleLeft;
        row.childControlWidth = row.childControlHeight = false;
        row.childForceExpandWidth = row.childForceExpandHeight = false;
        ContentSizeFitter contentFit = content.GetComponent<ContentSizeFitter>();
        if (contentFit == null) contentFit = Undo.AddComponent<ContentSizeFitter>(content.gameObject);
        contentFit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        contentFit.verticalFit = ContentSizeFitter.FitMode.Unconstrained;

        // Thanh cuộn ngang dưới đáy bảng
        RectTransform sbRt = Child(options, "Scrollbar");
        PlaceTopLeft(sbRt, 16f, height - 16f, width - 32f, 6f);
        UISkin.SetSliced(Img(sbRt), skin.fillWhite, TrackColor, 8f);
        RectTransform sliding = Child(sbRt, "Sliding Area");
        Stretch(sliding);
        RectTransform handle = Child(sliding, "Handle");
        Stretch(handle);
        UISkin.SetSliced(Img(handle), skin.fillWhite, new Color32(0x58, 0x66, 0x50, 0xFF), 8f);
        Scrollbar scrollbar = sbRt.GetComponent<Scrollbar>();
        if (scrollbar == null) scrollbar = Undo.AddComponent<Scrollbar>(sbRt.gameObject);
        scrollbar.handleRect = handle;
        scrollbar.targetGraphic = Img(handle);
        scrollbar.direction = Scrollbar.Direction.LeftToRight;

        scrollRect.content = content;
        scrollRect.viewport = viewport;
        scrollRect.horizontal = true;
        scrollRect.vertical = false;
        scrollRect.movementType = ScrollRect.MovementType.Clamped;
        scrollRect.scrollSensitivity = 40f;
        scrollRect.horizontalScrollbar = scrollbar;
        scrollRect.horizontalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        EditorUtility.SetDirty(scrollRect);

        // Thẻ mẫu: ảnh công trình + dải chân (tên, giá)
        RectTransform template = R(options, "Option_Template");
        if (template == null) template = R(content, "Option_Template");
        if (template == null) return;
        if (template.parent != content)
            Undo.SetTransformParent(template, content, "Apply UI Skin");
        Place(template, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(CardW, CardH));
        UISkin.SetSliced(Img(template), skin.boxGold, Color.white);
        UISkin.SetButtonTint(template.GetComponent<Button>());

        RectTransform footer = Child(template, "Footer");
        StretchBottom(footer, 3f, 42f, 3f);
        UISkin.SetSliced(Img(footer), skin.fillWhite, FooterColor, 8f);
        Img(footer).raycastTarget = false;
        Undo.SetSiblingIndex(footer, 0, "Apply UI Skin");

        RectTransform preview = Child(template, "Img_Preview");
        PlaceTopLeft(preview, 14f, 10f, CardW - 28f, CardH - 62f);
        Image previewImg = Img(preview);
        previewImg.preserveAspect = true;
        previewImg.raycastTarget = false;
        previewImg.color = Color.white;
        Undo.SetSiblingIndex(preview, 1, "Apply UI Skin");

        TMP_Text name = T(template, "Txt_Name");
        TMP_Text cost = T(template, "Txt_Cost");
        StretchBottom(name.rectTransform, 22f, 20f, 12f);
        StretchBottom(cost.rectTransform, 6f, 16f, 12f);
        StyleTmp(name, 14f, UISkin.Cream, TextAlignmentOptions.Left);
        StyleTmp(cost, 11f, UISkin.Tan, TextAlignmentOptions.Left);
        name.textWrappingMode = cost.textWrappingMode = TextWrappingModes.NoWrap;
        name.overflowMode = cost.overflowMode = TextOverflowModes.Ellipsis;

        BuildOptionView view = template.GetComponent<BuildOptionView>();
        if (view != null)
        {
            SetRef(view, "imgPreview", previewImg);
            SetColor(view, "affordableCostColor", UISkin.Tan);
            SetColor(view, "missingCostColor", UISkin.Negative);
        }

        BuildMenuController menu = bar.GetComponent<BuildMenuController>();
        if (menu != null)
        {
            SetRef(menu, "optionsPanel", options);
            SetRef(menu, "optionsContent", content);
            SetRef(menu, "txtTitle", title);
            SetRef(menu, "closeButton", close.GetComponent<Button>());
            SetRef(menu, "optionsScroll", scrollRect);
        }
    }

    // ------------------------------------------------------------------
    // KHỐI DÙNG CHUNG (HUD V2)
    // ------------------------------------------------------------------

    /// <summary>Ô trắng bo góc viền mảnh trong khung HUD.</summary>
    private static void Cell(RectTransform rt)
    {
        Image image = Img(rt);
        UISkin.SetSliced(image, skin.boxGold, Color.white);
        image.raycastTarget = false;
    }

    /// <summary>Đặt theo toạ độ x mockup nhưng neo giữa trên (màn rộng hơn 16:9 vẫn giữ giữa).</summary>
    private static void PlaceTopCenter(RectTransform rt, float x, float y, float width, float height)
    {
        Place(rt, new Vector2(0.5f, 1f), new Vector2(0f, 1f), new Vector2(x - 960f, -y), new Vector2(width, height));
    }

    /// <summary>Lấy nút con theo tên, chưa có thì tạo (Image + Button).</summary>
    private static RectTransform EnsureButton(Transform parent, string name)
    {
        RectTransform rt = Child(parent, name);
        Img(rt).raycastTarget = true;
        if (rt.GetComponent<Button>() == null)
            Undo.AddComponent<Button>(rt.gameObject);
        return rt;
    }
}
