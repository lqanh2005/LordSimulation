using System;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SaveLoadManager : MonoBehaviour
{
    [Header("Cấu Hình Tệp Tin")]
    [SerializeField] private string saveSlotFileName = "city_save_slot_1.dat";
    [SerializeField] private bool enableAutoSave = true;
    [SerializeField] private float autoSaveIntervalMinutes = 5f;

    [Header("Tên Scene Gameplay")]
    [SerializeField] private string gameplaySceneName = "GamePlayScene";

    /// <summary>Số ô lưu trong màn Lưu / Tải game. Ô 1 dùng đúng file cũ nên save cũ vẫn mở được.</summary>
    public const int SlotCount = 5;

    private string _saveFilePath;
    private float _autoSaveTimer;
    private bool _isSaving;

    /// <summary>Ô đang dùng cho lưu tự động / Tiếp tục (0-based).</summary>
    public int ActiveSlot { get; private set; }

    /// <summary>Thông tin hiển thị một ô lưu (đọc từ file .meta đi kèm).</summary>
    public struct SlotInfo
    {
        public bool exists;
        public DateTime savedAt;
        public int year;
        public int month;
        public int population;
        public bool hasMeta;
    }

    public void Init()
    {
        // Tiếp tục = bản lưu mới nhất
        int latest = GetLatestSlot();
        SetActiveSlot(latest >= 0 ? latest : 0);
    }

    /// <summary>Thư mục lưu thay thế (chỉ test PlayMode dùng, để không ghi đè save thật). null = persistentDataPath.</summary>
    public static string DirectoryOverride;

    // Project tắt Domain Reload: test lỗi giữa chừng (không chạy TearDown) không được để save thật ghi vào thư mục tạm
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => DirectoryOverride = null;

    public string GetSlotPath(int slot)
    {
        string file = slot <= 0 ? saveSlotFileName : $"city_save_slot_{slot + 1}.dat";
        return Path.Combine(string.IsNullOrEmpty(DirectoryOverride) ? Application.persistentDataPath : DirectoryOverride, file);
    }

    public void SetActiveSlot(int slot)
    {
        ActiveSlot = Mathf.Clamp(slot, 0, SlotCount - 1);
        _saveFilePath = GetSlotPath(ActiveSlot);
    }

    public void SaveToSlot(int slot)
    {
        SetActiveSlot(slot);
        SaveGame();
    }

    public bool LoadFromSlot(int slot)
    {
        SetActiveSlot(slot);
        return LoadGame();
    }

    public int GetLatestSlot()
    {
        int best = -1;
        DateTime bestTime = DateTime.MinValue;
        for (int i = 0; i < SlotCount; i++)
        {
            string path = GetSlotPath(i);
            if (!File.Exists(path))
                continue;
            DateTime time = File.GetLastWriteTime(path);
            if (best < 0 || time > bestTime)
            {
                best = i;
                bestTime = time;
            }
        }
        return best;
    }

    public SlotInfo GetSlotInfo(int slot)
    {
        var info = new SlotInfo();
        string path = GetSlotPath(slot);
        if (!File.Exists(path))
            return info;

        info.exists = true;
        info.savedAt = File.GetLastWriteTime(path);
        try
        {
            string metaPath = path + ".meta";
            if (File.Exists(metaPath))
            {
                string[] parts = File.ReadAllText(metaPath).Split('|');
                if (parts.Length >= 3
                    && int.TryParse(parts[0], out info.year)
                    && int.TryParse(parts[1], out info.month)
                    && int.TryParse(parts[2], out info.population))
                    info.hasMeta = true;
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[SaveLoadManager] Không đọc được meta ô {slot + 1}: {ex.Message}");
        }
        return info;
    }

    private void WriteSlotMeta(in GlobalSystemData data)
    {
        try
        {
            File.WriteAllText(_saveFilePath + ".meta", $"{data.currentYear}|{data.currentMonth}|{data.totalPopulation}");
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[SaveLoadManager] Không ghi được meta: {ex.Message}");
        }
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        // Tự động lưu khi người chơi ẩn app / home ra ngoài
        if (pauseStatus && CanAutoSave())
        {
            SaveGame();
        }
    }

    private void OnApplicationQuit()
    {
        // Tự động lưu trước khi ứng dụng đóng hoàn toàn
        if (CanAutoSave())
        {
            SaveGame();
        }
    }

    public void TickAutoSave(float deltaTime)
    {
        if (!enableAutoSave || autoSaveIntervalMinutes <= 0f)
            return;

        _autoSaveTimer += deltaTime;
        if (_autoSaveTimer < autoSaveIntervalMinutes * 60f)
            return;

        _autoSaveTimer = 0f;
        SaveGame();
    }

    public void ResetAutoSaveTimer()
    {
        _autoSaveTimer = 0f;
    }

    private bool CanAutoSave()
    {
        GamePlayController gameplay = GamePlayController.Instance;
        if (gameplay == null
            || !gameplay.IsIn(GamePlayStateID.Playing) && !gameplay.IsIn(GamePlayStateID.Paused))
            return false;

        if (GameController.Instance != null)
            return GameController.Instance.IsIn(AppStateID.GamePlay);

        return SceneManager.GetActiveScene().name == gameplaySceneName;
    }

    public void SaveGame()
    {
        // Tutorial ván mới: tháng đóng băng, dân chưa đủ -> không cho lưu (kể cả tự lưu khi về menu)
        if (TutorialState.Active)
        {
            NotificationFeed.Show("Hoàn thành hướng dẫn trước khi lưu", NoticeLevel.Warning, "tutorial-save");
            return;
        }

        if (_isSaving)
        {
            Debug.LogWarning("[SaveLoadManager] Đang lưu, bỏ qua yêu cầu trùng lặp.");
            return;
        }

        if (string.IsNullOrEmpty(_saveFilePath))
        {
            Debug.LogError("[SaveLoadManager] Chưa Init() — không thể lưu.");
            GameEvents.Post(EventID.SaveFailed, "Chưa khởi tạo thư mục lưu");
            return;
        }

        if (GamePlayController.Instance == null || GamePlayController.Instance.playerContain == null)
        {
            Debug.LogError("[SaveLoadManager] GamePlayController hoặc PlayerContain chưa sẵn sàng.");
            GameEvents.Post(EventID.SaveFailed, "Màn chơi chưa sẵn sàng");
            return;
        }

        GameEvents.Post(EventID.SaveStarted);
        _isSaving = true;

        string tempPath = _saveFilePath + ".tmp";
        string backupPath = _saveFilePath + ".bak";

        try
        {
            PlayerContain contain = GamePlayController.Instance.playerContain;

            GlobalSystemData globalData = contain.globalSystemManager.GetGlobalDataRef();
            globalData.currentGameSpeed = GamePlayController.Instance.ResolveSaveSpeed(globalData.currentGameSpeed);

            ResidentData[] residents = contain.residentManager.allResidents;
            int residentCount = contain.residentManager.activeCount;

            BuildingData[] buildings = contain.buildingManager.allBuildings;
            int buildingCount = contain.buildingManager.activeCount;

            EdictRuleData[] edicts = contain.edictManager.allEdicts;
            int edictCount = contain.edictManager.activeCount;

            TradeRouteData[] tradeRoutes = contain.tradeManager.allTradeRoutes;
            int tradeCount = contain.tradeManager.activeCount;

            using (FileStream fs = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None))
            using (BinaryWriter writer = new BinaryWriter(fs))
            {
                CitySaveSerializer.SerializeFullGame(
                    writer,
                    in globalData,
                    residents, residentCount,
                    buildings, buildingCount,
                    edicts, edictCount,
                    tradeRoutes, tradeCount,
                    contain.immigrationManager.waitingApplicants,
                    contain.immigrationManager.waitingCount,
                    contain.researchManager != null ? contain.researchManager.GetSaveData() : default,
                    contain.merchantManager != null ? contain.merchantManager.GetSaveData() : default
                );
            }

            if (File.Exists(_saveFilePath))
            {
                File.Replace(tempPath, _saveFilePath, backupPath);
            }
            else
            {
                File.Move(tempPath, _saveFilePath);
            }

            WriteSlotMeta(in globalData);
            Debug.Log($"[SaveLoadManager] Lưu game thành công vào: {_saveFilePath}");
            GameEvents.Post(EventID.SaveCompleted);
        }
        catch (Exception ex)
        {
            TryDeleteFile(tempPath);
            Debug.LogError($"[SaveLoadManager] Lỗi lưu game: {ex.Message}");
            GameEvents.Post(EventID.SaveFailed, ex.Message);
        }
        finally
        {
            _isSaving = false;
        }
    }

    public bool LoadGame()
    {
        // Tutorial ván mới: nạp đè lên ván đang hướng dẫn sẽ giữ tháng đóng băng / xây miễn phí -> không cho tải
        if (TutorialState.Active)
        {
            NotificationFeed.Show("Hoàn thành hoặc bỏ qua hướng dẫn trước khi tải bản lưu", NoticeLevel.Warning, "tutorial-load");
            return false;
        }

        if (string.IsNullOrEmpty(_saveFilePath))
        {
            Debug.LogError("[SaveLoadManager] Chưa Init() — không thể nạp.");
            GameEvents.Post(EventID.LoadFailed, "Chưa khởi tạo thư mục lưu");
            return false;
        }

        if (!File.Exists(_saveFilePath))
        {
            Debug.LogWarning($"[SaveLoadManager] Không tìm thấy file save tại: {_saveFilePath}");
            GameEvents.Post(EventID.LoadFailed, "Không tìm thấy bản lưu");
            return false;
        }

        if (GamePlayController.Instance == null || GamePlayController.Instance.playerContain == null)
        {
            Debug.LogError("[SaveLoadManager] GamePlayController hoặc PlayerContain chưa sẵn sàng.");
            GameEvents.Post(EventID.LoadFailed, "Màn chơi chưa sẵn sàng");
            return false;
        }

        GameEvents.Post(EventID.LoadStarted);
        PlayerContain contain = GamePlayController.Instance.playerContain;
        if (contain.immigrationManager != null)
            contain.immigrationManager.SetSuppressArrivals(true);
        if (contain.edictManager != null)
            contain.edictManager.SetSuppressEffects(true);

        try
        {
            // Đọc vào mảng tạm: file hỏng giữa chừng sẽ không làm bẩn dữ liệu đang chạy
            ResidentData[] residentBuffer = new ResidentData[contain.residentManager.allResidents.Length];
            BuildingData[] buildingBuffer = new BuildingData[contain.buildingManager.allBuildings.Length];
            EdictRuleData[] edictBuffer = new EdictRuleData[contain.edictManager.allEdicts.Length];
            TradeRouteData[] tradeBuffer = new TradeRouteData[contain.tradeManager.allTradeRoutes.Length];
            ResidentData[] immigrantBuffer = new ResidentData[contain.immigrationManager.waitingApplicants.Length];

            using (FileStream fs = new FileStream(_saveFilePath, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (BinaryReader reader = new BinaryReader(fs))
            {
                CitySaveSerializer.DeserializeFullGame(
                    reader,
                    out GlobalSystemData globalData,
                    residentBuffer, out int residentCount,
                    buildingBuffer, out int buildingCount,
                    edictBuffer, out int edictCount,
                    tradeBuffer, out int tradeCount,
                    immigrantBuffer, out int immigrantCount,
                    out ResearchSaveData researchData,
                    out MerchantSaveData merchantData
                );

                Array.Copy(residentBuffer, contain.residentManager.allResidents, residentBuffer.Length);
                Array.Copy(buildingBuffer, contain.buildingManager.allBuildings, buildingBuffer.Length);
                Array.Copy(edictBuffer, contain.edictManager.allEdicts, edictBuffer.Length);
                Array.Copy(tradeBuffer, contain.tradeManager.allTradeRoutes, tradeBuffer.Length);
                Array.Copy(immigrantBuffer, contain.immigrationManager.waitingApplicants, immigrantBuffer.Length);

                contain.globalSystemManager.SetGlobalData(globalData);
                contain.residentManager.activeCount = residentCount;
                contain.buildingManager.activeCount = buildingCount;
                contain.buildingManager.InvalidateIdCache();
                contain.edictManager.activeCount = edictCount;
                contain.tradeManager.activeCount = tradeCount;
                contain.immigrationManager.waitingCount = immigrantCount;
                if (contain.researchManager != null)
                    contain.researchManager.ApplySaveData(in researchData);
                if (contain.merchantManager != null)
                    contain.merchantManager.ApplySaveData(in merchantData);

                ClearInactiveSlots(contain.residentManager.allResidents, residentCount);
                ClearInactiveSlots(contain.buildingManager.allBuildings, buildingCount);
                ClearInactiveSlots(contain.edictManager.allEdicts, edictCount);
                ClearInactiveSlots(contain.tradeManager.allTradeRoutes, tradeCount);
                ClearInactiveSlots(contain.immigrationManager.waitingApplicants, immigrantCount);
            }

            contain.residentManager.RebindAllVisualAgents();
            // Tính lại chỉ số tổng (dân số, % hạnh phúc…) ngay — save cũ lưu hạnh phúc theo thang 0–1
            contain.residentManager.RefreshMetricsCache();
            contain.buildingManager.RebuildVisualCity();
            contain.immigrationManager.RefreshAfterLoad();
            contain.edictManager.RefreshAfterLoad();

            _autoSaveTimer = 0f;
            ResidentSocialSystem.ResetStats();
            EconomySystem.ResetStatics();
            Debug.Log("[SaveLoadManager] Nạp game thành công!");
            GameEvents.Post(EventID.LoadCompleted);
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogError($"[SaveLoadManager] Lỗi nạp game: {ex.Message}");
            GameEvents.Post(EventID.LoadFailed, ex.Message);
            return false;
        }
        finally
        {
            if (contain.immigrationManager != null)
                contain.immigrationManager.SetSuppressArrivals(false);
            if (contain.edictManager != null)
                contain.edictManager.SetSuppressEffects(false);
        }
    }

    public bool HasSaveFile() => !string.IsNullOrEmpty(_saveFilePath) && File.Exists(_saveFilePath);

    public void DeleteSaveFile()
    {
        if (HasSaveFile())
        {
            File.Delete(_saveFilePath);
            Debug.Log("[SaveLoadManager] Đã xóa file save hiện tại.");
        }
    }

    private static void ClearInactiveSlots<T>(T[] array, int activeCount) where T : struct
    {
        if (activeCount >= array.Length)
            return;

        Array.Clear(array, activeCount, array.Length - activeCount);
    }

    private static void TryDeleteFile(string path)
    {
        if (string.IsNullOrEmpty(path) || !File.Exists(path))
            return;

        try
        {
            File.Delete(path);
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[SaveLoadManager] Không xóa được file tạm {path}: {ex.Message}");
        }
    }
}
