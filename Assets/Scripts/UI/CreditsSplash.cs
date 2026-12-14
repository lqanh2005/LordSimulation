using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Màn credit nhóm thực hiện, hiện ngay sau splash Unity khi mở game (AppLoadingState).
/// Nền tối → chữ hiện dần → giữ → mờ đi, lộ ra màn Loading phía sau. Dữ liệu vẫn nạp ngầm trong lúc này.
/// Click / phím bất kỳ để bỏ qua. Dựng UI lúc chạy, không cần sửa scene.
/// </summary>
public class CreditsSplash : MonoBehaviour
{
    // Danh sách thành viên (sửa ở đây)
    private static readonly string[] Lines =
    {
        "A project for BGP",
        "",
        "Lê Quốc Anh - B23DCPT012",
        "Nguyễn Đình Thi - B23DCPT295",
        "Võ Hoài Nam - B23DCPT227",
    };

    private const float FadeInSeconds = 0.8f;
    private const float HoldSeconds = 2.5f;
    private const float FadeOutSeconds = 0.8f;
    private const float SkipAfterSeconds = 0.3f; // tránh lỡ tay bỏ qua ngay khi vừa hiện

    private static readonly Color Background = new Color32(0x14, 0x13, 0x12, 0xFF);
    private static readonly Color TextColor = new Color32(0xF3, 0xE6, 0xBC, 0xFF);

    public static bool IsShowing { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        IsShowing = false;
    }

    private CanvasGroup root;
    private CanvasGroup textGroup;
    private bool skipRequested;

    public static void Show()
    {
        if (IsShowing)
            return;
        IsShowing = true;

        GameObject go = new GameObject("CreditsSplash", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler),
            typeof(GraphicRaycaster), typeof(CanvasGroup), typeof(Image));
        go.AddComponent<CreditsSplash>().Build();
    }

    private void Build()
    {
        Canvas canvas = GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30000; // phủ lên màn Loading

        CanvasScaler scaler = GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        Image bg = GetComponent<Image>();
        bg.color = Background;
        bg.raycastTarget = true; // chặn click xuống màn Loading

        root = GetComponent<CanvasGroup>();
        root.alpha = 1f;
        root.blocksRaycasts = true;

        GameObject textGo = new GameObject("Names", typeof(RectTransform), typeof(CanvasGroup), typeof(TextMeshProUGUI));
        RectTransform rt = (RectTransform)textGo.transform;
        rt.SetParent(transform, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(1400f, 400f);

        TextMeshProUGUI text = textGo.GetComponent<TextMeshProUGUI>();
        text.text = string.Join("\n", Lines);
        text.fontSize = 44f;
        text.lineSpacing = 20f;
        text.alignment = TextAlignmentOptions.Left;
        text.color = TextColor;
        text.raycastTarget = false;
        text.enableWordWrapping = false;
        UISkin skin = UISkin.Instance;
        if (skin != null && skin.bodyFont != null)
            text.font = skin.bodyFont;

        // Căn khối chữ ra giữa nhưng các dòng thẳng lề trái như mẫu
        text.ForceMeshUpdate();
        rt.sizeDelta = new Vector2(text.preferredWidth + 4f, text.preferredHeight + 4f);

        textGroup = textGo.GetComponent<CanvasGroup>();
        textGroup.alpha = 0f;

        StartCoroutine(Run());
    }

    private void Update()
    {
        if (skipRequested)
            return;
        bool pressed = (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
            || (Mouse.current != null && (Mouse.current.leftButton.wasPressedThisFrame || Mouse.current.rightButton.wasPressedThisFrame));
        if (pressed)
            skipRequested = true;
    }

    private IEnumerator Run()
    {
        float t = 0f;
        float shown = 0f;

        // Chữ hiện dần
        while (t < FadeInSeconds && !CanSkip(shown))
        {
            t += Time.unscaledDeltaTime;
            shown += Time.unscaledDeltaTime;
            textGroup.alpha = Smooth(t / FadeInSeconds);
            yield return null;
        }
        textGroup.alpha = 1f;

        // Giữ
        t = 0f;
        while (t < HoldSeconds && !CanSkip(shown))
        {
            t += Time.unscaledDeltaTime;
            shown += Time.unscaledDeltaTime;
            yield return null;
        }

        // Cả màn mờ đi, lộ màn Loading
        root.blocksRaycasts = false;
        IsShowing = false; // cho phép Loading chạy tiếp ngay khi bắt đầu mờ
        t = 0f;
        while (t < FadeOutSeconds)
        {
            t += Time.unscaledDeltaTime;
            root.alpha = 1f - Smooth(t / FadeOutSeconds);
            yield return null;
        }

        Destroy(gameObject);
    }

    private bool CanSkip(float shown) => skipRequested && shown >= SkipAfterSeconds;

    private static float Smooth(float x)
    {
        x = Mathf.Clamp01(x);
        return x * x * (3f - 2f * x);
    }

    private void OnDestroy()
    {
        IsShowing = false;
    }
}
