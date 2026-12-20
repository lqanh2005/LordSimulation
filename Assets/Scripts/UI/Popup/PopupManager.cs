using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// Nạp và quản lý popup prefab (BasePopup). Prefab nạp qua Addressables theo address "Popup/&lt;tên lớp&gt;"
/// (group "UI" cùng UISkin, đăng ký bằng Tools/LordSimulation/Popups/Build All), sinh một instance cho mỗi scene
/// (instance nằm ở gốc scene đang chạy, đổi scene thì bị huỷ theo và lần gọi sau tự sinh lại).
/// Popup phải chạy logic từ đầu scene (nghe sự kiện, bắt click) thì gọi Preload&lt;T&gt;() lúc khởi tạo scene.
/// </summary>
public static class PopupManager
{
    public const string KeyPrefix = "Popup/";

    /// <summary>
    /// Mọi popup prefab - màn Loading nạp bất đồng bộ trước (GameDataPreloader). WebGL không nạp đồng bộ được,
    /// thiếu popup ở đây thì Get&lt;T&gt;() lỗi trên web. Thêm popup mới thì thêm vào danh sách (PopupPreloadTests kiểm tra).
    /// </summary>
    public static readonly Type[] AllTypes =
    {
        typeof(ImmigrationPopupUI), typeof(BuildingInfoPopup), typeof(ConfirmDialog), typeof(EdictPopupController),
        typeof(EmergencyCard), typeof(GameOverPopupController), typeof(LetterWindow), typeof(MailWindow),
        typeof(MerchantPopup), typeof(NoticeWindow), typeof(PauseMenuController), typeof(ResearchTreePopupController),
        typeof(ResidentInfoPopup), typeof(SaveLoadWindow), typeof(SettingsPopup), typeof(StorageWindow),
        typeof(TreasuryWindow), typeof(TutorialOverlay),
    };

    private static readonly Dictionary<Type, BasePopup> Instances = new Dictionary<Type, BasePopup>();
    // Thứ tự mở gần nhất (cuối = trên cùng) để xếp sortingOrder trong cùng tầng
    private static readonly List<BasePopup> Order = new List<BasePopup>();

    // Project tắt Domain Reload: dọn tham chiếu của lần Play trước
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instances.Clear();
        Order.Clear();
    }

    public static string KeyOf(Type type) => KeyPrefix + type.Name;

    /// <summary>Instance đã có trong scene (không sinh mới); chưa có thì null.</summary>
    public static T Find<T>() where T : BasePopup
    {
        if (Instances.TryGetValue(typeof(T), out BasePopup popup) && popup != null)
            return (T)popup;
        return null;
    }

    /// <summary>Instance của popup; chưa có thì nạp prefab và sinh ra (root tắt sẵn).</summary>
    public static T Get<T>() where T : BasePopup
    {
        T existing = Find<T>();
        if (existing != null)
            return existing;

        // Có thể đã nằm sẵn trong scene (vd. đặt tay để thử) -> dùng luôn
        T inScene = Object.FindFirstObjectByType<T>(FindObjectsInactive.Include);
        if (inScene != null)
        {
            Instances[typeof(T)] = inScene;
            return inScene;
        }

        string key = KeyOf(typeof(T));
        GameObject prefab = GameAssets.LoadSync<GameObject>(key);
        if (prefab == null)
        {
            Debug.LogError($"[PopupManager] Không nạp được prefab '{key}'. Chạy Tools/LordSimulation/Popups/Build All.");
            return null;
        }

        GameObject go = Object.Instantiate(prefab);
        go.name = prefab.name;
        T popup = go.GetComponent<T>();
        if (popup == null)
        {
            Debug.LogError($"[PopupManager] Prefab '{key}' không có component {typeof(T).Name}.");
            Object.Destroy(go);
            return null;
        }

        Instances[typeof(T)] = popup;
        popup.Canvas.sortingOrder = popup.BaseSortingOrder;
        return popup;
    }

    /// <summary>Sinh sẵn popup (để nó nghe sự kiện / chạy Update ngay từ đầu scene).</summary>
    public static void Preload<T>() where T : BasePopup => Get<T>();

    public static T Show<T>() where T : BasePopup
    {
        T popup = Get<T>();
        if (popup != null)
            popup.Show();
        return popup;
    }

    public static void Hide<T>() where T : BasePopup
    {
        T popup = Find<T>();
        if (popup != null)
            popup.Hide();
    }

    public static void Toggle<T>() where T : BasePopup
    {
        T popup = Get<T>();
        if (popup != null)
            popup.Toggle();
    }

    public static bool IsOpen<T>() where T : BasePopup
    {
        T popup = Find<T>();
        return popup != null && popup.IsOpen;
    }

    /// <summary>Popup đang mở nằm trên cùng (sortingOrder cao nhất); không có thì null.</summary>
    public static BasePopup TopOpen()
    {
        BasePopup best = null;
        foreach (BasePopup p in Instances.Values)
        {
            if (p == null || !p.IsOpen)
                continue;
            if (best == null || p.Canvas.sortingOrder > best.Canvas.sortingOrder)
                best = p;
        }
        return best;
    }

    /// <summary>Đưa popup lên trên các popup cùng tầng (gọi từ BasePopup.Show).</summary>
    public static void BringToFront(BasePopup popup)
    {
        if (popup == null)
            return;
        if (!Instances.ContainsKey(popup.GetType()) || Instances[popup.GetType()] == null)
            Instances[popup.GetType()] = popup;

        Order.Remove(popup);
        Order.RemoveAll(p => p == null);
        Order.Add(popup);
        for (int i = 0; i < Order.Count; i++)
            Order[i].Canvas.sortingOrder = Order[i].BaseSortingOrder + i;
    }

    internal static void Unregister(BasePopup popup)
    {
        Order.Remove(popup);
        if (popup != null && Instances.TryGetValue(popup.GetType(), out BasePopup current) && current == popup)
            Instances.Remove(popup.GetType());
    }
}
