using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Tạo / cập nhật group Addressables cho dữ liệu nạp theo nhu cầu:
///  - UI:    UISkin (+ sprite HUD nó tham chiếu), ảnh nền Cổng (nạp khi mở Cổng, giải phóng khi đóng),
///           popup prefab Assets/Prefabs/UI/Popups/*.prefab (address "Popup/&lt;tên&gt;", PopupManager nạp) - chung group
///           với UISkin để sprite không bị nhân đôi sang bundle khác
///  - Music: mỗi bài một bundle riêng (PackSeparately) để nạp mùa nào chỉ tải bài đó
/// Address lấy từ GameAssets. Chạy lại an toàn. Build game sẽ tự build Addressables (BuildWithPlayer).
/// </summary>
public static class AddressablesSetup
{
    private const string UIGroup = "UI";
    private const string MusicGroup = "Music";

    private static readonly (string path, string key)[] MusicEntries =
    {
        // Nhạc của nhóm (Drive "sound game", 30/11/2026) thay bộ nhạc tạm CozyPuzzle/Etirwer
        ("Assets/Audio/Music/Menu_Home.mp3", GameAssets.MusicMenuKey),
        ("Assets/Audio/Music/Spring.mp3", GameAssets.MusicSpringKey),
        ("Assets/Audio/Music/Summer_2.mp3", GameAssets.MusicSummerKey),
        ("Assets/Audio/Music/Autumn.mp3", GameAssets.MusicAutumnKey),
        ("Assets/Audio/Music/Winter.mp3", GameAssets.MusicWinterKey),
        ("Assets/Audio/Ambient/Ambient_General.mp3", GameAssets.AmbientGeneralKey),
    };

    [MenuItem("Tools/LordSimulation/Addressables/Setup Groups")]
    public static void SetupGroups()
    {
        UISkinSetup.CreateOrUpdateSkin(); // đảm bảo UISkin đã nằm ở thư mục Addressables

        AddressableAssetSettings settings = AddressableAssetSettingsDefaultObject.GetSettings(true);
        settings.BuildAddressablesWithPlayerBuild = AddressableAssetSettings.PlayerBuildOption.BuildWithPlayer;

        AddressableAssetGroup ui = EnsureGroup(settings, UIGroup, BundledAssetGroupSchema.BundlePackingMode.PackTogether);
        AddEntry(settings, ui, UISkinSetup.SkinPath, GameAssets.UISkinKey);
        AddEntry(settings, ui, "Assets/UI/Generated/FilteringResidentMockup.png", GameAssets.GateBackgroundKey);   // ảnh nền màn Cổng (18/12/2026)
        AddPopupEntries(settings, ui);

        AddressableAssetGroup music = EnsureGroup(settings, MusicGroup, BundledAssetGroupSchema.BundlePackingMode.PackSeparately);
        RemoveStaleMusicEntries(settings, music);
        foreach ((string path, string key) in MusicEntries)
        {
            ConfigureMusicImport(path);
            AddEntry(settings, music, path, key);
        }

        settings.SetDirty(AddressableAssetSettings.ModificationEvent.BatchModification, null, true, true);
        AssetDatabase.SaveAssets();
        ClearOldMusicReferences();
        Debug.Log("[Addressables] Đã cấu hình group UI + Music.");
    }

    /// <summary>Chỉ đăng ký popup prefab (Tools/LordSimulation/Popups/Build All gọi sau khi dựng prefab).</summary>
    public static void SetupPopupGroup()
    {
        AddressableAssetSettings settings = AddressableAssetSettingsDefaultObject.GetSettings(true);
        AddressableAssetGroup ui = EnsureGroup(settings, UIGroup, BundledAssetGroupSchema.BundlePackingMode.PackTogether);
        AddPopupEntries(settings, ui);
        settings.SetDirty(AddressableAssetSettings.ModificationEvent.BatchModification, null, true, true);
        AssetDatabase.SaveAssets();
    }

