using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Màn kiểm duyệt ở Cổng (bố cục ảnh mẫu 18/12/2026): nền cổng thành toàn màn hình; thẻ trái "Người di cư"
/// (chân dung, số người đang chờ, nút Danh sách hàng chờ); thẻ phải "Hồ sơ người di cư" (tên hộ, dải
/// "Hồ sơ cấp N • gợi ý", các dòng thông tin, danh sách Thành viên có nút Xem, dòng phán quyết + lý do sắc lệnh,
/// 3 nút Từ chối / Cách ly / Cho vào). Prefab: Popups/ImmigrationPopupUI.prefab dựng bằng PopupPrefabBuilder
/// (Canvas riêng sortingOrder 200, che cả HUD); ImmigrationManager.Init lấy qua PopupManager rồi Bind.
/// Script chỉ đổi chữ và xếp vị trí các dòng có sẵn trong prefab theo số dòng cần hiện.
/// </summary>
public class ImmigrationPopupUI : BasePopup
{
    [Header("Cổng")]
    [SerializeField] private TMP_Text titleText;      // "Nhà Evans"
    [SerializeField] private TMP_Text bandText;       // "Hồ sơ cấp 0 • Duyệt thủ công"
    [SerializeField] private TMP_Text bodyText;       // dòng phán quyết (xanh) + lý do sắc lệnh (xám)
    [SerializeField] private TMP_Text queueText;
    [SerializeField] private Button entryTaxButton;   // chọn mức thuế nhập thành (GDD 6.4)
    [SerializeField] private TMP_Text entryTaxLabel;
    [SerializeField] private TMP_Text autoLogText;    // Gate Clerk + danh sách gia đình đã được rule xử lý
    [SerializeField] private Button acceptButton;
    [SerializeField] private Button denyButton;
    [SerializeField] private Button quarantineButton;
    [SerializeField] private Button closeButton;      // "Quay về thành"
    [SerializeField] private Button[] extraCloseButtons;   // nút X trên hai thẻ
    [SerializeField] private Image portrait;
    [SerializeField] private Image background;        // ảnh nền cổng: nạp khi mở, giải phóng khi đóng (Addressables)

    [Header("Dòng thông tin (Gia đình, Nguồn gốc, Tài sản, Chờ ngoài tường, Tin đồn)")]
    [SerializeField] private RectTransform[] infoRows;
    [SerializeField] private TMP_Text[] rowLabels;
    [SerializeField] private TMP_Text[] rowValues;
    [SerializeField] private Image[] rowIcons;
    [SerializeField] private Sprite[] rowIconSprites;   // Gia đình, Nguồn gốc, Tài sản, Chờ ngoài tường, Tin đồn, Giai đoạn / tuổi, Nghề nghiệp, Ghi chú sức khỏe

    [Header("Thành viên")]
    [SerializeField] private TMP_Text membersHeader;
    [SerializeField] private RectTransform[] memberRows;
    [SerializeField] private Image[] memberBgs;
    [SerializeField] private TMP_Text[] memberNames;
    [SerializeField] private TMP_Text[] memberInfos;
    [SerializeField] private Button[] memberViewButtons;

    [Header("Chi tiết thành viên (bấm Xem)")]
    [SerializeField] private GameObject memberDetailPanel;
    [SerializeField] private TMP_Text detailTitle;       // "Thành viên · Anna"
    [SerializeField] private TMP_Text[] detailValues;    // Tên, Giai đoạn / tuổi, Nghề nghiệp, Ghi chú sức khỏe
    [SerializeField] private Image detailPortrait;
    [SerializeField] private Button[] detailCloseButtons;   // X + "Quay lại hồ sơ"

    [Header("Danh sách hàng chờ")]
    [SerializeField] private Button queueListButton;
    [SerializeField] private GameObject queueListPanel;
    [SerializeField] private RectTransform queueListContent;
    [SerializeField] private Button queueRowTemplate;

    // Vùng đặt các dòng trong thẻ hồ sơ (toạ độ từ mép trên thẻ, màn 1920x1080)
    public const float RowsTop = 168f;
    public const float RowsBottom = 534f;
    public const float MaxRowStride = 45f;
    public const float RowGap = 5f;
    public const float SectionHeaderHeight = 30f;
    public const int MaxInfoRows = 7;   // người đi một mình: + Giai đoạn / tuổi, Nghề nghiệp, Ghi chú sức khỏe
    public const int MaxMembers = 5;

