using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Thiết lập sprite trong Assets/UI (import + viền 9-slice) và tạo UISkin.asset (Addressables, group UI).
/// Chạy lại an toàn bất cứ lúc nào (khi designer thay ảnh trong Assets/UI).
/// </summary>
public static class UISkinSetup
{
    private const string Root = "Assets/UI/";
    public const string SkinPath = "Assets/Addressables/UI/UISkin.asset";
    private const string OldSkinPath = "Assets/Resources/UISkin.asset";

    // Ảnh từ cỡ này trở lên nén BC7 (ảnh nền 1920x1080 không nén tốn ~8 MB VRAM mỗi tấm)
    private const int CompressPixelThreshold = 512 * 512;

    // Viền 9-slice (trái, dưới, phải, trên) theo pixel ảnh gốc.
    private static readonly Dictionary<string, Vector4> Borders = new Dictionary<string, Vector4>
    {
        { "BackPopup.png", new Vector4(50, 50, 50, 50) },
        { "Black_Frame.png", new Vector4(12, 12, 12, 12) },
        { "Home/Frame_1.png", new Vector4(34, 20, 34, 20) },
        { "Home/Frame_1_Select.png", new Vector4(34, 20, 34, 20) },
        { "Home/Un_Frame_1.png", new Vector4(34, 20, 34, 20) },
        { "Gate/Accept_Frame.png", new Vector4(34, 22, 34, 22) },
        { "Gate/Deny_Frame.png", new Vector4(34, 22, 34, 22) },
        { "Gate/Quarantine_Frame.png", new Vector4(34, 22, 34, 22) },
        { "Gate/Stack_Frame.png", new Vector4(22, 22, 22, 22) },
        { "Gate/Frame_Avt.png", new Vector4(44, 44, 44, 60) },
        { "Cài đặt/Tab.png", new Vector4(20, 20, 20, 20) },
        { "Cài đặt/Tab_Select.png", new Vector4(20, 20, 20, 20) },
        { "Cài đặt/Frame.png", new Vector4(10, 10, 10, 10) },
        { "Cài đặt/Frame_Select.png", new Vector4(10, 10, 10, 10) },
        { "Cài đặt/Select_Frame.png", new Vector4(10, 10, 10, 10) },
        { "Cài đặt/Slider_Value.png", new Vector4(10, 0, 10, 0) },
        { "Loading/Slide_Bar.png", new Vector4(40, 0, 40, 0) },
        { "Loading/Slide_Value.png", new Vector4(9, 0, 9, 0) },
        { "Generated/Frame_Gold.png", new Vector4(8, 8, 8, 8) },
        { "Generated/Frame_GoldBright.png", new Vector4(8, 8, 8, 8) },
        { "Generated/Frame_Dim.png", new Vector4(8, 8, 8, 8) },
        { "Generated/Fill_Gold.png", new Vector4(8, 8, 8, 8) },
        { "Generated/Fill_Dark.png", new Vector4(8, 8, 8, 8) },
        { "Generated/Fill_White.png", new Vector4(8, 8, 8, 8) },
        { "Generated/Pill_White.png", new Vector4(15, 15, 15, 15) },
        { "Generated/Btn_Square.png", new Vector4(10, 10, 10, 10) },
        { "Generated/Frame_Dialog.png", new Vector4(8, 8, 8, 8) },
        { "Generated/Btn_SquareActive.png", new Vector4(10, 10, 10, 10) },

        // ---- UI V2 (Drive "UI mới sửa") ----
        { "Generated/V2/Panel_Frame.png", new Vector4(48, 48, 48, 48) },
        { "Generated/V2/Dialog_Frame.png", new Vector4(14, 14, 14, 14) },
        { "Generated/V2/Box.png", new Vector4(9, 9, 9, 9) },
        { "Generated/V2/Box_Selected.png", new Vector4(9, 9, 9, 9) },
        { "Generated/V2/Box_Dim.png", new Vector4(9, 9, 9, 9) },
        { "Generated/V2/Fill_Green.png", new Vector4(9, 9, 9, 9) },
        { "Generated/V2/Fill_Light.png", new Vector4(9, 9, 9, 9) },
        { "Generated/V2/Btn_Square.png", new Vector4(11, 12, 11, 10) },
        { "Generated/V2/Btn_SquareActive.png", new Vector4(11, 12, 11, 10) },
        { "Generated/V2/Header_Ribbon.png", new Vector4(12, 0, 50, 0) },
        { "Generated/V2/Header_Ribbon_Amber.png", new Vector4(12, 0, 50, 0) },
        { "V2/Icons/12345.png", new Vector4(12, 12, 12, 12) },
        { "V2/Icons/4241.png", new Vector4(12, 12, 12, 12) },
        { "V2/Icons/5235.png", new Vector4(12, 12, 12, 12) },
        { "V2/Icons/6346.png", new Vector4(10, 10, 10, 10) },
        { "V2/Icons/745757.png", new Vector4(10, 10, 10, 10) },
        { "V2/Icons/21334.png", new Vector4(10, 10, 10, 10) },
        { "V2/Icons/123125.png", new Vector4(10, 10, 10, 10) },
        { "V2/Icons/2123.png", new Vector4(10, 10, 10, 10) },
        { "V2/Icons/Frame_389.png", new Vector4(12, 0, 12, 0) },
        { "V2/Icons/Frame_391.png", new Vector4(12, 0, 12, 0) },
        { "V2/Parts/Group_38.png", new Vector4(20, 0, 20, 0) },
        { "V2/Parts/Group_39.png", new Vector4(10, 0, 10, 0) },
        { "V2/Parts/Vector-2.png", new Vector4(2, 0, 2, 0) },
        { "V2/Parts/Toast_surface.png", new Vector4(10, 10, 10, 10) },
        { "V2/Parts/756.png", new Vector4(2, 0, 2, 0) },
    };

