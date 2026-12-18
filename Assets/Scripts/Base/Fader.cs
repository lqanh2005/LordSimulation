using UnityEngine;
using System.Collections;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Hiệu ứng chuyển scene: màn che tối phủ dần → load scene mới (async) → màn che tan.
/// Không còn màn logo + 3 hình thoi "đang tải" (bỏ 17/12/2026 theo yêu cầu).
/// Tạo bởi Initiate.Fade; chạy bằng thời gian unscaled.
/// </summary>
public class Fader : MonoBehaviour
{
    [HideInInspector]
    public bool start = false;
    [HideInInspector]
    public float fadeDamp = 0.0f;
    [HideInInspector]
    public string fadeScene;
    [HideInInspector]
    public float alpha = 0.0f;
    [HideInInspector]
    public Color fadeColor;
    [HideInInspector]
    public bool isFadeIn = false;

    // Màu màn che theo theme UI (khi gọi với màu đen mặc định)
    private static readonly Color ThemeCurtain = new Color32(0x14, 0x13, 0x12, 0xFF);

    const float LoadTimeoutSeconds = 10f;

    CanvasGroup myCanvas;
    Image bg;
    bool startedLoading = false;

    public void InitiateFader()
    {
        DontDestroyOnLoad(gameObject);
        myCanvas = GetComponent<CanvasGroup>();
        if (myCanvas == null)
            myCanvas = gameObject.AddComponent<CanvasGroup>();

        CanvasScaler scaler = GetComponent<CanvasScaler>();
        if (scaler == null)
            scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        bg = GetComponent<Image>();
        if (bg == null)
            bg = gameObject.AddComponent<Image>();
        bg.color = fadeColor == Color.black ? ThemeCurtain : fadeColor;

        alpha = 0f;
        isFadeIn = false;
        startedLoading = false;
        myCanvas.alpha = 0f;
        myCanvas.blocksRaycasts = true;
        StartCoroutine(FadeIt());
    }

    IEnumerator FadeIt()
    {
        while (!start)
            yield return null;

        float duration = fadeDamp > 0f ? 1f / fadeDamp : 0.5f;

        // 1. Màn che phủ dần
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / duration);
            alpha = EaseInOut(k);
            myCanvas.alpha = alpha;
            yield return null;
        }
        alpha = 1f;
        myCanvas.alpha = 1f;

        // 2. Load scene mới (async)
        if (!startedLoading)
        {
            startedLoading = true;
            if (Application.CanStreamedLevelBeLoaded(fadeScene))
            {
                AsyncOperation op = SceneManager.LoadSceneAsync(fadeScene);
                float waited = 0f;
                while (op != null && !op.isDone && waited < LoadTimeoutSeconds)
                {
                    waited += Time.unscaledDeltaTime;
                    yield return null;
                }
                if (waited >= LoadTimeoutSeconds)
                    Debug.LogWarning($"[Fader] Chờ load scene '{fadeScene}' quá {LoadTimeoutSeconds}s, tự mở màn.");
            }
            else
            {
                // Scene sai tên / chưa có trong Build Settings: mở màn lại để không kẹt Initiate.IsFading
                Debug.LogError($"[Fader] Không thể load scene '{fadeScene}'.");
            }
        }
        isFadeIn = true;

        // 3. Màn che tan
        t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            alpha = 1f - EaseInOut(Mathf.Clamp01(t / duration));
            myCanvas.alpha = alpha;
            yield return null;
        }

        start = false;
        Initiate.DoneFading();
        Destroy(gameObject);
    }

    static float EaseInOut(float x) => x < 0.5f ? 4f * x * x * x : 1f - Mathf.Pow(-2f * x + 2f, 3f) / 2f;
}
