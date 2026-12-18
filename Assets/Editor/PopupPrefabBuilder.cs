using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Dựng popup prefab (Assets/Prefabs/UI/Popups/&lt;Tên lớp&gt;.prefab) cho PopupManager.
/// Mỗi prefab: gốc = Canvas riêng + CanvasScaler 1920x1080 + GraphicRaycaster + script kế thừa BasePopup;
/// con "Root" (UIPopupAnim) là phần hiện / ẩn. Hình lấy từ UISkin (sprite có sẵn trong Assets/UI), gán thẳng vào Image.
///   1. Build Code Popup Prefabs  - các popup trước đây vẽ bằng code lúc chạy (PopupPrefabBuilder.Code.cs)
///   2. Extract Scene Popups      - tách Tạm dừng / Kết thúc ván / Sắc lệnh / Nghiên cứu khỏi GameplayHUD (PopupPrefabBuilder.Scene.cs)
///   Build All                    - cả hai + đăng ký Addressables (group "UI", address "Popup/<tên>")
/// Chạy lại an toàn: ghi đè prefab cũ (giữ GUID nên address Addressables không đổi). Sau khi tách, chỉnh popup
/// trong scene thì sửa thẳng trên prefab.
/// </summary>
public static partial class PopupPrefabBuilder
{
    public const string Folder = "Assets/Prefabs/UI/Popups";

    // Listener tạm khi dựng: listener không cố định không được lưu vào prefab, script popup tự gắn lại trong Awake
    private static readonly UnityAction Noop = () => { };

    // Tầng vẽ (Canvas.sortingOrder gốc): HUD = 10, Fader = 1000
    public const int OrderHint = 15;
    public const int OrderInfo = 20;
    public const int OrderCard = 30;
    public const int OrderWindow = 100;
    public const int OrderGameOver = 150;
    public const int OrderGate = 200;
    public const int OrderTutorial = 250;   // lớp phủ tutorial: trên Cổng, dưới hộp thoại xác nhận
    public const int OrderDialog = 500;

    [MenuItem("Tools/LordSimulation/Popups/Build All")]
    public static void BuildAll()
    {
        BuildCodePopups();
        ExtractScenePopups();
        AddressablesSetup.SetupPopupGroup();
        Debug.Log("[Popups] Xong: prefab ở " + Folder + ", đã đăng ký Addressables (group UI).");
    }

    [MenuItem("Tools/LordSimulation/Popups/3. Register Addressables")]
    public static void RegisterAddressables() => AddressablesSetup.SetupPopupGroup();

    // ==========================================
    // KHUNG CHUNG
    // ==========================================

    private static string PathOf(string name) => $"{Folder}/{name}.prefab";

    private static void EnsureFolder()
    {
        if (AssetDatabase.IsValidFolder(Folder))
            return;
        string parent = "Assets";
        foreach (string part in Folder.Substring("Assets/".Length).Split('/'))
        {
            string next = parent + "/" + part;
            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(parent, part);
            parent = next;
        }
    }

    /// <summary>Gốc prefab: Canvas overlay + scaler như GameplayHUD + script popup.</summary>
    private static T NewPopup<T>(int sortingOrder) where T : BasePopup
    {
        GameObject go = new GameObject(typeof(T).Name, typeof(RectTransform));
        go.layer = LayerMask.NameToLayer("UI");
        SetupCanvas(go, sortingOrder);
        T popup = go.AddComponent<T>();
        SetInt(popup, "sortingOrder", sortingOrder);
        return popup;
    }

    private static void SetupCanvas(GameObject go, int sortingOrder)
    {
        Canvas canvas = go.GetComponent<Canvas>();
        if (canvas == null)
            canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;

        CanvasScaler scaler = go.GetComponent<CanvasScaler>();
        if (scaler == null)
            scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        if (go.GetComponent<GraphicRaycaster>() == null)
            go.AddComponent<GraphicRaycaster>();
    }

    /// <summary>Lưu prefab (ghi đè giữ GUID) rồi xoá bản tạm.</summary>
    private static void Save(BasePopup popup)
    {
        if (popup == null)
            return;
        GameObject go = popup.gameObject;
        GameObject root = popup.Root;
        if (root != null && root != go)
            root.SetActive(false);   // prefab lưu ở trạng thái đóng

        string path = PathOf(go.name);
        PrefabUtility.SaveAsPrefabAsset(go, path, out bool ok);
        if (!ok)
            Debug.LogError("[Popups] Không lưu được " + path);
        Object.DestroyImmediate(go);
    }

    /// <summary>Chạy hàm dựng trong một scene tạm (không làm bẩn scene đang mở).</summary>
    private static void InTempScene(System.Action build)
    {
        Scene previous = SceneManager.GetActiveScene();
        Scene temp = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        SceneManager.SetActiveScene(temp);
        try
        {
            build();
        }
        finally
        {
            if (previous.IsValid() && previous.isLoaded)
                SceneManager.SetActiveScene(previous);
            EditorSceneManager.CloseScene(temp, true);
        }
    }

    // ==========================================
    // GÁN THAM CHIẾU (SerializedObject - trường private [SerializeField])
    // ==========================================

    private static SerializedProperty Prop(SerializedObject so, string name)
    {
        SerializedProperty p = so.FindProperty(name);
        if (p == null)
            throw new System.ArgumentException($"[Popups] {so.targetObject.GetType().Name} không có trường '{name}'");
        return p;
    }

