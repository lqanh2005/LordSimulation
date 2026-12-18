using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Cửa sổ Lưu / Tải theo Mockup_Save (1000x620): "Chọn ô lưu" bên trái (icon đĩa, "Ô 01", ngày trong game + giờ lưu),
/// "Thông tin bản lưu" bên phải (ô xem trước, tên ô, các dòng thông tin, nút xanh), có hộp thoại xác nhận.
/// Prefab: Popups/SaveLoadWindow.prefab (dựng sẵn SaveLoadManager.SlotCount ô).
/// </summary>
public class SaveLoadWindow : BasePopup
{
    public enum Mode { Save, Load }

    [Header("Lưu / Tải")]
    [SerializeField] private Button btnClose;
    [SerializeField] private TextMeshProUGUI txtTitle;
    [SerializeField] private Button[] slotButtons;
    [SerializeField] private TextMeshProUGUI[] slotInfos;
    [SerializeField] private Image[] slotIcons;
    [SerializeField] private TextMeshProUGUI txtPreview;
    [SerializeField] private TextMeshProUGUI txtSelectedTitle;
    [SerializeField] private TextMeshProUGUI[] infoValues;   // Ngày trong trò chơi / Dân số / Lưu gần nhất
    [SerializeField] private Button btnAction;
    [SerializeField] private TextMeshProUGUI txtAction;

    private Mode _mode;
    private int _selected;
    private Action<int> _onLoad;

    /// <summary>
    /// Mở cửa sổ. Chế độ Load: onLoad(slot) được gọi sau khi người chơi xác nhận.
    /// Chế độ Save: tự lưu vào ô đã chọn qua SaveLoadManager.
    /// </summary>
    public static void Open(Mode mode, Action<int> onLoad = null)
    {
        SaveLoadManager manager = ResolveManager();
        if (manager == null)
            return;
        SaveLoadWindow window = PopupManager.Get<SaveLoadWindow>();
        if (window == null)
            return;

        window._mode = mode;
        window._onLoad = onLoad;
        window.txtTitle.text = mode == Mode.Save ? "LƯU TRÒ CHƠI" : "TẢI TRÒ CHƠI";
        window.txtAction.text = mode == Mode.Save ? "Lưu trò chơi" : "Tải trò chơi";

        int latest = manager.GetLatestSlot();
        window._selected = mode == Mode.Save ? manager.ActiveSlot : Mathf.Max(0, latest);
        window.Refresh();
        window.Show();
    }

    protected override void Awake()
    {
        base.Awake();
        if (btnClose != null) btnClose.onClick.AddListener(Hide);
        if (btnAction != null) btnAction.onClick.AddListener(OnAction);
        for (int i = 0; i < slotButtons.Length; i++)
        {
            int slot = i;
            slotButtons[i].onClick.AddListener(() => Select(slot));
        }
    }

    private static SaveLoadManager ResolveManager()
    {
        if (GameController.Instance != null && GameController.Instance.saveLoadManager != null)
            return GameController.Instance.saveLoadManager;
        return FindFirstObjectByType<SaveLoadManager>();
    }

    // ==========================================
    // HIỂN THỊ
    // ==========================================

    private void Refresh()
    {
        SaveLoadManager manager = ResolveManager();
        if (manager == null)
            return;

        for (int i = 0; i < slotInfos.Length; i++)
        {
            SaveLoadManager.SlotInfo info = manager.GetSlotInfo(i);
            slotInfos[i].text = DescribeRow(info);
            if (slotIcons != null && i < slotIcons.Length && slotIcons[i] != null)
                slotIcons[i].color = info.exists ? Color.white : new Color(1f, 1f, 1f, 0.45f);
            UIWidgets.SetBoxBright((Image)slotButtons[i].targetGraphic, i == _selected);
        }

        SaveLoadManager.SlotInfo selected = manager.GetSlotInfo(_selected);
        txtSelectedTitle.text = !selected.exists ? $"Ô {_selected + 1:00}: Ô lưu trống"
            : selected.hasMeta ? $"Ô {_selected + 1:00}: Năm {selected.year}, Tháng {selected.month}"
            : $"Ô {_selected + 1:00}: Bản lưu cũ";
        SetInfo(0, selected.exists && selected.hasMeta ? $"Tháng {selected.month} · Mùa {SeasonName(selected.month)}, Năm {selected.year}" : "-");
        SetInfo(1, selected.exists && selected.hasMeta ? selected.population.ToString() : "-");
        SetInfo(2, selected.exists ? selected.savedAt.ToString("HH:mm · dd/MM/yyyy") : "-");
        txtPreview.text = !selected.exists
            ? "<color=#8A8474>Chưa có dữ liệu</color>"
            : selected.hasMeta
                ? $"<size=34><color=#9A6A12>Năm {selected.year}</color></size>\nTháng {selected.month} · Mùa {SeasonName(selected.month)}\nDân số {selected.population}"
                : "Bản lưu cũ\n<size=14>(chưa có thông tin)</size>";

        btnAction.interactable = _mode == Mode.Save || selected.exists;
    }

    private void SetInfo(int index, string value)
    {
        if (infoValues != null && index < infoValues.Length && infoValues[index] != null)
            infoValues[index].text = value;
    }

    /// <summary>Hai dòng của một ô: ngày trong trò chơi (đậm) + giờ lưu (nhỏ, nhạt).</summary>
    private static string DescribeRow(SaveLoadManager.SlotInfo info)
    {
        if (!info.exists)
            return "Ô lưu trống\n<size=13><color=#8A8474>Chưa có dữ liệu</color></size>";
        string time = info.savedAt.ToString("HH:mm · dd/MM/yyyy");
        string day = info.hasMeta ? $"Tháng {info.month} · Mùa {SeasonName(info.month)}, Năm {info.year}" : "Bản lưu cũ";
        return $"{day}\n<size=13><color=#7A7468>{time}</color></size>";
    }

    private static string SeasonName(int month) => (month - 1) switch
    {
        >= 0 and <= 2 => "Xuân",
        >= 3 and <= 5 => "Hạ",
        >= 6 and <= 8 => "Thu",
        _ => "Đông"
    };

    private void Select(int slot)
    {
        _selected = slot;
        Refresh();
    }

    private void OnAction()
    {
        SaveLoadManager manager = ResolveManager();
        if (manager == null)
            return;

        int slot = _selected;
        bool exists = manager.GetSlotInfo(slot).exists;
        if (_mode == Mode.Save)
        {
            if (exists)
                ConfirmDialog.AskOverwrite(slot, () => DoSave(slot));
            else
                DoSave(slot);
            return;
        }

        if (!exists)
            return;
        Action<int> onLoad = _onLoad;
        ConfirmDialog.AskLoad(() =>
        {
            Hide();
            onLoad?.Invoke(slot);
        });
    }

    private void DoSave(int slot)
    {
        SaveLoadManager manager = ResolveManager();
        if (manager == null)
            return;
        manager.SaveToSlot(slot);
        Refresh();
    }
}
