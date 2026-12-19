using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Bộ skin chung theo mockup UI V2 trong Assets/UI/V2 (nền kem, viền xanh xám, điểm nhấn xanh lá, chữ nâu).
/// Asset nằm ở Assets/Addressables/UI/UISkin.asset (address GameAssets.UISkinKey), nạp ở màn Loading.
/// Tạo / cập nhật asset bằng menu Tools/LordSimulation/UI Skin/Create Or Update Skin Asset.
/// </summary>
[CreateAssetMenu(menuName = "LordSimulation/UI Skin", fileName = "UISkin")]
public class UISkin : ScriptableObject
{
    // ---------- Màu ----------
    // UI V2 (Drive "UI mới sửa", 17/12/2026): nền kem sáng, viền xanh xám, điểm nhấn xanh lá, chữ nâu đậm.
    // Giữ tên cũ theo VAI TRÒ để không phải sửa chỗ gọi: Gold = viền / gạch phân cách, GoldBright = điểm nhấn
    // (tiêu đề, mục đang chọn, thanh trượt), Cream = chữ chính, Tan = chữ phụ, Dark/DarkHud = nền.
    public static readonly Color Gold = new Color32(0x7D, 0x8C, 0x75, 0xFF);
    public static readonly Color GoldBright = new Color32(0x43, 0x8C, 0x50, 0xFF);
    public static readonly Color GoldFill = new Color32(0x43, 0x8C, 0x50, 0xFF);
    public static readonly Color Dark = new Color32(0xF2, 0xF0, 0xE8, 0xFF);
    public static readonly Color DarkHud = new Color32(0xED, 0xF0, 0xE3, 0xF5);
    public static readonly Color Cream = new Color32(0x33, 0x21, 0x11, 0xFF);   // màu chữ chính (17/12/2026: #332111)
    public static readonly Color Tan = new Color32(0x6B, 0x5E, 0x52, 0xFF);
    public static readonly Color Muted = new Color32(0x9A, 0x98, 0x8C, 0xFF);
    public static readonly Color Positive = new Color32(0x3E, 0x8E, 0x4F, 0xFF);
    public static readonly Color Negative = new Color32(0xB8, 0x43, 0x2C, 0xFF);
    public static readonly Color Overlay = new Color(0.08f, 0.1f, 0.06f, 0.45f);
    /// <summary>Chữ trên nền xanh / đỏ (nút đang chọn, nút nguy hiểm, dải tiêu đề).</summary>
    public static readonly Color OnAccent = new Color32(0xFF, 0xFF, 0xFF, 0xFF);
    /// <summary>Vàng cảnh báo (nút Cách ly, thông báo Warning).</summary>
    public static readonly Color Warning = new Color32(0xE9, 0xB9, 0x5C, 0xFF);

    // ---------- Khung ----------
    [Header("Khung")]
    public Sprite popupFrame;        // khung popup lớn: nền kem, viền xanh xám, đinh tán góc
    public Sprite boxGold;           // thẻ kem viền xanh xám mảnh
    public Sprite boxGoldBright;     // như trên, viền xanh lá (đang chọn)
    public Sprite boxDim;            // hộp xám (khóa / vô hiệu)
    public Sprite fillGold;          // nền vàng đậm (chip đang bật)
    public Sprite fillDark;          // nền tối bo góc, không viền
    public Sprite fillWhite;         // bo góc trắng để tô màu
    public Sprite pillWhite;         // viên thuốc trắng (thanh tiến trình)
    public Sprite blackFrame;        // khung đen bo góc lớn
    public Sprite squareButton;      // nút vuông HUD
    public Sprite squareButtonActive;
    public Sprite ornateButton;      // Frame_1: nút vát hai đầu
    public Sprite ornateButtonSelected;
    public Sprite ornateButtonDisabled;
    public Sprite tab;
    public Sprite tabSelected;
    [Header("UI V2")]
    public Sprite dangerButton;      // nút đỏ (Thoát, Từ chối)
    public Sprite warningButton;     // nút vàng (Cách ly)
    public Sprite headerRibbon;      // dải tiêu đề xanh vát phải của popup
    public Sprite headerSkyline;     // bóng thành phố (khối nhà + tháp nước) ở bên phải dải tiêu đề
    public Sprite menuBackground;    // nền màn Loading / Menu chính
    public Sprite progressTrack;     // rãnh thanh tải
    public Sprite progressFill;      // phần đã tải (xanh)
    public Sprite toastSurface;      // nền thông báo nhỏ (viền trái màu theo mức)

