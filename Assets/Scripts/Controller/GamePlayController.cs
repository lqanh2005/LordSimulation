#if UNITY_EDITOR
using Sirenix.OdinInspector;
#endif
using UnityEngine;

public class GamePlayController : Singleton<GamePlayController>
{
    public PlayerContain playerContain;
    public GameScene scene;

    private StateMachine<GamePlayController, GamePlayStateID> stateMachine;

    public GamePlayStateID State => stateMachine != null ? stateMachine.CurrentId : GamePlayStateID.None;
    public GlobalSystemManager GlobalSystem => playerContain != null ? playerContain.globalSystemManager : null;

    protected override void OnAwake()
    {
        stateMachine = new StateMachine<GamePlayController, GamePlayStateID>(this);
        stateMachine.Register(GamePlayStateID.Init, new GamePlayInitState());
        stateMachine.Register(GamePlayStateID.Playing, new GamePlayPlayingState());
        stateMachine.Register(GamePlayStateID.Paused, new GamePlayPausedState());
        stateMachine.Register(GamePlayStateID.GameOver, new GamePlayOverState());
        stateMachine.Register(GamePlayStateID.Victory, new GamePlayVictoryState());
        stateMachine.StateChanged += OnStateChanged;
    }

    private void OnEnable()
    {
        GameEvents.Unlisten(EventID.LoadCompleted, OnLoadCompleted);
        GameEvents.Listen(EventID.LoadCompleted, OnLoadCompleted);
    }

    private void OnDisable()
    {
        GameEvents.Unlisten(EventID.LoadCompleted, OnLoadCompleted);
    }

    private void Start()
    {
        stateMachine?.ChangeState(GamePlayStateID.Init);
    }

    private void Update()
    {
        stateMachine?.Tick(Time.unscaledDeltaTime);
    }

    public bool IsIn(GamePlayStateID id) => stateMachine != null && stateMachine.IsIn(id);

    public bool ChangeState(GamePlayStateID id) => stateMachine != null && stateMachine.ChangeState(id);

    public void Pause()
    {
        if (IsIn(GamePlayStateID.Playing))
            ChangeState(GamePlayStateID.Paused);
    }

    public void Resume()
    {
        if (IsIn(GamePlayStateID.Paused))
            ChangeState(GamePlayStateID.Playing);
    }

    public GameSpeed ResolveSaveSpeed(GameSpeed current)
    {
        if (!IsIn(GamePlayStateID.Paused))
            return current;

        GamePlayPausedState paused = stateMachine.GetState<GamePlayPausedState>(GamePlayStateID.Paused);
        return paused != null ? paused.SpeedBeforePause : current;
    }

    public GameOverReason LastGameOverReason { get; private set; }

    public void TriggerGameOver(GameOverReason reason)
    {
        if (IsIn(GamePlayStateID.Init) || IsIn(GamePlayStateID.GameOver))
            return;

        LastGameOverReason = reason;
        ChangeState(GamePlayStateID.GameOver);
    }

    /// <summary>Đạt mục tiêu MVP: đánh dấu đã thắng (lưu vào save) và mở popup chiến thắng.</summary>
    public void TriggerVictory()
    {
        if (!IsIn(GamePlayStateID.Playing) && !IsIn(GamePlayStateID.Paused))
            return;

        GlobalSystemManager global = GlobalSystem;
        if (global != null)
            global.GetGlobalDataRef().victoryAchieved = true;

        ChangeState(GamePlayStateID.Victory);
    }

    /// <summary>Chơi tiếp sau khi thắng (endless).</summary>
    public void ContinueAfterVictory()
    {
        if (IsIn(GamePlayStateID.Victory))
            ChangeState(GamePlayStateID.Playing);
    }

    /// <summary>Ván này bắt đầu bằng tutorial (TutorialDirector đọc để dẫn bước).</summary>
    public bool TutorialStarted { get; private set; }

    public bool InitializeSession()
    {
        if (playerContain == null)
        {
            Debug.LogError("[GamePlayController] Chưa gán PlayerContain.");
            return false;
        }

        GameController app = GameController.Instance;
        GameStartMode mode = app != null ? app.ConsumeStartMode() : GameStartMode.Auto;
        SaveLoadManager saveLoad = app != null ? app.saveLoadManager : null;
        bool loadSave = mode != GameStartMode.NewGame && saveLoad != null && saveLoad.HasSaveFile();

        ResidentSocialSystem.ResetStats();
        EconomySystem.ResetStatics();
        EmergencyOrders.ResetStatics();

        if (!loadSave)
            playerContain.globalSystemManager.InitializeNewGame();

        playerContain.Init();

        bool isNewGame = !loadSave;
        if (loadSave && !saveLoad.LoadGame())
        {
            playerContain.globalSystemManager.InitializeNewGame();
            isNewGame = true;
        }

        // Tutorial ván mới: dân khởi đầu chưa sinh (bước 2 mới đi từ Cổng vào), tháng đứng ở 9h sáng
        bool forceTutorial = TutorialState.ForceNextRun;
        TutorialState.ForceNextRun = false;
        TutorialStarted = isNewGame && TutorialRules.ShouldRun(
            mode, PlayerPrefs.GetInt(TutorialRules.PrefDone, 0) == 1, forceTutorial);

        if (TutorialStarted)
        {
            TutorialState.Active = TutorialState.FreezeMonth = TutorialState.FreeBuild = true;
            playerContain.globalSystemManager.GetGlobalDataRef().timeTickProgress = TutorialRules.FrozenMonthProgress;
        }
        else if (isNewGame)
            playerContain.residentManager.SpawnStartingResidents();

        return true;
    }

