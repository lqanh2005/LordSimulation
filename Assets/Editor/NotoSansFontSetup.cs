using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

/// <summary>
/// Font Noto Sans (SIL OFL, Assets/Fonts/NotoSans-OFL.txt) dạng TMP Static, atlas đã nướng sẵn
/// ASCII + Latin-1 + toàn bộ chữ tiếng Việt có dấu, nên không cần sinh glyph lúc chạy.
/// Kèm hai material preset dùng chung atlas: chữ trắng viền đen và chữ đen viền trắng
/// (chọn ở ô Material Preset của TextMeshPro). Chạy lại an toàn: giữ GUID, chỉ thêm ký tự còn thiếu.
/// </summary>
public static class NotoSansFontSetup
{
    private const string FontFolder = "Assets/Fonts/";
    private const string SourceTtf = FontFolder + "NotoSans-Variable.ttf";
    public const string FontAssetPath = FontFolder + "NotoSans SDF.asset";

    // Tên preset phải bắt đầu bằng tên font để TMP liệt kê trong Material Preset
    public const string WhiteOutlineBlackSuffix = " - Trang Vien Den";
    public const string BlackOutlineWhiteSuffix = " - Den Vien Trang";
    public const string DropShadowSuffix = " - Drop Shadow";   // chữ thường (UISkin.textMaterial), giống bản LiberationSans

    public static string PresetPath(string suffix) => FontFolder + "NotoSans SDF" + suffix + ".mat";

    private const int SamplingSize = 72;
    private const int Padding = 8;          // padding/cỡ ~0,11, gần với font cũ (9/90) nên độ dày viền tương đương
    private const int AtlasSize = 2048;
    private const float OutlineWidth = 0.3f;    // mỏng hơn font cũ (0,45): Noto Sans nét mảnh, viền dày làm dính chữ ở cỡ nhỏ
    private const float FaceDilate = 0.1f;

    [MenuItem("Tools/LordSimulation/UI Skin/6. Create Noto Sans (Tieng Viet) + Presets")]
    public static void CreateAll()
    {
        TMP_FontAsset font = CreateOrUpdateFontAsset();
        if (font == null)
            return;
        Material white = CreatePreset(font, WhiteOutlineBlackSuffix, Color.white, Color.black);
        Material black = CreatePreset(font, BlackOutlineWhiteSuffix, Color.black, Color.white);
        Material shadow = CreateDropShadowPreset(font);
        AssetDatabase.SaveAssets();
        Debug.Log("[NotoSans] Đã tạo " + FontAssetPath + " (" + font.characterTable.Count + " ký tự) + preset: "
                  + (white != null ? white.name : "-") + ", " + (black != null ? black.name : "-")
                  + ", " + (shadow != null ? shadow.name : "-"));
    }