    [Header("Chi tiết")]
    public Sprite titleLine;         // ArrowLeft: gạch tiêu đề
    public Sprite titleLineRight;
    public Sprite rhombus;
    public Sprite closeIcon;
    public Sprite chevronDown;
    public Sprite checkIcon;
    public Sprite checkboxOn;
    public Sprite checkboxOff;
    public Sprite toggleOn;
    public Sprite toggleOff;
    public Sprite deleteIcon;
    public Sprite sliderKnob;
    public Sprite sliderFill;
    public Sprite alertIcon;
    public Sprite saveIcon;
    public Sprite loadIcon;
    public Sprite logo;              // logo game (màn chuyển scene)

    [Header("Cổng (ảnh nền cổng 1920x1080 nạp riêng: GameAssets.GateBackgroundKey)")]
    public Sprite gatePortraitFrame;
    public Sprite gateStackFrame;
    public Sprite gateAccept;
    public Sprite gateDeny;
    public Sprite gateQuarantine;
    public Sprite portraitAdult;
    public Sprite portraitKid;
    public ResidentArt residentArt;  // Chân dung theo nhân vật + tư thế bệnh (Tools > Resident > Setup Sprites & Animations)
    public Sprite dialogFrame;       // hộp thoại xác nhận: nền xám viền vàng mảnh

    [Header("Icon HUD")]
    public Sprite iconPause;
    public Sprite iconSun;
    public Sprite iconNotice;
    public Sprite iconMap;        // Nút "Bản đồ" (HUD V2)
    public Sprite iconStorage;    // Nút "Kho" (HUD V2)
    public Sprite iconLetter;
    public Sprite iconSetting;
    public Sprite iconGate;
    public Sprite iconResearch;
    public Sprite iconLaw;
    public Sprite iconTax;
    public Sprite iconBuild;
    public Sprite iconHouse;
    public Sprite iconProduct;
    public Sprite iconAgriculture;
    public Sprite iconInfrastructure;
    public Sprite iconDecor;

    [Header("Icon tài nguyên")]
    public Sprite resWood;
    public Sprite resStone;
    public Sprite resFood;
    public Sprite resCoal;
    public Sprite resGold;
    public Sprite resMedicine;

    [Header("Icon trạng thái thành trì")]
    public Sprite statPopulation;
    public Sprite statDisease;
    public Sprite statStability;
    public Sprite statRiot;
    public Sprite statReputation;

    [Header("Font (để trống = font mặc định TMP)")]
    public TMP_FontAsset titleFont;
    public TMP_FontAsset bodyFont;
    [Tooltip("Material preset gán cho mọi chữ thường (vd. LiberationSans SDF - Drop Shadow); để trống = material mặc định của font")]
    public Material textMaterial;
    [Tooltip("Chữ trắng viền đen (material preset của titleFont / bodyFont) - UI Skin/4. Create Outline Font Materials")]
    public Material titleFontOutline;
    public Material bodyFontOutline;

    private static UISkin _instance;
    private static bool _searched;

    // Project tắt Domain Reload: lần tìm thất bại ở Edit mode (hoặc handle đã Release của lần Play trước)
    // không được chặn việc nạp skin khi vào Play
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _instance = null;
        _searched = false;
    }

    public static UISkin Instance
    {
        get
        {
            if (_instance == null && !_searched)
            {
#if UNITY_EDITOR
                _searched = true;
                // Ngoài Play mode (editor tool) Addressables chưa chạy -> đọc thẳng asset
                if (!Application.isPlaying)
                {
                    string[] guids = UnityEditor.AssetDatabase.FindAssets("t:UISkin");
                    if (guids.Length > 0)
                        _instance = UnityEditor.AssetDatabase.LoadAssetAtPath<UISkin>(UnityEditor.AssetDatabase.GUIDToAssetPath(guids[0]));
                    return _instance;
                }
#endif
                // Màn Loading đã nạp trước (GameDataPreloader)
                _instance = GameAssets.GetLoaded<UISkin>(GameAssets.UISkinKey);
#if !UNITY_WEBGL || UNITY_EDITOR
                // Mở thẳng scene khác (không qua Loading): nạp đồng bộ.
                // WebGL không hỗ trợ WaitForCompletion -> chỉ khởi động nạp async, lần gọi sau sẽ có.
                if (_instance == null)
                    _instance = GameAssets.LoadSync<UISkin>(GameAssets.UISkinKey);
                _searched = _instance == null; // lỗi thật thì thôi không thử lại mỗi frame
#else
                if (_instance == null)
                    GameAssets.LoadAsync<UISkin>(GameAssets.UISkinKey);
#endif
            }
            return _instance;
        }
    }

