using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Áp skin mockup (Assets/UI) lên UI đã có trong scene — sửa tại chỗ, không xoá/tạo lại
/// nên giữ nguyên các tham chiếu và listener đã gắn. Chạy lại nhiều lần vẫn an toàn.
/// Toạ độ lấy theo mockup 1920x1080.
/// </summary>
public static partial class UISkinApplier
{
    private const string GameplayScenePath = "Assets/Scenes/GamePlayScene.unity";

    // Viền khung vát góc (BackPopup) thu nhỏ cho HUD: 50px gốc / 4 = góc ~12px.
    private const float HudFramePpu = 4f;

    private static UISkin skin;

    [MenuItem("Tools/LordSimulation/UI Skin/Apply All")]
    public static void ApplyAll()
    {
        ApplyHomeScene();
        ApplyLoadingScene();
        ApplyGameplayHUD();
        ApplyGameplayPopups();
    }

    // ==========================================
    // GAMEPLAY HUD (GamePlay_Mockup.png)
    // ==========================================
    [MenuItem("Tools/LordSimulation/UI Skin/Apply Gameplay HUD")]
    public static void ApplyGameplayHUD()
    {
        if (!Begin(GameplayScenePath, out Scene scene))
            return;

        Transform hud = FindRoot(scene, "GameplayHUD");
        if (hud == null)
        {
            Debug.LogError("[UISkin] Không thấy GameplayHUD trong GamePlayScene.");
            return;
        }

        StyleHudV2(hud);   // UISkinApplier.Hud.cs

        HUDButtonBinder binder = hud.GetComponent<HUDButtonBinder>();
        if (binder == null)
            binder = Undo.AddComponent<HUDButtonBinder>(hud.gameObject);
        SetRef(binder, "btnGate", HudButton(hud, "Btn_Cống"));
        SetRef(binder, "btnNotices", HudButton(hud, "Btn_Thông báo"));
        SetRef(binder, "btnMap", HudButton(hud, "Btn_Bản đồ"));
        SetRef(binder, "btnStorage", HudButton(hud, "Btn_Kho"));
        SetRef(binder, "btnTax", HudButton(hud, "Btn_Thuế"));
        SetRef(binder, "btnEdicts", HudButton(hud, "Btn_Luật"));
        SetRef(binder, "btnResearch", HudButton(hud, "Btn_Nghiên cứu"));
        SetRef(binder, "btnPause", HudButton(hud, "Btn_Cài đặt"));
        SetRef(binder, "btnLetter", HudButton(hud, "Btn_Thư"));

        End(scene);
    }

    /// <summary>Nút HUD theo tên, tìm cả trong khung con (vd. TopRightPanel/Btn_Thư).</summary>
    private static Button HudButton(Transform hud, string name)
    {
        foreach (Transform t in hud.GetComponentsInChildren<Transform>(true))
        {
            if (t.name == name)
                return t.GetComponent<Button>();
        }
        return null;
    }

    // Thứ tự theo HUD 18/12/2026; tên cũ (Res_Iron, Row_Reputation) giữ để scene cũ vẫn áp được. Mỗi ô gắn HUDStatItem.
    private static readonly string[] ResourceItems = { "Res_Food", "Res_Wood", "Res_Coal", "Res_Gold", "Res_Herb", "Res_Medicine", "Res_Iron" };
    private static readonly string[] StatusRows = { "Row_Population", "Row_Infection", "Row_Fame", "Row_Riot", "Row_Happiness", "Row_Reputation" };

    // Bỏ nhóm "Xây dựng" (gộp mọi công trình) và "Trang trí" - chỉ giữ nhóm theo loại
    private static readonly string[] BuildButtons = { "Nhà ở", "Sản xuất", "Nông nghiệp", "Hạ tầng", "Phá dỡ" };
    private static readonly string[] RemovedBuildButtons = { "Xây dựng", "Trang trí" };   // Trang trí chỉ có Xe goòng, nay gộp vào Mỏ

    // ==========================================
    // KHỐI DÙNG CHUNG
    // ==========================================

    /// <summary>Nút vuông HUD: nền tối viền vàng + icon giữa.</summary>
    private static void SquareButton(RectTransform btn, Sprite icon, float iconWidth, float iconHeight)
    {
        UISkin.SetSliced(btn.GetComponent<Image>(), skin.squareButton, Color.white);
        UISkin.SetButtonTint(btn.GetComponent<Button>());

        RectTransform iconRt = Child(btn, "Icon");
        Place(iconRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(iconWidth, iconHeight));
        UISkin.SetIcon(Img(iconRt), icon);
        Img(iconRt).raycastTarget = false;
    }

    private static void Label(Transform parent, string name, float size, Color color)
    {
        TMP_Text text = T(parent, name);
        if (text != null)
            StyleTmp(text, size, color, TextAlignmentOptions.Center);
    }

