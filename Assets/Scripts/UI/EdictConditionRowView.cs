using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Một dòng điều kiện của sắc lệnh: [Trường] [Phép so sánh] [Giá trị].
/// GDD v0.3 mục 8.2: mọi phần chọn từ danh sách — trường xét gia đình có danh sách giá trị riêng
/// (ô giá trị đổi thành dropdown dựng lúc chạy), trường thành phố vẫn nhập số.
/// </summary>
public class EdictConditionRowView : MonoBehaviour
{
    [SerializeField] private Button btnLink;
    [SerializeField] private TMP_Text txtLink;
    [SerializeField] private TMP_Dropdown ddVariable;
    [SerializeField] private TMP_Dropdown ddOperator;
    [SerializeField] private TMP_InputField inputValue;
    [SerializeField] private Button btnRemove;

    public event Action<EdictConditionRowView> RemoveRequested;

    public LogicalLink Link { get; private set; }
    public int VariableIndex => ddVariable != null ? ddVariable.value : 0;
    public int OperatorIndex => ddOperator != null ? ddOperator.value : 0;

    private bool isFirst;
    private RuleVariable[] _variables;
    private ComparisonOp[] _ops = EdictRuleCatalog.Operators;
    private List<(string label, float value)> _values;
    private TMP_Dropdown _ddValue;   // Dropdown giá trị (clone từ ddOperator), hiện thay ô nhập số khi trường có danh sách

    private void Awake()
    {
        if (btnLink != null) btnLink.onClick.AddListener(ToggleLink);
        if (btnRemove != null) btnRemove.onClick.AddListener(() => RemoveRequested?.Invoke(this));
    }

    public void Setup(RuleVariable[] variables, List<string> variableOptions, LogicalLink link, bool first, string defaultValue)
    {
        WidenValueColumn();
        isFirst = first;
        _variables = variables;
        Link = first ? LogicalLink.None : (link == LogicalLink.None ? LogicalLink.AND : link);

        Fill(ddVariable, variableOptions);
        if (ddVariable != null)
        {
            ddVariable.onValueChanged.RemoveListener(OnVariableChanged);
            ddVariable.onValueChanged.AddListener(OnVariableChanged);
        }

        if (btnLink != null) btnLink.interactable = !first;
        if (btnRemove != null) btnRemove.gameObject.SetActive(!first);

        ResetValues(defaultValue);
        RefreshLink();
    }

    public void ResetValues(string defaultValue)
    {
        if (ddVariable != null) ddVariable.SetValueWithoutNotify(0);
        if (inputValue != null) inputValue.SetTextWithoutNotify(defaultValue);
        RefreshForVariable();
    }

    public RuleVariable CurrentVariable =>
        _variables != null && _variables.Length > 0 ? _variables[Mathf.Clamp(VariableIndex, 0, _variables.Length - 1)] : RuleVariable.Food;

    public ComparisonOp CurrentOperator => _ops[Mathf.Clamp(OperatorIndex, 0, _ops.Length - 1)];

    public bool TryGetValue(out float value)
    {
        value = 0f;
        if (_values != null)
        {
            if (_values.Count == 0 || _ddValue == null)
                return false;
            value = _values[Mathf.Clamp(_ddValue.value, 0, _values.Count - 1)].value;
            return true;
        }

        if (inputValue == null)
            return false;
        string text = inputValue.text.Trim().Replace(',', '.');
        return float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
    }

    private void OnVariableChanged(int _) => RefreshForVariable();

