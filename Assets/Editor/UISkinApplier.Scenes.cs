using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Skin cho HomeScene (V2/Mockup/Mockup_MainMenu) và LoadingScene (V2/Mockup/Mockup_Loading).</summary>
public static partial class UISkinApplier
{
    private const string HomeScenePath = "Assets/Scenes/HomeScene.unity";
    private const string LoadingScenePath = "Assets/Scenes/LoadingScene.unity";

    // ==========================================
    // HOME — menu dọc bên trái
    // ==========================================
    [MenuItem("Tools/LordSimulation/UI Skin/Apply Home Scene")]
    public static void ApplyHomeScene()
    {
        if (!Begin(HomeScenePath, out Scene scene))
            return;

        Transform canvas = FindRoot(scene, "HomeMenu");
        if (canvas == null)
        {
            Debug.LogError("[UISkin] Không thấy HomeMenu trong HomeScene.");
            return;
        }

        FullScreenBackground(R(canvas, "Background"), skin.menuBackground);
        Img(R(canvas, "Background")).color = new Color(0.88f, 0.88f, 0.88f, 1f);   // mockup menu tối hơn màn Loading
        SetActive(canvas, "Txt_Title", false);   // tên trò chơi đã có trong ảnh nền

        // Mockup V2: không còn bảng menu, cột nút đặt giữa màn hình dưới tên trò chơi
        RectTransform panel = R(canvas, "Panel");
        PlaceTopLeft(panel, 0f, 0f, 1920f, 1080f);
        Image panelImage = Img(panel);
        panelImage.sprite = null;
        panelImage.color = new Color(0f, 0f, 0f, 0f);
        panelImage.raycastTarget = false;

        HomeController home = Object.FindFirstObjectByType<HomeController>();
        RectTransform btnNew = R(panel, "Btn_NewGame");
        RectTransform btnContinue = R(panel, "Btn_Continue");
        RectTransform btnQuit = R(panel, "Btn_Quit");
        RectTransform btnLoad = CloneButton(btnNew, "Btn_Load");
        RectTransform btnSettings = CloneButton(btnNew, "Btn_Settings");

        (RectTransform btn, string label, Sprite icon, Sprite bg, bool accent)[] order =
        {
            (btnContinue, "Tiếp tục", UISkinSetup.S("V2/Icons/flag.png"), skin.ornateButtonSelected, true),
            (btnNew, "Ván mới", UISkinSetup.S("V2/Icons/Icon-1.png"), skin.ornateButton, false),
            (btnLoad, "Tải bản lưu", UISkinSetup.S("V2/Icons/box.png"), skin.ornateButton, false),
            (btnSettings, "Cài đặt", UISkinSetup.S("V2/Icons/gear.png"), skin.ornateButton, false),
            (btnQuit, "Thoát", UISkinSetup.S("V2/Icons/x.png"), skin.dangerButton, true)
        };
        for (int i = 0; i < order.Length; i++)
        {
            if (order[i].btn == null) continue;
            PlaceTopLeft(order[i].btn, 762f, 390f + i * 91f, 398f, 66f);
            order[i].btn.SetSiblingIndex(i);
            OrnateButton(order[i].btn, order[i].label, 24f);
            UISkin.SetSliced(Img(order[i].btn), order[i].bg, Color.white);
            TMP_Text label = T(order[i].btn, "Label");
            if (label != null)
                label.color = order[i].accent ? UISkin.OnAccent : UISkin.Cream;
            MenuIcon(order[i].btn, order[i].icon);
        }

        // HomeScene sửa tay có thể không còn Btn_NewGame -> không nhân bản được nút Tải / Cài đặt
        if (home != null && btnLoad != null && btnSettings != null)
        {
            SetRef(home, "btnLoad", btnLoad.GetComponent<Button>());
            SetRef(home, "btnSettings", btnSettings.GetComponent<Button>());
        }
        else if (btnNew == null)
            Debug.LogWarning("[UISkin] HomeScene không có Panel/Btn_NewGame - bỏ qua phần nút menu.");

        End(scene);
    }

