using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Tra đích khoét sáng cho lớp phủ tutorial lúc chạy (prefab không giữ được tham chiếu scene):
/// nút HUD, ô chỉ số HUD, phần của popup Cổng, ô lưới trên bản đồ. Toạ độ trả về là pixel màn hình.
/// </summary>
public static class TutorialTargets
{
    // Tên (duy nhất) các phần của popup Cổng (ImmigrationPopupUI, dựng bằng PopupPrefabBuilder.BuildImmigration)
    public static readonly string[] GatePortrait = { "PersonCard" };
    public static readonly string[] GateHeader = { "Txt_Name", "Band" };
    public static readonly string[] GateInfoRows = { "InfoRow_0", "InfoRow_1", "InfoRow_2", "InfoRow_3", "InfoRow_4", "InfoRow_5", "InfoRow_6" };
    public static readonly string[] GateMembers = { "Txt_Members", "MemberRow_0", "MemberRow_1", "MemberRow_2", "MemberRow_3", "MemberRow_4" };
    public const string GateMemberDetailPanel = "MemberDetail";   // tìm "Card" bên trong (tên "Card" không duy nhất)
    public static readonly string[] GateMemberDetailCard = { "Card" };
    public static readonly string[] GateEntryTax = { "Btn_EntryTax" };
    public static readonly string[] GateVerdict = { "Btn_Accept", "Btn_Deny", "Btn_Quarantine" };

    private static readonly Vector3[] Corners = new Vector3[4];

    public static RectTransform GateHudButton()
    {
        HUDButtonBinder binder = Object.FindFirstObjectByType<HUDButtonBinder>();
        return binder != null && binder.GateButton != null ? (RectTransform)binder.GateButton.transform : null;
    }

    /// <summary>Tìm con theo đường dẫn; thử cả tên trần (tìm sâu) khi đường dẫn đầy đủ không khớp.</summary>
    public static RectTransform Find(Transform root, string path)
    {
        if (root == null || string.IsNullOrEmpty(path))
            return null;
        Transform t = root.Find(path);
        if (t == null)
        {
            int slash = path.LastIndexOf('/');
            t = FindDeep(root, slash >= 0 ? path.Substring(slash + 1) : path);
        }
        return t as RectTransform;
    }

    private static Transform FindDeep(Transform root, string name)
    {
        if (root.name == name)
            return root;
        for (int i = 0; i < root.childCount; i++)
        {
            Transform found = FindDeep(root.GetChild(i), name);
            if (found != null)
                return found;
        }
        return null;
    }

    /// <summary>Hình chữ nhật màn hình bao mọi phần tử đang bật có tên trong danh sách (null nếu không có cái nào).</summary>
    public static Rect? UnionRect(Transform root, string[] names)
    {
        Rect? union = null;
        for (int i = 0; i < names.Length; i++)
        {
            RectTransform rt = Find(root, names[i]);
            if (rt == null || !rt.gameObject.activeInHierarchy)
                continue;
            Rect r = ScreenRect(rt);
            union = union.HasValue
                ? Rect.MinMaxRect(Mathf.Min(union.Value.xMin, r.xMin), Mathf.Min(union.Value.yMin, r.yMin),
                                  Mathf.Max(union.Value.xMax, r.xMax), Mathf.Max(union.Value.yMax, r.yMax))
                : r;
        }
        return union;
    }

    /// <summary>Các ô chỉ số / tài nguyên đang bật trên HUD, theo hàng (trên xuống) rồi trái sang phải.</summary>
    public static List<(RectTransform rect, HUDStatType type)> HudStats()
    {
        var list = new List<(RectTransform rect, HUDStatType type)>();
        HUDStatItem[] items = Object.FindObjectsByType<HUDStatItem>(FindObjectsSortMode.None);
        for (int i = 0; i < items.Length; i++)
            if (items[i] != null && items[i].isActiveAndEnabled)
                list.Add(((RectTransform)items[i].transform, items[i].Type));

        list.Sort((a, b) =>
        {
            Rect ra = ScreenRect(a.rect), rb = ScreenRect(b.rect);
            if (Mathf.Abs(ra.y - rb.y) >= 1f)
                return rb.y.CompareTo(ra.y);   // y màn hình lớn hơn = nằm trên
            return ra.x.CompareTo(rb.x);
        });
        return list;
    }

    /// <summary>Hình chữ nhật pixel màn hình của một phần tử UI (Canvas overlay, gốc ở góc dưới trái).</summary>
    public static Rect ScreenRect(RectTransform rt)
    {
        if (rt == null)
            return Rect.zero;
        rt.GetWorldCorners(Corners);
        Canvas canvas = rt.GetComponentInParent<Canvas>();
        Camera cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        Vector2 min = RectTransformUtility.WorldToScreenPoint(cam, Corners[0]);
        Vector2 max = RectTransformUtility.WorldToScreenPoint(cam, Corners[2]);
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    /// <summary>Tâm ô lưới (kể cả ô Cổng ngoài mép) ra pixel màn hình.</summary>
    public static Vector2 CellToScreen(Vector2Int cell)
    {
        Camera cam = Camera.main;
        GridController grid = Object.FindFirstObjectByType<GridController>();
        if (cam == null || grid == null)
            return Vector2.zero;
        return cam.WorldToScreenPoint(grid.GridToWorld(cell.x, cell.y));
    }
}