    private static readonly Color MemberBg = Color.white;
    private static readonly Color MemberBgSelected = new Color32(0xDD, 0xEB, 0xD5, 0xFF);

    private ImmigrationManager _manager;
    private readonly List<(string label, string value, int icon)> _rows = new List<(string, string, int)>();
    private readonly AgeGroupType[] _memberAges = new AgeGroupType[MaxMembers];
    private readonly GenderType[] _memberGenders = new GenderType[MaxMembers];
    private readonly ResidentPose[] _memberPoses = new ResidentPose[MaxMembers];
    private readonly string[] _memberName = new string[MaxMembers];
    private readonly string[] _memberStage = new string[MaxMembers];
    private readonly string[] _memberJob = new string[MaxMembers];
    private readonly string[] _memberHealth = new string[MaxMembers];
    private int _memberCount;
    private int _selectedMember;
    private bool _alone;   // người đi một mình -> ẩn phần gia đình
    private readonly List<Button> _queueRows = new List<Button>();

    protected override void Awake()
    {
        base.Awake();
        WireButtons();
        if (queueListPanel != null)
            queueListPanel.SetActive(false);
        if (queueRowTemplate != null)
            queueRowTemplate.gameObject.SetActive(false);
        CloseMemberDetail();
        UIPopupAnim anim = root != null ? root.GetComponent<UIPopupAnim>() : null;
        if (anim != null)
        {
            anim.Hidden += ReleaseBackground;
            anim.Hidden += () => SetGateTime(false);
        }
    }

    public void Bind(ImmigrationManager manager)
    {
        _manager = manager;
        Subscribe();
        EnsureEventSystem();
        HideImmediate();
    }

    private void OnEnable()
    {
        Subscribe();
    }

    private void OnDisable()
    {
        Unsubscribe();
        SetGateTime(false);
    }

    private void Subscribe()
    {
        GameEvents.Unlisten(EventID.ImmigrationQueueChanged, OnQueueChanged);
        GameEvents.Unlisten(EventID.PopulationChanged, OnPopulationOrResourcesChanged);
        GameEvents.Unlisten(EventID.ResourcesChanged, OnPopulationOrResourcesChanged);
        GameEvents.Listen(EventID.ImmigrationQueueChanged, OnQueueChanged);
        GameEvents.Listen(EventID.PopulationChanged, OnPopulationOrResourcesChanged);
        GameEvents.Listen(EventID.ResourcesChanged, OnPopulationOrResourcesChanged);
    }

    private void Unsubscribe()
    {
        GameEvents.Unlisten(EventID.ImmigrationQueueChanged, OnQueueChanged);
        GameEvents.Unlisten(EventID.PopulationChanged, OnPopulationOrResourcesChanged);
        GameEvents.Unlisten(EventID.ResourcesChanged, OnPopulationOrResourcesChanged);
    }

    private void OnQueueChanged(object param)
    {
        if (!IsOpen || _manager == null)
            return;

        if (_manager.HasApplicants)
            _manager.RefreshCurrent();
        else
            ShowEmpty();
        if (queueListPanel != null && queueListPanel.activeSelf)
            RefreshQueueList();
    }

    private void OnPopulationOrResourcesChanged(object param)
    {
        RefreshEntryTaxLabel();
        if (!IsOpen || _manager == null)
            return;
        if (!_manager.TryGetCurrent(out _))
            return;
        if (queueText != null)
            queueText.text = FormatQueue(_manager.waitingCount, _manager.CountFamilies());
    }

