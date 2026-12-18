using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Tách các popup trước đây nằm sẵn trong GameplayHUD (Tạm dừng, Kết thúc ván, Sắc lệnh, Nghiên cứu) ra prefab:
/// bọc object popup trong một Canvas mới, chuyển script popup lên gốc Canvas (giữ nguyên giá trị Inspector),
/// lưu prefab rồi xoá khỏi scene. Nút HUD trỏ vào popup cũ được gắn lại qua HUDButtonBinder lúc chạy.
/// Cũng thêm nút "Thương nhân" (MerchantHudButton) vào GameplayHUD.
/// Chạy lại khi popup đã tách: bỏ qua popup đó (chỉnh thẳng trên prefab).
/// </summary>
public static partial class PopupPrefabBuilder
{
    private const string GameplayScenePath = "Assets/Scenes/GamePlayScene.unity";

    [MenuItem("Tools/LordSimulation/Popups/2. Extract Scene Popups")]
    public static void ExtractScenePopups()
    {
        EnsureFolder();
        Scene scene = OpenGameplayScene(out bool openedHere);
        if (!scene.IsValid())
            return;

        Transform hud = null;
        foreach (GameObject g in scene.GetRootGameObjects())
        {
            if (g.name == "GameplayHUD")
                hud = g.transform;
        }
        if (hud == null)
        {
            Debug.LogError("[Popups] Không thấy GameplayHUD trong " + GameplayScenePath);
            return;
        }

        Extract<PauseMenuController>(hud, "PauseMenu", "PauseMenu/Overlay", "PauseMenu/Overlay/Window", OrderWindow);
        Extract<GameOverPopupController>(hud, "GameOverPopup", "GameOverPopup/Overlay", "GameOverPopup/Overlay/Window", OrderGameOver);
        Extract<EdictPopupController>(hud, "EdictPopup", "EdictPopup", "EdictPopup/Window", OrderWindow);
        Extract<ResearchTreePopupController>(hud, "ResearchPopup", "ResearchPopup", "ResearchPopup/Window", OrderWindow);

        BindHudButtons(hud);
        EnsureMerchantHudButton(hud);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        if (openedHere)
            EditorSceneManager.CloseScene(scene, true);
        AssetDatabase.SaveAssets();
    }

    private static Scene OpenGameplayScene(out bool openedHere)
    {
        openedHere = false;
        Scene scene = SceneManager.GetSceneByPath(GameplayScenePath);
        if (scene.IsValid() && scene.isLoaded)
            return scene;
        openedHere = true;
        return EditorSceneManager.OpenScene(GameplayScenePath, OpenSceneMode.Additive);
    }

