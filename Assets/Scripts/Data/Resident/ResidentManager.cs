using System;
using System.Collections.Generic;
using Unity.Profiling;
using UnityEngine;

public class ResidentManager : MonoBehaviour
{
    public const int MAX_RESIDENTS = 10000;
    private const byte HungerMonthsBeforeDeathRisk = 2;
    private const byte ColdMonthsBeforeDeathRisk = 2;
    private const float MaxMoveDeltaTime = 0.05f;

    [Header("Dữ Liệu Mảng Tĩnh Lõi")]
    public ResidentData[] allResidents = new ResidentData[MAX_RESIDENTS];
    public int activeCount = 0;

    [Header("Visual Pool")]
    [SerializeField] private ResidentBase residentPrefab;
    [SerializeField] private Transform visualRoot;
    [SerializeField] private BuildingManager buildingManager;
    [SerializeField] private GlobalSystemManager globalSystemManager;
    [SerializeField] private EdictManager edictManager;
    [SerializeField] private int maxVisualAgents = 200;
    [SerializeField] private int poolPreloadCount = 32;
    [Tooltip("Tốc độ đi bộ (đơn vị world/giây — 1 tile rộng ~1 đơn vị)")]
    [SerializeField] private float commuteSpeed = 0.8f;

    [Header("Tìm đường A*")]
    [Tooltip("Số lượt A* tối đa mỗi frame — tránh giật khi cả làng đổi ca cùng lúc")]
    [SerializeField] private int maxPathRequestsPerFrame = 8;
    [Tooltip("Một bước ngoài đường đắt gấp mấy lần một bước trên đường - càng lớn cư dân càng bám đường")]
    [SerializeField, Min(1)] private int offRoadCostMultiplier = 12;

    [Header("Dân khởi đầu (New Game)")]
    [SerializeField] private int startingResidentCount = 5;
    [Tooltip("Tuổi dân khởi đầu — nằm trong nhóm Adult (18-64) để dùng sprite Young")]
    [SerializeField] private Vector2Int startingAgeRange = new Vector2Int(3, 8);   // Tuổi nén GDD v0.3 (Adult 3–14)

    [Header("Đói / Chết đói")]
    [SerializeField] [Range(0f, 1f)] private float starveDeathChance = 0.1f;
    [Header("Lạnh / Chết rét")]
    [SerializeField] [Range(0f, 1f)] private float freezeDeathChance = 0.1f;
    // Đói / lạnh / khát trừ Happiness qua mục tiêu GDD 9.6 (ResidentSocialSystem), không trừ trực tiếp nữa

    [Header("Bệnh mẫu — RedFever")]
    // Lây / hồi phục Sốt Đỏ: hằng số GDD 7.4 trong ResidentDiseaseSystem

    [Header("Grid → World")]
    [SerializeField] private Grid isometricGrid;
    [Tooltip("Dùng khi không có Unity Grid (GamePlayScene dùng GridController)")]
    [SerializeField] private GridController gridController;
    [SerializeField] private Vector2 gridOrigin;
    [SerializeField] private float cellSize = 1f;

    private readonly List<ResidentBase> _activeVisuals = new List<ResidentBase>();
    private readonly bool[] _visualBoundFlags = new bool[MAX_RESIDENTS];

    private static readonly ProfilerMarker TickCommutesMarker = new ProfilerMarker("ResidentManager.TickVisualCommutes");
    private static readonly ProfilerMarker AssignPathMarker = new ProfilerMarker("ResidentManager.AssignPath");

    private GridPathfinder _pathfinder;
    private readonly List<Vector2Int> _cellPathBuffer = new List<Vector2Int>(64);
    private readonly List<Vector3> _worldPathBuffer = new List<Vector3>(64);
    private int _pathRoundRobin;

    private struct CommuteGoal
    {
        public Vector3 world;
        public Vector2Int cell;
        public ushort buildingId;
        public bool indoors;   // Tới nơi thì vào trong nhà (ẩn hình) — giờ ngủ
    }

    // ===== Lịch sinh hoạt theo vòng ngày–đêm (DayCycle) =====
    [Header("Lịch sinh hoạt (1 tháng = 1 vòng ngày–đêm)")]
    [Tooltip("Tỉ lệ lính gác / thầy thuốc làm ca đêm (1/N người)")]
    [SerializeField, Min(2)] private int nightShiftOneIn = 5;
    [Tooltip("Tỉ lệ người không đi làm ra quảng trường (Tòa thị chính) ban ngày (N/3)")]
    [SerializeField, Range(0, 3)] private int outingThirds = 2;

    private ushort _plazaBuildingId;
    private Vector3 _plazaWorld;
    private Vector2Int _plazaCell;
    private Vector2Int _plazaOrigin;
    private Vector2Int _plazaSize;
    private readonly List<CommuteGoal> _campfires = new List<CommuteGoal>(8);
    private float _goalHour;
    private bool _reassignPending;

    // ===== Debug: ép cư dân đi tới ô chỉ định (key = residentID, bền qua compact) =====
    private readonly Dictionary<int, CommuteGoal> _debugGoals = new Dictionary<int, CommuteGoal>();

    public float CommuteSpeed
    {
        get => commuteSpeed;
        set => commuteSpeed = Mathf.Max(0f, value);
    }

#if UNITY_EDITOR
    // ===== Test: cư dân đi tự do =====
    private struct RoamState
    {
        public CommuteGoal goal;
        public float nextTime;
    }

    private readonly Dictionary<int, RoamState> _roam = new Dictionary<int, RoamState>();
    private bool _freeRoam;

    /// <summary>Số lần tìm đường thất bại (khi đó cư dân đi thẳng tới đích).</summary>
    public int DebugPathFailures { get; private set; }

    /// <summary>Bỏ lịch đi làm / về nhà: mỗi người đi tới ô trống ngẫu nhiên, nghỉ chút rồi đi tiếp.</summary>
    public bool DebugFreeRoam
    {
        get => _freeRoam;
        set
        {
            _freeRoam = value;
            _roam.Clear();
            DebugPathFailures = 0;
        }
    }

    private void TickFreeRoam()
    {
        if (!_freeRoam || gridController == null)
            return;

        for (int i = 0; i < _activeVisuals.Count; i++)
        {
            ResidentBase view = _activeVisuals[i];
            if (view == null || !view.IsBound || (uint)view.DataIndex >= (uint)activeCount)
                continue;

            int id = allResidents[view.DataIndex].residentID;
            bool has = _roam.TryGetValue(id, out RoamState state);
            bool blocked = has && !IsFreeCell(state.goal.cell);
            if (has && !blocked)
            {
                Vector2 left = state.goal.world - view.transform.position;
                if (left.sqrMagnitude > 0.0025f)
                    continue;                       // chưa tới nơi
                if (state.nextTime <= 0f)           // vừa tới: nghỉ một chút
                {
                    state.nextTime = Time.time + UnityEngine.Random.Range(0.2f, 1.5f);
                    _roam[id] = state;
                    continue;
                }
                if (Time.time < state.nextTime)
                    continue;
            }

            if (TryPickFreeCell(out Vector2Int cell))
            {
                Vector3 world = gridController.GridToWorld(cell.x, cell.y);
                world.z = 0f;
                _roam[id] = new RoamState { goal = new CommuteGoal { world = world, cell = cell, buildingId = 0 } };
            }
        }
    }

    private bool IsFreeCell(Vector2Int c) =>
        gridController.IsInside(c.x, c.y) && !gridController.IsOccupied(c.x, c.y) && !gridController.HasObject(c.x, c.y);

    private bool TryPickFreeCell(out Vector2Int cell)
    {
        for (int t = 0; t < 30; t++)
        {
            cell = new Vector2Int(UnityEngine.Random.Range(0, gridController.Width), UnityEngine.Random.Range(0, gridController.Height));
            if (IsFreeCell(cell))
                return true;
        }
        cell = default;
        return false;
    }

    /// <summary>Test tải: đổi giới hạn số hình hiển thị; hạ xuống thì cất bớt hình.</summary>
    public int MaxVisualAgents
    {
        get => maxVisualAgents;
        set
        {
            maxVisualAgents = Mathf.Clamp(value, 0, MAX_RESIDENTS);
            for (int i = _activeVisuals.Count - 1; i >= maxVisualAgents; i--)
            {
                ResidentBase view = _activeVisuals[i];
                _activeVisuals.RemoveAt(i);
                if (view == null)
                    continue;
                view.Unbind();
                SimplePool2.Despawn(view.gameObject);
            }
            FillMissingVisualAgents();
        }
    }