    /// <summary>
    /// GDD v0.3 mục 4.1–4.3: thẻ hồ sơ của cả gia đình — dữ liệu cả nhà, từng thành viên và note
    /// (chỉ hiện khi có vấn đề, theo cấp hồ sơ). Phán quyết áp dụng cho cả nhà.
    /// </summary>
    public void ShowFamily(in ApplicantFamily family, RuleAction suggested, int waitingCount, int familyCount, string edictReason = null)
    {
        Show();
        SetGateTime(true);
        RefreshEntryTaxLabel();
        RefreshAutoLog();
        LoadBackground();

        CloseMemberDetail();
        ref ResidentData head = ref family.Head;
        // Người đi một mình: không có phần gia đình (dòng "Gia đình", mục Thành viên); thông tin của chính họ lên dòng hồ sơ
        _alone = family.count <= 1;
        string headName = NameDatabase.FirstNames[head.firstNameID % NameDatabase.FirstNames.Length];
        if (titleText != null)
            titleText.text = _alone
                ? $"{headName} {NameDatabase.GetLastName(head.lastNameID)}"
                : $"Nhà {NameDatabase.GetLastName(head.lastNameID)}";
        if (queueText != null)
            queueText.text = FormatQueue(waitingCount, familyCount);
        if (bandText != null)
        {
            string verdict = suggested == RuleAction.ManualReview
                ? "Duyệt thủ công"
                : $"Gợi ý: {ImmigrationRules.ActionLabel(suggested)}";
            bandText.text = $"Hồ sơ cấp {family.profileLevel} • {verdict}";
        }

        // ---- Dữ liệu từng người (dòng Thành viên + khung chi tiết) ----
        _memberCount = Mathf.Min(family.count, MaxMembers);
        string[] memberLine = new string[_memberCount];
        for (int i = 0; i < _memberCount; i++)
        {
            ref ResidentData m = ref family[i];
            _memberAges[i] = m.GetAgeGroup();
            _memberName[i] = NameDatabase.FirstNames[m.firstNameID % NameDatabase.FirstNames.Length];
            _memberStage[i] = $"{FamilyRules.AgeStageLabel(m.GetAgeGroup())} · {m.age}t";
            _memberJob[i] = ResidentInfoPopup.GetProfessionName(m.professionType);
            memberLine[i] = $"{_memberStage[i]} · {_memberJob[i]}";
            NoteFlags notes = FamilyRules.GetVisibleNotes(in m, family.profileLevel);
            _memberGenders[i] = m.gender;
            _memberPoses[i] = FamilyRules.PortraitPose(notes);
            if (notes != NoteFlags.None)
                memberLine[i] += $" · <color=#B8432C>{FamilyRules.DescribeNotes(notes)}</color>";
            // Ghi chú sức khỏe: có vấn đề thì đỏ; hồ sơ cấp 0 chưa thấy gì thì cần khám, cấp cao hơn thì "Không có"
            _memberHealth[i] = notes != NoteFlags.None
                ? $"<color=#B8432C>{FamilyRules.DescribeNotes(notes)}</color>"
                : family.profileLevel >= FamilyRules.ProfileLevelExam ? "Không có" : "Cần Khám sơ bộ";
        }
        for (int i = 0; i < _memberCount; i++)
        {
            if (memberNames != null && i < memberNames.Length && memberNames[i] != null)
                memberNames[i].text = _memberName[i];
            if (memberInfos != null && i < memberInfos.Length && memberInfos[i] != null)
                memberInfos[i].text = memberLine[i];
        }

        // ---- Dòng thông tin ----
        _rows.Clear();
        if (_alone)
        {
            _rows.Add(("Giai đoạn / tuổi", _memberStage[0], 5));
            _rows.Add(("Nghề nghiệp", _memberJob[0], 6));
        }
        else
        {
            int workers = FamilyRules.CountWorkers(in family);
            _rows.Add(("Gia đình", $"{family.count} người · {workers} làm được việc", 0));
        }
        _rows.Add(("Nguồn gốc", ImmigrationRules.OriginLabel(head.originRegion), 1));
        _rows.Add(("Tài sản", family.profileLevel >= FamilyRules.ProfileLevelExam
            ? $"{FamilyRules.TotalWealth(in family)} ({FamilyRules.WealthClassLabel(FamilyRules.GetWealthClass(in family))})"
            : "Cần Khám sơ bộ", 2));
        if (_alone)
            _rows.Add(("Ghi chú sức khỏe", _memberHealth[0], 7));
        if (head.hungerMonths > 0)
            _rows.Add(("Chờ ngoài tường", $"<color=#B8432C>{head.hungerMonths} tháng · đang đói</color>", 3));
        if ((FamilyRules.GetFamilyNotes(in family) & NoteFlags.MarketRumor) != 0)
        {
            GlobalSystemManager g = ResolveGlobal();
            string rumor = g != null ? MarketSystem.DescribeRumor(in g.GetGlobalDataRef()) : null;
            if (!string.IsNullOrEmpty(rumor))
                _rows.Add(("Tin đồn", $"<size=14><color=#9A6A12>{rumor}</color></size>", 4));
        }

        _selectedMember = 0;
        LayoutRows();
        SelectMember(0);

        // ---- Phán quyết + lý do ----
        if (bodyText != null)
        {
            string target = _alone ? "" : " cho cả nhà";
            string verdict = suggested == RuleAction.ManualReview
                ? $"Duyệt thủ công: bạn quyết định{target}."
                : $"Gợi ý: {ImmigrationRules.ActionLabel(suggested)}{(_alone ? "" : " cả nhà")}.";
            string text = $"<b><color=#2F7A3E>{verdict}</color></b>";
            text += string.IsNullOrEmpty(edictReason)
                ? $"\n<size=14><color=#7A7468>Chưa có sắc lệnh nhập cư áp dụng cho {(_alone ? "người này" : "hộ này")}.</color></size>"
                : $"\n<size=14><color=#7A7468>Vì sao: {edictReason}</color></size>";
            if (EmergencyOrders.GateClosed)
                text = $"<color=#B8432C>Cổng đang đóng ({EmergencyOrders.State.gateClosedMonths} tháng) - chỉ có thể Từ chối</color>\n" + text;
            bodyText.text = text;
        }

        SetButtons(true);
        if (EmergencyOrders.GateClosed)
        {
            if (acceptButton != null) acceptButton.interactable = false;
            if (quarantineButton != null) quarantineButton.interactable = false;
        }
        HighlightSuggestion(suggested);
    }