    public static void SetRef(Object target, string name, Object value)
    {
        var so = new SerializedObject(target);
        Prop(so, name).objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    public static void SetRefs(Object target, string name, Object[] values)
    {
        var so = new SerializedObject(target);
        SerializedProperty p = Prop(so, name);
        p.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++)
            p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    public static void SetInt(Object target, string name, int value)
    {
        var so = new SerializedObject(target);
        Prop(so, name).intValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    public static void SetFloat(Object target, string name, float value)
    {
        var so = new SerializedObject(target);
        Prop(so, name).floatValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetRootWindow(BasePopup popup, GameObject root, RectTransform window)
    {
        SetRef(popup, "root", root);
        SetRef(popup, "window", window);
    }

    // ==========================================
    // SPRITE + NÚT DÙNG CHUNG THEO MOCKUP V2
    // ==========================================

    /// <summary>Sprite trong Assets/UI (vd. "V2/Icons/bell.png"). Thiếu thì cảnh báo và trả null.</summary>
    public static Sprite Ui(string relPath)
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/" + relPath);
        if (sprite == null)
            Debug.LogWarning("[Popups] Không thấy sprite Assets/UI/" + relPath + " (chạy UI Skin/1. Configure Sprite Import?)");
        return sprite;
    }

    // Nút "phiến" 372x64 của mockup: kem (Đóng), xanh (hành động), đỏ (nguy hiểm)
    public static Sprite SlabLight => Ui("V2/Icons/12345.png");
    public static Sprite SlabGreen => Ui("V2/Icons/4241.png");
    public static Sprite SlabRed => Ui("V2/Icons/5235.png");

    /// <summary>
    /// Nút có icon + chữ căn giữa thành một cụm (mockup: "× Đóng", "✓ Tải game"). Nền là sprite phiến
    /// (accent = nền xanh / đỏ, chữ và icon trắng). icon null = chỉ có chữ.
    /// </summary>
    public static Button IconButton(Transform parent, string name, string label, Sprite icon, Sprite background,
        bool accent, float fontSize, out Image iconImage, out TMPro.TextMeshProUGUI labelText)
    {
        RectTransform rt = UIWidgets.Rect(parent, name);
        Image bg = UIWidgets.Image(rt, background, Color.white, true);
        Button button = rt.gameObject.AddComponent<Button>();
        button.targetGraphic = bg;
        UISkin.SetButtonTint(button);

        HorizontalLayoutGroup row = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
        row.childAlignment = TextAnchor.MiddleCenter;
        row.spacing = 12f;
        row.padding = new RectOffset(12, 12, 4, 6);
        row.childControlWidth = row.childControlHeight = true;
        row.childForceExpandWidth = row.childForceExpandHeight = false;

        Color ink = accent ? UISkin.OnAccent : UISkin.Cream;
        iconImage = null;
        if (icon != null)
        {
            RectTransform iconRt = UIWidgets.Rect(rt, "Icon");
            iconImage = iconRt.gameObject.AddComponent<Image>();
            UISkin.SetIcon(iconImage, icon, ink);
            iconImage.raycastTarget = false;
            LayoutElement le = iconRt.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = le.preferredHeight = fontSize + 2f;
        }
        labelText = UIWidgets.Text(rt, "Label", label, fontSize, ink, TMPro.TextAlignmentOptions.Center, true);
        labelText.fontStyle = TMPro.FontStyles.Bold;
        return button;
    }

    /// <summary>Chữ trong VerticalLayoutGroup: xuống dòng, cao theo nội dung.</summary>
    public static TMPro.TextMeshProUGUI FlowText(Transform parent, string name, string text, float size, Color color,
        TMPro.TextAlignmentOptions align, bool title = false)
    {
        TMPro.TextMeshProUGUI t = UIWidgets.Text(parent, name, text, size, color, align, title);
        t.textWrappingMode = TMPro.TextWrappingModes.Normal;
        t.overflowMode = TMPro.TextOverflowModes.Overflow;
        return t;
    }

    /// <summary>Ảnh có kích thước cố định trong layout group.</summary>
    public static Image LayoutIcon(Transform parent, string name, Sprite sprite, float size, Color? tint = null)
    {
        RectTransform rt = UIWidgets.Rect(parent, name);
        Image img = rt.gameObject.AddComponent<Image>();
        UISkin.SetIcon(img, sprite, tint);
        img.raycastTarget = false;
        LayoutElement le = rt.gameObject.AddComponent<LayoutElement>();
        le.preferredWidth = le.preferredHeight = size;
        le.minWidth = le.minHeight = size;
        return img;
    }

    /// <summary>VerticalLayoutGroup chuẩn: con giãn ngang, cao theo nội dung.</summary>
    public static VerticalLayoutGroup Column(RectTransform rt, float spacing, TextAnchor align, bool expandWidth = true)
    {
        VerticalLayoutGroup v = rt.gameObject.AddComponent<VerticalLayoutGroup>();
        v.spacing = spacing;
        v.childAlignment = align;
        v.childControlWidth = v.childControlHeight = true;
        v.childForceExpandWidth = expandWidth;
        v.childForceExpandHeight = false;
        return v;
    }

    private static Button CloseButtonOf(RectTransform frame)
    {
        Transform t = frame.Find("Btn_Close");
        return t != null ? t.GetComponent<Button>() : null;
    }
}