    /// <summary>Test: đích hiện tại theo lịch sinh hoạt của cư dân.</summary>
    public Vector3 DebugGetGoal(int dataIndex, out ushort buildingId)
    {
        CommuteGoal goal = ResolveCommuteGoal(in GetResidentRef(dataIndex));
        buildingId = goal.buildingId;
        return goal.world;
    }
#endif

    public IReadOnlyList<ResidentBase> ActiveVisuals => _activeVisuals;
    public GridController GridController => gridController;
    public int DebugOverrideCount => _debugGoals.Count;

    /// <summary>Ép cư dân của <paramref name="view"/> đi tới ô <paramref name="cell"/> (bỏ qua lịch đi làm/về nhà).</summary>
    public bool DebugMoveTo(ResidentBase view, Vector2Int cell)
    {
        if (view == null || !view.IsBound || (uint)view.DataIndex >= (uint)activeCount || gridController == null)
            return false;
        if (!gridController.IsInside(cell.x, cell.y))
            return false;

        ref ResidentData data = ref GetResidentRef(view.DataIndex);
        Vector3 world = gridController.GridToWorld(cell.x, cell.y);
        world.z = 0f;
        _debugGoals[data.residentID] = new CommuteGoal
        {
            world = world,
            cell = cell,
            buildingId = gridController.GetOccupantId(cell.x, cell.y)
        };
        return true;
    }

    public void ClearDebugMoves()
    {
        _debugGoals.Clear();
    }

    public int GetResidentId(ResidentBase view)
    {
        if (view == null || !view.IsBound || (uint)view.DataIndex >= (uint)activeCount)
            return -1;
        return GetResidentRef(view.DataIndex).residentID;
    }

    public void Init()
    {
        ResolveDependencies();

        if (residentPrefab != null && poolPreloadCount > 0)
            SimplePool2.PoolPreLoad(residentPrefab.gameObject, poolPreloadCount, visualRoot);
    }

    private void OnEnable()
    {
        ResolveDependencies();
        SubscribeEvents();
    }

    private void OnDisable()
    {
        UnsubscribeEvents();
    }

    private void SubscribeEvents()
    {
        GameEvents.Unlisten(EventID.HungerResolved, OnHungerResolved);
        GameEvents.Unlisten(EventID.ThirstResolved, OnThirstResolved);
        GameEvents.Unlisten(EventID.ColderResolved, OnColderResolved);
        GameEvents.Unlisten(EventID.DiseasePressure, OnDiseasePressure);
        GameEvents.Unlisten(EventID.YearChanged, OnYearChanged);
        GameEvents.Unlisten(EventID.MonthChanged, OnMonthChanged);
        GameEvents.Unlisten(EventID.BuildingDemolished, OnBuildingDemolished);
        GameEvents.Unlisten(EventID.BuildingCompleted, OnBuildingCompleted);

        GameEvents.Listen(EventID.HungerResolved, OnHungerResolved);
        GameEvents.Listen(EventID.ThirstResolved, OnThirstResolved);
        GameEvents.Listen(EventID.ColderResolved, OnColderResolved);
        GameEvents.Listen(EventID.DiseasePressure, OnDiseasePressure);
        GameEvents.Listen(EventID.YearChanged, OnYearChanged);
        GameEvents.Listen(EventID.MonthChanged, OnMonthChanged);
        GameEvents.Listen(EventID.BuildingDemolished, OnBuildingDemolished);
        GameEvents.Listen(EventID.BuildingCompleted, OnBuildingCompleted);
    }

    private void UnsubscribeEvents()
    {
        GameEvents.Unlisten(EventID.HungerResolved, OnHungerResolved);
        GameEvents.Unlisten(EventID.ThirstResolved, OnThirstResolved);
        GameEvents.Unlisten(EventID.ColderResolved, OnColderResolved);
        GameEvents.Unlisten(EventID.DiseasePressure, OnDiseasePressure);
        GameEvents.Unlisten(EventID.YearChanged, OnYearChanged);
        GameEvents.Unlisten(EventID.MonthChanged, OnMonthChanged);
        GameEvents.Unlisten(EventID.BuildingDemolished, OnBuildingDemolished);
        GameEvents.Unlisten(EventID.BuildingCompleted, OnBuildingCompleted);
    }

    // Công trình xây xong giữa tháng (Lều, Đường… xây tức thì) -> dân dọn vào / đi làm ngay
    private void OnBuildingCompleted(object param)
    {
        RequestReassign();
    }

    /// <summary>
    /// Xếp lại nghề / nhà / chỗ làm ngay (gom về LateUpdate, chạy 1 lần dù gọi nhiều lần trong frame).
    /// Gọi khi có người mới vào thành, công trình xây xong, bật/tắt công trình… để không ai phải đứng chờ tới tháng sau.
    /// </summary>
    public void RequestReassign()
    {
        _reassignPending = true;
    }

    private void LateUpdate()
    {
        if (!_reassignPending)
            return;
        _reassignPending = false;

        if (buildingManager == null)
            ResolveDependencies();
        if (buildingManager == null)
            return;

        ResidentProfessionSystem.ProcessMonthly(
            allResidents, activeCount, buildingManager.allBuildings, buildingManager.activeCount);
        ResidentAssignmentSystem.ProcessMonthly(
            allResidents, activeCount, buildingManager.allBuildings, buildingManager.activeCount);
        SyncAllVisualAgents();
        FillMissingVisualAgents();
    }

    // Công trình bị phá → cư dân mất nhà / chỗ làm ngay, rồi xếp lại chỗ mới luôn (không đợi sang tháng)
    private void OnBuildingDemolished(object param)
    {
        if (!(param is BuildingDemolishedPayload payload))
            return;

        int affected = 0;
        for (int i = 0; i < activeCount; i++)
        {
            ref ResidentData r = ref allResidents[i];
            if (r.assignedHouseID == payload.buildingId)
            {
                ResidentAssignmentRules.ClearHousingAssignment(ref r);
                affected++;
            }
            if (r.assignedWorkID == payload.buildingId)
            {
                ResidentAssignmentRules.ClearWorkAssignment(ref r);
                affected++;
            }
        }

        ResolveDependencies();
        if (affected > 0 && buildingManager != null)
        {
            ResidentAssignmentSystem.ProcessMonthly(
                allResidents,
                activeCount,
                buildingManager.allBuildings,
                buildingManager.activeCount);
        }
    }

    private void OnDestroy()
    {
        ClearAllVisualAgents();
    }

    private void ResolveDependencies()
    {
        if (isometricGrid == null && gridController == null)
            gridController = FindFirstObjectByType<GridController>();

        if (GamePlayController.Instance == null || GamePlayController.Instance.playerContain == null)
            return;

        PlayerContain contain = GamePlayController.Instance.playerContain;
        if (buildingManager == null)
            buildingManager = contain.buildingManager;
        if (globalSystemManager == null)
            globalSystemManager = contain.globalSystemManager;
        if (edictManager == null)
            edictManager = contain.edictManager;
    }

    private void EnsurePathfinder()
    {
        if (gridController == null && isometricGrid == null)
            gridController = FindFirstObjectByType<GridController>();

        // A* chỉ chạy trên GridController; Unity Grid cũ vẫn đi đường thẳng
        if (_pathfinder == null && gridController != null && isometricGrid == null)
            _pathfinder = new GridPathfinder(gridController);
        if (_pathfinder != null)
        {
            _pathfinder.OffRoadCostMultiplier = offRoadCostMultiplier;
            // Có Tòa thị chính rồi thì chỉ đi trên đường (RoadNetwork)
            _pathfinder.RoadOnly = RoadNetwork.RoadOnlyMovement;
        }
    }