    /// <summary>Icon nhỏ bên trái nút menu (mockup V2).</summary>
    internal static void MenuIcon(RectTransform btn, Sprite icon)
    {
        Transform existing = btn.Find("Icon");
        GameObject go = existing != null ? existing.gameObject : new GameObject("Icon", typeof(RectTransform), typeof(Image));
        if (existing == null)
        {
            go.transform.SetParent(btn, false);
            Undo.RegisterCreatedObjectUndo(go, "Apply UI Skin");
        }
        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(44f, 2f);
        rt.sizeDelta = new Vector2(34f, 34f);
        Image image = go.GetComponent<Image>();
        UISkin.SetIcon(image, icon);
        image.raycastTarget = false;
    }

    private static RectTransform CloneButton(RectTransform source, string name)
    {
        if (source == null) return null;
        Transform existing = source.parent.Find(name);
        if (existing != null)
            return (RectTransform)existing;

        GameObject clone = Object.Instantiate(source.gameObject, source.parent);
        clone.name = name;
        Undo.RegisterCreatedObjectUndo(clone, "Apply UI Skin");
        Button button = clone.GetComponent<Button>();
        if (button != null)
            button.onClick = new Button.ButtonClickedEvent();
        return (RectTransform)clone.transform;
    }

    private static void FullScreenBackground(RectTransform bg, Sprite sprite)
    {
        if (bg == null) return;
        Stretch(bg);
        Image image = Img(bg);
        image.sprite = sprite;
        image.type = Image.Type.Simple;
        image.preserveAspect = false;
        image.color = Color.white;
    }

    // ==========================================
    // LOADING — logo giữa + thanh tiến trình
    // ==========================================
    [MenuItem("Tools/LordSimulation/UI Skin/Apply Loading Scene")]
    public static void ApplyLoadingScene()
    {
        if (!Begin(LoadingScenePath, out Scene scene))
            return;

        Transform canvas = FindRoot(scene, "LoadingScreen");
        if (canvas == null)
        {
            Debug.LogError("[UISkin] Không thấy LoadingScreen trong LoadingScene.");
            return;
        }

        FullScreenBackground(R(canvas, "Background"), skin.menuBackground);
        SetActive(canvas, "Txt_Title", false);
        SetActive(canvas, "Logo", false);              // tên trò chơi đã có trong ảnh nền V2
        SetActive(canvas, "Ornament_Status", false);

        TMP_Text status = T(canvas, "Txt_Loading");
        Place(status.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -240f), new Vector2(500f, 40f));
        StyleTmp(status, 22f, UISkin.OnAccent, TextAlignmentOptions.Center, true);
        status.textWrappingMode = TextWrappingModes.NoWrap;
        status.fontStyle = FontStyles.Bold;
        status.text = "Đang khởi động...";

        RectTransform bar = Child(canvas, "ProgressBar");
        Place(bar, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -308f), new Vector2(896f, 40f));
        UISkin.SetSliced(Img(bar), skin.progressTrack, Color.white);
        Img(bar).raycastTarget = false;

        RectTransform fillRt = Child(bar, "Fill");
        Place(fillRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), new Vector2(876f, 22f));
        Image fill = Img(fillRt);
        fill.sprite = skin.progressFill;
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillOrigin = 0;
        fill.fillAmount = 0.68f;
        fill.color = Color.white;
        fill.raycastTarget = false;

        TMP_Text percent = Tmp(canvas, "Txt_Percent", "68%");
        Place(percent.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -368f), new Vector2(200f, 34f));
        StyleTmp(percent, 22f, UISkin.OnAccent, TextAlignmentOptions.Center, true);
        percent.fontStyle = FontStyles.Bold;

        LoadingScreenView view = canvas.GetComponent<LoadingScreenView>();
        if (view == null)
            view = Undo.AddComponent<LoadingScreenView>(canvas.gameObject);
        SetRef(view, "fill", fill);
        SetRef(view, "txtPercent", percent);
        SetRef(view, "txtStatus", status);

        End(scene);
    }
}
