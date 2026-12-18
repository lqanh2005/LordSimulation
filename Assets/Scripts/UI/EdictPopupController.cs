using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class EdictPopupController : BasePopup
{
    [Serializable]
    public struct ActionPreset
    {
        public string label;
        public RuleActionType type;
        public float param0;
        public float param1;

        public ActionPreset(string label, RuleActionType type, float param0 = 0f, float param1 = 0f)
        {
            this.label = label;
            this.type = type;
            this.param0 = param0;
            this.param1 = param1;
        }
    }

    [Header("Tham Chiếu")]
    [SerializeField] private EdictManager edictManager;
    [SerializeField] private Button btnClose;

    [Header("Tạo Sắc Lệnh Mới")]
    [SerializeField] private RectTransform conditionContainer;
    [SerializeField] private EdictConditionRowView firstConditionRow;
    [SerializeField] private Button btnAnd;
    [SerializeField] private Button btnOr;
    [SerializeField] private Button btnAddCondition;
    [SerializeField] private TMP_Dropdown ddAction;
    [SerializeField] private Button btnActivate;
    [SerializeField] private TMP_Text txtStatus;
    [SerializeField] private string defaultConditionValue = "30";

    [Header("Sắc Lệnh Đang Hoạt Động")]
    [SerializeField] private RectTransform ruleListContent;
    [SerializeField] private EdictRuleCardView ruleCardTemplate;
    [SerializeField] private TMP_Text txtEmpty;

    [Header("Màu")]
    [SerializeField] private Color linkNormalColor = new Color32(0xC9, 0xC9, 0xC9, 0xFF);
    [SerializeField] private Color linkSelectedColor = new Color32(0xAF, 0xAF, 0xAF, 0xFF);
    [SerializeField] private Color successColor = new Color32(0x4C, 0xAF, 0x50, 0xFF);
    [SerializeField] private Color errorColor = new Color32(0xE5, 0x48, 0x48, 0xFF);

    [Header("Hành Động")]
    [SerializeField] private string actionPlaceholder = "Hành động";
    [SerializeField] private ActionPreset[] actionPresets =
    {
        new ActionPreset("Tăng sản xuất lương thực", RuleActionType.BoostProduction, (float)BuildingType.Farm, 20f),
        new ActionPreset("Tăng khai thác gỗ", RuleActionType.BoostProduction, (float)BuildingType.LumberCamp, 20f),
        new ActionPreset("Tăng khai thác mỏ", RuleActionType.BoostProduction, (float)BuildingType.Mine, 20f),
        new ActionPreset("Tăng bào chế thuốc", RuleActionType.BoostProduction, (float)BuildingType.Clinic, 20f),
        new ActionPreset("Trợ cấp dân chúng", RuleActionType.ModifyGoldMonthly, -50f),
        new ActionPreset("Củng cố uy tín", RuleActionType.ModifyReputation, 5f),
        new ActionPreset("Cho vào", RuleActionType.ImmigrationAdmit),
        new ActionPreset("Từ chối", RuleActionType.ImmigrationDeny),
        new ActionPreset("Cách ly", RuleActionType.ImmigrationQuarantine, ImmigrationRules.DefaultQuarantineMonths),
        new ActionPreset("Duyệt thủ công", RuleActionType.ImmigrationManualReview)
    };

    private readonly List<EdictConditionRowView> rows = new List<EdictConditionRowView>(EdictRuleData.MaxConditions);
    private readonly List<EdictRuleCardView> cards = new List<EdictRuleCardView>();
    private readonly List<string> variableOptions = new List<string>();
    private RuleVariable[] variables;
    private TMP_Dropdown ddElse;   // Dropdown "Ngược lại" dựng lúc chạy (nhân bản dòng "Thì")
    private LogicalLink pendingLink = LogicalLink.AND;
    private bool initialized;

    protected override void Awake()
    {
        base.Awake();
        Initialize();
    }

    private void OnEnable()
    {
        GameEvents.Unlisten(EventID.EdictsChanged, OnEdictsChanged);
        GameEvents.Listen(EventID.EdictsChanged, OnEdictsChanged);
    }

    private void OnDisable()
    {
        GameEvents.Unlisten(EventID.EdictsChanged, OnEdictsChanged);
    }

    public override void Show()
    {
        base.Show();
        Initialize();

        edictManager = HUDLocator.ResolveEdictManager(edictManager);
        if (EdictRules.EdictsUnlocked)
            SetStatus(string.Empty, successColor);
        else
            SetStatus(EdictRules.EdictsLockedMessage, errorColor);
        RefreshRuleList();
    }



    private void Initialize()
    {
        if (initialized)
            return;
        initialized = true;

        // GDD v0.3 mục 8.2: các trường xét gia đình lên đầu, trường thành phố (sắc lệnh thành phố) ở sau
        variables = new RuleVariable[EdictRuleCatalog.ApplicantVariables.Length + EdictRuleCatalog.CityVariables.Length];
        EdictRuleCatalog.ApplicantVariables.CopyTo(variables, 0);
        EdictRuleCatalog.CityVariables.CopyTo(variables, EdictRuleCatalog.ApplicantVariables.Length);

        foreach (RuleVariable variable in variables)
            variableOptions.Add(EdictRuleCatalog.GetVariableName(variable));

        // Scene còn lưu preset Thu thêm thuế / Xoa dịu (đã bãi bỏ) -> bỏ khỏi danh sách
        actionPresets = Array.FindAll(actionPresets, p => !EdictRules.IsRetired(new RuleActionData(p.type, p.param0, p.param1)));

        // Scene cũ còn lưu preset "Áp giải" (cùng mã với MANUAL REVIEW) -> đổi nhãn cho đúng
        for (int i = 0; i < actionPresets.Length; i++)
        {
            if (actionPresets[i].type == RuleActionType.ImmigrationManualReview)
                actionPresets[i] = new ActionPreset("Duyệt thủ công", RuleActionType.ImmigrationManualReview);
            else if (actionPresets[i].type == RuleActionType.ImmigrationAdmit)
                actionPresets[i].label = "Cho vào";
        }

        if (firstConditionRow != null)
        {
            firstConditionRow.Setup(variables, variableOptions, LogicalLink.None, true, defaultConditionValue);
            rows.Add(firstConditionRow);
        }

        if (ddAction != null)
        {
            List<string> actionOptions = new List<string>(actionPresets.Length + 1) { actionPlaceholder };
            foreach (ActionPreset preset in actionPresets)
                actionOptions.Add(preset.label);

            ddAction.ClearOptions();
            ddAction.AddOptions(actionOptions);
            ddAction.SetValueWithoutNotify(0);
            ddAction.RefreshShownValue();

            CreateElseRow();
        }

        if (btnClose != null) btnClose.onClick.AddListener(Hide);
        if (btnAnd != null) btnAnd.onClick.AddListener(() => SetPendingLink(LogicalLink.AND));
        if (btnOr != null) btnOr.onClick.AddListener(() => SetPendingLink(LogicalLink.OR));
        if (btnAddCondition != null) btnAddCondition.onClick.AddListener(AddCondition);
        if (btnActivate != null) btnActivate.onClick.AddListener(Activate);

        if (ruleCardTemplate != null)
            ruleCardTemplate.gameObject.SetActive(false);

        SetPendingLink(LogicalLink.AND);
        UpdateAddButton();
    }

    private void OnEdictsChanged(object param)
    {
        if (IsOpen)
            RefreshRuleList();
    }

    private const string ElseLabel = "Ngược lại";
    private const string ElseNoneOption = "Không làm gì";
    private const float CompactRowSpacing = 16f;

    /// <summary>
    /// Dòng "Ngược lại" (GDD: Nếu / Thì / Ngược lại) nhân bản từ dòng "Thì" ngay bên dưới nó, trong cùng layout dọc
    /// (khung cuộn tự dài ra). Mặc định "Không làm gì" = sắc lệnh không có nhánh Ngược lại.
    /// </summary>
    private void CreateElseRow()
    {
        if (ddElse != null || ddAction == null)
            return;

        Transform thenRow = ddAction.transform.parent;
        if (thenRow == null || thenRow.parent == null)
            return;

        // Scene đặt các dòng cách nhau 40px: thêm dòng thứ tư thì bị nút Kích hoạt che -> thu khoảng cách lại
        if (thenRow.parent.TryGetComponent(out VerticalLayoutGroup layout) && layout.spacing > CompactRowSpacing)
            layout.spacing = CompactRowSpacing;

        GameObject elseRow = Instantiate(thenRow.gameObject, thenRow.parent);
        elseRow.name = "ElseRow";
        elseRow.transform.SetSiblingIndex(thenRow.GetSiblingIndex() + 1);

        ddElse = elseRow.transform.Find(ddAction.name)?.GetComponent<TMP_Dropdown>();
        if (ddElse == null)
            ddElse = elseRow.GetComponentInChildren<TMP_Dropdown>(true);
        if (ddElse == null)
            return;

        // Nhãn chip: "Thì" -> "Ngược lại" (chip hẹp -> cho chữ tự thu nhỏ)
        foreach (TMP_Text text in elseRow.GetComponentsInChildren<TMP_Text>(true))
        {
            if (text.transform.IsChildOf(ddElse.transform))
                continue;
            if (!text.enableAutoSizing)
            {
                text.fontSizeMax = text.fontSize;
                text.fontSizeMin = Mathf.Max(8f, text.fontSize * 0.6f);
                text.enableAutoSizing = true;
            }
            text.text = ElseLabel;
        }

        ddElse.onValueChanged.RemoveAllListeners();
        List<string> options = new List<string>(actionPresets.Length + 1) { ElseNoneOption };
        foreach (ActionPreset preset in actionPresets)
            options.Add(preset.label);
        ddElse.ClearOptions();
        ddElse.AddOptions(options);
        ddElse.SetValueWithoutNotify(0);
        ddElse.RefreshShownValue();
    }

    // ==========================================
    // TẠO LUẬT MỚI
    // ==========================================
    private void SetPendingLink(LogicalLink link)
    {
        pendingLink = link;
        Tint(btnAnd, link == LogicalLink.AND);
        Tint(btnOr, link == LogicalLink.OR);
    }

    private void Tint(Button button, bool selected)
    {
        if (button == null || button.targetGraphic == null)
            return;

        UISkin skin = UISkin.Instance;
        if (skin != null && button.targetGraphic is Image image && skin.fillGold != null)
        {
            UISkin.SetSliced(image, selected ? skin.fillGold : skin.boxGold, Color.white);
            UISkin.SetLabelOnAccent(button, selected);
            return;
        }
        button.targetGraphic.color = selected ? linkSelectedColor : linkNormalColor;
    }

    private void AddCondition()
    {
        if (firstConditionRow == null || rows.Count >= EdictRuleData.MaxConditions)
            return;

        Transform parent = conditionContainer != null ? conditionContainer : firstConditionRow.transform.parent;
        EdictConditionRowView row = Instantiate(firstConditionRow, parent);
        row.name = $"ConditionRow_{rows.Count}";
        row.Setup(variables, variableOptions, pendingLink, false, defaultConditionValue);
        row.RemoveRequested += RemoveCondition;
        rows.Add(row);

        UpdateAddButton();
        SetStatus(string.Empty, successColor);
    }

    private void RemoveCondition(EdictConditionRowView row)
    {
        if (row == firstConditionRow || !rows.Remove(row))
            return;

        row.gameObject.SetActive(false);
        Destroy(row.gameObject);
        UpdateAddButton();
    }

    private void UpdateAddButton()
    {
        if (btnAddCondition != null)
            btnAddCondition.interactable = rows.Count < EdictRuleData.MaxConditions;
    }

    private void Activate()
    {
        edictManager = HUDLocator.ResolveEdictManager(edictManager);
        if (edictManager == null)
        {
            SetStatus("Không tìm thấy hệ thống sắc lệnh trong màn chơi.", errorColor);
            return;
        }

        int presetIndex = ddAction != null ? ddAction.value - 1 : -1;
        if (presetIndex < 0 || presetIndex >= actionPresets.Length)
        {
            SetStatus("Hãy chọn hành động cho sắc lệnh.", errorColor);
            return;
        }

        ActionPreset preset = actionPresets[presetIndex];
        EdictRuleBuilder builder = new EdictRuleBuilder(preset.label);

        for (int i = 0; i < rows.Count; i++)
        {
            EdictConditionRowView row = rows[i];
            if (!row.TryGetValue(out float value))
            {
                SetStatus($"Giá trị ở điều kiện {i + 1} không hợp lệ.", errorColor);
                return;
            }

            RuleVariable variable = row.CurrentVariable;
            if (!EdictRules.IsUnlocked(variable))
            {
                SetStatus($"Điều kiện {i + 1} cần nghiên cứu Khám sơ bộ (hồ sơ cấp 1).", errorColor);
                return;
            }
            builder.AddCondition(i == 0 ? LogicalLink.None : row.Link, variable, row.CurrentOperator, value);
        }

        builder.ThenDo(preset.type, preset.param0, preset.param1);

        int elseIndex = ddElse != null ? ddElse.value - 1 : -1;   // 0 = Không làm gì
        if (elseIndex >= 0 && elseIndex < actionPresets.Length)
        {
            ActionPreset elsePreset = actionPresets[elseIndex];
            if (elsePreset.type == preset.type && Mathf.Approximately(elsePreset.param0, preset.param0)
                && Mathf.Approximately(elsePreset.param1, preset.param1))
            {
                SetStatus("Thì và Ngược lại đang giống nhau - bỏ điều kiện hoặc chọn hành động khác.", errorColor);
                return;
            }
            builder.ElseDo(elsePreset.type, elsePreset.param0, elsePreset.param1);
        }

        if (!builder.IsValid(out string error))
        {
            SetStatus(error, errorColor);
            return;
        }

        if (!EdictRules.EdictsUnlocked)
        {
            SetStatus(EdictRules.EdictsLockedMessage, errorColor);
            return;
        }

        if (edictManager.activeCount >= EdictManager.RuleLimit)
        {
            SetStatus($"Đã đạt tối đa {EdictManager.RuleLimit} sắc lệnh. Xoá bớt sắc lệnh cũ để thêm sắc lệnh mới.", errorColor);
            return;
        }

        if (edictManager.CreateRule(builder) < 0)
        {
            SetStatus("Không thể tạo sắc lệnh.", errorColor);
            return;
        }

        ResetForm();
        SetStatus($"Đã kích hoạt: {preset.label}", successColor);
        RefreshRuleList();
        ConfirmDialog.Success("Đã kích hoạt sắc lệnh");   // Mockup_RuleDone
    }

    private void ResetForm()
    {
        for (int i = rows.Count - 1; i >= 1; i--)
        {
            rows[i].gameObject.SetActive(false);
            Destroy(rows[i].gameObject);
            rows.RemoveAt(i);
        }

        if (firstConditionRow != null)
            firstConditionRow.ResetValues(defaultConditionValue);

        if (ddAction != null)
        {
            ddAction.SetValueWithoutNotify(0);
            ddAction.RefreshShownValue();
        }

        if (ddElse != null)
        {
            ddElse.SetValueWithoutNotify(0);
            ddElse.RefreshShownValue();
        }

        SetPendingLink(LogicalLink.AND);
        UpdateAddButton();
    }

    private void SetStatus(string message, Color color)
    {
        if (txtStatus == null)
            return;

        txtStatus.text = message;
        txtStatus.color = color;
    }

    // ==========================================
    // LUẬT ĐANG HOẠT ĐỘNG
    // ==========================================
    private void RefreshRuleList()
    {
        if (!initialized || ruleListContent == null || ruleCardTemplate == null)
            return;

        foreach (EdictRuleCardView card in cards)
        {
            if (card == null)
                continue;
            card.gameObject.SetActive(false);
            Destroy(card.gameObject);
        }
        cards.Clear();

        int count = edictManager != null ? edictManager.activeCount : 0;
        StringBuilder links = new StringBuilder();
        StringBuilder details = new StringBuilder();

        for (int i = 0; i < count; i++)
        {
            ref EdictRuleData rule = ref edictManager.GetEdictRef(i);
            DescribeRule(in rule, links, details);

            EdictRuleCardView card = Instantiate(ruleCardTemplate, ruleListContent);
            card.name = $"RuleCard_{rule.ruleID}";
            card.gameObject.SetActive(true);
            // Số thứ tự ưu tiên trước tên: sắc lệnh xét trên → dưới
            card.Bind(rule.ruleID, $"{i + 1}. {rule.ruleName}", rule.isActive, links.ToString(), details.ToString(),
                i > 0, i < count - 1);
            card.ToggleRequested += OnToggleRule;
            card.DeleteRequested += OnDeleteRule;
            card.MoveRequested += OnMoveRule;
            cards.Add(card);
        }

        if (txtEmpty != null)
            txtEmpty.gameObject.SetActive(count == 0);

        // Dải đường dẫn trên cùng (mockup V2): "02 / 03 sắc lệnh"
        Transform countText = transform.Find("Window/Breadcrumb/Txt_Count");
        if (countText != null && countText.TryGetComponent(out TMP_Text txtCount))
            txtCount.text = $"{count:00} / {EdictManager.RuleLimit:00} sắc lệnh";
    }

    private void OnToggleRule(ushort ruleId)
    {
        if (edictManager != null)
            edictManager.ToggleRule(ruleId);
    }

    private void OnDeleteRule(ushort ruleId)
    {
        if (edictManager != null)
            edictManager.RemoveRule(ruleId);
    }

    private void OnMoveRule(ushort ruleId, int delta)
    {
        if (edictManager == null)
            return;
        int index = edictManager.FindIndexById(ruleId);
        if (index >= 0)
            edictManager.MoveRule(ruleId, index + delta);   // MoveRule tự kẹp trong [0, số sắc lệnh - 1]
    }

    private static void DescribeRule(in EdictRuleData rule, StringBuilder links, StringBuilder details)
    {
        links.Clear();
        details.Clear();

        int count = rule.ConditionCount;
        for (int i = 0; i < count; i++)
        {
            RuleCondition condition = rule.conditions[i];
            links.Append(i == 0 ? "Nếu" : EdictRuleCatalog.GetLinkName(condition.link)).Append('\n');
            string text = EdictRuleCatalog.DescribeCondition(in condition, true);
            int tab = text.IndexOf('\t');
            details.Append(tab >= 0 ? text.Substring(tab + 1) : text).Append('\n');
        }

        // GDD 8.4: hiện ngoặc tự động để thấy rõ rule được hiểu thế nào (AND tính trước OR).
        // Chỉ toàn VÀ thì không có gì phải giải thích -> bỏ dòng này cho thẻ gọn
        bool hasOr = false;
        for (int i = 1; i < count; i++)
            hasOr |= rule.conditions[i].link == LogicalLink.OR;
        if (hasOr)
        {
            links.Append("Hiểu là\n");
            details.Append("<size=85%><i>").Append(EdictRuleCatalog.DescribeLogic(in rule)).Append("</i></size>\n");
        }

        links.Append("Thì");
        details.Append(EdictRuleCatalog.DescribeAction(in rule.thenAction));

        if (!rule.elseAction.IsNone)
        {
            links.Append("\nNgược lại");
            details.Append('\n').Append(EdictRuleCatalog.DescribeAction(in rule.elseAction));
        }
    }

    private static string FormatValue(float value)
    {
        return value.ToString(value % 1f == 0f ? "0" : "0.##", CultureInfo.InvariantCulture);
    }
}