    private static void AddPopupEntries(AddressableAssetSettings settings, AddressableAssetGroup group)
    {
        if (!AssetDatabase.IsValidFolder(PopupPrefabBuilder.Folder))
            return;
        int count = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { PopupPrefabBuilder.Folder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            AddEntry(settings, group, path, PopupManager.KeyPrefix + System.IO.Path.GetFileNameWithoutExtension(path));
            count++;
        }
        Debug.Log($"[Addressables] Đã đăng ký {count} popup prefab (address {PopupManager.KeyPrefix}<tên>).");
    }

    private static AddressableAssetGroup EnsureGroup(AddressableAssetSettings settings, string name, BundledAssetGroupSchema.BundlePackingMode packing)
    {
        AddressableAssetGroup group = settings.FindGroup(name);
        if (group == null)
            group = settings.CreateGroup(name, false, false, true, null, typeof(BundledAssetGroupSchema), typeof(ContentUpdateGroupSchema));

        BundledAssetGroupSchema bundled = group.GetSchema<BundledAssetGroupSchema>();
        if (bundled != null)
        {
            bundled.BundleMode = packing;
            bundled.Compression = BundledAssetGroupSchema.BundleCompressionMode.LZ4;
            bundled.IncludeInBuild = true;
        }
        return group;
    }

    private static void AddEntry(AddressableAssetSettings settings, AddressableAssetGroup group, string path, string address)
    {
        string guid = AssetDatabase.AssetPathToGUID(path);
        if (string.IsNullOrEmpty(guid))
        {
            Debug.LogWarning("[Addressables] Không thấy asset " + path);
            return;
        }
        AddressableAssetEntry entry = settings.CreateOrMoveEntry(guid, group, false, false);
        entry.SetAddress(address, false);
    }

    /// <summary>
    /// Bỏ khỏi group Music các bài không còn trong MusicEntries (vd. bộ nhạc tạm cũ),
    /// tránh hai asset trùng address khiến LoadAsync nạp nhầm bài cũ.
    /// </summary>
    private static void RemoveStaleMusicEntries(AddressableAssetSettings settings, AddressableAssetGroup group)
    {
        var keep = new System.Collections.Generic.HashSet<string>();
        foreach ((string path, string _) in MusicEntries)
            keep.Add(AssetDatabase.AssetPathToGUID(path));

        var stale = new System.Collections.Generic.List<string>();
        foreach (AddressableAssetEntry entry in group.entries)
        {
            if (!keep.Contains(entry.guid))
                stale.Add(entry.guid);
        }
        foreach (string guid in stale)
            settings.RemoveAssetEntry(guid, false);
    }

    /// <summary>Nhạc nền dài: nén Vorbis, nạp nền, không nạp sẵn khi mở bundle.</summary>
    private static void ConfigureMusicImport(string path)
    {
        if (!(AssetImporter.GetAtPath(path) is AudioImporter importer))
            return;

        AudioImporterSampleSettings sample = importer.defaultSampleSettings;
        sample.loadType = AudioClipLoadType.CompressedInMemory;
        sample.compressionFormat = AudioCompressionFormat.Vorbis;
        sample.quality = 0.8f; // 0.6 làm vỡ tiếng ở cú bass/trống mạnh
        sample.preloadAudioData = false;
        importer.defaultSampleSettings = sample;
        importer.loadInBackground = true;
        importer.SaveAndReimport();
    }

    /// <summary>
    /// MusicManager không còn trường AudioClip cho nhạc nền; lưu lại LoadingScene để bỏ hẳn tham chiếu cũ
    /// (nếu còn, các bài nhạc vẫn bị nạp cùng scene và mất tác dụng của Addressables).
    /// </summary>
    private static void ClearOldMusicReferences()
    {
        const string loadingScene = "Assets/Scenes/LoadingScene.unity";
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;
        var scene = EditorSceneManager.OpenScene(loadingScene, OpenSceneMode.Single);
        foreach (MusicManager music in Object.FindObjectsByType<MusicManager>(FindObjectsSortMode.None))
            EditorUtility.SetDirty(music);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }
}