    private void OnLoadCompleted(object param)
    {
        if (IsIn(GamePlayStateID.GameOver) || IsIn(GamePlayStateID.Victory))
        {
            ChangeState(GamePlayStateID.Playing);
            return;
        }

        if (!IsIn(GamePlayStateID.Paused))
            return;

        GamePlayPausedState paused = stateMachine.GetState<GamePlayPausedState>(GamePlayStateID.Paused);
        if (paused != null)
            paused.CaptureAndPause(this);
    }

    private void OnStateChanged(GamePlayStateID from, GamePlayStateID to)
    {
        GameEvents.Post(EventID.GamePlayStateChanged, new GamePlayStateChangedPayload { from = from, to = to });
    }

#if UNITY_EDITOR
    // ==========================================
    // TEST CƯ DÂN (chỉ Editor, bấm trong Play mode) — logic ở ResidentStressTest
    // ==========================================

    [System.NonSerialized, ShowInInspector, BoxGroup("Test cư dân"), LabelText("Số cư dân"), PropertyRange(1, 5000)]
    private int testCount = 200;

    [System.NonSerialized, ShowInInspector, BoxGroup("Test cư dân"), LabelText("Hiện hình tất cả (bỏ giới hạn)")]
    private bool testShowAll;

    [System.NonSerialized, ShowInInspector, BoxGroup("Test cư dân"), LabelText("Đủ lứa tuổi (trẻ em / người già)")]
    private bool testMixedAges = true;

    [System.NonSerialized, ShowInInspector, BoxGroup("Test cư dân"), LabelText("Toàn người khoẻ mạnh")]
    private bool testHealthy = true;

    [System.NonSerialized, ShowInInspector, BoxGroup("Test cư dân"), LabelText("Cấp đủ lương thực + than")]
    private bool testFeed = true;

    [ShowInInspector, BoxGroup("Test cư dân"), LabelText("Dân đi tự do (bỏ lịch đi làm / về nhà)"), EnableIf(nameof(CanTest))]
    private bool TestFreeRoam
    {
        get => Application.isPlaying && playerContain != null && playerContain.residentManager != null
               && playerContain.residentManager.DebugFreeRoam;
        set
        {
            if (CanTest)
                playerContain.residentManager.DebugFreeRoam = value;
        }
    }

    [ShowInInspector, BoxGroup("Test cư dân"), LabelText("Tốc độ đi bộ"), PropertyRange(0.1f, 5f), EnableIf(nameof(CanTest))]
    private float TestWalkSpeed
    {
        get => playerContain != null && playerContain.residentManager != null ? playerContain.residentManager.CommuteSpeed : 0.8f;
        set
        {
            if (CanTest)
                playerContain.residentManager.CommuteSpeed = value;
        }
    }

    private bool CanTest => Application.isPlaying && playerContain != null && IsIn(GamePlayStateID.Playing);

    [BoxGroup("Test cư dân"), Button("Spawn cư dân", ButtonSizes.Large), EnableIf(nameof(CanTest))]
    public void TestSpawnResidents()
    {
        ResidentManager rm = playerContain.residentManager;
        if (testShowAll)
            rm.MaxVisualAgents = Mathf.Max(rm.MaxVisualAgents, rm.activeCount + testCount);

        var sw = System.Diagnostics.Stopwatch.StartNew();
        int added = ResidentStressTest.Spawn(playerContain, testCount, testMixedAges, testHealthy);
        ResidentStressTest.Reassign(playerContain);
        sw.Stop();
        if (testFeed)
            ResidentStressTest.FeedEveryone(playerContain);
        Debug.Log($"[Test cư dân] Spawn {added} người trong {sw.Elapsed.TotalMilliseconds:0.0} ms. Dân {rm.activeCount}, hình {rm.ActiveVisuals.Count}/{rm.MaxVisualAgents}.");
    }

    [BoxGroup("Test cư dân"), Button("Xây khu nhà + chỗ làm mẫu"), EnableIf(nameof(CanTest))]
    public void TestBuildTown(int moiLoai = 2) =>
        Debug.Log("[Test cư dân] " + ResidentStressTest.BuildTown(playerContain, moiLoai));

