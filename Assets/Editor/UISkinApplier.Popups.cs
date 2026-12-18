using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Skin cho các popup Tạm dừng, Sắc lệnh, Nghiên cứu, Kết thúc ván (prefab trong Assets/Prefabs/UI/Popups).</summary>
public static partial class UISkinApplier
{
    /// <summary>
    /// Các popup này đã tách thành prefab (Tools/LordSimulation/Popups/2. Extract Scene Popups): skin áp thẳng lên
    /// prefab ở PopupPrefabBuilder.Folder. Đường dẫn con giữ như cũ (gốc prefab chứa "PauseMenu", "EdictPopup"...).
    /// Popup nào còn nằm trong GameplayHUD (chưa tách) thì vẫn áp trong scene như trước.
    /// </summary>
    [MenuItem("Tools/LordSimulation/UI Skin/Apply Gameplay Popups")]
    public static void ApplyGameplayPopups()
    {
        if (!Begin(GameplayScenePath, out Scene scene))
            return;

        Transform hud = FindRoot(scene, "GameplayHUD");
        if (hud == null)
            return;

        ApplyPopup(hud, "PauseMenuController", "PauseMenu", StylePauseMenu, "PauseMenu/Overlay");
        ApplyPopup(hud, "EdictPopupController", "EdictPopup", StyleEdictPopup, "EdictPopup");
        ApplyPopup(hud, "ResearchTreePopupController", "ResearchPopup", StyleResearchPopup, "ResearchPopup");
        ApplyPopup(hud, "GameOverPopupController", "GameOverPopup", StyleGameOverPopup, "GameOverPopup/Overlay");

        End(scene);
    }

    /// <summary>Áp skin + hiệu ứng hiện / ẩn (UIPopupAnim trên lớp phủ, phóng to khung Window) cho một popup.</summary>
    private static void ApplyPopup(Transform hud, string prefabName, string childName, System.Action<Transform> style, string animRoot)
    {
        if (hud.Find(childName) != null)
        {
            style(hud);
            AttachPopupAnim(R(hud, animRoot));
            return;
        }

        string path = $"{PopupPrefabBuilder.Folder}/{prefabName}.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
        {
            Debug.LogWarning("[UISkin] Không thấy popup " + childName + " trong scene lẫn prefab " + path);
            return;
        }

        GameObject contents = PrefabUtility.LoadPrefabContents(path);
        try
        {
            style(contents.transform);
            AttachPopupAnim(R(contents.transform, animRoot));
            PrefabUtility.SaveAsPrefabAsset(contents, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(contents);
        }
    }

    // ==========================================
    // THẮNG / THUA (không có mockup riêng — dùng kiểu Pause_Mockup)
    // ==========================================
    private static void StyleGameOverPopup(Transform hud)
    {
        RectTransform overlay = R(hud, "GameOverPopup/Overlay");
        if (overlay == null) return;
        overlay.GetComponent<Image>().color = UISkin.Overlay;

        RectTransform window = R(overlay, "Window");
        const float width = 587f;
        Place(window, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(width, 560f));
        PopupHeader(window, null, 32f, 30f, 80f);
        Ornament(window, "Ornament_Top", 88f, 0f, 170f);

        TMP_Text reason = T(window, "Txt_Reason");
        PlaceTopLeft(reason.rectTransform, 60f, 104f, width - 120f, 80f);
        StyleTmp(reason, 18f, UISkin.Cream, TextAlignmentOptions.Center);
        reason.textWrappingMode = TextWrappingModes.Normal;

        TMP_Text stats = T(window, "Txt_Stats");
        PlaceTopLeft(stats.rectTransform, 60f, 190f, width - 120f, 30f);
        StyleTmp(stats, 15f, UISkin.Tan, TextAlignmentOptions.Center);

        // Continue và Restart dùng chung một chỗ (chỉ hiện một nút tuỳ thắng/thua)
        (string name, float y)[] buttons = { ("Btn_Continue", 240f), ("Btn_Restart", 240f), ("Btn_Load", 325f), ("Btn_MainMenu", 410f) };
        foreach ((string name, float y) in buttons)
        {
            RectTransform btn = R(window, name);
            if (btn == null) continue;
            PlaceTopLeft(btn, (width - 340f) * 0.5f, y, 340f, 69f);
            OrnateButton(btn, null, 20f);
        }

        // GameOverPopupController tự đổi chiều cao theo thắng/thua -> không đặt gạch đáy cố định
        Transform bottom = window.Find("Ornament_Bottom");
        if (bottom != null)
            Undo.DestroyObjectImmediate(bottom.gameObject);
    }

    // ==========================================
    // NGHIÊN CỨU (Research_Mockup.png 1514x817)
    // ==========================================
    private static void StyleResearchPopup(Transform hud)
    {
        RectTransform overlay = R(hud, "ResearchPopup");
        if (overlay == null) return;
        overlay.GetComponent<Image>().color = UISkin.Overlay;
        ResearchTreePopupController popup = overlay.GetComponentInParent<ResearchTreePopupController>(true);

        // Mockup_Research (1008x900): tab nhánh ngang ở trên, cây theo cột bậc ở giữa, chi tiết ở đáy
        const float W = 1008f, H = 900f;
        RectTransform window = R(overlay, "Window");
        Place(window, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(W, H));
        PopupHeader(window, "NGHIÊN CỨU", 30f, 22f, 64f);
        RectTransform rHeader = R(window, "Header");
        TMP_Text rTitle = T(rHeader, "Txt_Title");
        if (rHeader != null && rTitle != null)
            UIWidgets.HeaderBar(rHeader, rTitle, 22f + 15f + 7f, W, 62f, 6f, UISkinSetup.S("V2/Icons/3562.png"));
        Ornament(window, "Ornament_Title", 60f, 190f, 155f);

        // --- Tab nhánh ngang (3 nhánh) ---
        RectTransform branchList = Child(window, "BranchList");
        PlaceTopLeft(branchList, 20f, 88f, 3f * 244f, 54f);
        RectTransform branchTemplate = Child(branchList, "Template_Branch");
        PlaceTopLeft(branchTemplate, 0f, 0f, 236f, 52f);
        Image branchImage = Img(branchTemplate);
        UISkin.SetSliced(branchImage, UISkinSetup.S("V2/Icons/4234.png"), Color.white);
        Button branchButton = branchTemplate.GetComponent<Button>();
        if (branchButton == null)
            branchButton = branchTemplate.gameObject.AddComponent<Button>();
        branchButton.targetGraphic = branchImage;
        UISkin.SetButtonTint(branchButton);
        RectTransform tabIcon = Child(branchTemplate, "Icon");
        Place(tabIcon, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(62f, 1f), new Vector2(28f, 28f));
        Img(tabIcon).raycastTarget = false;
        Img(tabIcon).preserveAspect = true;
        TMP_Text branchLabel = Tmp(branchTemplate, "Label", "Nhánh");
        Stretch(branchLabel.rectTransform);
        branchLabel.rectTransform.offsetMin = new Vector2(86f, 0f);
        StyleTmp(branchLabel, 18f, UISkin.Cream, TextAlignmentOptions.Left);
        branchTemplate.gameObject.SetActive(false);

        // --- Ô thứ tư của hàng tab: điểm nghiên cứu + đang nghiên cứu ---
        RectTransform strip = R(window, "StatusStrip");
        if (strip != null)
        {
            PlaceTopLeft(strip, 752f, 88f, 236f, 54f);
            UISkin.SetSliced(Img(strip), skin.boxGold, new Color32(0xDC, 0xE3, 0xD4, 0xFF));
            TMP_Text points = T(strip, "Txt_Points");
            PlaceTopLeft(points.rectTransform, 10f, 4f, 216f, 30f);
            StyleTmp(points, 11f, UISkin.Tan, TextAlignmentOptions.TopLeft);
            points.textWrappingMode = TextWrappingModes.Normal;
            points.overflowMode = TextOverflowModes.Overflow;

            TMP_Text current = T(strip, "Txt_Current");
            PlaceTopLeft(current.rectTransform, 10f, 30f, 216f, 14f);
            StyleTmp(current, 10f, UISkin.Cream, TextAlignmentOptions.TopLeft);
            current.textWrappingMode = TextWrappingModes.NoWrap;
            current.overflowMode = TextOverflowModes.Ellipsis;

            RectTransform bar = R(strip, "Progress_Bg");
            PlaceTopLeft(bar, 10f, 46f, 216f, 4f);
            UISkin.SetSliced(Img(bar), skin.fillWhite, new Color32(0xB9, 0xC5, 0xB2, 0xFF), 4f);
            RectTransform fill = R(bar, "Fill");
            if (fill != null)
                UISkin.SetSliced(Img(fill), skin.fillWhite, UISkin.GoldBright, 4f);
        }

        // --- Giữa: cây theo cột bậc ---
        RectTransform viewport = R(window, "TreeViewport");
        PlaceTopLeft(viewport, 20f, 156f, 968f, 488f);
        UISkin.SetSliced(Img(viewport), skin.boxGold, new Color32(0xE4, 0xEA, 0xDD, 0xFF));
        RectTransform content = R(viewport, "Content");
        PlaceTopLeft(content, 0f, 0f, 968f, 488f);

        RectTransform line = R(content, "Template_Line");
        if (line != null)
            Img(line).sprite = null;

        // Tiêu đề cột ("Cơ bản" / "Nâng cấp" ...): chữ giữa + gạch chân
        RectTransform column = Child(content, "Template_Column");
        PlaceTopLeft(column, 0f, 0f, 220f, 36f);
        TextMeshProUGUI columnText = column.GetComponent<TextMeshProUGUI>();
        if (columnText == null)
            columnText = column.gameObject.AddComponent<TextMeshProUGUI>();
        StyleTmp(columnText, 18f, UISkin.Cream, TextAlignmentOptions.Center);
        columnText.text = "Cơ bản";
        columnText.raycastTarget = false;
        RectTransform underline = Child(column, "Underline");
        Place(underline, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, -4f), new Vector2(220f, 2f));
        Img(underline).color = new Color32(0xB9, 0xC3, 0xAF, 0xFF);
        Img(underline).raycastTarget = false;
        column.gameObject.SetActive(false);

        RectTransform node = R(content, "Template_Node");
        if (node != null)
        {
            PlaceTopLeft(node, 0f, 0f, 220f, 64f);
            Img(node).color = Color.clear;
            RectTransform bg = R(node, "Background");
            Stretch(bg);
            UISkin.SetSliced(Img(bg), skin.boxGold, Color.white);

            RectTransform icon = Child(bg, "Icon");
            Place(icon, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(30f, 0f), new Vector2(36f, 36f));
            UISkin.SetIcon(Img(icon), skin.iconAgriculture);
            Img(icon).raycastTarget = false;

            TMP_Text name = T(bg, "Txt_Name");
            Place(name.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0f), new Vector2(58f, -1f), new Vector2(130f, 26f));
            StyleTmp(name, 17f, UISkin.Cream, TextAlignmentOptions.BottomLeft, true);
            name.overflowMode = TextOverflowModes.Ellipsis;

            TMP_Text info = T(bg, "Txt_Info");
            Place(info.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 1f), new Vector2(58f, -2f), new Vector2(150f, 20f));
            StyleTmp(info, 12f, UISkin.Tan, TextAlignmentOptions.TopLeft);

