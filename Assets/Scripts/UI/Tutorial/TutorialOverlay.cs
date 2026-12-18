using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum TutorialOverlayMode
{
    UiOnly,   // Tối quanh lỗ, chỉ lỗ bấm xuyên được
    Map,      // Không tối, không chặn chuột (trừ khung chữ) - để đặt công trình trên bản đồ
    Message   // Tối toàn màn, khung chữ giữa màn
}

/// <summary>
/// Lớp phủ chỉ dẫn của tutorial ván mới: 4 tấm tối quây một lỗ (đích cần bấm), khung viền lỗ, mũi tên nhún,
/// khung chữ có "Tiếp" / "Bỏ qua hướng dẫn". Đích tính lại mỗi frame (camera / bố cục có thể đổi).
/// Prefab: Popups/TutorialOverlay.prefab (PopupPrefabBuilder.BuildTutorialOverlay), sortingOrder 250.
/// Script chỉ gắn listener và đặt vị trí, không dựng UI.
/// </summary>
public class TutorialOverlay : BasePopup
{
    [Header("Lớp phủ")]
    [SerializeField] private Image dimTop;
    [SerializeField] private Image dimBottom;
    [SerializeField] private Image dimLeft;
    [SerializeField] private Image dimRight;
    [SerializeField] private RectTransform holeFrame;
    [SerializeField] private RectTransform arrow;

    [Header("Khung chữ")]
    [SerializeField] private RectTransform bubble;
    [SerializeField] private TextMeshProUGUI txtTitle;
    [SerializeField] private TextMeshProUGUI txtBody;
    [SerializeField] private Button btnNext;
    [SerializeField] private TextMeshProUGUI txtNext;
    [SerializeField] private Button btnSkip;

    private const float HolePadding = 6f;
    private const float BubbleGap = 28f;
    private const float ArrowGap = 10f;

    public event Action NextClicked;
    public event Action SkipClicked;

    private TutorialOverlayMode _mode;
    private Func<Rect?> _target;
    private RectTransform _rootRect;

    protected override void Awake()
    {
        base.Awake();
        _rootRect = root != null ? (RectTransform)root.transform : null;
        if (btnNext != null)
            btnNext.onClick.AddListener(() => NextClicked?.Invoke());
        if (btnSkip != null)
            btnSkip.onClick.AddListener(() => SkipClicked?.Invoke());
    }