    public int AddResident(in ResidentData newResident)
    {
        if (activeCount >= MAX_RESIDENTS)
        {
            Debug.LogError("[ResidentManager] Đã đạt giới hạn dân số tối đa!");
            return -1;
        }

        int index = activeCount;
        allResidents[index] = newResident;
        allResidents[index].isAlive = true;
        allResidents[index].hungerMonths = 0;
        allResidents[index].coldMonths = 0;
        if (allResidents[index].bodyTemperature <= 0f)
            allResidents[index].bodyTemperature = ResidentDiseaseRules.NormalBodyTemperature;
        ResidentSocialRules.EnsureFaction(ref allResidents[index]);
        if (allResidents[index].professionType == ProfessionType.None)
            allResidents[index].professionType = ResidentProfessionRules.GetInitialProfession(in allResidents[index]);
        activeCount++;
        TrySpawnVisual(index, in allResidents[index]);
        return index;
    }

    public void ConfigureVisualWorld(
        Grid grid,
        Transform root,
        ResidentBase prefab,
        BuildingManager buildings,
        GlobalSystemManager global,
        float commute = -1f)
    {
        isometricGrid = grid;
        visualRoot = root;
        residentPrefab = prefab;
        buildingManager = buildings;
        globalSystemManager = global;
        if (commute > 0f)
            commuteSpeed = commute;
    }

    public Vector3 GetBuildingWorldPosition(in BuildingData building)
    {
        return CellToWorld(building.coordX, building.coordY, BuildingRules.GetFootprint(in building));
    }

    public Vector3 CellToWorld(int cellX, int cellY, int size = 1)
    {
        size = Mathf.Max(1, size);
        return CellToWorld(cellX, cellY, new Vector2Int(size, size));
    }

    public Vector3 CellToWorld(int cellX, int cellY, Vector2Int size)
    {
        size = Vector2Int.Max(Vector2Int.one, size);
        if (isometricGrid != null)
        {
            Vector3Int origin = new Vector3Int(cellX, cellY, 0);
            Vector3Int top = origin + new Vector3Int(size.x - 1, size.y - 1, 0);
            Vector3 world = (isometricGrid.GetCellCenterWorld(origin) + isometricGrid.GetCellCenterWorld(top)) * 0.5f;
            world.z = 0f;
            return world;
        }

        if (gridController != null)
        {
            Vector3 world = gridController.GetFootprintCenterWorld(new Vector2Int(cellX, cellY), size);
            world.z = 0f;
            return world;
        }

        return new Vector3(
            gridOrigin.x + cellX * cellSize,
            gridOrigin.y + cellY * cellSize,
            0f
        );
    }

    // Gọi một lần khi bắt đầu New Game (không gọi khi load save)
    public void SpawnStartingResidents() => SpawnStartingResidents(null);

    // Vị trí xuất hiện ép cho hình cư dân mới sinh (tutorial: dân đầu tiên đi từ Cổng vào); null = đích lịch sinh hoạt
    private Vector3? _spawnAtOverride;

    /// <summary>
    /// Sinh dân khởi đầu. <paramref name="arriveCell"/> khác null: hình cư dân xuất hiện ở ô đó (vd. Cổng)
    /// rồi tự đi về nhà theo lịch sinh hoạt.
    /// </summary>
    public void SpawnStartingResidents(Vector2Int? arriveCell)
    {
        if (startingResidentCount <= 0)
            return;

        if (arriveCell.HasValue)
            _spawnAtOverride = CellWorldOrNull(arriveCell.Value);

        int nextId = PeekMaxResidentId() + 1;
        // GDD v0.3: tuổi nén, Adult = 3–14 năm trong game
        int minAge = Mathf.Max(ResidentData.AdultAge, startingAgeRange.x);
        int maxAge = Mathf.Min(ResidentData.ElderlyAge - 1, Mathf.Max(minAge, startingAgeRange.y));
        int added = 0;

        for (int i = 0; i < startingResidentCount; i++)
        {
            ResidentData resident = ImmigrationRules.CreateApplicant(nextId++);
            resident.age = (byte)UnityEngine.Random.Range(minAge, maxAge + 1);
            // Dân khởi đầu luôn khỏe mạnh — không mang bệnh tiềm ẩn như dân nhập cư
            resident.healthStatus = HealthStatus.Healthy;
            resident.diseaseType = DiseaseType.None;
            resident.IncubationMonths = 0;
            resident.recoveryMonths = 0;
            resident.symptoms = SymptomFlags.None;
            resident.bodyTemperature = ResidentDiseaseRules.NormalBodyTemperature;
            resident.professionType = ResidentProfessionRules.GetInitialProfession(in resident);

            if (AddResident(in resident) >= 0)
                added++;
        }

        if (globalSystemManager == null)
            ResolveDependencies();
        if (globalSystemManager != null)
            globalSystemManager.GetGlobalDataRef().totalPopulation += added;

        NotifyPopulationChanged();
        _spawnAtOverride = null;
    }

    /// <summary>
    /// Thêm dân di cư: hình xuất hiện ở Cổng thành rồi tự đi tới nhà / chỗ được xếp
    /// (lúc thêm chưa có nhà -> AddResident thường sẽ đặt hình ở chỗ tụ tập của người vô gia cư giữa làng).
    /// </summary>
    public int AddResidentAtGate(in ResidentData newResident)
    {
        if (gridController == null)
            gridController = FindFirstObjectByType<GridController>();
        _spawnAtOverride = gridController != null ? CellWorldOrNull(gridController.GateCell) : null;
        int index = AddResident(in newResident);
        _spawnAtOverride = null;
        return index;
    }

    private Vector3? CellWorldOrNull(Vector2Int cell)
    {
        if (gridController == null)
            gridController = FindFirstObjectByType<GridController>();
        return gridController != null ? gridController.GridToWorld(cell.x, cell.y) : (Vector3?)null;
    }

    public int PeekMaxResidentId()
    {
        int maxId = 0;
        for (int i = 0; i < activeCount; i++)
        {
            if (allResidents[i].residentID > maxId)
                maxId = allResidents[i].residentID;
        }

        return maxId;
    }

    public void NotifyPopulationChanged()
    {
        RefreshVisualPopulation();
        RequestReassign();   // Người mới vào thành có nhà / việc ngay, không đợi sang tháng
    }

    public ref ResidentData GetResidentRef(int index)
    {
        if ((uint)index >= (uint)activeCount)
            throw new ArgumentOutOfRangeException(nameof(index));

        return ref allResidents[index];
    }

    private void OnYearChanged(object param)
    {
        ProcessYearlyAging();
    }

    private void ProcessYearlyAging()
    {
        for (int i = 0; i < activeCount; i++)
        {
            ref ResidentData r = ref allResidents[i];
            if (!r.isAlive)
                continue;

            if (r.age < byte.MaxValue)
                r.age++;

            if (ResidentAgingRules.ShouldRetire(in r))
                ResidentAgingRules.Retire(ref r);
        }

        RefreshVisualPopulation();
    }

    /// <summary>GDD 5.4: người già mỗi tháng có nguy cơ chết già, tăng dần theo tuổi.</summary>
    private void ProcessMonthlyOldAge()
    {
        int aliveBefore = 0;
        int deaths = 0;

        for (int i = 0; i < activeCount; i++)
        {
            ref ResidentData r = ref allResidents[i];
            if (!r.isAlive)
                continue;

            aliveBefore++;
            float deathChance = ResidentAgingRules.GetOldAgeDeathChance(in r);
            if (deathChance <= 0f || UnityEngine.Random.value >= deathChance)
                continue;

            MarkHouseholdGrief(r.assignedHouseID, i);
            ResidentAgingRules.DieOfAge(ref r);
            deaths++;
        }

        ApplyMacroDeaths(deaths, aliveBefore, DeathCause.OldAge);
    }

    /// <summary>GDD 9.6: người thân (cùng nhà) chết trong 3 tháng qua -> −15 Happiness.</summary>
    private void MarkHouseholdGrief(short houseId, int deadIndex)
    {
        if (houseId < 0)
            return;
        for (int j = 0; j < activeCount; j++)
        {
            if (j == deadIndex)
                continue;
            ref ResidentData other = ref allResidents[j];
            if (other.isAlive && other.assignedHouseID == houseId)
                other.griefMonths = StabilityRules.GriefMonths;
        }
    }