    /// <summary>
    /// childName: object popup trong GameplayHUD (giữ nguyên tên làm con của prefab để UISkinApplier tìm theo đường dẫn cũ).
    /// rootPath / windowPath: tính từ gốc prefab.
    /// </summary>
    private static void Extract<T>(Transform hud, string childName, string rootPath, string windowPath, int sortingOrder) where T : BasePopup
    {
        Transform child = hud.Find(childName);
        if (child == null)
        {
            Debug.Log($"[Popups] {childName} không còn trong GameplayHUD (đã tách trước đó) - sửa trên prefab {PathOf(typeof(T).Name)}.");
            return;
        }

        T old = child.GetComponent<T>();
        if (old == null)
        {
            Debug.LogError($"[Popups] {childName} không có {typeof(T).Name}.");
            return;
        }

        // Gốc prefab tạm nằm cùng scene (không đổi cha xuyên scene được)
        GameObject wrapper = new GameObject(typeof(T).Name, typeof(RectTransform));
        wrapper.layer = LayerMask.NameToLayer("UI");
        SceneManager.MoveGameObjectToScene(wrapper, hud.gameObject.scene);
        SetupCanvas(wrapper, sortingOrder);

        child.SetParent(wrapper.transform, false);

        // Chuyển script popup lên gốc Canvas, giữ mọi giá trị Inspector (tham chiếu tới con vẫn đúng)
        T popup = wrapper.AddComponent<T>();
        EditorUtility.CopySerialized(old, popup);
        Object.DestroyImmediate(old);

        Transform root = wrapper.transform.Find(rootPath);
        Transform window = wrapper.transform.Find(windowPath);
        SetRef(popup, "root", root != null ? root.gameObject : null);
        SetRef(popup, "window", window as RectTransform);
        SetInt(popup, "sortingOrder", sortingOrder);
        if (root != null)
            root.gameObject.SetActive(false);

        string path = PathOf(typeof(T).Name);
        PrefabUtility.SaveAsPrefabAsset(wrapper, path, out bool ok);
        if (!ok)
        {
            // Lưu hỏng thì trả popup về chỗ cũ để không mất dữ liệu
            Debug.LogError("[Popups] Không lưu được " + path + " - giữ nguyên trong scene.");
            child.SetParent(hud, false);
            T back = child.gameObject.AddComponent<T>();
            EditorUtility.CopySerialized(popup, back);
            Object.DestroyImmediate(wrapper);
            return;
        }

        Object.DestroyImmediate(wrapper);
        Debug.Log($"[Popups] Đã tách {childName} -> {path}");
    }

    /// <summary>Bỏ listener cố định trỏ vào popup cũ (đã mất) và gán nút cho HUDButtonBinder.</summary>
    private static void BindHudButtons(Transform hud)
    {
        foreach (Button button in hud.GetComponentsInChildren<Button>(true))
        {
            for (int i = button.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
            {
                if (button.onClick.GetPersistentTarget(i) == null)
                    UnityEventTools.RemovePersistentListener(button.onClick, i);
            }
        }

        HUDButtonBinder binder = hud.GetComponent<HUDButtonBinder>();
        if (binder == null)
            binder = hud.gameObject.AddComponent<HUDButtonBinder>();
        SetRef(binder, "btnEdicts", FindDeep(hud, "Btn_Luật")?.GetComponent<Button>());
        SetRef(binder, "btnResearch", FindDeep(hud, "Btn_Nghiên cứu")?.GetComponent<Button>());
        SetRef(binder, "btnPause", FindDeep(hud, "Btn_Cài đặt")?.GetComponent<Button>());
    }

    private static Transform FindDeep(Transform parent, string name)
    {
        foreach (Transform t in parent.GetComponentsInChildren<Transform>(true))
        {
            if (t.name == name)
                return t;
        }
        return null;
    }

    /// <summary>Nút "Thương nhân" góc dưới trái HUD (trước đây MerchantPopup tự dựng lúc chạy).</summary>
    private static void EnsureMerchantHudButton(Transform hud)
    {
        Transform existing = hud.Find("Btn_Merchant");
        if (existing != null)
            Object.DestroyImmediate(existing.gameObject);

        Image image = RuntimeUIKit.CreateButton(hud, "Btn_Merchant", "Thương nhân", Noop);
        image.gameObject.layer = LayerMask.NameToLayer("UI");
        RuntimeUIKit.SetButtonStyle(image, RuntimeUIKit.ButtonStyle.Active);
        RectTransform rt = image.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 0f);
        rt.pivot = new Vector2(0f, 0f);
        rt.anchoredPosition = new Vector2(34f, 34f);
        rt.sizeDelta = new Vector2(150f, 64f);

        MerchantHudButton hudButton = image.gameObject.AddComponent<MerchantHudButton>();
        SetRef(hudButton, "button", image.GetComponent<Button>());
        SetRef(hudButton, "label", image.GetComponentInChildren<TextMeshProUGUI>());
        // Ẩn sẵn phần hình; MerchantHudButton bật khi thương nhân tới
        image.enabled = false;
        image.GetComponentInChildren<TextMeshProUGUI>().enabled = false;
    }
}
