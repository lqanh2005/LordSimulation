using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Cài đặt theo Mockup_SettingDisplay / SettingAudio / SettingSupport (778x570): tab dọc bên trái, mỗi tuỳ chọn là
/// một thẻ hàng 540x74 (nhãn trái, điều khiển phải), nút "Khôi phục mặc định" ngay dưới các hàng.
/// </summary>
public static partial class PopupPrefabBuilder
{
    private const float SetW = 778f, SetH = 570f;
    private const float SetTabX = 34f, SetTabY = 118f, SetTabStride = 48f;
    private const float SetContentX = 200f, SetContentY = 118f, SetContentW = 540f;
    private const float SetRowH = 74f, SetRowStride = 86f, SetControlX = 220f;

    private static SettingsPopup BuildSettings()
    {
        SettingsPopup popup = NewPopup<SettingsPopup>(OrderWindow + 10);
        UIWidgets.Window w = UIWidgets.CreateWindow(popup.transform, "Root", new Vector2(SetW, SetH), "Cài đặt", Noop, 46f,
            icon: Ui("V2/Icons/gear.png"));

        string[] tabNames = { "Hiển thị", "Âm thanh", "Trò chơi", "Hỗ trợ", "Điều khiển" };
        var tabs = new Object[tabNames.Length];
        for (int i = 0; i < tabNames.Length; i++)
        {
            Button tab = UIWidgets.TabButton(w.frame, "Tab_" + i, tabNames[i], Noop);
            UIWidgets.TopLeft((RectTransform)tab.transform, SetTabX, SetTabY + i * SetTabStride, 141f, 41f);
            TextMeshProUGUI label = tab.GetComponentInChildren<TextMeshProUGUI>();
            label.fontSize = 16f;
            label.fontStyle = FontStyles.Bold;
            UIWidgets.SetTabSelected(tab, i == 0);
            tabs[i] = tab;
        }

        RectTransform content = UIWidgets.Rect(w.frame, "Content");
        UIWidgets.TopLeft(content, SetContentX, SetContentY, SetContentW, SetH - SetContentY - 40f);

        var restores = new System.Collections.Generic.List<Object>();

        // --- Hiển thị ---
        RectTransform display = SettingsPage(content, "Page_Display");
        RectTransform r0 = SettingsRow(display, 0, "Độ phân giải");
        TMP_Dropdown resolution = UIWidgets.Dropdown(r0, "Dd_Resolution", 15f, 240f);
        AnchorRowControl((RectTransform)resolution.transform, -1f, 262f, 36f);
        resolution.captionText.alignment = TextAlignmentOptions.Left;

        RectTransform r1 = SettingsRow(display, 1, "Chế độ màn hình");
        Toggle windowed = CheckboxWithCaption(r1, "Window", "Cửa sổ", 0f);
        Toggle fullscreen = CheckboxWithCaption(r1, "Fullscreen", "Toàn màn hình", 140f);

        RectTransform r2 = SettingsRow(display, 2, "V-Sync");
        Toggle vsync = UIWidgets.Checkbox(r2, "Chk_VSync", false, null);
        AnchorRowControl((RectTransform)vsync.transform, 0f, 27f, 27f);

        RectTransform r3 = SettingsRow(display, 3, "Giới hạn FPS");
        Slider fps = RowSlider(r3, "Sld_Fps", 30f, 120f, 60f, "120");
        restores.Add(RestoreButton(display, 4));

        // --- Âm thanh ---
        RectTransform audio = SettingsPage(content, "Page_Audio");
        Slider master = RowSlider(SettingsRow(audio, 0, "Âm lượng tổng"), "Sld_Master", 0f, 100f, 100f, "100");
        Slider music = RowSlider(SettingsRow(audio, 1, "Nhạc"), "Sld_Music", 0f, 100f, 70f, "100");
        Slider sfx = RowSlider(SettingsRow(audio, 2, "Hiệu ứng"), "Sld_Sfx", 0f, 100f, 80f, "100");
        Slider ambient = RowSlider(SettingsRow(audio, 3, "Âm thanh môi trường"), "Sld_Ambient", 0f, 100f, 70f, "100");
        restores.Add(RestoreButton(audio, 4));

        // --- Trò chơi ---
        RectTransform game = SettingsPage(content, "Page_Game");
        RectTransform g0 = SettingsRow(game, 0, "Hướng dẫn chơi");
        Button tutorial = IconButton(g0, "Btn_Tutorial", "Xem lại", Ui("V2/Icons/reset.png"), SlabLight, false, 15f, out _, out _);
        AnchorRowControl((RectTransform)tutorial.transform, 0f, 160f, 40f);
        restores.Add(RestoreButton(game, 1));

        // --- Hỗ trợ: hướng dẫn nhanh trong một thẻ ---
        RectTransform help = SettingsPage(content, "Page_Help");
        RectTransform helpCard = UIWidgets.Box(help, "Card");
        UIWidgets.TopLeft(helpCard, 0f, 0f, SetContentW, 380f);
        TextMeshProUGUI helpText = UIWidgets.Text(helpCard, "Txt_Help",
            "<b>Mục tiêu</b>: sống sót qua mùa đông đầu tiên mà thành không sụp đổ.\n\n" +
            "• Kiểm duyệt người tị nạn ở Cổng: Cho vào / Từ chối / Cách ly - mỗi lựa chọn đều có cái giá.\n" +
            "• Dự trữ Than trước mùa đông, thiếu sưởi dân sẽ chết cóng.\n" +
            "• Mỗi Giếng nước cấp nước cho 15 người; thiếu giếng dân sẽ khát.\n" +
            "• Thi thể không thu gom sinh Chướng khí → dịch bệnh → bạo loạn.\n" +
            "• Ban hành Sắc lệnh để tự động hoá việc kiểm duyệt ở Cổng.\n" +
            "• Bấm vào thông báo để tới ngay nơi đang có vấn đề.",
            16f, UISkin.Cream, TextAlignmentOptions.TopLeft);
        helpText.textWrappingMode = TextWrappingModes.Normal;
        helpText.overflowMode = TextOverflowModes.Overflow;
        helpText.lineSpacing = 10f;
        UIWidgets.Stretch(helpText.rectTransform, 22f);

        // --- Điều khiển: bảng phím tắt hai cột trong một thẻ ---
        RectTransform controls = SettingsPage(content, "Page_Controls");
        RectTransform keyCard = UIWidgets.Box(controls, "Card");
        UIWidgets.TopLeft(keyCard, 0f, 0f, SetContentW, 380f);
        (string key, string action)[] hotkeys =
        {
            ("WASD / chuột giữa", "Di chuyển camera"),
            ("Lăn chuột", "Phóng to / thu nhỏ"),
            ("Space", "Tạm dừng"),
            ("Tab", "Đổi tốc độ"),
            ("1 - 4", "Nhóm xây dựng"),
            ("Delete / X", "Chế độ phá dỡ"),
            ("G", "Tới Cổng"),
            ("H", "Về trung tâm"),
            ("T", "Cây nghiên cứu"),
            ("E", "Sắc lệnh"),
            ("F5", "Lưu nhanh"),
            ("Esc", "Đóng / Tạm dừng"),
        };
        int perColumn = (hotkeys.Length + 1) / 2;
        for (int i = 0; i < hotkeys.Length; i++)
        {
            float x = 22f + i / perColumn * 262f;
            float y = 20f + i % perColumn * 58f;
            RectTransform chip = UIWidgets.Rect(keyCard, "Key_" + i);
            UIWidgets.TopLeft(chip, x, y, 112f, 36f);
            UIWidgets.Image(chip, Skin.fillWhite, new Color32(0xDC, 0xE3, 0xD4, 0xFF));
            TextMeshProUGUI key = UIWidgets.Text(chip, "Txt", hotkeys[i].key, 13f, UISkin.Cream, TextAlignmentOptions.Center, true);
            key.fontStyle = FontStyles.Bold;
            key.enableAutoSizing = true;
            key.fontSizeMin = 10f;
            key.fontSizeMax = 13f;
            UIWidgets.Stretch(key.rectTransform, 4f);
            TextMeshProUGUI act = UIWidgets.Text(keyCard, "Action_" + i, hotkeys[i].action, 14f, UISkin.Cream, TextAlignmentOptions.Left);
            UIWidgets.TopLeft(act.rectTransform, x + 120f, y, 140f, 36f);
        }

        RectTransform[] pages = { display, audio, game, help, controls };
        for (int i = 1; i < pages.Length; i++)
            pages[i].gameObject.SetActive(false);

        SetRootWindow(popup, w.overlay.gameObject, w.frame);
        SetRef(popup, "btnClose", CloseButtonOf(w.frame));
        SetRefs(popup, "tabs", tabs);
        SetRefs(popup, "pages", pages);
        SetRef(popup, "ddResolution", resolution);
        SetRef(popup, "chkWindowed", windowed);
        SetRef(popup, "chkFullscreen", fullscreen);
        SetRef(popup, "chkVSync", vsync);
        SetRef(popup, "sldFps", fps);
        SetRef(popup, "sldMaster", master);
        SetRef(popup, "sldMusic", music);
        SetRef(popup, "sldSfx", sfx);
        SetRef(popup, "sldAmbient", ambient);
        SetRef(popup, "btnTutorial", tutorial);
        SetRefs(popup, "btnRestores", restores.ToArray());
        return popup;
    }