    /// <summary>Quy số chết trong mẫu ra dân số thật, trừ vào tổng và báo cho UI.</summary>
    private void ApplyMacroDeaths(int deaths, int aliveBefore, DeathCause cause)
    {
        if (deaths <= 0 || aliveBefore <= 0)
            return;

        int macroDeaths = deaths;
        if (globalSystemManager != null)
        {
            ref GlobalSystemData global = ref globalSystemManager.GetGlobalDataRef();
            float sampleDeathRate = (float)deaths / aliveBefore;
            macroDeaths = Mathf.Min(global.totalPopulation, Mathf.RoundToInt(global.totalPopulation * sampleDeathRate));
            global.totalPopulation -= macroDeaths;
        }

        if (macroDeaths > 0)
            GameEvents.Post(EventID.ResidentsDied, new ResidentsDiedPayload { cause = cause, count = macroDeaths });
    }

    private void OnHungerResolved(object param)
    {
        ProcessMonthlyHunger((float)param);
    }

    private void OnThirstResolved(object param)
    {
        ProcessMonthlyThirst((float)param);
    }

    private void OnColderResolved(object param)
    {
        if (globalSystemManager != null)
            ProcessMonthlyColder(globalSystemManager.LastHousedColdRate, globalSystemManager.LastHomelessWarmRate);
        else
            ProcessMonthlyColder((float)param);
    }

    /// <summary>Tỉ lệ cư dân mẫu còn sống đang vô gia cư (chưa có nhà).</summary>
    public float GetHomelessShare()
    {
        int alive = 0, homeless = 0;
        for (int i = 0; i < activeCount; i++)
        {
            ref ResidentData r = ref allResidents[i];
            if (!r.isAlive)
                continue;
            alive++;
            if (r.assignedHouseID < 0)
                homeless++;
        }
        return alive > 0 ? (float)homeless / alive : 0f;
    }

    private void OnDiseasePressure(object param)
    {
        ProcessMonthlyDisease((float)param);
    }

    private void OnMonthChanged(object param)
    {
        MonthChangedPayload payload = (MonthChangedPayload)param;
        if (!payload.isSimulationTick)
            return;

        ProcessMonthlyAssignment(payload.year, payload.month, payload.season);
    }

    public void ProcessMonthlyHunger(float hungryRate)
    {
        hungryRate = Mathf.Clamp01(hungryRate);

        int aliveBefore = 0;
        int deaths = 0;

        for (int i = 0; i < activeCount; i++)
        {
            ref ResidentData r = ref allResidents[i];
            if (!r.isAlive)
                continue;

            aliveBefore++;

            bool hungryThisMonth = hungryRate > 0f && UnityEngine.Random.value < hungryRate;
            if (hungryThisMonth)
            {
                if (r.hungerMonths < byte.MaxValue)
                    r.hungerMonths++;

            }
            else
            {
                r.hungerMonths = 0;
            }

            if (r.hungerMonths >= HungerMonthsBeforeDeathRisk
                && UnityEngine.Random.value < starveDeathChance)
            {
                r.isAlive = false;
                r.hungerMonths = 0;
                deaths++;
            }
        }

        ApplyMacroDeaths(deaths, aliveBefore, DeathCause.Starvation);

        RefreshVisualPopulation();
    }
    /// <summary>Khát (thiếu Giếng nước): như đói — trừ hạnh phúc, khát liên tiếp thì có thể chết.</summary>
    public void ProcessMonthlyThirst(float thirstyRate)
    {
        thirstyRate = Mathf.Clamp01(thirstyRate);

        int aliveBefore = 0;
        int deaths = 0;

        for (int i = 0; i < activeCount; i++)
        {
            ref ResidentData r = ref allResidents[i];
            if (!r.isAlive)
                continue;

            aliveBefore++;

            bool thirstyThisMonth = thirstyRate > 0f && UnityEngine.Random.value < thirstyRate;
            if (thirstyThisMonth)
            {
                if (r.thirstMonths < byte.MaxValue)
                    r.thirstMonths++;

            }
            else
            {
                r.thirstMonths = 0;
            }

            if (r.thirstMonths >= WaterRules.ThirstMonthsBeforeDeathRisk
                && UnityEngine.Random.value < WaterRules.ThirstDeathChance)
            {
                r.isAlive = false;
                r.thirstMonths = 0;
                deaths++;
            }
        }

        ApplyMacroDeaths(deaths, aliveBefore, DeathCause.Thirst);

        RefreshVisualPopulation();
    }

    /// <param name="coldRate">Tỉ lệ người có nhà bị lạnh (thiếu than).</param>
    /// <param name="homelessWarmRate">Tỉ lệ người vô gia cư được Lửa trại / Lò sưởi sưởi (0 = mùa đông ai cũng lạnh).</param>
    public void ProcessMonthlyColder(float coldRate, float homelessWarmRate = 0f)
    {
        coldRate = Mathf.Clamp01(coldRate);
        homelessWarmRate = Mathf.Clamp01(homelessWarmRate);
        // GDD: vô gia cư không được sưởi trong nhà -> mùa đông bị lạnh, trừ phần được Lửa trại / Lò sưởi sưởi
        bool isWinter = globalSystemManager != null
            && globalSystemManager.GetGlobalDataRef().CurrentSeason == SeasonType.Winter;
        int aliveBefore = 0;
        int deaths = 0;
        for(int i = 0; i < activeCount; i++)
        {
            ref ResidentData r = ref allResidents[i];
            if(!r.isAlive)
                continue;
            aliveBefore++;
            bool coldThisMonth = r.assignedHouseID < 0
                ? isWinter && UnityEngine.Random.value >= homelessWarmRate
                : coldRate > 0f && UnityEngine.Random.value < coldRate;
            if (coldThisMonth)
            {
                if(r.coldMonths < byte.MaxValue)
                    r.coldMonths++;
            }
            else r.coldMonths = 0;
            if(r.coldMonths >= ColdMonthsBeforeDeathRisk && UnityEngine.Random.value < freezeDeathChance)
            {
                r.isAlive = false;
                r.coldMonths = 0;
                deaths++;
            }
        }
        ApplyMacroDeaths(deaths, aliveBefore, DeathCause.Cold);
        RefreshVisualPopulation();
    }

    public void ProcessMonthlyDisease(float diseasePressure)
    {
        if (buildingManager == null)
            ResolveDependencies();

        ResidentDiseaseSystem.ProcessMonthly(
            allResidents,
            activeCount,
            buildingManager != null ? buildingManager.allBuildings : null,
            buildingManager != null ? buildingManager.activeCount : 0,
            diseasePressure,   // = độ phủ vùng Miasma (GDD 7.4)
            globalSystemManager);

        RefreshVisualPopulation();
    }

    public void ProcessMonthlyAssignment(int year, byte month, SeasonType season)
    {
        if (buildingManager == null)
            ResolveDependencies();

        if (buildingManager == null)
            return;

        buildingManager.ProcessMonthlyConstruction();
        buildingManager.ProcessMonthlyCrops(season);

        ResidentProfessionSystem.ProcessMonthly(
            allResidents,
            activeCount,
            buildingManager.allBuildings,
            buildingManager.activeCount);

        ResidentAssignmentSystem.ProcessMonthly(
            allResidents,
            activeCount,
            buildingManager.allBuildings,
            buildingManager.activeCount);

        // Tính lại thưởng sản xuất của sắc lệnh theo tình hình tháng này trước khi sản xuất
        // (EdictManager cũng nghe MonthChanged nhưng thứ tự listener không cố định)
        if (edictManager != null)
            edictManager.EvaluateCityRules(false);

        ResidentProductionSystem.ProcessMonthly(
            allResidents,
            activeCount,
            buildingManager.allBuildings,
            buildingManager.activeCount,
            season,
            globalSystemManager,
            edictManager,
            GamePlayController.Instance != null && GamePlayController.Instance.playerContain != null
                ? GamePlayController.Instance.playerContain.researchManager
                : null);

        ResidentProfessionEffectSystem.ProcessMonthly(
            allResidents,
            activeCount,
            buildingManager.allBuildings,
            buildingManager.activeCount,
            globalSystemManager);

        ProcessMonthlyOldAge();

        // GDD v0.3 mục 6.4: lương, thuế thu nhập, tiền ăn / sưởi của hộ, nợ lương -> đình công (trước Happiness)
        EconomySystem.ProcessMonthly(
            allResidents,
            activeCount,
            buildingManager.allBuildings,
            buildingManager.activeCount,
            globalSystemManager);

        ResidentSocialSystem.ProcessMonthly(
            allResidents,
            activeCount,
            buildingManager.allBuildings,
            buildingManager.activeCount,
            globalSystemManager);

        ResidentReproductionSystem.ProcessMonthly(
            allResidents,
            ref activeCount,
            MAX_RESIDENTS,
            buildingManager.allBuildings,
            buildingManager.activeCount,
            season,
            globalSystemManager);

        RefreshVisualPopulation();
    }