    private static void StyleTmp(TMP_Text text, float size, Color color, TextAlignmentOptions align, bool title = false)
    {
        if (text == null) return;
        Undo.RecordObject(text, "Apply UI Skin");
        text.fontSize = size;
        text.alignment = align;
        text.fontStyle = FontStyles.Normal;
        UISkin.StyleText(text, color, title);
        EditorUtility.SetDirty(text);
    }

    // ==========================================
    // HELPER
    // ==========================================

    private static bool Begin(string scenePath, out Scene scene)
    {
        skin = UISkinSetup.LoadSkin();
        scene = SceneManager.GetSceneByPath(scenePath);
        if (!scene.IsValid() || !scene.isLoaded)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return false;
            scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        }
        return scene.IsValid();
    }

    private static void End(Scene scene)
    {
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[UISkin] Đã áp skin cho " + scene.name);
    }

    private static Transform FindRoot(Scene scene, string name)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
            if (root.name == name)
                return root.transform;
        return null;
    }

    private static RectTransform R(Transform parent, string path)
    {
        return parent != null ? parent.Find(path) as RectTransform : null;
    }

    private static TMP_Text T(Transform parent, string path)
    {
        Transform t = parent != null ? parent.Find(path) : null;
        return t != null ? t.GetComponent<TMP_Text>() : null;
    }

    /// <summary>Lấy con theo tên, chưa có thì tạo (RectTransform, layer UI).</summary>
    private static RectTransform Child(Transform parent, string name)
    {
        Transform existing = parent.Find(name);
        if (existing != null)
            return (RectTransform)existing;

        GameObject go = new GameObject(name, typeof(RectTransform));
        go.layer = LayerMask.NameToLayer("UI");
        go.transform.SetParent(parent, false);
        Undo.RegisterCreatedObjectUndo(go, "Apply UI Skin");
        return (RectTransform)go.transform;
    }

    /// <summary>Lấy TMP con theo tên, chưa có thì tạo.</summary>
    private static TMP_Text Tmp(Transform parent, string name, string defaultText)
    {
        TMP_Text existing = T(parent, name);
        if (existing != null)
            return existing;
        RectTransform rt = Child(parent, name);
        TextMeshProUGUI tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
        tmp.text = defaultText;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static Image Img(RectTransform rt)
    {
        Image image = rt.GetComponent<Image>();
        return image != null ? image : rt.gameObject.AddComponent<Image>();
    }

    private static void Hide(Transform parent, string path) => SetActive(parent, path, false);

    private static void SetActive(Transform parent, string path, bool active)
    {
        Transform t = parent != null ? parent.Find(path) : null;
        if (t != null && t.gameObject.activeSelf != active)
        {
            Undo.RecordObject(t.gameObject, "Apply UI Skin");
            t.gameObject.SetActive(active);
        }
    }

    private static void Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
    {
        if (rt == null) return;
        Undo.RecordObject(rt, "Apply UI Skin");
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
    }

    /// <summary>Đặt theo toạ độ mockup: (x, y) là góc trái trên, tính từ góc trái trên của cha.</summary>
    private static void PlaceTopLeft(RectTransform rt, float x, float y, float width, float height)
    {
        Place(rt, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, -y), new Vector2(width, height));
    }

    /// <summary>Kéo ngang theo cha, dính mép trên, cách mép trên `top`, cao `height`.</summary>
    private static void StretchTop(RectTransform rt, float top, float height, float sideInset = 0f)
    {
        if (rt == null) return;
        Undo.RecordObject(rt, "Apply UI Skin");
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.offsetMin = new Vector2(sideInset, -top - height);
        rt.offsetMax = new Vector2(-sideInset, -top);
    }

    private static void StretchBottom(RectTransform rt, float bottom, float height, float sideInset = 0f)
    {
        if (rt == null) return;
        Undo.RecordObject(rt, "Apply UI Skin");
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.offsetMin = new Vector2(sideInset, bottom);
        rt.offsetMax = new Vector2(-sideInset, bottom + height);
    }

    private static void Stretch(RectTransform rt, float inset = 0f)
    {
        Undo.RecordObject(rt, "Apply UI Skin");
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(inset, inset);
        rt.offsetMax = new Vector2(-inset, -inset);
    }

    private static void SetRef(Object target, string field, Object value)
    {
        SerializedObject so = new SerializedObject(target);
        SerializedProperty property = so.FindProperty(field);
        if (property == null)
        {
            Debug.LogWarning($"[UISkin] {target.GetType().Name} không có field {field}");
            return;
        }
        property.objectReferenceValue = value;
        so.ApplyModifiedProperties();
    }

    private static void SetColor(Object target, string field, Color value)
    {
        SerializedObject so = new SerializedObject(target);
        SerializedProperty property = so.FindProperty(field);
        if (property == null) return;
        property.colorValue = value;
        so.ApplyModifiedProperties();
    }
}