    /// <summary>Ảnh cần nét hơn 2048 px (ảnh nền toàn màn hình 1920x1080 vẽ khổ lớn).</summary>
    public static readonly Dictionary<string, int> MaxSizeOverrides = new Dictionary<string, int>
    {
        { "Generated/FilteringResidentMockup.png", 4096 },   // nền màn Cổng (8000x4500)
    };

    [MenuItem("Tools/LordSimulation/UI Skin/1. Configure Sprite Import")]
    public static void ConfigureImporters()
    {
        string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/UI" });
        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!(AssetImporter.GetAtPath(path) is TextureImporter importer))
                    continue;

                string rel = path.Substring(Root.Length);
                bool isMockup = rel.Contains("Mockup") || rel.Contains("MAIN MENU") || rel.EndsWith(".jpg");

                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.filterMode = FilterMode.Bilinear;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.GetSourceTextureWidthAndHeight(out int width, out int height);
                bool large = width * height >= CompressPixelThreshold;
                importer.textureCompression = isMockup || large ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Uncompressed;
                int maxSize = MaxSizeOverrides.TryGetValue(rel, out int customMax) ? customMax : 2048;
                importer.maxTextureSize = maxSize;
                ApplyPlatformMaxSize(importer, maxSize);

                TextureImporterSettings settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                settings.spriteBorder = Borders.TryGetValue(rel, out Vector4 border) ? border : Vector4.zero;
                importer.SetTextureSettings(settings);
                importer.SaveAndReimport();
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
        }
        Debug.Log($"[UISkin] Đã cấu hình {guids.Length} ảnh trong Assets/UI.");
    }

    /// <summary>Thiết lập riêng theo nền tảng (đã ghi đè) cũng phải theo cùng Max Size, nếu không vẫn bị giới hạn.</summary>
    public static void ApplyPlatformMaxSize(TextureImporter importer, int maxSize)
    {
        foreach (string platform in new[] { "Standalone", "Android", "iPhone", "WebGL" })
        {
            TextureImporterPlatformSettings ps = importer.GetPlatformTextureSettings(platform);
            if (!ps.overridden || ps.maxTextureSize == maxSize)
                continue;
            ps.maxTextureSize = maxSize;
            importer.SetPlatformTextureSettings(ps);
        }
    }

    [MenuItem("Tools/LordSimulation/UI Skin/2. Create Or Update Skin Asset")]
    public static UISkin CreateOrUpdateSkin()
    {
        EnsureFolder("Assets/Addressables/UI");
        // Bản cũ nằm trong Resources -> chuyển sang thư mục Addressables (giữ GUID)
        if (AssetDatabase.LoadAssetAtPath<UISkin>(SkinPath) == null && AssetDatabase.LoadAssetAtPath<UISkin>(OldSkinPath) != null)
        {
            string error = AssetDatabase.MoveAsset(OldSkinPath, SkinPath);
            if (!string.IsNullOrEmpty(error))
                Debug.LogError("[UISkin] Không chuyển được UISkin: " + error);
        }

        UISkin skin = AssetDatabase.LoadAssetAtPath<UISkin>(SkinPath);
        if (skin == null)
        {
            skin = ScriptableObject.CreateInstance<UISkin>();
            AssetDatabase.CreateAsset(skin, SkinPath);
        }

        // ---- Khung (UI V2: nền kem, viền xanh xám, điểm nhấn xanh lá) ----
        skin.popupFrame = S("Generated/V2/Panel_Frame.png");
        skin.boxGold = S("Generated/V2/Box.png");
        skin.boxGoldBright = S("Generated/V2/Box_Selected.png");
        skin.boxDim = S("Generated/V2/Box_Dim.png");
        skin.fillGold = S("Generated/V2/Fill_Green.png");
        skin.fillDark = S("Generated/V2/Fill_Light.png");
        skin.fillWhite = S("Generated/Fill_White.png");
        skin.pillWhite = S("Generated/Pill_White.png");
        skin.blackFrame = S("Generated/V2/Dialog_Frame.png");
        skin.squareButton = S("Generated/V2/Btn_Square.png");
        skin.squareButtonActive = S("Generated/V2/Btn_SquareActive.png");
        skin.ornateButton = S("V2/Icons/12345.png");
        skin.ornateButtonSelected = S("V2/Icons/4241.png");
        skin.ornateButtonDisabled = S("Generated/V2/Box_Dim.png");
        skin.tab = S("V2/Icons/6346.png");
        skin.tabSelected = S("V2/Icons/745757.png");
        skin.dangerButton = S("V2/Icons/5235.png");
        skin.warningButton = S("V2/Icons/2123.png");
        skin.headerRibbon = S("Generated/V2/Header_Ribbon.png");
        skin.headerSkyline = S("Generated/V2/Header_Skyline.png");
        skin.menuBackground = S("V2/Background_Home.jpg");
        skin.progressTrack = S("V2/Parts/Group_38.png");
        skin.progressFill = S("V2/Parts/Group_39.png");
        skin.toastSurface = S("V2/Parts/Toast_surface.png");

        skin.titleLine = S("V2/Parts/756.png");
        skin.titleLineRight = S("V2/Parts/756.png");
        skin.rhombus = S("Rhombus_Icon.png");
        skin.closeIcon = S("Generated/V2/Close_Button.png");
        skin.chevronDown = S("V2/Parts/3457.png");
        skin.checkIcon = S("V2/Parts/Frame_659.png");
        skin.checkboxOn = S("Generated/V2/Checkbox_On.png");
        skin.checkboxOff = S("V2/Icons/Checkbox.png");
        skin.toggleOn = S("V2/Icons/Frame_389.png");
        skin.toggleOff = S("V2/Icons/Frame_391.png");
        skin.deleteIcon = S("V2/Icons/24234.png");
        skin.sliderKnob = S("V2/Parts/323.png");
        skin.sliderFill = S("V2/Parts/Vector-2.png");
        skin.alertIcon = S("V2/Icons/warning.png");
        skin.saveIcon = S("V2/Icons/Frame_644.png");
        skin.loadIcon = S("Generated/Load_Icon.png");
        skin.logo = S("Loading/Avt.png");

        skin.gatePortraitFrame = S("Generated/V2/Box.png");
        skin.gateStackFrame = S("Generated/V2/Box.png");
        skin.gateAccept = S("V2/Icons/21334.png");
        skin.gateDeny = S("V2/Icons/123125.png");
        skin.gateQuarantine = S("V2/Icons/2123.png");
        // Chân dung từ ResidentArt (Tools > Resident > Setup Sprites & Animations dựng và gán lại)
        ResidentArt residentArt = AssetDatabase.LoadAssetAtPath<ResidentArt>(ResidentSpriteSetup.ArtPath);
        skin.residentArt = residentArt;
        skin.portraitAdult = residentArt != null ? residentArt.adultMale.normal : null;
        skin.portraitKid = residentArt != null ? residentArt.kid.normal : null;
        skin.dialogFrame = S("Generated/V2/Dialog_Frame.png");

        // ---- Icon HUD (theo Mockup_GamePlay) ----
        skin.iconPause = S("V2/Icons/pause.png");
        skin.iconSun = S("V2/Icons/1111.png");
        skin.iconNotice = S("V2/Icons/bell.png");
        skin.iconLetter = S("V2/Icons/mail.png");
        skin.iconSetting = S("V2/Icons/gear.png");
        skin.iconMap = S("V2/Icons/map.png");
        skin.iconStorage = S("V2/Icons/box.png");
        skin.iconGate = S("V2/Icons/bridge.png");
        skin.iconResearch = S("V2/Icons/3562.png");
        skin.iconLaw = S("V2/Icons/scale.png");
        skin.iconTax = S("V2/Icons/book.png");
        skin.iconBuild = S("V2/Icons/hammer.png");
        skin.iconHouse = S("V2/Icons/people.png");
        skin.iconProduct = S("V2/Icons/gear.png");
        skin.iconAgriculture = S("V2/Icons/plant.png");
        skin.iconInfrastructure = S("V2/Icons/factory.png");
        skin.iconDecor = S("V2/Icons/flower.png");

        skin.resWood = S("V2/Icons/log.png");
        skin.resStone = S("V2/Icons/Group-1.png");
        skin.resFood = S("V2/Icons/plant.png");
        skin.resCoal = S("V2/Icons/worker-3.png");
        skin.resGold = S("V2/Icons/521524.png");
        skin.resMedicine = S("V2/Icons/med.png");

        skin.statPopulation = S("V2/Icons/people.png");
        skin.statDisease = S("V2/Icons/germ.png");
        skin.statStability = S("V2/Icons/scale.png");
        skin.statRiot = S("V2/Icons/fire.png");
        skin.statReputation = S("V2/Icons/flag.png");

        EditorUtility.SetDirty(skin);
        AssetDatabase.SaveAssets();
        UISkin.ResetCache();
        Debug.Log("[UISkin] Đã cập nhật " + SkinPath);
        return skin;
    }

    // ==========================================
    // FONT: Noto Serif (tiêu đề / nút) + Inter (nội dung) — SIL OFL, kèm license trong Assets/Fonts
    // ==========================================
    private const string FontFolder = "Assets/Fonts/";

    [MenuItem("Tools/LordSimulation/UI Skin/3. Create Font Assets")]
    public static void CreateFontAssets()
    {
        UISkin skin = LoadSkin();
        skin.titleFont = CreateDynamicFont("NotoSerif-Variable.ttf", "NotoSerif SDF.asset");
        skin.bodyFont = CreateDynamicFont("Inter-Variable.ttf", "Inter SDF.asset");
        EditorUtility.SetDirty(skin);
        AssetDatabase.SaveAssets();
        UISkin.ResetCache();
        Debug.Log("[UISkin] Đã tạo font TMP và gán vào UISkin.");
    }

    /// <summary>
    /// Bản "chữ trắng viền đen" của hai font (material preset TMP dùng chung atlas với font gốc, nên glyph tiếng Việt
    /// vẫn sinh động như font thường). Chọn trong ô Material Preset của TextMeshPro, hoặc gọi UISkin.StyleOutlined.
    /// </summary>
    [MenuItem("Tools/LordSimulation/UI Skin/4. Create Outline Font Materials")]
    public static void CreateOutlineFontMaterials()
    {
        UISkin skin = LoadSkin();
        if (skin.titleFont == null || skin.bodyFont == null)
            CreateFontAssets();
        skin.titleFontOutline = CreateOutlineMaterial(skin.titleFont);
        skin.bodyFontOutline = CreateOutlineMaterial(skin.bodyFont);
        EditorUtility.SetDirty(skin);
        AssetDatabase.SaveAssets();
        UISkin.ResetCache();
        Debug.Log("[UISkin] Đã tạo font chữ trắng viền đen: " + FontFolder + "*" + OutlineSuffix + ".mat");
    }

    /// <summary>Đuôi tên preset; tên phải bắt đầu bằng tên font để TMP liệt kê trong Material Preset.</summary>
    public const string OutlineSuffix = " - Vien Den";
    public const float OutlineWidth = 0.45f;   // 0..1 trong vùng SDF của atlas (padding 9 / cỡ 90): dày rõ, góc chữ chưa vỡ

    private static Material CreateOutlineMaterial(TMPro.TMP_FontAsset font)
    {
        if (font == null || font.material == null)
            return null;

        string path = FontFolder + font.name + OutlineSuffix + ".mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(font.material) { name = font.name + OutlineSuffix };
            AssetDatabase.CreateAsset(mat, path);
        }
        else
        {
            mat.shader = font.material.shader;
            mat.CopyPropertiesFromMaterial(font.material);
        }

        // Shader Distance Field đầy đủ (bản Mobile của font gốc vẽ viền mảnh, không có bóng đổ)
        Shader full = Shader.Find("TextMeshPro/Distance Field");
        if (full != null)
            mat.shader = full;
        // Chữ trắng, viền đen; dịch mặt chữ ra một chút để viền không ăn vào nét mảnh của dấu tiếng Việt
        mat.SetColor(TMPro.ShaderUtilities.ID_FaceColor, Color.white);
        mat.SetColor(TMPro.ShaderUtilities.ID_OutlineColor, Color.black);
        mat.SetFloat(TMPro.ShaderUtilities.ID_OutlineWidth, OutlineWidth);
        mat.SetFloat(TMPro.ShaderUtilities.ID_FaceDilate, 0.2f);
        mat.EnableKeyword(TMPro.ShaderUtilities.Keyword_Outline);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    /// <summary>
    /// Font TMP dạng Dynamic: glyph (kể cả tiếng Việt có dấu) được sinh khi cần, fallback về
    /// LiberationSans cho ký tự font gốc không có (›, ≥, ◇...).
    /// </summary>
    private static TMPro.TMP_FontAsset CreateDynamicFont(string ttf, string assetName)
    {
        string assetPath = FontFolder + assetName;
        TMPro.TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>(assetPath);
        if (existing != null)
            return existing;

        Font source = AssetDatabase.LoadAssetAtPath<Font>(FontFolder + ttf);
        if (source == null)
        {
            Debug.LogError("[UISkin] Không thấy font " + FontFolder + ttf);
            return null;
        }

        TMPro.TMP_FontAsset font = TMPro.TMP_FontAsset.CreateFontAsset(source, 90, 9,
            UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024,
            TMPro.AtlasPopulationMode.Dynamic, true);
        font.name = System.IO.Path.GetFileNameWithoutExtension(assetName);

        AssetDatabase.CreateAsset(font, assetPath);
        font.atlasTextures[0].name = font.name + " Atlas";
        AssetDatabase.AddObjectToAsset(font.atlasTextures[0], font);
        font.material.name = font.name + " Material";
        AssetDatabase.AddObjectToAsset(font.material, font);

        TMPro.TMP_FontAsset liberation = TMPro.TMP_Settings.defaultFontAsset;
        if (liberation != null)
            font.fallbackFontAssetTable = new System.Collections.Generic.List<TMPro.TMP_FontAsset> { liberation };

        EditorUtility.SetDirty(font);
        AssetDatabase.SaveAssets();
        return font;
    }

    public static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
            return;
        string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
    }

    public static UISkin LoadSkin()
    {
        UISkin skin = AssetDatabase.LoadAssetAtPath<UISkin>(SkinPath);
        return skin != null ? skin : CreateOrUpdateSkin();
    }

    public static Sprite S(string relativePath)
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Root + relativePath);
        if (sprite == null)
            Debug.LogWarning("[UISkin] Không tìm thấy sprite " + Root + relativePath);
        return sprite;
    }
}