    private static RectTransform SettingsPage(RectTransform content, string name)
    {
        RectTransform page = UIWidgets.Rect(content, name);
        UIWidgets.Stretch(page);
        return page;
    }

    /// <summary>Thẻ hàng thứ row: nền kem viền mảnh, nhãn bên trái.</summary>
    private static RectTransform SettingsRow(RectTransform page, int row, string label)
    {
        RectTransform card = UIWidgets.Box(page, "Row_" + row);
        UIWidgets.TopLeft(card, 0f, row * SetRowStride, SetContentW, SetRowH);
        TextMeshProUGUI text = UIWidgets.Text(card, "Label", label, 17f, UISkin.Cream, TextAlignmentOptions.Left);
        RectTransform tr = text.rectTransform;
        tr.anchorMin = new Vector2(0f, 0f);
        tr.anchorMax = new Vector2(0f, 1f);
        tr.pivot = new Vector2(0f, 0.5f);
        tr.anchoredPosition = new Vector2(22f, 0f);
        tr.sizeDelta = new Vector2(SetControlX - 30f, 0f);
        return card;
    }

    /// <summary>Đặt điều khiển trong thẻ hàng: x tính từ cột điều khiển, căn giữa dọc.</summary>
    private static void AnchorRowControl(RectTransform rt, float x, float width, float height)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
        rt.pivot = new Vector2(0f, 0.5f);
        rt.anchoredPosition = new Vector2(SetControlX + x, 0f);
        rt.sizeDelta = new Vector2(width, height);
    }

    /// <summary>Nhãn nhỏ + ô tick (mockup: "Window ☐   Fullscreen ☑").</summary>
    private static Toggle CheckboxWithCaption(RectTransform row, string name, string caption, float x)
    {
        TextMeshProUGUI text = UIWidgets.Text(row, "Caption_" + name, caption, 14f, UISkin.Cream, TextAlignmentOptions.Left);
        float textW = text.GetPreferredValues(caption).x + 4f;
        AnchorRowControl(text.rectTransform, x, textW, 27f);
        Toggle toggle = UIWidgets.Checkbox(row, "Chk_" + name, false, null);
        AnchorRowControl((RectTransform)toggle.transform, x + textW + 10f, 27f, 27f);
        return toggle;
    }

    /// <summary>Thanh trượt rộng 258 trong thẻ hàng, số lớn nhất ghi bên phải rãnh (mockup).</summary>
    private static Slider RowSlider(RectTransform row, string name, float min, float max, float value, string maxLabel)
    {
        Slider slider = UIWidgets.Slider(row, name, min, max, value, true, v => Mathf.RoundToInt(v).ToString(), null);
        RectTransform rt = (RectTransform)slider.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
        rt.pivot = new Vector2(0f, 0.5f);
        rt.anchoredPosition = new Vector2(SetControlX + 3f, -6f);
        rt.sizeDelta = new Vector2(258f, 22f);

        TextMeshProUGUI hi = UIWidgets.Text(row, "Max", maxLabel, 12f, UISkin.Muted, TextAlignmentOptions.Left);
        AnchorRowControl(hi.rectTransform, 282f, 40f, 18f);
        hi.rectTransform.anchoredPosition += new Vector2(0f, -4f);
        return slider;
    }

    /// <summary>Nút "Khôi phục mặc định" nhỏ ngay dưới hàng cuối (afterRows = số hàng phía trên).</summary>
    private static Button RestoreButton(RectTransform page, int afterRows)
    {
        Button button = UIWidgets.BoxButton(page, "Btn_Restore", "Khôi phục mặc định", 14f, null, false);
        UIWidgets.TopLeft((RectTransform)button.transform, 0f, afterRows * SetRowStride, 176f, 40f);
        return button;
    }
}
