using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Cửa sổ Cài đặt theo Mockup_SettingDisplay / SettingAudio / SettingSupport: tab dọc bên trái (Hiển thị / Âm thanh /
/// Trò chơi / Hỗ trợ / Điều khiển), mỗi tuỳ chọn là một thẻ hàng, nút "Khôi phục mặc định" dưới các hàng.
/// Lưu bằng PlayerPrefs. Prefab: Popups/SettingsPopup.prefab (dùng ở cả Home lẫn màn chơi).
/// </summary>
public class SettingsPopup : BasePopup
{
    public const string PrefVSync = "Settings.VSync";
    public const string PrefFpsLimit = "Settings.FpsLimit";
    private const int DefaultFps = 60;

    [Header("Cài đặt")]
    [SerializeField] private Button btnClose;
    [SerializeField] private Button[] tabs;
    [SerializeField] private RectTransform[] pages;
    [SerializeField] private TMP_Dropdown ddResolution;
    [SerializeField] private Toggle chkWindowed;
    [SerializeField] private Toggle chkFullscreen;
    [SerializeField] private Toggle chkVSync;
    [SerializeField] private Slider sldFps;
    [SerializeField] private Slider sldMaster;
    [SerializeField] private Slider sldMusic;
    [SerializeField] private Slider sldSfx;
    [SerializeField] private Slider sldAmbient;
    [SerializeField] private Button btnTutorial;
    [SerializeField] private Button[] btnRestores;   // mỗi trang có tuỳ chọn một nút

    private int _currentTab;
    private readonly List<Resolution> _resolutions = new List<Resolution>();

    public static void Open() => PopupManager.Show<SettingsPopup>();

    public static void CloseIfOpen() => PopupManager.Hide<SettingsPopup>();

    public static bool AnyOpen => PopupManager.IsOpen<SettingsPopup>();

    /// <summary>Áp V-Sync / giới hạn FPS đã lưu ngay khi game khởi động.</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    public static void ApplySavedDisplaySettings()
    {
        QualitySettings.vSyncCount = PlayerPrefs.GetInt(PrefVSync, 0);
#if UNITY_WEBGL && !UNITY_EDITOR
        // Web: chưa tự chọn giới hạn thì để trình duyệt điều phối khung hình (requestAnimationFrame), mượt hơn ép 60
        if (!PlayerPrefs.HasKey(PrefFpsLimit))
        {
            Application.targetFrameRate = -1;
            return;
        }
#endif
        Application.targetFrameRate = PlayerPrefs.GetInt(PrefFpsLimit, DefaultFps);
    }

    protected override void Awake()
    {
        base.Awake();
        if (btnClose != null) btnClose.onClick.AddListener(Hide);
        for (int i = 0; i < tabs.Length; i++)
        {
            int index = i;
            tabs[i].onClick.AddListener(() => SelectTab(index));
        }

        ddResolution.onValueChanged.AddListener(OnResolutionChanged);
        chkWindowed.onValueChanged.AddListener(v => { if (v) SetFullscreen(false); else chkWindowed.SetIsOnWithoutNotify(true); });
        chkFullscreen.onValueChanged.AddListener(v => { if (v) SetFullscreen(true); else chkFullscreen.SetIsOnWithoutNotify(true); });
        chkVSync.onValueChanged.AddListener(SetVSync);

        BindSlider(sldFps, v => Mathf.RoundToInt(v).ToString(), SetFps);
        BindSlider(sldMaster, Percent, v => SetVolume(MusicManager.PrefMaster, v));
        BindSlider(sldMusic, Percent, v => SetVolume(MusicManager.PrefMusic, v));
        BindSlider(sldSfx, Percent, v => SetVolume(MusicManager.PrefSfx, v));
        if (sldAmbient != null)
            BindSlider(sldAmbient, Percent, v => SetVolume(MusicManager.PrefAmbient, v));

        btnTutorial.onClick.AddListener(ReplayTutorial);
        if (btnRestores != null)
            foreach (Button b in btnRestores)
                if (b != null) b.onClick.AddListener(AskRestoreDefaults);
    }

    // Mockup: số trên núm không kèm "%" (thang 0-100)
    private static string Percent(float v) => Mathf.RoundToInt(v).ToString();

    /// <summary>Nhãn giá trị nổi trên núm (Handle/Bubble/Value) cập nhật theo slider, rồi mới tới hành động.</summary>
    private static void BindSlider(Slider slider, Func<float, string> format, UnityEngine.Events.UnityAction<float> onChange)
    {
        TMP_Text bubble = slider.handleRect != null ? slider.handleRect.Find("Bubble/Value")?.GetComponent<TMP_Text>() : null;
        if (bubble != null)
            slider.onValueChanged.AddListener(v => bubble.text = format(v));
        slider.onValueChanged.AddListener(onChange);
    }

    public override void Show()
    {
        base.Show();
        Refresh();
        SelectTab(_currentTab);
    }

    // ==========================================
    // GIÁ TRỊ
    // ==========================================

    private void Refresh()
    {
        chkWindowed.SetIsOnWithoutNotify(!Screen.fullScreen);
        chkFullscreen.SetIsOnWithoutNotify(Screen.fullScreen);
        chkVSync.SetIsOnWithoutNotify(QualitySettings.vSyncCount > 0);
        SetSliderSilently(sldFps, PlayerPrefs.GetInt(PrefFpsLimit, DefaultFps), v => Mathf.RoundToInt(v).ToString());
        SetSliderSilently(sldMaster, MusicManager.MasterVolume * 100f, Percent);
        SetSliderSilently(sldMusic, MusicManager.MusicVolume * 100f, Percent);
        SetSliderSilently(sldSfx, MusicManager.SfxVolume * 100f, Percent);
        if (sldAmbient != null)
            SetSliderSilently(sldAmbient, MusicManager.AmbientVolume * 100f, Percent);
        RefreshResolutions();
    }

    private static void SetSliderSilently(Slider slider, float value, Func<float, string> format)
    {
        slider.SetValueWithoutNotify(value);
        TMP_Text bubble = slider.handleRect != null ? slider.handleRect.Find("Bubble/Value")?.GetComponent<TMP_Text>() : null;
        if (bubble != null)
            bubble.text = format(slider.value);
    }

    private void RefreshResolutions()
    {
        _resolutions.Clear();
        var options = new List<string>();
        int current = 0;
        foreach (Resolution r in Screen.resolutions)
        {
            string label = $"{r.width} x {r.height}";
            if (options.Contains(label))
                continue;
            if (r.width == Screen.width && r.height == Screen.height)
                current = options.Count;
            options.Add(label);
            _resolutions.Add(r);
        }
        if (options.Count == 0)
        {
            options.Add($"{Screen.width} x {Screen.height}");
            _resolutions.Add(new Resolution { width = Screen.width, height = Screen.height });
        }

        ddResolution.ClearOptions();
        ddResolution.AddOptions(options);
        ddResolution.SetValueWithoutNotify(current);
        ddResolution.RefreshShownValue();
    }

    private void OnResolutionChanged(int index)
    {
        if ((uint)index >= (uint)_resolutions.Count)
            return;
        Resolution r = _resolutions[index];
        Screen.SetResolution(r.width, r.height, Screen.fullScreenMode);
    }

    private void SetFullscreen(bool fullscreen)
    {
        Screen.fullScreen = fullscreen;
        chkWindowed.SetIsOnWithoutNotify(!fullscreen);
        chkFullscreen.SetIsOnWithoutNotify(fullscreen);
    }

    private static void SetVSync(bool on)
    {
        QualitySettings.vSyncCount = on ? 1 : 0;
        PlayerPrefs.SetInt(PrefVSync, on ? 1 : 0);
        PlayerPrefs.Save();
    }

    private static void SetFps(float value)
    {
        int fps = Mathf.RoundToInt(value);
        Application.targetFrameRate = fps;
        PlayerPrefs.SetInt(PrefFpsLimit, fps);
        PlayerPrefs.Save();
    }

    private static void SetVolume(string key, float percent)
    {
        PlayerPrefs.SetFloat(key, Mathf.Clamp01(percent / 100f));
        PlayerPrefs.Save();
        AudioListener.volume = MusicManager.MasterVolume;
        if (MusicManager.Instance != null)
            MusicManager.Instance.ApplyVolumes();
    }

    private void AskRestoreDefaults()
    {
        ConfirmDialog.AskRestore(RestoreDefaults);
    }

    private void RestoreDefaults()
    {
        PlayerPrefs.DeleteKey(MusicManager.PrefMaster);
        PlayerPrefs.DeleteKey(MusicManager.PrefMusic);
        PlayerPrefs.DeleteKey(MusicManager.PrefSfx);
        PlayerPrefs.DeleteKey(MusicManager.PrefAmbient);
        PlayerPrefs.DeleteKey(PrefVSync);
        PlayerPrefs.DeleteKey(PrefFpsLimit);
        PlayerPrefs.Save();

        ApplySavedDisplaySettings();
        Screen.fullScreen = true;
        AudioListener.volume = MusicManager.MasterVolume;
        if (MusicManager.Instance != null)
            MusicManager.Instance.ApplyVolumes();
        Refresh();
    }

    private void ReplayTutorial()
    {
        // Tutorial chỉ chạy ở ván mới (cần đứng ở tháng 1, chưa có dân) -> bật lại cho ván mới kế tiếp
        PlayerPrefs.SetInt(TutorialRules.PrefDone, 0);
        PlayerPrefs.Save();
        NotificationFeed.Show("Hướng dẫn sẽ chạy ở ván mới", NoticeLevel.Info, "tutorial-replay");
        Hide();
    }

    private void SelectTab(int index)
    {
        _currentTab = index;
        for (int i = 0; i < tabs.Length; i++)
        {
            bool on = i == index;
            UIWidgets.SetTabSelected(tabs[i], on);
            pages[i].gameObject.SetActive(on);
        }
    }
}