    /// <summary>Xếp các dòng thông tin + tiêu đề "Thành viên" + dòng thành viên từ trên xuống, co khoảng cách khi nhiều dòng.</summary>
    private void LayoutRows()
    {
        int infoCount = Mathf.Min(_rows.Count, infoRows != null ? infoRows.Length : 0);
        int members = _alone ? 0 : _memberCount;   // đi một mình: tắt tiêu đề "Thành viên" + dòng thành viên
        float header = members > 0 ? SectionHeaderHeight : 0f;
        int lines = infoCount + members;
        float stride = lines > 0 ? Mathf.Min(MaxRowStride, (RowsBottom - RowsTop - header) / lines) : MaxRowStride;
        float rowHeight = stride - RowGap;
        float y = RowsTop;

        for (int i = 0; infoRows != null && i < infoRows.Length; i++)
        {
            bool on = i < infoCount;
            if (infoRows[i] == null) continue;
            infoRows[i].gameObject.SetActive(on);
            if (!on) continue;
            Place(infoRows[i], y, rowHeight);
            y += stride;
            rowLabels[i].text = _rows[i].label;
            rowValues[i].text = _rows[i].value;
            if (rowIcons != null && i < rowIcons.Length && rowIcons[i] != null)
            {
                int iconIndex = _rows[i].icon;
                Sprite icon = rowIconSprites != null && iconIndex < rowIconSprites.Length ? rowIconSprites[iconIndex] : null;
                rowIcons[i].sprite = icon;
                rowIcons[i].enabled = icon != null;
            }
        }

        if (membersHeader != null)
        {
            membersHeader.gameObject.SetActive(members > 0);
            if (members > 0)
            {
                Place(membersHeader.rectTransform, y + 4f, SectionHeaderHeight - 4f);
                y += header;
            }
        }

        for (int i = 0; memberRows != null && i < memberRows.Length; i++)
        {
            bool on = i < members;
            if (memberRows[i] == null) continue;
            memberRows[i].gameObject.SetActive(on);
            if (!on) continue;
            Place(memberRows[i], y, rowHeight);
            y += stride;
        }
    }