    private void RefreshVisualPopulation()
    {
        SyncAllVisualAgents();
        CompactDeadResidents();
        FillMissingVisualAgents();
        RefreshMetricsCache();
    }

    public void RefreshMetricsCache()
    {
        if (globalSystemManager == null)
            return;

        int alive = 0;
        int infected = 0;
        float happinessSum = 0f;

        for (int i = 0; i < activeCount; i++)
        {
            ref ResidentData r = ref allResidents[i];
            if (!r.isAlive)
                continue;

            alive++;
            happinessSum += r.happiness;
            if (r.healthStatus == HealthStatus.ActiveInfected)
                infected++;
        }

        // Trung bình hạnh phúc mẫu, thang 0–1 (đổi sang % khi ghi vào overallHappiness bên dưới)
        float avgHappiness = alive > 0 ? happinessSum / alive : 0f;

        ref GlobalSystemData global = ref globalSystemManager.GetGlobalDataRef();
        // Mẫu là tập con của dân thật: dân số thật luôn >= số mẫu còn sống (không để làm tròn kéo lệch),
        // và hết mẫu = tuyệt chủng (trước đây dân số về 0 lại "hồi sinh" bằng số mẫu).
        int pop = alive == 0 ? 0 : Mathf.Max(global.totalPopulation, alive);
        int scaledInfected = alive > 0
            ? Mathf.RoundToInt(pop * ((float)infected / alive))
            : 0;

        // Hạnh phúc từng người 0–1; chỉ số toàn thành lưu theo % (0–100) cho HUD và sắc lệnh
        globalSystemManager.UpdateMetricsCache(pop, scaledInfected, avgHappiness * 100f);
        GameEvents.Post(EventID.PopulationChanged, pop);
    }

    public void RebindAllVisualAgents()
    {
        CompactDeadResidents();
        ClearAllVisualAgents();

        if (residentPrefab == null)
        {
            Debug.LogWarning("[ResidentManager] Chưa gán residentPrefab — bỏ qua visual rebind.");
            return;
        }

        ResolveDependencies();
        FillMissingVisualAgents();
        Debug.Log($"[ResidentManager] Đã bind {_activeVisuals.Count}/{activeCount} visual agent(s).");
    }

    public void SyncAllVisualAgents()
    {
        for (int i = _activeVisuals.Count - 1; i >= 0; i--)
        {
            ResidentBase view = _activeVisuals[i];
            if (view == null)
            {
                _activeVisuals.RemoveAt(i);
                continue;
            }

            if (!view.IsBound || (uint)view.DataIndex >= (uint)activeCount)
            {
                view.Unbind();
                SimplePool2.Despawn(view.gameObject);
                _activeVisuals.RemoveAt(i);
                continue;
            }

            ref ResidentData data = ref GetResidentRef(view.DataIndex);
            if (!data.isAlive)
            {
                _activeVisuals.RemoveAt(i);
                if (view.BecomeCorpse())
                {
                    _corpses.Add((view, Time.unscaledTime + CorpseSeconds));
                    continue;
                }
                view.Unbind();
                SimplePool2.Despawn(view.gameObject);
                continue;
            }

            view.SyncFromData(in data);
        }
    }

    private void FillMissingVisualAgents()
    {
        if (residentPrefab == null || _activeVisuals.Count >= maxVisualAgents)
            return;

        Array.Clear(_visualBoundFlags, 0, activeCount);
        for (int i = 0; i < _activeVisuals.Count; i++)
        {
            ResidentBase view = _activeVisuals[i];
            if (view == null || !view.IsBound)
                continue;

            if ((uint)view.DataIndex < (uint)activeCount)
                _visualBoundFlags[view.DataIndex] = true;
        }

        for (int priority = 3; priority >= 0 && _activeVisuals.Count < maxVisualAgents; priority--)
        {
            for (int i = 0; i < activeCount && _activeVisuals.Count < maxVisualAgents; i++)
            {
                if (_visualBoundFlags[i] || !allResidents[i].isAlive)
                    continue;
                if (VisualFillPriority(in allResidents[i]) != priority)
                    continue;

                if (TrySpawnVisual(i, in allResidents[i]))
                    _visualBoundFlags[i] = true;
            }
        }
    }

    private static int VisualFillPriority(in ResidentData resident)
    {
        if (resident.healthStatus == HealthStatus.ActiveInfected)
            return 3;
        if (resident.assignedWorkID >= 0)
            return 2;
        if (resident.assignedHouseID >= 0)
            return 1;
        return 0;
    }

    private void CompactDeadResidents()
    {
        // Người chết còn giữ nhà (đói / lạnh / khát / bệnh) -> người cùng nhà để tang 3 tháng
        for (int i = 0; i < activeCount; i++)
        {
            if (!allResidents[i].isAlive && allResidents[i].assignedHouseID >= 0)
                MarkHouseholdGrief(allResidents[i].assignedHouseID, i);
        }

        int write = 0;
        for (int read = 0; read < activeCount; read++)
        {
            if (!allResidents[read].isAlive)
                continue;

            if (write != read)
            {
                allResidents[write] = allResidents[read];
                RemapVisualDataIndex(read, write);
            }

            write++;
        }

        activeCount = write;
    }

    private void RemapVisualDataIndex(int from, int to)
    {
        for (int i = 0; i < _activeVisuals.Count; i++)
        {
            ResidentBase view = _activeVisuals[i];
            if (view != null && view.DataIndex == from)
                view.RebindIndex(to);
        }
    }

    private bool TrySpawnVisual(int index, in ResidentData resident)
    {
        if (residentPrefab == null || !resident.isAlive || _activeVisuals.Count >= maxVisualAgents)
            return false;

        _goalHour = CurrentHour();
        Vector3 worldPosition = _spawnAtOverride ?? ResolveCommuteGoal(in resident).world;
        ResidentBase view = SimplePool2.Spawn(residentPrefab, worldPosition, Quaternion.identity);

        if (visualRoot != null)
            view.transform.SetParent(visualRoot, true);

        view.Bind(index, in resident, worldPosition);
        ApplyDepthSorting(view);
        _activeVisuals.Add(view);
        return true;
    }

    private void ClearAllVisualAgents()
    {
        for (int i = _activeVisuals.Count - 1; i >= 0; i--)
        {
            ResidentBase view = _activeVisuals[i];
            if (view == null)
                continue;

            view.Unbind();
            SimplePool2.Despawn(view.gameObject);
        }

        _activeVisuals.Clear();
        ClearCorpses();
    }

    private void Update()
    {
        using (TickCommutesMarker.Auto())
            TickVisualCommutes();
        TickCorpses();
    }

    // Xác nằm lại chỗ chết (tư thế chết ngẫu nhiên) rồi mờ dần; số thi thể thật do CrisisManager tính theo tháng
    private const float CorpseSeconds = 12f;
    private const float CorpseFadeSeconds = 2f;
    private readonly List<(ResidentBase view, float despawnAt)> _corpses = new List<(ResidentBase, float)>();

    private void TickCorpses()
    {
        float now = Time.unscaledTime;
        for (int i = _corpses.Count - 1; i >= 0; i--)
        {
            (ResidentBase view, float despawnAt) = _corpses[i];
            if (view == null)
            {
                _corpses.RemoveAt(i);
                continue;
            }
            float left = despawnAt - now;
            if (left > 0f)
            {
                if (left < CorpseFadeSeconds)
                    view.SetCorpseAlpha(left / CorpseFadeSeconds);
                continue;
            }
            _corpses.RemoveAt(i);
            view.Unbind();
            SimplePool2.Despawn(view.gameObject);
        }
    }

