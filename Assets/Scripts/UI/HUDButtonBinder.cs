using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Gắn các nút HUD chưa có listener cố định: Cổng thành → mở kiểm duyệt, Chuông → cửa sổ Thông báo, Thư → Hộp thư,
/// Bánh răng → Cài đặt, Bản đồ (chưa có Bản đồ thế giới → báo), Kho → cửa sổ Kho, Thuế → Ngân khố, Sắc lệnh / Nghiên cứu
/// → popup prefab qua PopupManager. Menu Tạm dừng mở bằng Esc.
/// Gắn trên GameplayHUD (UISkinApplier tự thêm và gán tham chiếu).
/// </summary>
public class HUDButtonBinder : MonoBehaviour
{
    [SerializeField] private Button btnGate;
    [SerializeField] private Button btnNotices;
    [SerializeField] private Button btnMap;
    [SerializeField] private Button btnStorage;
    [SerializeField] private Button btnTax;
    [SerializeField] private Button btnEdicts;
    [SerializeField] private Button btnResearch;
    [SerializeField] private Button btnPause;      // nút bánh răng góc phải trên -> Cài đặt
    [SerializeField] private Button btnLetter;     // nút phong thư góc phải trên -> Hộp thư

    /// <summary>Nút Cổng thành (tutorial khoét sáng).</summary>
    public Button GateButton => btnGate;

    private void Awake()
    {
        if (btnGate != null)
            btnGate.onClick.AddListener(UIActions.OpenGate);
        if (btnNotices != null)
            btnNotices.onClick.AddListener(PopupManager.Toggle<NoticeWindow>);
        if (btnMap != null)
            btnMap.onClick.AddListener(OnMapClicked);
        if (btnStorage != null)
            btnStorage.onClick.AddListener(PopupManager.Toggle<StorageWindow>);
        if (btnTax != null)
            btnTax.onClick.AddListener(PopupManager.Toggle<TreasuryWindow>);
        // Nút mở popup prefab (trước đây gắn listener cố định vào popup nằm trong scene)
        if (btnEdicts != null)
            btnEdicts.onClick.AddListener(UIActions.OpenEdicts);
        if (btnResearch != null)
            btnResearch.onClick.AddListener(UIActions.OpenResearch);
        if (btnPause != null)
            btnPause.onClick.AddListener(PopupManager.Toggle<SettingsPopup>);
        if (btnLetter != null)
            btnLetter.onClick.AddListener(PopupManager.Toggle<MailWindow>);
    }

    private static void OnMapClicked()
    {
        NotificationFeed.Show("Bản đồ thế giới chưa có trong bản này", NoticeLevel.Info, "world-map");
    }
}
