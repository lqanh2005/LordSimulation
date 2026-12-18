using UnityEngine;

/// <summary>
/// Gốc chung của mọi popup dạng prefab (Assets/Prefabs/UI/Popups, address "Popup/&lt;tên lớp&gt;").
/// Cấu trúc prefab: gốc = Canvas riêng (Screen Space Overlay, CanvasScaler 1920x1080) + script popup, luôn bật
/// để còn nghe sự kiện / Update; con `root` (có UIPopupAnim) là phần hiện / ẩn; `window` là khung chính.
/// Mở / đóng qua PopupManager (Show&lt;T&gt; / Hide&lt;T&gt; / Toggle&lt;T&gt;) hoặc gọi thẳng Show / Hide trên instance.
/// Prefab dựng bằng Tools/LordSimulation/Popups (Editor/PopupPrefabBuilder*.cs).
/// </summary>
[RequireComponent(typeof(Canvas))]
public abstract class BasePopup : MonoBehaviour
{
    [Header("Popup")]
    [SerializeField] protected GameObject root;
    [SerializeField] protected RectTransform window;
    [Tooltip("Thứ tự vẽ gốc của Canvas; popup mở sau cùng được cộng thêm để nằm trên các popup cùng tầng")]
    [SerializeField] private int sortingOrder = 100;

    private Canvas _canvas;

    public Canvas Canvas => _canvas != null ? _canvas : _canvas = GetComponent<Canvas>();
    public int BaseSortingOrder => sortingOrder;
    public GameObject Root => root;

    /// <summary>Đang hiện và không trong lúc chạy hiệu ứng đóng.</summary>
    public virtual bool IsOpen => root != null && UIPopupAnim.IsVisible(root);

    protected virtual void Awake()
    {
        // Prefab lưu root đang tắt; phòng khi ai đó lưu nhầm lúc đang bật thì tắt thẳng (không chạy hiệu ứng)
        if (root != null && root.activeSelf)
            root.SetActive(false);
    }

    protected virtual void OnDestroy()
    {
        PopupManager.Unregister(this);
    }

    public virtual void Show()
    {
        if (root == null)
            return;
        PopupManager.BringToFront(this);
        UIPopupAnim.Show(root);
    }

    public virtual void Hide()
    {
        if (root != null)
            UIPopupAnim.Hide(root);
    }

    public void Toggle()
    {
        if (IsOpen)
            Hide();
        else
            Show();
    }

    /// <summary>Tắt ngay không chạy hiệu ứng (vd. khi nạp bản lưu).</summary>
    public void HideImmediate()
    {
        if (root != null)
            root.SetActive(false);
    }
}
