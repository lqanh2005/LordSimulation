using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Đổi toàn bộ chữ sang kiểu chung (18/12/2026): font Noto Sans SDF (Static, đủ tiếng Việt), preset
/// "NotoSans SDF - Drop Shadow", màu chữ #332111 (UISkin.Cream). Font + preset do NotoSansFontSetup tạo (tự chạy nếu thiếu).
///  - Gán vào UISkin (titleFont / bodyFont / textMaterial) -> chữ dựng lúc chạy và prefab dựng bằng tool tự theo.
///  - Sửa mọi TMP_Text có sẵn trong 3 scene + mọi prefab trong Assets (trừ thư mục TextMesh Pro).
/// Chữ đang màu sáng (trắng trên nút xanh / đỏ, chữ trên ảnh nền) giữ màu, chữ đang dùng preset viền đen
/// chuyển sang "NotoSans SDF - Trang Vien Den", chữ đen viền trắng giữ "NotoSans SDF - Den Vien Trang". Chạy lại an toàn.
/// </summary>
public static class TextStyleConverter
{
    private const string FontPath = NotoSansFontSetup.FontAssetPath;
    private static string ShadowPath => NotoSansFontSetup.PresetPath(NotoSansFontSetup.DropShadowSuffix);
    private static string OutlinePath => NotoSansFontSetup.PresetPath(NotoSansFontSetup.WhiteOutlineBlackSuffix);
    private static string InvertedOutlinePath => NotoSansFontSetup.PresetPath(NotoSansFontSetup.BlackOutlineWhiteSuffix);

    private static readonly string[] Scenes =
    {
        "Assets/Scenes/LoadingScene.unity",
        "Assets/Scenes/HomeScene.unity",
        "Assets/Scenes/GamePlayScene.unity",
    };

    [MenuItem("Tools/LordSimulation/UI Skin/5. Apply Text Style To All (Noto Sans + Drop Shadow)")]
    public static void ApplyAll()
    {
        if (AssetDatabase.LoadAssetAtPath<Material>(ShadowPath) == null || AssetDatabase.LoadAssetAtPath<Material>(InvertedOutlinePath) == null)
            NotoSansFontSetup.CreateAll();
        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        Material shadow = AssetDatabase.LoadAssetAtPath<Material>(ShadowPath);
        Material outline = AssetDatabase.LoadAssetAtPath<Material>(OutlinePath);
        inverted = AssetDatabase.LoadAssetAtPath<Material>(InvertedOutlinePath);
        if (font == null || shadow == null || outline == null || inverted == null)
        {
            Debug.LogError("[TextStyle] Thiếu NotoSans SDF / preset Drop Shadow / viền trong Assets/Fonts - chạy UI Skin/6 trước.");
            return;
        }

        UISkin skin = UISkinSetup.LoadSkin();
        skin.titleFont = font;
        skin.bodyFont = font;
        skin.textMaterial = shadow;
        skin.titleFontOutline = outline;
        skin.bodyFontOutline = outline;
        EditorUtility.SetDirty(skin);
        AssetDatabase.SaveAssets();
        UISkin.ResetCache();

        int changed = 0;

        // ---- Prefab ----
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (path.StartsWith("Assets/TextMesh Pro"))
                continue;
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null || asset.GetComponentInChildren<TMP_Text>(true) == null)
                continue;

            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                int n = Convert(root.GetComponentsInChildren<TMP_Text>(true), font, shadow, outline)
                         + ConvertInputs(root.GetComponentsInChildren<TMP_InputField>(true), font);
                if (n > 0)
                {
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    changed += n;
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // ---- Scene ----
        foreach (string scenePath in Scenes)
        {
            Scene scene = SceneManager.GetSceneByPath(scenePath);
            bool openedHere = !scene.IsValid() || !scene.isLoaded;
            if (openedHere)
                scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);

            var texts = new List<TMP_Text>();
            var inputs = new List<TMP_InputField>();
            foreach (GameObject go in scene.GetRootGameObjects())
            {
                texts.AddRange(go.GetComponentsInChildren<TMP_Text>(true));
                inputs.AddRange(go.GetComponentsInChildren<TMP_InputField>(true));
            }
            int n = Convert(texts, font, shadow, outline) + ConvertInputs(inputs, font);
            changed += n;
            if (n > 0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            if (openedHere)
                EditorSceneManager.CloseScene(scene, true);
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"[TextStyle] Đã đổi {changed} chữ sang NotoSans SDF + Drop Shadow, màu #332111.");
    }

    private static Material inverted;   // chữ đen viền trắng

    /// <summary>Font chung của ô nhập (m_GlobalFontAsset) - chữ con đã đổi ở Convert, đây chỉ để đồng bộ.</summary>
    private static int ConvertInputs(IEnumerable<TMP_InputField> inputs, TMP_FontAsset font)
    {
        int n = 0;
        foreach (TMP_InputField input in inputs)
        {
            if (input == null || input.fontAsset == font)
                continue;
            Undo.RecordObject(input, "Apply Text Style");
            input.fontAsset = font;
            EditorUtility.SetDirty(input);
            n++;
        }
        return n;
    }

    private static int Convert(IEnumerable<TMP_Text> texts, TMP_FontAsset font, Material shadow, Material outline)
    {
        int n = 0;
        foreach (TMP_Text text in texts)
        {
            if (text == null)
                continue;
            Undo.RecordObject(text, "Apply Text Style");

            // Chữ đang có viền (preset viền đen / Outline) giữ kiểu viền, còn lại dùng Drop Shadow
            Material current = text.fontSharedMaterial;
            bool wasInverted = current != null && current.name.Contains("Den Vien Trang");
            bool wasOutlined = wasInverted
                || (current != null && (current.name.Contains("Vien Den") || current.name.Contains("Outline")));

            text.font = font;
            text.fontSharedMaterial = wasInverted ? inverted : wasOutlined ? outline : shadow;

            // Chỉ đổi chữ thường (nâu / xám, ít sắc); giữ chữ sáng (trên nền xanh / đỏ / ảnh) và chữ màu nhấn
            // (đỏ cảnh báo, xanh tích cực, vàng) để không mất nghĩa
            Color c = text.color;
            float luminance = 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
            float saturation = Mathf.Max(c.r, Mathf.Max(c.g, c.b)) - Mathf.Min(c.r, Mathf.Min(c.g, c.b));
            if (luminance < 0.6f && saturation < 0.25f && !wasOutlined)
                text.color = new Color(UISkin.Cream.r, UISkin.Cream.g, UISkin.Cream.b, c.a);

            EditorUtility.SetDirty(text);
            n++;
        }
        return n;
    }
}