    /// <summary>Đặt một dòng (neo góc trái trên của thẻ) tại y, giữ x / độ rộng có sẵn trong prefab.</summary>
    private static void Place(RectTransform rt, float y, float height)
    {
        rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, -y);
        rt.sizeDelta = new Vector2(rt.sizeDelta.x, height);
    }

    /// <summary>Nút "Xem" của thành viên: chân dung bên trái đổi theo người đó, dòng được chọn tô xanh nhạt.</summary>
    private void SelectMember(int index)
    {
        if (_memberCount <= 0)
            return;
        _selectedMember = Mathf.Clamp(index, 0, _memberCount - 1);
        for (int i = 0; memberBgs != null && i < memberBgs.Length; i++)
            if (memberBgs[i] != null)
                memberBgs[i].color = i == _selectedMember ? MemberBgSelected : MemberBg;

        if (portrait != null)
        {
            Sprite sprite = PortraitFor(_selectedMember);
            portrait.sprite = sprite;
            portrait.enabled = sprite != null;
        }
    }

    /// <summary>Chân dung đúng nhân vật (tuổi + giới) trong tư thế theo bệnh tình đang thấy; chưa có ResidentArt thì dùng ảnh cũ.</summary>
    private Sprite PortraitFor(int member)
    {
        UISkin skin = UISkin.Instance;
        if (skin == null)
            return null;
        if (skin.residentArt != null)
        {
            Sprite sprite = skin.residentArt.For(_memberAges[member], _memberGenders[member]).Get(_memberPoses[member]);
            if (sprite != null)
                return sprite;
        }
        return _memberAges[member] == AgeGroupType.Child ? skin.portraitKid : skin.portraitAdult;
    }

    /// <summary>Nút "Xem": chọn thành viên rồi bật khung chi tiết "Thành viên · Tên".</summary>
    private void OpenMemberDetail(int index)
    {
        SelectMember(index);
        if (memberDetailPanel == null || _memberCount <= 0)
            return;
        int i = _selectedMember;
        if (detailTitle != null)
            detailTitle.text = $"Thành viên · {_memberName[i]}";
        string[] values = { _memberName[i], _memberStage[i], _memberJob[i], _memberHealth[i] };
        for (int k = 0; detailValues != null && k < detailValues.Length && k < values.Length; k++)
            if (detailValues[k] != null)
                detailValues[k].text = values[k];
        if (detailPortrait != null && portrait != null)
        {
            detailPortrait.sprite = portrait.sprite;
            detailPortrait.enabled = portrait.sprite != null;
        }
        memberDetailPanel.SetActive(true);
    }

    /// <summary>Khung chi tiết thành viên đang mở (chặn bấm phần hồ sơ bên dưới).</summary>
    public bool MemberDetailOpen => memberDetailPanel != null && memberDetailPanel.activeSelf;

    private void CloseMemberDetail()
    {
        if (memberDetailPanel != null)
            memberDetailPanel.SetActive(false);
    }

    /// <summary>Góc trái trên: Gate Clerk + các gia đình rule đã xử lý tự động tháng này.</summary>
    private void RefreshAutoLog()
    {
        if (autoLogText == null || _manager == null)
            return;
        var sb = new System.Text.StringBuilder(256);
        if (!EdictRules.EdictsUnlocked)
            sb.Append("<b>Kiểm soát viên Cổng</b>: cần nghiên cứu Bộ luật");
        else
        {
            int clerks = _manager.ActiveClerks;
            sb.Append("<b>Kiểm soát viên Cổng</b>: ").Append(clerks > 0
                ? $"{clerks} người - tự duyệt tối đa {clerks * ImmigrationManager.FamiliesPerClerk} gia đình/tháng theo sắc lệnh"
                : "<color=#B8432C>chưa có ai rảnh việc để giao</color>");
        }
        if (_manager.RecentAutoDecisions.Count > 0)
        {
            sb.Append("\n\n<b>Đã được sắc lệnh xử lý:</b>");
            foreach (string line in _manager.RecentAutoDecisions)
                sb.Append("\n• ").Append(line);
        }
        autoLogText.text = sb.ToString();
    }

    /// <summary>"Đang chờ: 4 gia đình (9 người)".</summary>
    private static string FormatQueue(int waitingCount, int familyCount = -1)
    {
        return familyCount >= 0
            ? $"Đang chờ: {familyCount} gia đình ({waitingCount} người)"
            : $"Số người di cư đang chờ: {waitingCount}";
    }

    public void ShowEmpty()
    {
        Show();
        SetGateTime(true);
        RefreshEntryTaxLabel();
        LoadBackground();
        if (titleText != null)
            titleText.text = "Cổng thành";
        if (bandText != null)
            bandText.text = "Không có ai đang chờ";
        if (queueText != null)
            queueText.text = FormatQueue(0, 0);
        CloseMemberDetail();
        _rows.Clear();
        _memberCount = 0;
        LayoutRows();
        if (bodyText != null)
            bodyText.text = "<color=#7A7468>Không có ai đang chờ ở Cổng.</color>";
        if (portrait != null)
            portrait.enabled = false;
        SetButtons(false);
        HighlightSuggestion((RuleAction)255);
    }

    // ==========================================
    // DANH SÁCH HÀNG CHỜ
    // ==========================================

    private void ToggleQueueList()
    {
        if (queueListPanel == null)
            return;
        bool open = !queueListPanel.activeSelf;
        queueListPanel.SetActive(open);
        if (open)
            RefreshQueueList();
    }

    /// <summary>Mỗi gia đình đang chờ một dòng "Nhà X · n người · chờ m tháng"; bấm để xét gia đình đó.</summary>
    private void RefreshQueueList()
    {
        if (_manager == null || queueListContent == null || queueRowTemplate == null)
            return;

        int used = 0;
        int current = _manager.InspectIndex;
        for (int i = 0; i < _manager.waitingCount;)
        {
            ApplicantFamily family = _manager.GetFamilyAt(i);
            int length = Mathf.Max(1, family.count);
            int start = i;

            Button row = used < _queueRows.Count ? _queueRows[used] : CreateQueueRow();
            row.gameObject.SetActive(true);
            ref ResidentData head = ref family.Head;
            string text = $"<b>Nhà {NameDatabase.GetLastName(head.lastNameID)}</b> · {family.count} người";
            if (head.hungerMonths > 0)
                text += $" · <color=#B8432C>chờ {head.hungerMonths} tháng</color>";
            bool isCurrent = current >= start && current < start + length;
            if (isCurrent)
                text = "► " + text;
            TMP_Text label = row.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
                label.text = text;
            row.onClick.RemoveAllListeners();
            row.onClick.AddListener(() => PickFamily(start));

            used++;
            i += length;
        }
        for (int i = used; i < _queueRows.Count; i++)
            _queueRows[i].gameObject.SetActive(false);
    }

    private Button CreateQueueRow()
    {
        Button row = Instantiate(queueRowTemplate, queueListContent);
        row.name = "QueueRow_" + _queueRows.Count;
        _queueRows.Add(row);
        return row;
    }

    private void PickFamily(int index)
    {
        if (queueListPanel != null)
            queueListPanel.SetActive(false);
        if (_manager != null)
            _manager.InspectAt(index);
    }

    // ==========================================

    private void LoadBackground()
    {
        if (background == null || background.sprite != null)
            return;

        GameAssets.LoadAsync<Sprite>(GameAssets.GateBackgroundKey).Completed += handle =>
        {
            if (background == null || handle.Status != UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationStatus.Succeeded)
                return;
            background.sprite = handle.Result;
            background.color = Color.white;
        };
    }

    /// <summary>Màn Cổng đã tắt hẳn (sau hiệu ứng): trả ảnh nền 1920x1080 về bộ nhớ.</summary>
    private void ReleaseBackground()
    {
        if (background == null)
            return;
        background.sprite = null;
        background.color = new Color(0.08f, 0.08f, 0.1f, 1f);
        GameAssets.Release(GameAssets.GateBackgroundKey);
    }

    public override void Hide()
    {
        if (queueListPanel != null)
            queueListPanel.SetActive(false);
        CloseMemberDetail();
        base.Hide();
        SetGateTime(false);
    }

    private static GlobalSystemManager ResolveGlobal() =>
        GamePlayController.Instance != null && GamePlayController.Instance.playerContain != null
            ? GamePlayController.Instance.playerContain.globalSystemManager
            : null;

    private void CycleEntryTax()
    {
        GlobalSystemManager global = ResolveGlobal();
        if (global == null)
            return;
        EntryTaxLevel next = (EntryTaxLevel)(((int)global.GetGlobalDataRef().pendingEntryTaxLevel + 1) % 5);
        global.SetPendingEntryTax(next);
        RefreshEntryTaxLabel();
    }

    private void RefreshEntryTaxLabel()
    {
        if (entryTaxLabel == null)
            return;
        GlobalSystemManager global = ResolveGlobal();
        if (global == null)
            return;
        ref GlobalSystemData d = ref global.GetGlobalDataRef();
        string text = $"Thuế nhập thành: {StabilityRules.EntryTaxLabel(d.entryTaxLevel)} ({StabilityRules.GetEntryTaxPercent(d.entryTaxLevel):0}%)";
        if (d.pendingEntryTaxLevel != d.entryTaxLevel)
            text += $" → <color=#2F7A3E>{StabilityRules.EntryTaxLabel(d.pendingEntryTaxLevel)} từ tháng sau</color>";
        entryTaxLabel.text = text;
    }

    /// <summary>GDD v0.3 mục 3: ở màn Cổng thời gian chạy chậm 1/4, không dừng / tăng tốc được.</summary>
    private static void SetGateTime(bool open)
    {
        GlobalSystemManager global = GamePlayController.Instance != null && GamePlayController.Instance.playerContain != null
            ? GamePlayController.Instance.playerContain.globalSystemManager
            : null;
        if (global != null)
            global.SetGateView(open);
    }

    private void SetButtons(bool interactable)
    {
        if (acceptButton != null)
            acceptButton.interactable = interactable;
        if (denyButton != null)
            denyButton.interactable = interactable;
        if (quarantineButton != null)
            quarantineButton.interactable = interactable;
    }

    /// <summary>Nút được gợi ý: phóng to nhẹ + chữ gạch chân.</summary>
    private void HighlightSuggestion(RuleAction suggested)
    {
        Mark(acceptButton, suggested == RuleAction.Admit);
        Mark(denyButton, suggested == RuleAction.Deny);
        Mark(quarantineButton, suggested == RuleAction.Quarantine);
    }

    private static void Mark(Button button, bool suggested)
    {
        if (button == null)
            return;
        button.transform.localScale = suggested ? new Vector3(1.06f, 1.06f, 1f) : Vector3.one;
        TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
        if (label != null)
            label.fontStyle = suggested ? FontStyles.Bold | FontStyles.Underline : FontStyles.Bold;
    }

    private void WireButtons()
    {
        Wire(entryTaxButton, CycleEntryTax);
        Wire(acceptButton, OnAccept);
        Wire(denyButton, OnDeny);
        Wire(quarantineButton, OnQuarantine);
        Wire(closeButton, Hide);
        if (extraCloseButtons != null)
            foreach (Button b in extraCloseButtons)
                Wire(b, Hide);
        Wire(queueListButton, ToggleQueueList);

        for (int i = 0; memberViewButtons != null && i < memberViewButtons.Length; i++)
        {
            if (memberViewButtons[i] == null) continue;
            int index = i;
            memberViewButtons[i].onClick.RemoveAllListeners();
            memberViewButtons[i].onClick.AddListener(() => OpenMemberDetail(index));
        }
        if (detailCloseButtons != null)
            foreach (Button b in detailCloseButtons)
                Wire(b, CloseMemberDetail);
    }

    private static void Wire(Button button, UnityEngine.Events.UnityAction action)
    {
        if (button == null)
            return;
        button.onClick.RemoveListener(action);
        button.onClick.AddListener(action);
    }

    private void OnAccept()
    {
        if (_manager != null)
            _manager.AcceptCurrent();
    }

    private void OnDeny()
    {
        if (_manager != null)
            _manager.DenyCurrent();
    }

    private void OnQuarantine()
    {
        if (_manager != null)
            _manager.QuarantineCurrent();
    }

    private static void EnsureEventSystem()
    {
        if (FindFirstObjectByType<EventSystem>() != null)
            return;

        GameObject es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<StandaloneInputModule>();
    }
}