    private void ClearCorpses()
    {
        foreach ((ResidentBase view, _) in _corpses)
        {
            if (view == null)
                continue;
            view.Unbind();
            SimplePool2.Despawn(view.gameObject);
        }
        _corpses.Clear();
    }

    private void TickVisualCommutes()
    {
        if (_activeVisuals.Count == 0)
            return;

        // Đi bộ nhanh theo tốc độ game (x2/x3) để lịch sinh hoạt vẫn khớp giờ trong vòng ngày–đêm;
        // khung hình bị khựng thì đi chậm lại thay vì nhảy một đoạn dài
        float speedMult = globalSystemManager != null ? globalSystemManager.SpeedMultiplier : 1f;
        float step = commuteSpeed * Mathf.Min(Time.deltaTime, MaxMoveDeltaTime) * speedMult;
        if (step <= 0f)
            return;

        EnsurePathfinder();
        RefreshScheduleCache();
#if UNITY_EDITOR
        TickFreeRoam();
#endif
        // Đổi lưới hoặc đổi mạng đường (vd. Tòa thị chính xây xong) -> người đang đi / đang kẹt tìm lại đường
        int gridVersion = (gridController != null ? gridController.OccupancyVersion : 0) + RoadNetwork.Version;
        int pathBudget = Mathf.Max(1, maxPathRequestsPerFrame);

        int count = _activeVisuals.Count;
        if (_pathRoundRobin >= count)
            _pathRoundRobin = 0;

        // Bắt đầu từ vị trí xoay vòng để mọi cư dân đều tới lượt tìm đường
        for (int n = 0; n < count; n++)
        {
            int i = (_pathRoundRobin + n) % count;
            ResidentBase view = _activeVisuals[i];
            if (view == null || !view.IsBound)
                continue;
            if ((uint)view.DataIndex >= (uint)activeCount)
                continue;

            ref ResidentData data = ref GetResidentRef(view.DataIndex);
            if (!data.isAlive)
                continue;

            CommuteGoal goal = ResolveCommuteGoal(in data);
            if (pathBudget > 0 && view.NeedsPath(goal.world, gridVersion))
            {
                pathBudget--;
                if (pathBudget == 0)
                    _pathRoundRobin = (i + 1) % count;
                using (AssignPathMarker.Auto())
                    AssignPath(view, in goal, gridVersion);
            }

            view.TickPath(step);
            bool arrivedInside = goal.indoors && !view.IsMoving && !view.PathBlocked;
            view.SetIndoors(arrivedInside || IsInsideBuildingArt(view.transform.position));
            ApplyDepthSorting(view);
        }
    }

    /// <summary>
    /// Chân cư dân đang nằm trên ô của một công trình VÀ trên phần có hình vẽ của nó (tường, đá, lán…) ->
    /// coi như đã vào trong: ẩn luôn, không đi xuyên qua hình. Cư dân chỉ đi vào ô công trình khi đó là nơi
    /// xuất phát / đích (GridPathfinder), nên luật này áp cho cả lúc đi vào lẫn đi ra. Ruộng / đường không tính;
    /// bãi trống trong footprint (sân Mỏ, Trại gỗ) vẫn đi lại thấy được.
    /// </summary>
    private bool IsInsideBuildingArt(Vector3 worldPos)
    {
        if (gridController == null)
            return false;

        Vector2Int c = gridController.WorldToGrid(worldPos);
        if (!gridController.IsInside(c.x, c.y))
            return false;
        GridCell cell = gridController.GetCell(c.x, c.y);
        if (!cell.IsOccupied || cell.OccupantBuildingId == 0)
            return false;

        BuildingView view = BuildingView.Find(cell.OccupantBuildingId);
        if (view == null || IsFlatGroundBuilding(view.Type))
            return false;
        // Không có hình để so (khối màu tạm…) -> cả footprint là "trong nhà"
        return !view.HasArtProfile || view.ClassifyResident(worldPos) == BuildingView.ResidentSide.Behind;
    }

    // Cùng sorting layer + thang order với cây/building → vật phía trước che resident đúng
    private void ApplyDepthSorting(ResidentBase view)
    {
        if (gridController == null)
            return;

        Vector3 pos = view.transform.position;
        int order = gridController.GetDynamicSortingOrder(pos);
        if (buildingManager != null)
            order = ClampOrderAroundBuildings(pos, order);
        view.SetDepthSorting(gridController.SortingLayerId, order);
    }

    private readonly ushort[] _sortSeenIds = new ushort[9];

    /// <summary>
    /// Công trình nhiều ô chỉ có 1 sorting order (theo tâm footprint), nên chỉ so độ sâu theo tâm thì cư dân
    /// đi qua ô của công trình hoặc đứng sát mép công trình chữ nhật sẽ bị vẽ đè LÊN công trình.
    /// Ở đây so cư dân với footprint của các công trình quanh đó (3x3 ô):
    /// - đứng trong footprint hoặc phía sau (x / y lớn hơn mép sau) -> vẽ dưới công trình (đi vào trong nhà);
    /// - phía trước (x / y nhỏ hơn mép trước) -> vẽ trên công trình;
    /// - chéo (trước một trục, sau trục kia) -> so tổng x+y với tâm.
    /// Mâu thuẫn giữa hai công trình thì ưu tiên "phía sau" (thà bị che còn hơn đứng trên mái).
    /// Ruộng (công trình phẳng) không che cư dân.
    /// </summary>
    private int ClampOrderAroundBuildings(Vector3 worldPos, int order)
    {
        Vector2 f = gridController.WorldToGridContinuous(worldPos);
        int cx = Mathf.RoundToInt(f.x);
        int cy = Mathf.RoundToInt(f.y);
        int lower = int.MinValue;
        int upper = int.MaxValue;
        int seen = 0;

        for (int dy = -1; dy <= 1; dy++)
        {
            for (int dx = -1; dx <= 1; dx++)
            {
                GridCell cell = gridController.GetCell(cx + dx, cy + dy);
                if (!cell.IsOccupied || cell.OccupantBuildingId == 0)
                    continue;

                ushort id = cell.OccupantBuildingId;
                bool dup = false;
                for (int s = 0; s < seen; s++)
                {
                    if (_sortSeenIds[s] == id)
                    {
                        dup = true;
                        break;
                    }
                }
                if (dup)
                    continue;
                _sortSeenIds[seen++] = id;

                int index = buildingManager.FindBuildingIndexById(id);
                if (index < 0)
                    continue;

                ref BuildingData b = ref buildingManager.GetBuildingRef(index);
                if (IsFlatGroundBuilding(b.buildingType))
                    continue;

                Vector2Int origin = new Vector2Int(b.coordX, b.coordY);
                Vector2Int size = Vector2Int.Max(Vector2Int.one, BuildingRules.GetFootprint(in b));
                int side = GetFootprintSide(f, origin, size);

                int buildingOrder = gridController.GetFootprintSortingOrder(origin, size);
                BuildingView view = BuildingView.Find(id);
                int topOrder = view != null ? Mathf.Max(buildingOrder, view.TopOrder) : buildingOrder;

                // Đứng trong footprint của công trình có sân trống (Mỏ, Trại gỗ…): xét theo hình vẽ thật,
                // không mặc định "đã vào trong nhà" — nếu không người đứng trước xe goòng vẫn bị đường ray che
                if (side == 0 && view != null && view.HasArtProfile
                    && view.ClassifyResident(worldPos) == BuildingView.ResidentSide.Front)
                {
                    lower = Mathf.Max(lower, OrderAbove(topOrder));
                    continue;
                }

                if (side < 0)
                    lower = Mathf.Max(lower, OrderAbove(topOrder));
                else
                    upper = Mathf.Min(upper, OrderBelow(buildingOrder));   // phía sau hoặc đang ở trong
            }
        }

        // Công trình ở xa hơn 1 ô nhưng hình vẽ cao chồng lên thân cư dân (nhà sau lưng người đi trên đường…).
        // Trước / sau quyết định bằng FOOTPRINT (mặt đất thật của công trình), không bằng hình vẽ: phần hình tràn
        // ra trước footprint (bậc thềm, ống, nền) nằm trên mặt đường — người đứng đó vẫn ở TRƯỚC công trình,
        // nếu xét theo hình thì cả nửa thân trên bị công trình phía sau che. Hình vẽ chỉ dùng để biết có chồng
        // lên nhau không (None = không) và để xét người đứng trong footprint.
        Vector2 feet = worldPos;
        List<BuildingView> occluders = BuildingView.Occluders;
        for (int i = 0; i < occluders.Count; i++)
        {
            BuildingView view = occluders[i];
            if (view == null)
                continue;

            BuildingView.ResidentSide art = view.ClassifyResident(feet);
            if (art == BuildingView.ResidentSide.None)
                continue;

            int side = GetFootprintSide(f, view.Origin, view.Footprint);
            if (side == 0)
            {
                // Ruộng: người đang làm đồng trong ô ruộng luôn vẽ trên mặt ruộng (cả lớp cây trồng)
                if (view.OccludeOnlyOutsideFootprint || art == BuildingView.ResidentSide.Front)
                    lower = Mathf.Max(lower, OrderAbove(view.TopOrder));
                else
                    upper = Mathf.Min(upper, OrderBelow(view.BaseOrder));
            }
            else if (side < 0)
                lower = Mathf.Max(lower, OrderAbove(view.TopOrder));   // trên cả sprite con (xe goòng…)
            else
                upper = Mathf.Min(upper, OrderBelow(view.BaseOrder));
        }

        if (order < lower)
            order = lower;
        if (order > upper)
            order = upper;
        return order;
    }