    /// <summary>Hiện một bước. <paramref name="screenTarget"/> trả pixel màn hình của đích (null = không lỗ / mũi tên).</summary>
    public void ShowStep(string title, string body, TutorialOverlayMode mode, Func<Rect?> screenTarget, bool showNext)
    {
        _mode = mode;
        _target = screenTarget;
        if (txtTitle != null) txtTitle.text = title;
        if (txtBody != null) txtBody.text = body;
        if (btnNext != null) btnNext.gameObject.SetActive(showNext);
        SetPrimaryLabel("Tiếp");

        bool dim = mode != TutorialOverlayMode.Map;
        SetDim(dimTop, dim);
        SetDim(dimBottom, dim && mode == TutorialOverlayMode.UiOnly);
        SetDim(dimLeft, dim && mode == TutorialOverlayMode.UiOnly);
        SetDim(dimRight, dim && mode == TutorialOverlayMode.UiOnly);

        if (!IsOpen)
            Show();
        if (bubble != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(bubble);
        Relayout();
    }

    public void SetPrimaryLabel(string text)
    {
        if (txtNext != null)
            txtNext.text = text;
    }

    private static void SetDim(Image image, bool on)
    {
        if (image == null)
            return;
        image.gameObject.SetActive(on);
        image.raycastTarget = on;
    }

    private void LateUpdate()
    {
        if (root != null && root.activeSelf)
            Relayout();
    }

    private void Relayout()
    {
        if (_rootRect == null)
            return;
        Rect area = _rootRect.rect;
        Rect? screen = _target != null ? _target() : null;
        bool hasHole = screen.HasValue && _mode != TutorialOverlayMode.Message;

        Rect hole = default;
        if (hasHole)
        {
            hole = ScreenToLocal(screen.Value);
            hole = Rect.MinMaxRect(hole.xMin - HolePadding, hole.yMin - HolePadding, hole.xMax + HolePadding, hole.yMax + HolePadding);
        }

        // Tấm tối: Message phủ cả màn bằng dimTop; UiOnly quây quanh lỗ (không lỗ thì phủ cả màn)
        if (_mode == TutorialOverlayMode.Message || (_mode == TutorialOverlayMode.UiOnly && !hasHole))
        {
            Place(dimTop, area);
            SetDim(dimBottom, false);
            SetDim(dimLeft, false);
            SetDim(dimRight, false);
        }
        else if (_mode == TutorialOverlayMode.UiOnly)
        {
            Rect h = Rect.MinMaxRect(Mathf.Max(hole.xMin, area.xMin), Mathf.Max(hole.yMin, area.yMin),
                                     Mathf.Min(hole.xMax, area.xMax), Mathf.Min(hole.yMax, area.yMax));
            Place(dimTop, Rect.MinMaxRect(area.xMin, h.yMax, area.xMax, area.yMax));
            Place(dimBottom, Rect.MinMaxRect(area.xMin, area.yMin, area.xMax, h.yMin));
            Place(dimLeft, Rect.MinMaxRect(area.xMin, h.yMin, h.xMin, h.yMax));
            Place(dimRight, Rect.MinMaxRect(h.xMax, h.yMin, area.xMax, h.yMax));
        }

        // Khung viền lỗ: chỉ với đích UI (ô bản đồ là điểm, chỉ dùng mũi tên)
        bool frame = hasHole && _mode == TutorialOverlayMode.UiOnly;
        if (holeFrame != null)
        {
            holeFrame.gameObject.SetActive(frame);
            if (frame)
                PlaceRect(holeFrame, hole);
        }

        // Mũi tên trên đích (sát mép trên thì đặt dưới, quay ngược), nhún nhẹ
        if (arrow != null)
        {
            arrow.gameObject.SetActive(hasHole);
            if (hasHole)
            {
                float bob = Mathf.Sin(Time.unscaledTime * 5f) * 8f;
                float h = arrow.rect.height;
                bool below = hole.yMax + ArrowGap + h > area.yMax;
                arrow.localRotation = Quaternion.Euler(0f, 0f, below ? 180f : 0f);
                float y = below ? hole.yMin - ArrowGap - h * 0.5f - bob : hole.yMax + ArrowGap + h * 0.5f + bob;
                arrow.anchoredPosition = LocalToAnchored(new Vector2(hole.center.x, y));
            }
        }

        if (bubble != null)
            PlaceBubble(area, hasHole ? hole : (Rect?)null);
    }

    /// <summary>Khung chữ ở phía có nhiều chỗ trống nhất quanh lỗ, kẹp trong màn; không lỗ thì giữa màn.</summary>
    private void PlaceBubble(Rect area, Rect? hole)
    {
        Vector2 size = bubble.rect.size;
        Vector2 center = area.center;
        // Chế độ bản đồ không có đích: khung ở trên giữa, không che chỗ đặt công trình
        if (!hole.HasValue && _mode == TutorialOverlayMode.Map)
            center = new Vector2(area.center.x, area.yMax - 150f - size.y * 0.5f);
        if (hole.HasValue)
        {
            Rect h = hole.Value;
            float above = area.yMax - h.yMax, belowSpace = h.yMin - area.yMin;
            float left = h.xMin - area.xMin, right = area.xMax - h.xMax;
            float arrowRoom = arrow != null ? arrow.rect.height + ArrowGap : 0f;
            // Ưu tiên dưới / trên đích (không che các thẻ cùng hàng), chỉ sang ngang khi không đủ chỗ
            if (belowSpace >= size.y + BubbleGap + 16f)
                center = new Vector2(h.center.x, h.yMin - BubbleGap - size.y * 0.5f);
            else if (above >= size.y + BubbleGap + arrowRoom + 16f)
                center = new Vector2(h.center.x, h.yMax + BubbleGap + arrowRoom + size.y * 0.5f);
            else if (right >= left)
                center = new Vector2(h.xMax + BubbleGap + size.x * 0.5f, h.center.y);
            else
                center = new Vector2(h.xMin - BubbleGap - size.x * 0.5f, h.center.y);
        }
        center.x = Mathf.Clamp(center.x, area.xMin + size.x * 0.5f + 16f, area.xMax - size.x * 0.5f - 16f);
        center.y = Mathf.Clamp(center.y, area.yMin + size.y * 0.5f + 16f, area.yMax - size.y * 0.5f - 16f);
        bubble.anchoredPosition = LocalToAnchored(center);
    }

    private Rect ScreenToLocal(Rect screen)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(_rootRect, screen.min, null, out Vector2 min);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(_rootRect, screen.max, null, out Vector2 max);
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    // Con của root dùng anchor + pivot giữa root -> anchoredPosition = toạ độ local (root pivot giữa)
    private Vector2 LocalToAnchored(Vector2 local) => local;

    private void Place(Image image, Rect local)
    {
        if (image == null)
            return;
        if (!image.gameObject.activeSelf)
            image.gameObject.SetActive(true);
        PlaceRect(image.rectTransform, local);
    }

    private void PlaceRect(RectTransform rt, Rect local)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(Mathf.Max(0f, local.width), Mathf.Max(0f, local.height));
        rt.anchoredPosition = LocalToAnchored(local.center);
    }
}