    /// <summary>Viền đen mảnh 0,1 + bóng đổ đen 50% lệch (0,5; -0,5), như "LiberationSans SDF - Drop Shadow".</summary>
    private static Material CreateDropShadowPreset(TMP_FontAsset font)
    {
        Material mat = CreatePreset(font, DropShadowSuffix, Color.white, Color.black);
        mat.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.1f);
        mat.SetFloat(ShaderUtilities.ID_FaceDilate, 0.1f);
        mat.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0f, 0f, 0f, 0.5f));
        mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0.5f);
        mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.5f);
        mat.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.05f);
        mat.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0f);
        mat.EnableKeyword(ShaderUtilities.Keyword_Underlay);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    /// <summary>ASCII, Latin-1, chữ tiếng Việt (Ă Đ Ĩ Ũ Ơ Ư, khối Ạ..ỹ), dấu tổ hợp và vài ký hiệu hay dùng.</summary>
    public static string BuildCharacterSet()
    {
        StringBuilder sb = new StringBuilder();
        void Range(int from, int to)
        {
            for (int c = from; c <= to; c++)
                sb.Append((char)c);
        }

        Range(0x20, 0x7E);              // ASCII
        Range(0xA0, 0xFF);              // Latin-1 (À Á Â Ã È É Ê Ì Í Ò Ó Ô Õ Ù Ú Ý ...)
        Range(0x0102, 0x0103);          // Ă ă
        Range(0x0110, 0x0111);          // Đ đ
        Range(0x0128, 0x0129);          // Ĩ ĩ
        Range(0x0168, 0x0169);          // Ũ ũ
        Range(0x01A0, 0x01A1);          // Ơ ơ
        Range(0x01AF, 0x01B0);          // Ư ư
        Range(0x1EA0, 0x1EF9);          // Ạ ... ỹ
        Range(0x0300, 0x0303);          // dấu huyền, sắc, mũ, ngã (tổ hợp)
        sb.Append('̉');            // dấu hỏi (tổ hợp)
        sb.Append('̣');            // dấu nặng (tổ hợp)
        sb.Append("–—‘’‚“”„•…‰‹›€™−×÷±≤≥≠←↑→↓▲▼►◄●○◆◇★☆✓");
        return sb.ToString();
    }

    private static TMP_FontAsset CreateOrUpdateFontAsset()
    {
        Font source = AssetDatabase.LoadAssetAtPath<Font>(SourceTtf);
        if (source == null)
        {
            Debug.LogError("[NotoSans] Không thấy " + SourceTtf);
            return null;
        }

        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
        if (font == null)
        {
            font = TMP_FontAsset.CreateFontAsset(source, SamplingSize, Padding, GlyphRenderMode.SDFAA,
                AtlasSize, AtlasSize, AtlasPopulationMode.Dynamic, true);
            font.name = "NotoSans SDF";
            AssetDatabase.CreateAsset(font, FontAssetPath);
            font.atlasTextures[0].name = font.name + " Atlas";
            AssetDatabase.AddObjectToAsset(font.atlasTextures[0], font);
            font.material.name = font.name + " Material";
            AssetDatabase.AddObjectToAsset(font.material, font);
        }

        // Thêm ký tự (font phải ở chế độ Dynamic mới sinh glyph được), rồi khoá lại thành Static
        font.atlasPopulationMode = AtlasPopulationMode.Dynamic;
        if (!font.TryAddCharacters(BuildCharacterSet(), out string missing) && !string.IsNullOrEmpty(missing))
            Debug.LogWarning("[NotoSans] Noto Sans không có " + missing.Length + " ký tự (dùng fallback): " + missing);

        // Atlas phụ (khi tràn trang 1) cũng phải nằm trong asset, nếu không sẽ mất khi lưu
        for (int i = 0; i < font.atlasTextures.Length; i++)
        {
            Texture2D tex = font.atlasTextures[i];
            if (tex == null || AssetDatabase.Contains(tex))
                continue;
            tex.name = font.name + " Atlas " + i;
            AssetDatabase.AddObjectToAsset(tex, font);
        }

        font.atlasPopulationMode = AtlasPopulationMode.Static;

        // Ký hiệu Noto Sans thiếu thì lấy từ LiberationSans (font mặc định của TMP)
        TMP_FontAsset liberation = TMP_Settings.defaultFontAsset;
        if (liberation != null && liberation != font)
        {
            if (font.fallbackFontAssetTable == null)
                font.fallbackFontAssetTable = new List<TMP_FontAsset>();
            if (!font.fallbackFontAssetTable.Contains(liberation))
                font.fallbackFontAssetTable.Add(liberation);
        }

        EditorUtility.SetDirty(font);
        AssetDatabase.SaveAssets();
        return font;
    }

    private static Material CreatePreset(TMP_FontAsset font, string suffix, Color face, Color outline)
    {
        string path = FontFolder + font.name + suffix + ".mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(font.material) { name = font.name + suffix };
            AssetDatabase.CreateAsset(mat, path);
        }
        else
        {
            mat.shader = font.material.shader;
            mat.CopyPropertiesFromMaterial(font.material);
        }

        // Shader Distance Field đầy đủ để viền dày và có thể thêm bóng đổ
        Shader full = Shader.Find("TextMeshPro/Distance Field");
        if (full != null)
            mat.shader = full;
        mat.SetTexture(ShaderUtilities.ID_MainTex, font.atlasTexture);
        mat.SetColor(ShaderUtilities.ID_FaceColor, face);
        mat.SetColor(ShaderUtilities.ID_OutlineColor, outline);
        mat.SetFloat(ShaderUtilities.ID_OutlineWidth, OutlineWidth);
        // Dịch mặt chữ ra một chút để viền không ăn vào nét mảnh của dấu tiếng Việt
        mat.SetFloat(ShaderUtilities.ID_FaceDilate, FaceDilate);
        mat.EnableKeyword(ShaderUtilities.Keyword_Outline);
        EditorUtility.SetDirty(mat);
        return mat;
    }
}