    private void RefreshForVariable()
    {
        RuleVariable variable = CurrentVariable;
        _ops = EdictRuleCatalog.GetAllowedOperators(variable);
        var opLabels = new List<string>(_ops.Length);
        foreach (ComparisonOp op in _ops)
            opLabels.Add(EdictRuleCatalog.GetOperatorSymbol(op));
        Fill(ddOperator, opLabels);
        if (ddOperator != null)
            ddOperator.gameObject.SetActive(variable != RuleVariable.FamilyNoHealthNote);   // GDD: "không cần so sánh"

        _values = EdictRuleCatalog.GetValueOptions(variable);
        if (_values != null)
        {
            EnsureValueDropdown();
            var labels = new List<string>(_values.Count);
            foreach (var v in _values)
                labels.Add(v.label);
            if (labels.Count == 0)
                labels.Add("(chưa mở ghi chú nào)");
            Fill(_ddValue, labels);
        }

        if (_ddValue != null)
            _ddValue.gameObject.SetActive(_values != null);
        if (inputValue != null)
            inputValue.gameObject.SetActive(_values == null);
    }

    private const float OperatorWidth = 84f;   // ô phép so sánh chỉ chứa 1 ký hiệu (=, ≠, ≥ ...)
    private const float CaptionLeft = 12f;     // lề chữ trên ô (scene: 18 / 44 -> ô hẹp chỉ còn vài px cho chữ)
    private const float CaptionRight = 36f;    // vừa tránh mũi tên (mũi tên cách mép phải 17-35px)

    private static void TightenCaption(TMP_Dropdown dropdown)
    {
        if (dropdown == null || dropdown.captionText == null)
            return;
        RectTransform cap = dropdown.captionText.rectTransform;
        cap.offsetMin = new Vector2(CaptionLeft, cap.offsetMin.y);
        cap.offsetMax = new Vector2(-CaptionRight, cap.offsetMax.y);
    }

    /// <summary>
    /// Ô phép so sánh trong scene rộng 119px cho 1 ký hiệu, ô giá trị chỉ 105px nên "Thợ thủ công" bị cắt:
    /// thu ô so sánh lại (giữ mép trái) và nới ô giá trị sang trái đúng phần đó. Dòng nhân bản đã chỉnh sẵn thì bỏ qua.
    /// </summary>
    private void WidenValueColumn()
    {
        if (ddOperator == null || inputValue == null)
            return;

        RectTransform op = (RectTransform)ddOperator.transform;
        float delta = op.rect.width - OperatorWidth;
        if (delta <= 1f)
            return;

        TightenCaption(ddOperator);   // ô giá trị nhân bản từ ô này nên cũng được lề hẹp
        float opLeft = op.anchoredPosition.x - op.sizeDelta.x * op.pivot.x;
        op.sizeDelta = new Vector2(OperatorWidth, op.sizeDelta.y);
        op.anchoredPosition = new Vector2(opLeft + OperatorWidth * op.pivot.x, op.anchoredPosition.y);

        RectTransform val = (RectTransform)inputValue.transform;
        float valLeft = val.anchoredPosition.x - val.sizeDelta.x * val.pivot.x - delta;
        float valWidth = val.sizeDelta.x + delta;
        val.sizeDelta = new Vector2(valWidth, val.sizeDelta.y);
        val.anchoredPosition = new Vector2(valLeft + valWidth * val.pivot.x, val.anchoredPosition.y);
    }

    private void EnsureValueDropdown()
    {
        if (_ddValue != null || ddOperator == null || inputValue == null)
            return;

        // Dòng nhân bản từ dòng đầu đã mang sẵn dropdown giá trị -> dùng lại
        Transform existing = inputValue.transform.parent.Find("ddValue");
        if (existing != null && existing.TryGetComponent(out _ddValue))
            return;

        GameObject go = Instantiate(ddOperator.gameObject, inputValue.transform.parent);
        go.name = "ddValue";
        RectTransform src = (RectTransform)inputValue.transform;
        RectTransform dst = (RectTransform)go.transform;
        dst.anchorMin = src.anchorMin;
        dst.anchorMax = src.anchorMax;
        dst.pivot = src.pivot;
        dst.anchoredPosition = src.anchoredPosition;
        dst.sizeDelta = src.sizeDelta;
        dst.SetSiblingIndex(src.GetSiblingIndex());
        LayoutElement srcLayout = inputValue.GetComponent<LayoutElement>();
        LayoutElement dstLayout = go.GetComponent<LayoutElement>();
        if (srcLayout != null)
        {
            if (dstLayout == null) dstLayout = go.AddComponent<LayoutElement>();
            dstLayout.preferredWidth = srcLayout.preferredWidth;
            dstLayout.minWidth = srcLayout.minWidth;
            dstLayout.flexibleWidth = srcLayout.flexibleWidth;
            dstLayout.preferredHeight = srcLayout.preferredHeight;
        }
        _ddValue = go.GetComponent<TMP_Dropdown>();
        _ddValue.onValueChanged.RemoveAllListeners();
    }

