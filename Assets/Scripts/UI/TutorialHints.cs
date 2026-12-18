using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Hướng dẫn chơi lần đầu: một dòng gợi ý dưới thanh tài nguyên, tự chuyển bước khi người chơi làm xong
/// (đi đúng MVP Flow trong GDD 5.3). Bỏ qua được; xem lại từ Cài đặt. Trạng thái lưu PlayerPrefs.
/// Prefab: Popups/TutorialHints.prefab (sinh sẵn đầu màn chơi; root là dải gợi ý).
/// </summary>
public class TutorialHints : BasePopup
{
    private const string PrefStep = "tutorial.step";
    private const float CheckInterval = 0.5f;

    private struct Step
    {
        public string text;
        public Func<TutorialHints, bool> done;
    }

    [Header("Hướng dẫn")]
    [SerializeField] private TextMeshProUGUI txtHint;
    [SerializeField] private Button btnSkip;

    private Step[] _steps;
    private int _step;
    private float _nextCheck;
    private PlayerContain _contain;
    private bool _gateOpened;

    /// <summary>
    /// Bắt đầu lại từ bước đầu (nút "Xem lại hướng dẫn" trong Cài đặt). Ở Home chỉ đặt lại PlayerPrefs,
    /// vào màn chơi sẽ hiện từ bước 1.
    /// </summary>
    public static void Restart()
    {
        PlayerPrefs.SetInt(PrefStep, 0);
        PlayerPrefs.Save();
        TutorialHints hints = PopupManager.Find<TutorialHints>();
        if (hints == null)
            return;
        hints._step = 0;
        hints._gateOpened = false;
        hints.Refresh();
    }

    protected override void Awake()
    {
        base.Awake();
        if (btnSkip != null)
            btnSkip.onClick.AddListener(Skip);

        _steps = new[]
        {
            new Step { text = "Người tị nạn đang chờ ở Cổng. Bấm <b>G</b> để kiểm duyệt: Cho vào / Từ chối / Cách ly.",
                       done = t => t._gateOpened },
            new Step { text = "Dân cần chỗ ở, vô gia cư sẽ chết rét mùa đông. Bấm <b>1</b> (Nhà ở) và xây Lều tạm hoặc Nhà dân.",
                       done = t => t.HasBuilding(b => ResidentAssignmentRules.IsNormalHousing(b.buildingType)) },
            new Step { text = "Cần lương thực: bấm <b>3</b> (Nông nghiệp) xây Nông trại rồi bấm vào nó để chọn trồng Lúa.",
                       done = t => t.HasBuilding(b => b.buildingType == BuildingType.Farm && b.cropType != CropType.None) },
            new Step { text = "Gỗ để xây, than để sưởi mùa đông: bấm <b>2</b> (Sản xuất) xây Trại gỗ và Mỏ.",
                       done = t => t.HasBuilding(b => b.buildingType == BuildingType.LumberCamp || b.buildingType == BuildingType.Mine) },
            new Step { text = "Bấm <b>T</b> mở Cây nghiên cứu. Nghiên cứu <b>Bộ luật</b> để ban hành Sắc lệnh, <b>Khám sơ bộ</b> để xem thêm hồ sơ người tị nạn.",
                       done = t => t._contain != null && t._contain.researchManager != null
                                   && t._contain.researchManager.CurrentResearch != ResearchID.None
                                   || t.ResearchDone() },
            new Step { text = "Nghiên cứu xong <b>Bộ luật</b> thì bấm <b>E</b> đặt Sắc lệnh để gợi ý quyết định ở Cổng (tối đa 3 sắc lệnh).",
                       done = t => t._contain != null && t._contain.edictManager != null && t._contain.edictManager.activeCount > 0
                                   || t.Month() >= 10 || t.Year() >= 2 },
            new Step { text = "Mục tiêu: sống qua mùa đông đầu (tháng 10-12) với ≥20 dân. Tích trữ than & lương thực! (Space: dừng, Tab: tốc độ)",
                       done = t => t.Month() >= 10 || t.Year() >= 2 },
        };

        _step = Mathf.Clamp(PlayerPrefs.GetInt(PrefStep, 0), 0, _steps.Length);
    }

    private void OnEnable()
    {
        GameEvents.Listen(EventID.ImmigrationQueueChanged, OnGateUsed);
    }

    private void OnDisable()
    {
        GameEvents.Unlisten(EventID.ImmigrationQueueChanged, OnGateUsed);
    }

    private void OnGateUsed(object param)
    {
        // Mở bàn kiểm duyệt (kể cả bằng chuột vào Cổng) hoặc đã xử lý một người
        if (PopupManager.IsOpen<ImmigrationPopupUI>())
            _gateOpened = true;
    }

    private void Start()
    {
        _contain = FindFirstObjectByType<PlayerContain>();
        Refresh();
    }

    private void Update()
    {
        if (_step >= _steps.Length || Time.unscaledTime < _nextCheck)
            return;
        _nextCheck = Time.unscaledTime + CheckInterval;

        if (!_gateOpened)
        {
            _gateOpened = PopupManager.IsOpen<ImmigrationPopupUI>();
        }

        if (_steps[_step].done(this))
        {
            _step++;
            PlayerPrefs.SetInt(PrefStep, _step);
            PlayerPrefs.Save();
            Refresh();
        }
    }

    private void Skip()
    {
        _step = _steps.Length;
        PlayerPrefs.SetInt(PrefStep, _step);
        PlayerPrefs.Save();
        Refresh();
    }

    private void Refresh()
    {
        bool show = _step < _steps.Length;
        if (show)
        {
            txtHint.text = $"<b>Hướng dẫn {_step + 1}/{_steps.Length}:</b> {_steps[_step].text}";
            if (!IsOpen)
                Show();
        }
        else if (IsOpen)
        {
            Hide();
        }
    }

    // ===== Điều kiện =====

    private bool HasBuilding(Func<BuildingData, bool> match)
    {
        BuildingManager buildings = _contain != null ? _contain.buildingManager : null;
        if (buildings == null)
            return false;
        for (int i = 0; i < buildings.activeCount; i++)
        {
            if (match(buildings.GetBuildingRef(i)))
                return true;
        }
        return false;
    }

    private bool ResearchDone() =>
        _contain != null && _contain.researchManager != null && _contain.researchManager.CompletedCount > 0;

    private int Month() => _contain != null && _contain.globalSystemManager != null
        ? _contain.globalSystemManager.GetGlobalDataRef().currentMonth : 1;

    private int Year() => _contain != null && _contain.globalSystemManager != null
        ? _contain.globalSystemManager.GetGlobalDataRef().currentYear : 1;
}