    /// <summary>
    /// Vị trí chân (toạ độ lưới liên tục) so với footprint: -1 phía trước, 1 phía sau, 0 bên trong.
    /// Chéo (trước một trục, sau trục kia) thì so tổng x+y với tâm footprint.
    /// </summary>
    private static int GetFootprintSide(Vector2 f, Vector2Int origin, Vector2Int size)
    {
        float minX = origin.x - 0.5f, maxX = origin.x + size.x - 0.5f;
        float minY = origin.y - 0.5f, maxY = origin.y + size.y - 0.5f;
        bool front = f.x < minX || f.y < minY;
        bool behind = f.x > maxX || f.y > maxY;
        if (front && behind)
            return f.x + f.y < (minX + maxX + minY + maxY) * 0.5f ? -1 : 1;
        return front ? -1 : behind ? 1 : 0;
    }

    // Cư dân luôn nhận order LẺ (công trình / cây chẵn, GridController.GetDynamicSortingOrder). Sprite con của
    // công trình có thể lẻ (xe goòng = gốc + 1) -> nhảy qua để không trùng order (trùng thì Unity vẽ tuỳ ý, nhấp nháy).
    private static int OrderAbove(int order) => (order & 1) == 0 ? order + 1 : order + 2;
    private static int OrderBelow(int order) => (order & 1) == 0 ? order - 1 : order - 2;

    /// <summary>Công trình nằm sát mặt đất (ruộng): cư dân làm việc trên đó vẫn vẽ phía trên.</summary>
    private static bool IsFlatGroundBuilding(BuildingType type) =>
        type == BuildingType.Farm || type == BuildingType.HerbFarm || type == BuildingType.Road;

    private void AssignPath(ResidentBase view, in CommuteGoal goal, int gridVersion)
    {
        _worldPathBuffer.Clear();

        if (_pathfinder != null && _pathfinder.IsValid)
        {
            Vector2Int startCell = gridController.WorldToGrid(view.transform.position);
            ushort startBuilding = gridController.GetOccupantId(startCell.x, startCell.y);

            bool found = _pathfinder.FindPath(startCell, goal.cell, startBuilding, goal.buildingId, _cellPathBuffer);
            if (!found && _pathfinder.RoadOnly)
            {
                // Không có đường tới đích: không đi xuyên cỏ — chỉ bước ra ô đường gần nhất (nếu đang lạc ngoài đường)
                // rồi đứng chờ; tìm lại khi mạng đường đổi (ResidentBase.NeedsPath)
                for (int c = 0; c < _cellPathBuffer.Count; c++)
                {
                    Vector3 p = gridController.GridToWorld(_cellPathBuffer[c].x, _cellPathBuffer[c].y);
                    p.z = 0f;
                    _worldPathBuffer.Add(p);
                }
#if UNITY_EDITOR
                DebugPathFailures++;
#endif
                view.SetPath(_worldPathBuffer, goal.world, gridVersion, blocked: true);
                return;
            }

            if (found)
            {
                // Bỏ ô cuối — thay bằng điểm đích chính xác (tâm công trình + slot offset)
                for (int c = 0; c < _cellPathBuffer.Count - 1; c++)
                {
                    Vector3 p = gridController.GridToWorld(_cellPathBuffer[c].x, _cellPathBuffer[c].y);
                    p.z = 0f;
                    _worldPathBuffer.Add(p);
                }
            }
#if UNITY_EDITOR
            else
            {
                DebugPathFailures++;
            }
#endif
        }

        _worldPathBuffer.Add(goal.world);
        view.SetPath(_worldPathBuffer, goal.world, gridVersion);
    }

    private CommuteGoal ResolveCommuteGoal(in ResidentData data)
    {
        if (_debugGoals.Count > 0 && _debugGoals.TryGetValue(data.residentID, out CommuteGoal debugGoal))
            return debugGoal;
#if UNITY_EDITOR
        if (_freeRoam && _roam.TryGetValue(data.residentID, out RoamState roam))
            return roam.goal;
#endif

        // Lịch sinh hoạt kiểu Cities: Skylines — 1 tháng = 1 vòng ngày–đêm (DayCycle), giờ lệch theo từng người
        float hour = _goalHour;
        int id = data.residentID;
        bool hasHouse = TryResolveBuildingGoal(data.assignedHouseID, id, 0, out CommuteGoal house, out BuildingType houseType);
        bool hasWork = TryResolveBuildingGoal(data.assignedWorkID, id, 1, out CommuteGoal work, out _);

        // Tới chỗ làm / chỗ chữa bệnh thì vào trong (ẩn hình) như mọi công trình, kể cả Nông trại (ruộng không có tường che)
        work.indoors = true;

        // 1. Bệnh nhân được xếp vào Phòng khám: nằm ở đó cả ngày
        if (hasWork && ResidentAssignmentRules.NeedsClinicCare(in data))
            return work;

        // 2. Đi làm / đi học theo ca, xuất phát sớm theo quãng đường để tới đúng giờ
        if (hasWork && IsWorkTime(in data, hour, hasHouse ? house.world : work.world, work.world))
            return work;

        if (hasHouse)
        {
            // 3. Người không đi làm (già, thất nghiệp, trẻ chưa đi học) ra quảng trường ban ngày
            if (houseType != BuildingType.QuarantineWard && WantsOuting(in data, hasWork, hour)
                && TryGetPlazaGoal(id, out CommuteGoal plaza))
                return plaza;

            // 4. Ở nhà; tới giờ ngủ thì vào trong
            house.indoors = IsSleepTime(in data, hour);
            return house;
        }

        // 5. Vô gia cư: đêm co cụm quanh lửa trại gần nhất, ngày tụ ở giữa làng
        Vector2Int fallbackCell = FallbackCell(id);
        CommuteGoal street = new CommuteGoal
        {
            world = CellToWorld(fallbackCell.x, fallbackCell.y) + SlotOffset(id, 0),
            cell = fallbackCell,
            buildingId = 0
        };
        if (DayCycle.IsBetween(hour, 19f + DayCycle.PersonalJitter(id, 0.75f, 7), 6f)
            && TryGetNearestCampfire(street.world, id, out CommuteGoal camp))
            return camp;
        // Chỉ đi trên đường: giữa làng là bãi cỏ, không tới được -> tụ ở quảng trường (Tòa thị chính)
        if (_pathfinder != null && _pathfinder.RoadOnly && TryGetPlazaGoal(id, out CommuteGoal square))
            return square;
        return street;
    }

    /// <summary>Giờ trong vòng ngày–đêm dùng cho mọi cư dân trong frame này.</summary>
    private float CurrentHour() =>
        globalSystemManager != null ? DayCycle.GetHour(in globalSystemManager.GetGlobalDataRef()) : 12f;

    private bool IsNightShift(in ResidentData data) =>
        (data.professionType == ProfessionType.Guard || data.professionType == ProfessionType.Doctor)
        && DayCycle.PersonalHash(data.residentID, 11) % nightShiftOneIn == 0;