            RectTransform state = Child(bg, "StateIcon");
            Place(state, new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-16f, -16f), new Vector2(18f, 18f));
            Img(state).raycastTarget = false;
            Img(state).preserveAspect = true;

            RectTransform progress = R(bg, "Progress");
            if (progress != null)
            {
                progress.offsetMin = new Vector2(10f, 6f);
                progress.offsetMax = new Vector2(-10f, 9f);
                UISkin.SetSliced(Img(progress), skin.fillWhite, UISkin.GoldBright, 6f);
            }

            ResearchNodeView view = node.GetComponent<ResearchNodeView>();
            if (view != null)
            {
                SetRef(view, "icon", Img(icon));
                SetRef(view, "stateIcon", Img(state));
                SetRef(view, "checkSprite", UISkinSetup.S("V2/Icons/check.png"));
                SetRef(view, "lockSprite", UISkinSetup.S("V2/Icons/lock.png"));
            }
        }

        // --- Đáy: chi tiết công nghệ đang chọn ---
        RectTransform detail = R(window, "Detail");
        PlaceTopLeft(detail, 20f, 656f, 968f, 222f);
        UISkin.SetSliced(Img(detail), skin.boxGold, Color.white);

        RectTransform iconBox = Child(detail, "IconBox");
        PlaceTopLeft(iconBox, 14f, 14f, 180f, 194f);
        UISkin.SetSliced(Img(iconBox), skin.boxGold, new Color32(0xDC, 0xE3, 0xD4, 0xFF));
        Img(iconBox).raycastTarget = false;
        iconBox.SetAsFirstSibling();

        RectTransform dIcon = Child(detail, "Icon");
        Place(dIcon, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(14f + 90f, -(14f + 97f)), new Vector2(84f, 84f));
        UISkin.SetIcon(Img(dIcon), skin.iconAgriculture);
        Img(dIcon).raycastTarget = false;

        TMP_Text dBranch = T(detail, "Txt_Branch");
        PlaceTopLeft(dBranch.rectTransform, 212f, 16f, 360f, 20f);
        StyleTmp(dBranch, 12f, UISkin.Tan, TextAlignmentOptions.Left);

        TMP_Text dName = T(detail, "Txt_Name");
        PlaceTopLeft(dName.rectTransform, 212f, 36f, 360f, 42f);
        StyleTmp(dName, 28f, UISkin.Cream, TextAlignmentOptions.Left, true);
        dName.overflowMode = TextOverflowModes.Overflow;

        TMP_Text dDesc = T(detail, "Txt_Desc");
        PlaceTopLeft(dDesc.rectTransform, 212f, 82f, 360f, 44f);
        StyleTmp(dDesc, 15f, UISkin.Cream, TextAlignmentOptions.TopLeft);
        dDesc.textWrappingMode = TextWrappingModes.Normal;

        TMP_Text dEffects = T(detail, "Txt_Effects");
        PlaceTopLeft(dEffects.rectTransform, 212f, 126f, 360f, 54f);
        StyleTmp(dEffects, 13f, UISkin.Tan, TextAlignmentOptions.TopLeft);
        dEffects.textWrappingMode = TextWrappingModes.Normal;
        dEffects.overflowMode = TextOverflowModes.Overflow;

        TMP_Text dStatus = T(detail, "Txt_Status");
        PlaceTopLeft(dStatus.rectTransform, 604f, 118f, 344f, 30f);
        StyleTmp(dStatus, 12f, UISkin.Tan, TextAlignmentOptions.BottomLeft);
        dStatus.textWrappingMode = TextWrappingModes.Normal;
        dStatus.overflowMode = TextOverflowModes.Overflow;

        RectTransform vDivider = Child(detail, "VDivider");
        PlaceTopLeft(vDivider, 588f, 16f, 2f, 190f);
        Img(vDivider).color = new Color32(0xC9, 0xD1, 0xBF, 0xFF);
        Img(vDivider).raycastTarget = false;

        TMP_Text costTitle = Tmp(detail, "Txt_CostTitle", "Chi phí");
        PlaceTopLeft(costTitle.rectTransform, 604f, 16f, 344f, 28f);
        StyleTmp(costTitle, 18f, UISkin.Cream, TextAlignmentOptions.Left);
        costTitle.text = "Chi phí";

        RectTransform divider = Child(detail, "Divider");
        PlaceTopLeft(divider, 604f, 48f, 344f, 1f);
        Img(divider).color = new Color32(0xC9, 0xD1, 0xBF, 0xFF);
        Img(divider).raycastTarget = false;

        TMP_Text cost = Tmp(detail, "Txt_Cost", "");
        PlaceTopLeft(cost.rectTransform, 604f, 56f, 344f, 56f);
        StyleTmp(cost, 18f, UISkin.Cream, TextAlignmentOptions.TopLeft);
        cost.textWrappingMode = TextWrappingModes.Normal;
        cost.richText = true;

        RectTransform btn = R(detail, "Btn_Research");
        PlaceTopLeft(btn, 604f, 152f, 344f, 56f);
        BoxButton(btn, 20f, "Nghiên cứu");
        UISkin.SetSliced(Img(btn), UISkinSetup.S("V2/Icons/4241.png"), Color.white);
        TMP_Text btnLabel = T(btn, "Label");
        if (btnLabel != null)
        {
            btnLabel.color = UISkin.OnAccent;
            btnLabel.fontStyle = FontStyles.Bold;
        }

        if (popup != null)
        {
            SetRef(popup, "branchList", branchList);
            SetRef(popup, "branchButtonTemplate", branchButton);
            SetRef(popup, "imgDetailIcon", Img(dIcon));
            SetRef(popup, "txtDetailCost", cost);
            SetRef(popup, "columnHeaderTemplate", columnText);
            SetBool(popup, "horizontalTabs", true);
            SetFloat(popup, "branchButtonWidth", 236f);
            SetFloat(popup, "branchButtonHeight", 52f);
            SetFloat(popup, "branchButtonSpacing", 8f);
            SetRef(popup, "tabSprite", UISkinSetup.S("V2/Icons/4234.png"));
            SetRef(popup, "tabSelectedSprite", UISkinSetup.S("V2/Icons/Frame_541.png"));
            SetVector2(popup, "nodeSize", new Vector2(220f, 64f));
            SetFloat(popup, "columnSpacing", 240f);
            SetFloat(popup, "rowSpacing", 80f);
            SetVector2(popup, "padding", new Vector2(14f, 58f));
            SetFloat(popup, "lineThickness", 2f);
            SetColor(popup, "textColor", UISkin.Cream);
            SetColor(popup, "lockedTextColor", new Color32(0xE7, 0xEB, 0xE0, 0xFF));
            SetColor(popup, "selectedOutlineColor", UISkin.GoldBright);
            SetColor(popup, "lineColor", new Color32(0x9A, 0xA4, 0x92, 0xFF));
            SetColor(popup, "lineDoneColor", UISkin.GoldBright);
        }
    }

    private static void SetBool(Object target, string field, bool value)
    {
        SerializedObject so = new SerializedObject(target);
        SerializedProperty property = so.FindProperty(field);
        if (property == null) return;
        property.boolValue = value;
        so.ApplyModifiedProperties();
    }

    private static void AttachPopupAnim(RectTransform root)
    {
        if (root == null) return;
        UIPopupAnim anim = root.GetComponent<UIPopupAnim>();
        if (anim == null)
            anim = Undo.AddComponent<UIPopupAnim>(root.gameObject);
        SetRef(anim, "window", R(root, "Window"));
    }

    private static void SetFloat(Object target, string field, float value)
    {
        SerializedObject so = new SerializedObject(target);
        SerializedProperty property = so.FindProperty(field);
        if (property == null) return;
        property.floatValue = value;
        so.ApplyModifiedProperties();
    }

    private static void SetVector2(Object target, string field, Vector2 value)
    {
        SerializedObject so = new SerializedObject(target);
        SerializedProperty property = so.FindProperty(field);
        if (property == null) return;
        property.vector2Value = value;
        so.ApplyModifiedProperties();
    }

    // ==========================================
    // SẮC LỆNH (V2/Mockup/Mockup_Rules.png 1100x695, phóng ×1,16 -> khung 1276x806)
    // Chữ giữ thuật ngữ "Sắc lệnh" theo CLAUDE.md (mockup ghi "Luật").
    // ==========================================
    private const float EdictLabelX = 21f, EdictLabelW = 98f;     // cột nhãn NẾU / VÀ / THÌ / NGƯỢC LẠI
    private const float EdictFieldX = 126f, EdictFieldRight = 601f; // ô chọn bắt đầu / kết thúc
    private const float EdictRowH = 48f;
    private static readonly Color EdictLineColor = new Color32(0xB9, 0xC3, 0xAF, 0xFF);

    private static void StyleEdictPopup(Transform hud)
    {
        RectTransform overlay = R(hud, "EdictPopup");
        if (overlay == null) return;
        overlay.GetComponent<Image>().color = UISkin.Overlay;

        const float width = 1276f, height = 806f;
        RectTransform window = R(overlay, "Window");
        Place(window, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(width, height));
        UISkin.SetSliced(Img(window), skin.popupFrame, Color.white, 2f);
        SetActive(window, "Ornament_Title", false);

        // --- Dải tiêu đề: icon cân + chữ in hoa trên nền xanh rộng, bóng thành phố bên phải ---
        RectTransform header = R(window, "Header");
        if (header != null)
        {
            StretchTop(header, 0f, 100f);
            header.GetComponent<Image>().color = Color.clear;
            TMP_Text txt = T(header, "Txt_Title");
            if (txt != null)
            {
                StyleTmp(txt, 27f, UISkin.OnAccent, TextAlignmentOptions.Left, true);
                txt.text = "Sắc lệnh";
                txt.fontStyle = FontStyles.Bold | FontStyles.UpperCase;
                UIWidgets.HeaderBar(header, txt, 50f, width, 74f, 8f, skin.iconLaw, width * 0.74f);
                txt.fontStyle = FontStyles.Bold | FontStyles.UpperCase;
            }
            RectTransform close = R(header, "Btn_Close");
            if (close != null)
            {
                Place(close, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(-48f, -50f), new Vector2(46f, 46f));
                UISkin.SetIcon(Img(close), skin.closeIcon);
                Hide(close, "Label");
                UISkin.SetButtonTint(close.GetComponent<Button>());
                close.SetAsLastSibling();
            }
        }

        // --- Dải đường dẫn: "HỒ SƠ QUẢN TRỊ / QUY TẮC TỰ ĐỘNG" ...  "02 / 03 sắc lệnh" ---
        RectTransform crumb = Child(window, "Breadcrumb");
        PlaceTopLeft(crumb, 35f, 107f, width - 70f, 32f);
        UISkin.SetSliced(Img(crumb), skin.fillWhite, new Color32(0xD9, 0xDF, 0xD1, 0xFF), 8f);
        Img(crumb).raycastTarget = false;
        TMP_Text path = Tmp(crumb, "Txt_Path", "Hồ sơ quản trị / Quy tắc tự động");
        Stretch(path.rectTransform);
        path.rectTransform.offsetMin = new Vector2(16f, 0f);
        StyleTmp(path, 13f, UISkin.Tan, TextAlignmentOptions.Left);
        path.fontStyle = FontStyles.UpperCase;
        TMP_Text count = Tmp(crumb, "Txt_Count", "00 / 03 sắc lệnh");
        Stretch(count.rectTransform);
        count.rectTransform.offsetMax = new Vector2(-16f, 0f);
        StyleTmp(count, 14f, UISkin.Tan, TextAlignmentOptions.Right);

        // --- Thẻ trái: tạo sắc lệnh mới ---
        RectTransform create = R(window, "CreateRulePanel");
        PlaceTopLeft(create, 37f, 159f, 645f, 603f);
        EdictCard(create, "Tạo sắc lệnh mới", UISkinSetup.S("V2/Icons/Frame_416.png"), Color.white);

        RectTransform body = R(create, "Body");
        PlaceTopLeft(body, 0f, 62f, 645f, 448f);
        RectTransform content = R(body, "Content");
        if (content != null && content.TryGetComponent(out VerticalLayoutGroup contentLayout))
        {
            contentLayout.spacing = 8f;
            contentLayout.padding = new RectOffset(0, 0, 0, 8);
            contentLayout.childControlWidth = true;
            contentLayout.childForceExpandWidth = true;
        }

        RectTransform conditions = R(content, "Conditions");
        if (conditions != null && conditions.TryGetComponent(out VerticalLayoutGroup condLayout))
        {
            condLayout.spacing = 8f;
            condLayout.childControlWidth = true;
            condLayout.childForceExpandWidth = true;
        }
        if (conditions != null)
            EdictSection(content, "Section_Conditions", "01 / Điều kiện", conditions);

        RectTransform row = R(content, "Conditions/ConditionRow");
        if (row != null)
        {
            EdictRowHeight(row);
            RectTransform link = R(row, "Btn_Link");
            PlaceLeftEdge(link, EdictLabelX, EdictLabelW, 44f);
            Chip(link, false, "Nếu");
            EdictLabel(T(link, "Label"), 12f, 26f);
            RectTransform arrow = Child(link, "Arrow");
            Place(arrow, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-10f, 0f), new Vector2(14f, 14f));
            UISkin.SetIcon(Img(arrow), skin.chevronDown);
            Img(arrow).raycastTarget = false;

            float opX = 376f, opW = 84f, valX = 468f;
            EdictDropdown(row.Find("Dd_Variable")?.GetComponent<TMP_Dropdown>(), EdictFieldX, opX - 8f - EdictFieldX);
            EdictDropdown(row.Find("Dd_Operator")?.GetComponent<TMP_Dropdown>(), opX, opW);
            TMP_InputField input = row.Find("Input_Value")?.GetComponent<TMP_InputField>();
            StyleInput(input, valX, EdictFieldRight - valX);
            if (input != null)
                ((RectTransform)input.transform).sizeDelta = new Vector2(EdictFieldRight - valX, 44f);

            RectTransform remove = R(row, "Btn_Remove");
            if (remove != null)
            {
                PlaceLeftEdge(remove, EdictFieldRight + 10f, 22f, 22f);
                UISkin.SetIcon(Img(remove), skin.deleteIcon, new Color(1f, 1f, 1f, 0.75f));
                Hide(remove, "Label");
            }
        }

        RectTransform linkRow = R(content, "LinkRow");
        if (linkRow != null)
        {
            EdictRowHeight(linkRow, 42f);
            // Và / Hoặc chọn ngay trên từng dòng (ô "VÀ ▾"), nên chỉ còn nút thêm điều kiện
            SetActive(linkRow, "Btn_And", false);
            SetActive(linkRow, "Btn_Or", false);
            RectTransform add = R(linkRow, "Btn_AddCondition");
            PlaceLeftEdge(add, EdictFieldX, EdictFieldRight - EdictFieldX, 38f);
            Chip(add, false, "+ Thêm điều kiện");
            StyleTmp(T(add, "Label"), 15f, UISkin.Tan, TextAlignmentOptions.Center);
        }

        RectTransform thenRow = R(content, "ThenRow");
        if (thenRow != null)
        {
            EdictSection(content, "Section_Action", "02 / Hành động", thenRow);
            EdictRowHeight(thenRow);
            RectTransform then = R(thenRow, "Chip_Then");
            PlaceLeftEdge(then, EdictLabelX, EdictLabelW, 44f);
            Chip(then, false, "Thì");
            Img(then).enabled = false;   // chỉ là nhãn chữ
            EdictLabel(T(then, "Label"), 12f, 2f);
            EdictDropdown(thenRow.Find("Dd_Action")?.GetComponent<TMP_Dropdown>(), EdictFieldX, EdictFieldRight - EdictFieldX);
        }

        RectTransform activate = R(create, "Btn_Activate");
        PlaceTopLeft(activate, 24f, 518f, 597f, 56f);
        BoxButton(activate, 21f, "Kích hoạt sắc lệnh");
        UISkin.SetSliced(Img(activate), skin.ornateButtonSelected, Color.white);
        TMP_Text activateLabel = T(activate, "Label");
        activateLabel.color = UISkin.OnAccent;
        activateLabel.rectTransform.offsetMin = new Vector2(24f, 0f);   // chừa chỗ cho dấu tick
        RectTransform tick = Child(activate, "Icon");
        float half = activateLabel.GetPreferredValues(activateLabel.text).x * 0.5f;
        Place(tick, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-half - 10f, 1f), new Vector2(22f, 22f));
        UISkin.SetIcon(Img(tick), UISkinSetup.S("V2/Parts/Frame_659.png"));
        Img(tick).raycastTarget = false;

        TMP_Text status = T(create, "Txt_Status");
        if (status != null)
        {
            PlaceTopLeft(status.rectTransform, 24f, 577f, 597f, 22f);
            StyleTmp(status, 14f, UISkin.Tan, TextAlignmentOptions.Center);
        }

        // --- Thẻ phải: sắc lệnh đã tạo ---
        RectTransform active = R(window, "ActiveRulesPanel");
        PlaceTopLeft(active, 708f, 159f, 531f, 603f);
        EdictCard(active, "Sắc lệnh đã tạo", UISkinSetup.S("V2/Icons/Frame_415.png"), new Color32(0xE4, 0xEA, 0xDE, 0xFF));

        RectTransform list = R(active, "List");
        PlaceTopLeft(list, 0f, 62f, 531f, 530f);
        RectTransform listContent = R(list, "Content");
        if (listContent != null && listContent.TryGetComponent(out VerticalLayoutGroup listLayout))
        {
            listLayout.padding = new RectOffset(20, 21, 4, 12);
            listLayout.spacing = 18f;
            listLayout.childControlWidth = true;
            listLayout.childForceExpandWidth = true;
            listLayout.childControlHeight = true;
            listLayout.childForceExpandHeight = false;
        }

        TMP_Text empty = T(active, "Txt_Empty");
        if (empty != null)
        {
            Place(empty.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -220f), new Vector2(440f, 60f));
            StyleTmp(empty, 15f, UISkin.Muted, TextAlignmentOptions.Center);
            empty.textWrappingMode = TextWrappingModes.Normal;
        }

        RectTransform card = R(list, "Content/RuleCard_Template");
        if (card != null)
        {
            GoldBox(card);
            const float cardW = 490f;

            RectTransform stripe = Child(card, "Stripe");
            stripe.SetSiblingIndex(0);
            stripe.anchorMin = new Vector2(0f, 0f);
            stripe.anchorMax = new Vector2(0f, 1f);
            stripe.pivot = new Vector2(0f, 0.5f);
            stripe.anchoredPosition = new Vector2(3f, 0f);
            stripe.sizeDelta = new Vector2(5f, -10f);
            UISkin.SetSliced(Img(stripe), skin.fillWhite, UISkin.GoldBright, 4f);
            Img(stripe).raycastTarget = false;

            TMP_Text title = T(card, "Txt_Title");
            PlaceTopLeft(title.rectTransform, 20f, 12f, cardW - 20f - 90f, 30f);
            StyleTmp(title, 17f, UISkin.Cream, TextAlignmentOptions.Left);
            title.overflowMode = TextOverflowModes.Ellipsis;

            RectTransform toggle = R(card, "Btn_Toggle");
            PlaceTopLeft(toggle, cardW - 20f - 58f, 11f, 58f, 30f);
            UISkin.SetIcon(Img(toggle), skin.toggleOn);
            Img(toggle).pixelsPerUnitMultiplier = 1f;
            SetActive(toggle, "Knob", false);

            RectTransform delete = R(card, "Btn_Delete");
            Place(delete, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-18f, 12f), new Vector2(24f, 24f));
            UISkin.SetIcon(Img(delete), skin.deleteIcon);
            Hide(delete, "Label");

            EdictCardColumn(T(card, "Txt_Links"), 20f, 70f, true);
            EdictCardColumn(T(card, "Txt_Details"), 92f, cardW - 92f - 18f, false);

            EdictRuleCardView view = card.GetComponent<EdictRuleCardView>();
            if (view != null)
            {
                SetColor(view, "activeTextColor", UISkin.Cream);
                SetColor(view, "inactiveTextColor", UISkin.Muted);
                SetFloat(view, "headerHeight", 50f);
                SetFloat(view, "bottomPadding", 46f);   // hàng ↑ ↓ thùng rác ở đáy thẻ
            }
        }

        EdictPopupController popup = overlay.GetComponentInParent<EdictPopupController>(true);
        if (popup != null)
        {
            SetColor(popup, "successColor", UISkin.Positive);
            SetColor(popup, "errorColor", UISkin.Negative);
        }
    }

    /// <summary>Thẻ nội dung của popup Sắc lệnh: nền sáng, tiêu đề trái có icon (Header/Txt_Title + Header/Icon).</summary>
    private static void EdictCard(RectTransform panel, string title, Sprite icon, Color tint)
    {
        if (panel == null) return;
        UISkin.SetSliced(Img(panel), skin.boxGold, tint);
        RectTransform header = R(panel, "Header");
        if (header == null) return;
        StretchTop(header, 0f, 60f);
        Img(header).color = Color.clear;
        TMP_Text text = T(header, "Txt_Title");
        if (text != null)
        {
            PlaceTopLeft(text.rectTransform, 62f, 14f, 420f, 36f);
            StyleTmp(text, 20f, UISkin.Cream, TextAlignmentOptions.Left, true);
            text.fontStyle = FontStyles.Bold;
            text.text = title;
        }
        RectTransform iconRt = Child(header, "Icon");
        PlaceTopLeft(iconRt, 24f, 16f, 30f, 30f);
        UISkin.SetIcon(Img(iconRt), icon);
        Img(iconRt).raycastTarget = false;
    }

    /// <summary>Tiêu đề mục "01 / ĐIỀU KIỆN" + gạch chân, đặt ngay trước before trong layout dọc (chạy lại an toàn).</summary>
    private static void EdictSection(RectTransform content, string name, string label, Transform before)
    {
        RectTransform section = Child(content, name);
        int target = before.GetSiblingIndex();
        int current = section.GetSiblingIndex();
        section.SetSiblingIndex(current < target ? target - 1 : target);
        LayoutElement layout = section.GetComponent<LayoutElement>();
        if (layout == null) layout = Undo.AddComponent<LayoutElement>(section.gameObject);
        layout.minHeight = layout.preferredHeight = 46f;

        TMP_Text text = Tmp(section, "Label", label);
        Stretch(text.rectTransform);
        text.rectTransform.offsetMin = new Vector2(EdictLabelX, 10f);
        StyleTmp(text, 17f, UISkin.Tan, TextAlignmentOptions.BottomLeft);
        text.fontStyle = FontStyles.UpperCase;
        text.text = label;

        RectTransform line = Child(section, "Line");
        line.anchorMin = new Vector2(0f, 0f);
        line.anchorMax = new Vector2(1f, 0f);
        line.pivot = new Vector2(0.5f, 0f);
        line.offsetMin = new Vector2(EdictLabelX - 2f, 2f);
        line.offsetMax = new Vector2(-(645f - EdictFieldRight - 22f), 4f);
        UISkin.SetSliced(Img(line), skin.fillWhite, EdictLineColor, 8f);
        Img(line).raycastTarget = false;
    }

    private static void EdictRowHeight(RectTransform row, float height = EdictRowH)
    {
        LayoutElement layout = row.GetComponent<LayoutElement>();
        if (layout == null) return;
        layout.minHeight = layout.preferredHeight = height;
    }

    /// <summary>Nhãn cột trái (NẾU / VÀ / THÌ): chữ in hoa căn trái.</summary>
    private static void EdictLabel(TMP_Text text, float left, float right)
    {
        if (text == null) return;
        Stretch(text.rectTransform);
        text.rectTransform.offsetMin = new Vector2(left, 0f);
        text.rectTransform.offsetMax = new Vector2(-right, 0f);
        StyleTmp(text, 16f, UISkin.Cream, TextAlignmentOptions.Left);
        text.fontStyle = FontStyles.UpperCase;
    }

    private static void EdictDropdown(TMP_Dropdown dropdown, float x, float width)
    {
        if (dropdown == null) return;
        StyleDropdown(dropdown, x, width);
        ((RectTransform)dropdown.transform).sizeDelta = new Vector2(width, 44f);
        if (dropdown.captionText != null)
            dropdown.captionText.fontSize = 16f;
    }

    /// <summary>Cột chữ trong thẻ sắc lệnh (nhãn NẾU/THÌ hoặc nội dung), kéo dài theo chiều cao thẻ.</summary>
    private static void EdictCardColumn(TMP_Text text, float x, float width, bool labels)
    {
        if (text == null) return;
        RectTransform rt = text.rectTransform;
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.offsetMin = new Vector2(x, 44f);
        rt.offsetMax = new Vector2(x + width, -50f);
        StyleTmp(text, labels ? 14f : 15f, labels ? UISkin.Tan : UISkin.Cream, TextAlignmentOptions.TopLeft);
        text.fontStyle = labels ? FontStyles.UpperCase : FontStyles.Normal;
        text.lineSpacing = 12f;
        text.richText = true;   // dòng "Hiểu là" dùng <size>/<i>
        text.textWrappingMode = labels ? TextWrappingModes.NoWrap : TextWrappingModes.Normal;
    }

    /// <summary>Vùng nội dung: hộp tối viền vàng, Header trong suốt với tiêu đề kem ở giữa.</summary>
    private static void SectionBox(RectTransform section, string title)
    {
        GoldBox(section);
        RectTransform header = R(section, "Header");
        if (header == null) return;
        Img(header).color = Color.clear;
        TMP_Text text = T(header, "Txt_Title");
        if (text == null) return;
        StretchTop(text.rectTransform, 18f, 34f, 10f);
        StyleTmp(text, 18f, UISkin.Cream, TextAlignmentOptions.Center, true);
        text.text = title;
    }

    /// <summary>Chip trong bảng luật: vàng đậm (đang chọn / nhãn) hoặc tối viền vàng.</summary>
    private static void Chip(RectTransform chip, bool filled, string label)
    {
        if (chip == null) return;
        UISkin.SetSliced(Img(chip), filled ? skin.fillGold : skin.boxGold, Color.white);
        Button button = chip.GetComponent<Button>();
        if (button != null)
        {
            UISkin.SetButtonTint(button);
            ColorBlock colors = button.colors;
            colors.disabledColor = Color.white; // chip "Nếu" bị khoá nhưng vẫn phải sáng
            button.colors = colors;
        }
        TMP_Text text = T(chip, "Label");
        if (text == null) return;
        Stretch(text.rectTransform);
        StyleTmp(text, 16f, UISkin.Cream, TextAlignmentOptions.Center, true);
        text.text = label;
    }

    private static void PlaceLeftEdge(RectTransform rt, float x, float width, float height)
    {
        Place(rt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(x, 0f), new Vector2(width, height));
    }

    private static void StyleDropdown(TMP_Dropdown dropdown, float x, float width)
    {
        if (dropdown == null) return;
        RectTransform rt = (RectTransform)dropdown.transform;
        PlaceLeftEdge(rt, x, width, 50f);
        GoldBox(rt);
        UISkin.SetButtonTint(dropdown);

        if (dropdown.captionText != null)
            StyleTmp(dropdown.captionText, 14f, UISkin.Cream, TextAlignmentOptions.Left);

        RectTransform arrow = R(rt, "Arrow");
        if (arrow != null)
        {
            Place(arrow, new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-26f, 0f), new Vector2(18f, 18f));
            UISkin.SetIcon(Img(arrow), skin.chevronDown);
        }

        RectTransform template = dropdown.template;
        if (template == null) return;
        GoldBox(template);
        Transform viewport = template.Find("Viewport");
        if (viewport != null && viewport.GetComponent<Image>() != null)
            viewport.GetComponent<Image>().color = Color.white;

        Transform item = template.Find("Viewport/Content/Item");
        if (item != null)
        {
            Toggle toggle = item.GetComponent<Toggle>();
            if (toggle != null)
            {
                ColorBlock colors = toggle.colors;
                colors.normalColor = new Color(1f, 1f, 1f, 0f);
                colors.highlightedColor = new Color32(0x43, 0x8C, 0x50, 0x40);
                colors.pressedColor = new Color32(0x43, 0x8C, 0x50, 0x80);
                colors.selectedColor = new Color32(0x43, 0x8C, 0x50, 0x26);
                toggle.colors = colors;
            }
            Image checkmark = item.Find("Item Checkmark")?.GetComponent<Image>();
            if (checkmark != null)
                checkmark.color = UISkin.GoldBright;
        }
        if (dropdown.itemText != null)
            StyleTmp(dropdown.itemText, 14f, UISkin.Cream, TextAlignmentOptions.Left);

        Scrollbar scrollbar = template.GetComponentInChildren<Scrollbar>(true);
        if (scrollbar != null)
        {
            Image bar = scrollbar.GetComponent<Image>();
            if (bar != null) bar.color = new Color(0f, 0f, 0f, 0.3f);
            if (scrollbar.handleRect != null)
                UISkin.SetSliced(scrollbar.handleRect.GetComponent<Image>(), skin.fillWhite, UISkin.Gold, 3f);
        }
    }

    private static void StyleInput(TMP_InputField input, float x, float width)
    {
        if (input == null) return;
        RectTransform rt = (RectTransform)input.transform;
        PlaceLeftEdge(rt, x, width, 50f);
        GoldBox(rt);
        UISkin.SetButtonTint(input);
        input.caretColor = UISkin.Cream;
        input.selectionColor = new Color32(0x43, 0x8C, 0x50, 0x66);
        if (input.textComponent != null)
            StyleTmp(input.textComponent, 15f, UISkin.Cream, TextAlignmentOptions.Center);
        if (input.placeholder is TMP_Text placeholder)
            StyleTmp(placeholder, 15f, UISkin.Muted, TextAlignmentOptions.Center);
    }

    // ==========================================
    // TẠM DỪNG (Pause_Mockup.png 587x723)
    // ==========================================
    private static void StylePauseMenu(Transform hud)
    {
        RectTransform overlay = R(hud, "PauseMenu/Overlay");
        if (overlay == null) return;
        overlay.GetComponent<Image>().color = UISkin.Overlay;

        RectTransform window = R(overlay, "Window");
        const float width = 575f;
        const float height = 660f;
        Place(window, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(width, height));
        PopupHeader(window, "TẠM DỪNG", 30f, 22f, 64f);
        RectTransform pauseHeader = R(window, "Header");
        TMP_Text pauseTitle = T(pauseHeader, "Txt_Title");
        if (pauseHeader != null && pauseTitle != null)
            UIWidgets.HeaderBar(pauseHeader, pauseTitle, 22f + 15f + 7f, width, 62f, 6f, UISkinSetup.S("V2/Icons/pause.png"));
        Ornament(window, "Ornament_Top", 91f, 0f, 170f);

        // Mockup_Pause: nút 372x62, icon một màu | vạch | chữ; thứ tự Chơi tiếp, Tải, Lưu, Cài đặt, Trang chủ, Thoát
        string[] buttons = { "Btn_Resume", "Btn_Load", "Btn_Save", "Btn_Settings", "Btn_MainMenu", "Btn_Exit" };
        string[] labels = { "Chơi tiếp", "Tải trò chơi", "Lưu trò chơi", "Cài đặt", "Trang chủ", "Thoát trò chơi" };
        string[] icons = { "Generated/V2/Play_Icon.png", "V2/Icons/box.png", "V2/Icons/Frame_644.png", "V2/Icons/gear.png", "V2/Icons/Icon-1.png", "V2/Icons/12123.png" };
        for (int i = 0; i < buttons.Length; i++)
        {
            RectTransform btn = R(window, buttons[i]);
            if (btn == null) continue;
            PlaceTopLeft(btn, (width - 372f) * 0.5f, 106f + i * 80f, 372f, 62f);
            OrnateButton(btn, labels[i], 22f);
            bool first = i == 0, last = i == buttons.Length - 1;
            bool accent = first || last;
            if (accent)
            {
                UISkin.SetSliced(Img(btn), first ? skin.ornateButtonSelected : skin.dangerButton, Color.white);
                TMP_Text label = T(btn, "Label");
                if (label != null) label.color = UISkin.OnAccent;
            }
            MenuIcon(btn, UISkinSetup.S(icons[i]));
            Image icon = Img(R(btn, "Icon"));
            if (icon != null)
            {
                icon.color = accent ? UISkin.OnAccent : UISkin.Cream;   // icon một màu như mockup
                ((RectTransform)icon.transform).anchoredPosition = new Vector2(60f, 2f);
                ((RectTransform)icon.transform).sizeDelta = new Vector2(30f, 30f);
            }

            // Vạch ngăn giữa icon và chữ
            RectTransform divider = Child(btn, "Divider");
            Place(divider, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(106f, 2f), new Vector2(2f, 30f));
            Image dividerImg = divider.GetComponent<Image>();
            if (dividerImg == null)
                dividerImg = divider.gameObject.AddComponent<Image>();
            dividerImg.sprite = null;
            dividerImg.color = accent ? new Color(1f, 1f, 1f, 0.6f) : new Color(0.24f, 0.14f, 0.11f, 0.45f);
            dividerImg.raycastTarget = false;

            TMP_Text text = T(btn, "Label");
            if (text != null)
            {
                text.rectTransform.offsetMin = new Vector2(110f, 0f);   // chữ căn giữa phần bên phải vạch
                text.rectTransform.offsetMax = new Vector2(-16f, 0f);
            }
        }

        TMP_Text status = T(window, "Txt_Status");
        if (status != null)
        {
            PlaceTopLeft(status.rectTransform, 60f, 590f, width - 120f, 26f);
            StyleTmp(status, 15f, UISkin.Tan, TextAlignmentOptions.Center);
        }

        Ornament(window, "Ornament_Bottom", 662f, 0f, 170f);

        PauseMenuController menu = hud.GetComponentInChildren<PauseMenuController>(true);
        if (menu != null)
        {
            SetColor(menu, "infoColor", UISkin.Tan);
            SetColor(menu, "successColor", UISkin.Positive);
            SetColor(menu, "errorColor", UISkin.Negative);
        }
    }

    // ==========================================
    // KHỐI POPUP DÙNG CHUNG
    // ==========================================

    /// <summary>
    /// Khung popup chuẩn mockup: nền BackPopup, Header trong suốt, tiêu đề vàng sáng ở giữa
    /// (cách mép trên titleTop), nút X vàng góc phải. Window phải có con Header/Txt_Title, Header/Btn_Close.
    /// </summary>
    private static void PopupHeader(RectTransform window, string title, float titleSize, float titleTop, float headerHeight)
    {
        UISkin.SetSliced(Img(window), skin.popupFrame, Color.white, 2f);

        RectTransform header = R(window, "Header");
        if (header == null) return;
        StretchTop(header, 0f, headerHeight);
        header.GetComponent<Image>().color = Color.clear;

        TMP_Text txt = T(header, "Txt_Title");
        float centerY = titleTop + titleSize * 0.5f + 7f;
        if (txt != null)
        {
            StretchTop(txt.rectTransform, titleTop, titleSize + 14f, 120f);
            StyleTmp(txt, titleSize, UISkin.GoldBright, TextAlignmentOptions.Center, true);
            if (!string.IsNullOrEmpty(title))
                txt.text = title;
            // V2: dải tiêu đề xanh (chữ trắng căn trái) thay cho chữ vàng giữa + gạch trang trí
            UIWidgets.HeaderBar(header, txt, centerY, window.rect.width);
            RegisterNew(header, "Header_Band");
            RegisterNew(header, "Header_Ribbon");
        }

        RectTransform close = R(header, "Btn_Close");
        if (close != null)
        {
            Place(close, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(-40f, -centerY), new Vector2(36f, 36f));
            UISkin.SetIcon(Img(close), skin.closeIcon);
            Hide(close, "Label");
            UISkin.SetButtonTint(close.GetComponent<Button>());
            close.SetAsLastSibling();
        }
    }

    /// <summary>Ghi Undo cho object UIWidgets vừa tạo (để scene được lưu đúng, Ctrl+Z được).</summary>
    private static void RegisterNew(Transform parent, string name)
    {
        Transform t = parent.Find(name);
        if (t != null)
            EditorUtility.SetDirty(t.gameObject);
    }

    /// <summary>
    /// Gạch trang trí "———◇ [gap] ◇———" căn giữa tại toạ độ y (tính từ mép trên cha).
    /// gap = 0 thì chỉ có một hình thoi ở giữa.
    /// </summary>
    private static void Ornament(RectTransform parent, string name, float centerY, float gap, float lineLength)
    {
        RectTransform root = Child(parent, name);
        Place(root, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -centerY), new Vector2(gap + 2f * (lineLength + 14f), 12f));
        root.gameObject.SetActive(skin.headerRibbon == null);   // mockup V2 không còn gạch + hình thoi

        float half = gap * 0.5f;
        bool single = gap <= 0f;

        RectTransform leftLine = Child(root, "Line_L");
        Place(leftLine, new Vector2(0.5f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-half - (single ? 8f : 14f), 0f), new Vector2(lineLength, 3f));
        SetDecor(leftLine, skin.titleLine);

        RectTransform rightLine = Child(root, "Line_R");
        Place(rightLine, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f), new Vector2(half + (single ? 8f : 14f), 0f), new Vector2(lineLength, 3f));
        SetDecor(rightLine, skin.titleLineRight);

        RectTransform leftGem = Child(root, "Gem_L");
        Place(leftGem, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(single ? 0f : -half - 6f, 0f), new Vector2(9f, 9f));
        SetDecor(leftGem, skin.rhombus);

        RectTransform rightGem = Child(root, "Gem_R");
        rightGem.gameObject.SetActive(!single);
        Place(rightGem, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(half + 6f, 0f), new Vector2(9f, 9f));
        SetDecor(rightGem, skin.rhombus);
    }

    private static void SetDecor(RectTransform rt, Sprite sprite)
    {
        Image image = Img(rt);
        image.sprite = sprite;
        image.type = Image.Type.Simple;
        image.preserveAspect = false;
        image.color = Color.white;
        image.raycastTarget = false;
    }

    /// <summary>Nút vát hai đầu (Frame_1) + nhãn đậm màu kem.</summary>
    private static void OrnateButton(RectTransform btn, string label, float fontSize)
    {
        UISkin.SetSliced(Img(btn), skin.ornateButton, Color.white);
        Button button = btn.GetComponent<Button>();
        UISkin.SetButtonTint(button);
        if (button != null)
        {
            SpriteState state = button.spriteState;
            // V2: rê chuột = viền xanh nhạt (chữ nâu vẫn đọc được), nhấn = xanh đậm
            state.highlightedSprite = skin.boxGoldBright;
            state.pressedSprite = skin.boxGoldBright;
            state.disabledSprite = skin.ornateButtonDisabled;
            button.spriteState = state;
            button.transition = Selectable.Transition.SpriteSwap;
        }

        TMP_Text text = T(btn, "Label");
        if (text == null) return;
        Stretch(text.rectTransform);
        StyleTmp(text, fontSize, UISkin.Cream, TextAlignmentOptions.Center, true);
        text.fontStyle = FontStyles.Bold;
        if (!string.IsNullOrEmpty(label))
            text.text = label;
    }

    /// <summary>Hộp nền tối viền vàng mảnh (vùng nội dung trong popup).</summary>
    private static void GoldBox(RectTransform rt, bool bright = false)
    {
        UISkin.SetSliced(Img(rt), bright ? skin.boxGoldBright : skin.boxGold, Color.white);
    }

    /// <summary>Nút chữ dạng hộp viền vàng (Kích hoạt, Nghiên cứu, Lưu game...).</summary>
    private static void BoxButton(RectTransform btn, float fontSize, string label = null)
    {
        GoldBox(btn);
        UISkin.SetButtonTint(btn.GetComponent<Button>());
        TMP_Text text = T(btn, "Label");
        if (text == null) return;
        Stretch(text.rectTransform);
        StyleTmp(text, fontSize, UISkin.Cream, TextAlignmentOptions.Center, true);
        if (!string.IsNullOrEmpty(label))
            text.text = label;
    }
}