    [BoxGroup("Test cư dân"), Button("Tua 1 tháng"), EnableIf(nameof(CanTest))]
    public void TestAdvanceMonth()
    {
        if (testFeed)
            ResidentStressTest.FeedEveryone(playerContain);
        var sw = System.Diagnostics.Stopwatch.StartNew();
        playerContain.globalSystemManager.DebugAdvanceMonth();
        Debug.Log($"[Test cư dân] Tính 1 tháng: {sw.Elapsed.TotalMilliseconds:0.0} ms.");
    }

    [BoxGroup("Test cư dân"), Button("Kiểm tra logic", ButtonSizes.Large), EnableIf(nameof(CanTest))]
    public void TestValidateLogic()
    {
        string report = ResidentStressTest.Validate(playerContain, out int errors);
        if (errors > 0)
            Debug.LogError(report);
        else
            Debug.Log(report);
    }

    [BoxGroup("Test cư dân"), Button("Đo hiệu năng (50 → 2000 người)", ButtonSizes.Large), EnableIf(nameof(CanTest))]
    public void TestBenchmark() =>
        StartCoroutine(ResidentStressTest.Benchmark(playerContain, new[] { 50, 100, 200, 500, 1000, 2000 }, testShowAll, 4f, Debug.Log));

    [BoxGroup("Test cư dân"), Button("Xoá cư dân test"), EnableIf(nameof(CanTest))]
    public void TestClearResidents() =>
        Debug.Log($"[Test cư dân] Đã xoá {ResidentStressTest.Clear(playerContain)} cư dân test.");

    // ==========================================
    // TEST TẢI TỐI ĐA: lấp kín công trình + dân tới giới hạn rồi đo lag
    // ==========================================

    [System.NonSerialized, ShowInInspector, BoxGroup("Test tải tối đa"), LabelText("Số công trình tối đa"), PropertyRange(1, BuildingManager.MAX_BUILDINGS)]
    private int maxLoadBuildings = BuildingManager.MAX_BUILDINGS;

    [System.NonSerialized, ShowInInspector, BoxGroup("Test tải tối đa"), LabelText("Số cư dân tối đa"), PropertyRange(1, ResidentManager.MAX_RESIDENTS)]
    private int maxLoadResidents = ResidentManager.MAX_RESIDENTS;

    [System.NonSerialized, ShowInInspector, BoxGroup("Test tải tối đa"), LabelText("Hiện hình toàn bộ cư dân")]
    private bool maxLoadShowAll = true;

    [System.NonSerialized, ShowInInspector, BoxGroup("Test tải tối đa"), LabelText("Thời gian đo (giây)"), PropertyRange(2f, 30f)]
    private float maxLoadSeconds = 5f;

    [BoxGroup("Test tải tối đa"), Button("Spawn TỐI ĐA (công trình + cư dân) rồi đo lag", ButtonSizes.Gigantic), GUIColor(1f, 0.6f, 0.3f), EnableIf(nameof(CanTest))]
    public void TestMaxLoad()
    {
        TestFillBuildings();
        TestSpawnMaxResidents();
        TestMeasureLag();
    }

    [BoxGroup("Test tải tối đa"), Button("Chỉ lấp kín công trình"), EnableIf(nameof(CanTest))]
    public void TestFillBuildings() =>
        Debug.Log("[Test tải tối đa] " + ResidentStressTest.FillMapWithBuildings(playerContain, maxLoadBuildings, out _));

    [BoxGroup("Test tải tối đa"), Button("Chỉ spawn cư dân tối đa"), EnableIf(nameof(CanTest))]
    public void TestSpawnMaxResidents()
    {
        ResidentManager rm = playerContain.residentManager;
        int target = Mathf.Min(maxLoadResidents, ResidentManager.MAX_RESIDENTS);
        if (maxLoadShowAll)
            rm.MaxVisualAgents = Mathf.Max(rm.MaxVisualAgents, target);

        var sw = System.Diagnostics.Stopwatch.StartNew();
        int added = ResidentStressTest.Spawn(playerContain, Mathf.Max(0, target - rm.activeCount), true, true);
        ResidentStressTest.Reassign(playerContain);
        sw.Stop();
        ResidentStressTest.FeedEveryone(playerContain);
        Debug.Log($"[Test tải tối đa] Spawn {added} người trong {sw.Elapsed.TotalMilliseconds:0} ms. Dân {rm.activeCount}/{ResidentManager.MAX_RESIDENTS}, hình {rm.ActiveVisuals.Count}/{rm.MaxVisualAgents}.");
    }

    [BoxGroup("Test tải tối đa"), Button("Đo lag với số dân hiện tại", ButtonSizes.Large), EnableIf(nameof(CanTest))]
    public void TestMeasureLag() =>
        StartCoroutine(ResidentStressTest.MeasureLag(playerContain, maxLoadSeconds, Debug.Log));
#endif
}