#if UNITY_EDITOR
    /// <summary>Cho editor tool gán lại sau khi tạo asset.</summary>
    public static void ResetCache()
    {
        _instance = null;
        _searched = false;
    }
#endif

    // ==========================================
    // HELPER ÁP STYLE (dùng chung editor + runtime)
    // ==========================================

    /// <summary>Gán sprite 9-slice. pixelsPerUnitMultiplier &gt; 1 làm viền/góc nhỏ lại.</summary>
    public static void SetSliced(Image image, Sprite sprite, Color color, float ppuMultiplier = 1f)
    {
        if (image == null)
            return;
        image.sprite = sprite;
        image.color = color;
        image.type = sprite != null && sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
        image.pixelsPerUnitMultiplier = ppuMultiplier;
        image.preserveAspect = false;
    }

    /// <summary>Đổi màu chữ trong nút theo nền: nền xanh / đỏ (accent) -> trắng, nền kem -> nâu.</summary>
    public static void SetLabelOnAccent(Component button, bool accent)
    {
        if (button == null)
            return;
        foreach (TMP_Text t in button.GetComponentsInChildren<TMP_Text>(true))
            t.color = accent ? OnAccent : Cream;
    }

    public static void SetIcon(Image image, Sprite sprite, Color? tint = null)
    {
        if (image == null)
            return;
        image.sprite = sprite;
        image.type = Image.Type.Simple;
        image.preserveAspect = true;
        image.color = tint ?? Color.white;
        image.enabled = sprite != null;
    }

    public static void StyleText(TMP_Text text, Color color, bool title = false)
    {
        if (text == null)
            return;
        text.color = color;
        UISkin skin = Instance;
        TMP_FontAsset font = skin != null ? (title ? skin.titleFont : skin.bodyFont) : null;
        if (font != null)
            text.font = font;
        // Preset phải dùng chung atlas với font (vd. LiberationSans SDF - Drop Shadow cho LiberationSans SDF)
        if (skin != null && skin.textMaterial != null && text.font != null && text.font.material != null
            && skin.textMaterial.mainTexture == text.font.material.mainTexture)
            text.fontSharedMaterial = skin.textMaterial;
    }

    /// <summary>
    /// Chữ trắng viền đen (đọc được trên ảnh nền / bản đồ): font + material preset viền đen của skin.
    /// Thiếu preset thì tự bật viền trên material riêng của chữ (tốn thêm một material cho mỗi chữ).
    /// </summary>
    public static void StyleOutlined(TMP_Text text, bool title = false)
    {
        if (text == null)
            return;
        StyleText(text, OnAccent, title);
        UISkin skin = Instance;
        Material preset = skin != null ? (title ? skin.titleFontOutline : skin.bodyFontOutline) : null;
        if (preset != null)
        {
            text.fontSharedMaterial = preset;
            return;
        }
        text.outlineColor = Color.black;
        text.outlineWidth = 0.45f;
    }

    /// <summary>Đổi màu theo trạng thái nút về dạng tint nhẹ (sprite đã mang màu).</summary>
    public static void SetButtonTint(Selectable selectable)
    {
        if (selectable == null)
            return;
        ColorBlock colors = selectable.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.12f, 1.08f, 0.95f, 1f);
        colors.pressedColor = new Color(0.78f, 0.74f, 0.66f, 1f);
        colors.selectedColor = Color.white;
        colors.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.7f);
        colors.colorMultiplier = 1f;
        selectable.colors = colors;
    }
}
