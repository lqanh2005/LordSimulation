using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Nút "Thương nhân" ở góc dưới trái HUD: chỉ hiện khi thương nhân đang ở Cổng, bấm để mở MerchantPopup.
/// Nằm sẵn trong GameplayHUD (Tools/LordSimulation/Popups/Build All tự thêm vào scene).
/// </summary>
public class MerchantHudButton : MonoBehaviour
{
    [SerializeField] private Button button;
    [SerializeField] private TextMeshProUGUI label;

    private MerchantManager _merchant;

    private void Awake()
    {
        if (button == null)
            button = GetComponent<Button>();
        if (button != null)
            button.onClick.AddListener(PopupManager.Toggle<MerchantPopup>);
    }

    private void OnEnable()
    {
        GameEvents.Listen(EventID.MerchantArrived, OnMerchantChanged);
        GameEvents.Listen(EventID.MerchantLeft, OnMerchantChanged);
        GameEvents.Listen(EventID.MerchantTraded, OnMerchantChanged);
        GameEvents.Listen(EventID.MonthChanged, OnMerchantChanged);
        GameEvents.Listen(EventID.LoadCompleted, OnMerchantChanged);
    }

    private void OnDisable()
    {
        GameEvents.Unlisten(EventID.MerchantArrived, OnMerchantChanged);
        GameEvents.Unlisten(EventID.MerchantLeft, OnMerchantChanged);
        GameEvents.Unlisten(EventID.MerchantTraded, OnMerchantChanged);
        GameEvents.Unlisten(EventID.MonthChanged, OnMerchantChanged);
        GameEvents.Unlisten(EventID.LoadCompleted, OnMerchantChanged);
    }

    private void Start() => Refresh();

    private void OnMerchantChanged(object param) => Refresh();

    private void Refresh()
    {
        if (_merchant == null)
            _merchant = MerchantPopup.FindMerchant();
        bool present = _merchant != null && _merchant.IsPresent;

        // Tắt phần hình (Image + chữ) thay vì cả GameObject để component vẫn nghe sự kiện
        if (button != null)
        {
            button.enabled = present;
            if (button.targetGraphic != null)
                button.targetGraphic.enabled = present;
        }
        if (label != null)
        {
            label.enabled = present;
            if (present)
                label.text = $"Thương nhân\n<size=13>còn {_merchant.MonthsLeft} tháng</size>";
        }
    }
}