    private bool IsWorkTime(in ResidentData data, float hour, Vector3 from, Vector3 to)
    {
        float start, end;
        if (data.professionType == ProfessionType.Student)
        {
            start = DayCycle.SchoolStart;
            end = DayCycle.SchoolEnd;
        }
        else if (IsNightShift(in data))
        {
            start = DayCycle.NightShiftStart;
            end = DayCycle.NightShiftEnd;
        }
        else
        {
            start = DayCycle.WorkStart;
            end = DayCycle.WorkEnd;
        }

        // Giờ đi đường (giờ trong vòng): quãng đường thẳng × hệ số đường vòng / tốc độ đi bộ
        float secondsPerHour = globalSystemManager != null ? globalSystemManager.RealSecondsPerMonth / 24f : 5f;
        float travelHours = commuteSpeed > 0f && secondsPerHour > 0f
            ? Vector3.Distance(from, to) * 1.4f / (commuteSpeed * secondsPerHour)
            : 0f;
        travelHours = Mathf.Min(travelHours, 3f);

        int id = data.residentID;
        float leave = start - travelHours + DayCycle.PersonalJitter(id, 0.5f, 1);
        float finish = end + DayCycle.PersonalJitter(id, 0.6f, 2);
        return DayCycle.IsBetween(hour, leave, finish);
    }

    private bool WantsOuting(in ResidentData data, bool hasWork, float hour)
    {
        if (hasWork || _plazaBuildingId == 0)
            return false;
        if (data.healthStatus == HealthStatus.ActiveInfected || data.healthStatus == HealthStatus.Treated)
            return false;
        if (data.GetAgeGroup() == AgeGroupType.Child && data.age < ResidentAssignmentRules.SchoolStartAge)
            return false;
        if (DayCycle.PersonalHash(data.residentID, 23) % 3 >= outingThirds)
            return false;

        int id = data.residentID;
        return DayCycle.IsBetween(hour,
            DayCycle.OutingStart + DayCycle.PersonalJitter(id, 1f, 3),
            DayCycle.OutingEnd + DayCycle.PersonalJitter(id, 1f, 4));
    }

    private bool IsSleepTime(in ResidentData data, float hour)
    {
        int id = data.residentID;
        // Ca đêm ngủ ban ngày
        if (data.assignedWorkID >= 0 && IsNightShift(in data))
            return DayCycle.IsBetween(hour, 8f + DayCycle.PersonalJitter(id, 0.5f, 5), 16f);

        return DayCycle.IsBetween(hour,
            DayCycle.BedTime + DayCycle.PersonalJitter(id, 1f, 5),
            DayCycle.WakeTime + DayCycle.PersonalJitter(id, 0.5f, 6));
    }

    /// <summary>Quét công trình 1 lần mỗi frame: quảng trường (Tòa thị chính) và các lửa trại đang cháy.</summary>
    private void RefreshScheduleCache()
    {
        _goalHour = CurrentHour();
        _plazaBuildingId = 0;
        _campfires.Clear();
        if (buildingManager == null)
            return;

        for (int i = 0; i < buildingManager.activeCount; i++)
        {
            ref BuildingData b = ref buildingManager.allBuildings[i];
            if (!BuildingEffectRules.IsEffectActive(in b))
                continue;

            if (b.buildingType == BuildingType.CityHall && _plazaBuildingId == 0)
            {
                Vector2Int size = BuildingRules.GetFootprint(in b);
                _plazaBuildingId = b.buildingID;
                _plazaWorld = GetBuildingWorldPosition(in b);
                _plazaCell = new Vector2Int(b.coordX + (size.x - 1) / 2, b.coordY + (size.y - 1) / 2);
                _plazaOrigin = new Vector2Int(b.coordX, b.coordY);
                _plazaSize = Vector2Int.Max(Vector2Int.one, size);
            }
            else if (BuildingEffectRules.IsHeater(b.buildingType))   // Lửa trại / Lò sưởi: đêm vô gia cư tụ quanh
            {
                _campfires.Add(new CommuteGoal
                {
                    world = GetBuildingWorldPosition(in b),
                    cell = new Vector2Int(b.coordX, b.coordY),
                    buildingId = b.buildingID
                });
            }
        }
    }

    private bool TryGetPlazaGoal(int residentId, out CommuteGoal goal)
    {
        goal = default;
        if (_plazaBuildingId == 0)
            return false;

        goal.buildingId = _plazaBuildingId;

        // Quảng trường = dải ô ngay trước hai mặt tiền Tòa thị chính (mép -x và -y), không phải trên mái nhà
        int slots = _plazaSize.x + _plazaSize.y;
        int pick = DayCycle.PersonalHash(residentId, 13) % slots;
        Vector2Int cell = pick < _plazaSize.x
            ? new Vector2Int(_plazaOrigin.x + pick, _plazaOrigin.y - 1)
            : new Vector2Int(_plazaOrigin.x - 1, _plazaOrigin.y + pick - _plazaSize.x);

        if (gridController != null && gridController.IsInside(cell.x, cell.y) && !gridController.IsOccupied(cell.x, cell.y))
        {
            goal.cell = cell;
            goal.world = CellToWorld(cell.x, cell.y) + SlotOffset(residentId, 2);
        }
        else
        {
            goal.cell = _plazaCell;
            goal.world = _plazaWorld + SlotOffset(residentId, 2) * 2.5f;
        }
        return true;
    }

    private bool TryGetNearestCampfire(Vector3 near, int residentId, out CommuteGoal goal)
    {
        goal = default;
        float best = float.MaxValue;
        for (int i = 0; i < _campfires.Count; i++)
        {
            float d = (_campfires[i].world - near).sqrMagnitude;
            if (d < best)
            {
                best = d;
                goal = _campfires[i];
            }
        }

        if (best == float.MaxValue)
            return false;
        goal.world += SlotOffset(residentId, 3) * 1.5f;
        return true;
    }

    private bool TryResolveBuildingGoal(int buildingId, int residentId, int slot, out CommuteGoal goal, out BuildingType type)
    {
        goal = default;
        type = BuildingType.None;
        if (buildingManager == null || buildingId < 0)
            return false;

        int index = buildingManager.FindBuildingIndexById((ushort)buildingId);
        if (index < 0)
            return false;

        ref BuildingData building = ref buildingManager.GetBuildingRef(index);
        type = building.buildingType;
        Vector2Int footprint = Vector2Int.Max(Vector2Int.one, BuildingRules.GetFootprint(in building));
        goal.world = GetBuildingWorldPosition(in building) + SlotOffset(residentId, slot);
        goal.cell = new Vector2Int(
            building.coordX + (footprint.x - 1) / 2,
            building.coordY + (footprint.y - 1) / 2);
        goal.buildingId = building.buildingID;

        // Chỗ làm có điểm làm việc riêng (cửa hầm Mỏ): đi tới đó rồi khuất vào trong, không đứng giữa sân / đường ray
        if (slot == 1 && BuildingView.TryGetWorkSpot(building.buildingID, out Vector3 spot))
        {
            goal.world = spot + SlotOffset(residentId, slot) * 0.25f;
            if (gridController != null)
            {
                Vector2Int c = gridController.WorldToGrid(spot);
                goal.cell = new Vector2Int(
                    Mathf.Clamp(c.x, building.coordX, building.coordX + footprint.x - 1),
                    Mathf.Clamp(c.y, building.coordY, building.coordY + footprint.y - 1));
            }
            goal.indoors = true;
        }
        return true;
    }

    private static Vector3 SlotOffset(int residentId, int slot)
    {
        int seed = residentId * 3 + slot;
        float x = (seed % 7 - 3) * 0.18f;
        float y = ((seed / 7) % 5 - 2) * 0.12f;
        return new Vector3(x, y, 0f);
    }

    // Dân chưa có nhà tụ tập quanh giữa bản đồ (nơi camera mở ra), rải trong vùng 3x3 ô
    private Vector2Int FallbackCell(int residentId)
    {
        Vector2Int center = gridController != null
            ? new Vector2Int(gridController.Width / 2, gridController.Height / 2)
            : new Vector2Int(10, 10);

        return new Vector2Int(center.x - 1 + residentId % 3, center.y - 1 + (residentId / 3) % 3);
    }
}