    private void ToggleLink()
    {
        if (isFirst)
            return;

        Link = Link == LogicalLink.AND ? LogicalLink.OR : LogicalLink.AND;
        RefreshLink();
    }

    private void RefreshLink()
    {
        if (txtLink != null)
            txtLink.text = isFirst ? EdictRuleCatalog.GetLinkLabel(LogicalLink.None) : EdictRuleCatalog.GetLinkLabel(Link);

        // Mockup V2: dòng đầu chỉ là chữ "NẾU"; dòng sau là ô "VÀ ▾" / "HOẶC ▾" bấm để đổi
        if (btnLink != null)
        {
            if (btnLink.targetGraphic != null)
                btnLink.targetGraphic.enabled = !isFirst;
            Transform arrow = btnLink.transform.Find("Arrow");
            if (arrow != null)
                arrow.gameObject.SetActive(!isFirst);
        }
    }

    private void Fill(TMP_Dropdown dropdown, List<string> options)
    {
        if (dropdown == null)
            return;

        dropdown.ClearOptions();
        dropdown.AddOptions(options);
        dropdown.SetValueWithoutNotify(0);
        FitToOptions(dropdown, options);
        dropdown.RefreshShownValue();
    }

    private const float CaptionMinFontRatio = 0.7f;
    private const float ListExtraPadding = 12f;

    /// <summary>
    /// Ô dropdown hẹp (vd. ô giá trị) làm chữ bị cắt "Nôn...": nới danh sách thả xuống theo nhãn dài nhất
    /// (ô nằm nửa phải dòng thì nới sang trái để không tràn khỏi cửa sổ), chữ trên ô tự thu nhỏ khi không vừa.
    /// </summary>
    private void FitToOptions(TMP_Dropdown dropdown, List<string> options)
    {
        TMP_Text caption = dropdown.captionText;
        if (caption != null && !caption.enableAutoSizing)
        {
            caption.fontSizeMax = caption.fontSize;
            caption.fontSizeMin = Mathf.Max(8f, caption.fontSize * CaptionMinFontRatio);
            caption.enableAutoSizing = true;
        }

        RectTransform template = dropdown.template;
        TMP_Text item = dropdown.itemText;
        if (template == null || item == null)
            return;

        float ddWidth = ((RectTransform)dropdown.transform).rect.width;
        float textWidth = item.rectTransform.rect.width;
        float margin = textWidth > 0f ? ddWidth - textWidth : 40f;   // ô đánh dấu, thanh cuộn, lề

        float longest = 0f;
        foreach (string option in options)
            longest = Mathf.Max(longest, item.GetPreferredValues(option).x);

        float extra = Mathf.Max(0f, Mathf.Ceil(longest + margin + ListExtraPadding - ddWidth));

        // Nửa phải của dòng -> mép phải giữ nguyên, danh sách mở rộng sang trái
        float centerX = transform.InverseTransformPoint(dropdown.transform.position).x;
        bool growLeft = centerX > ((RectTransform)transform).rect.center.x;

        Vector2 pivot = template.pivot;
        pivot.x = growLeft ? 1f : 0f;
        template.pivot = pivot;
        Vector2 pos = template.anchoredPosition;
        pos.x = 0f;
        template.anchoredPosition = pos;
        Vector2 size = template.sizeDelta;
        size.x = extra;
        template.sizeDelta = size;
    }
}
