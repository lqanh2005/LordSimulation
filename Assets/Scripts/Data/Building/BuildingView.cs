using System.Collections.Generic;
using UnityEngine;

public class BuildingView : MonoBehaviour
{
    // ===== Che cư dân theo hình vẽ thật của công trình =====
    // Độ phủ hình vẽ theo cột lấy từ mesh Tight của sprite (Sprite.vertices / triangles), không đọc texture.
    // ResidentManager dùng nó để biết hình công trình có chồng lên thân cư dân không, và để xét người đứng
    // TRONG footprint (sân Mỏ, Trại gỗ). Trước / sau với người đứng ngoài footprint do footprint quyết định:
    // phần hình tràn ra trước footprint (bậc thềm, ống, nền) nằm trên mặt đường, không được che người đi đường.

    /// <summary>Công trình đã đặt (không gồm bóng xem trước) có thể che cư dân.</summary>
    public static readonly List<BuildingView> Occluders = new List<BuildingView>();

    /// <summary>View công trình đã đặt theo id (để tra order / điểm làm việc mà không cần PlacementManager).</summary>
    private static readonly Dictionary<ushort, BuildingView> ById = new Dictionary<ushort, BuildingView>();

    // Project tắt Domain Reload
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Occluders.Clear();
        ById.Clear();
    }

    public static BuildingView Find(ushort buildingId) =>
        buildingId != 0 && ById.TryGetValue(buildingId, out BuildingView view) && view != null ? view : null;

    /// <summary>
    /// Child "WorkSpot" trong prefab = chỗ công nhân đi tới rồi khuất vào trong (vd. cửa hầm Mỏ).
    /// Không có thì công nhân đứng ở tâm footprint như cũ.
    /// </summary>
    public const string WorkSpotName = "WorkSpot";

    public static bool TryGetWorkSpot(ushort buildingId, out Vector3 world)
    {
        BuildingView view = Find(buildingId);
        Transform spot = view != null ? view.transform.Find(WorkSpotName) : null;
        world = spot != null ? spot.position : default;
        return spot != null;
    }

    public enum ResidentSide : byte { None = 0, Front = 1, Behind = 2 }

    private const int ProfileColumns = 128;
    /// <summary>Khe hở nhỏ hơn mức này trong cùng cột coi như liền (mesh Tight có kẽ giữa các tam giác).</summary>
    private const float GapTolerance = 0.02f;
    /// <summary>Cư dân cao khoảng chừng này: chân thấp hơn đáy hình vẽ quá mức này thì không thể chồng lên nhau.</summary>
    private const float ResidentHeight = 1.5f;

    private float[][] _cover;   // theo cột: [min0, max0, min1, max1…] các đoạn y có hình vẽ
    private float _artMinX, _artMaxX, _artMinY, _artMaxY;
    private bool _registered;

    /// <summary>Sorting order gốc (theo tâm footprint) của công trình.</summary>
    public int BaseOrder { get; private set; }

    /// <summary>Order cao nhất trong các sprite con (vd. xe goòng của Mỏ = gốc + 1): cư dân phía trước phải vẽ trên mức này.</summary>
    public int TopOrder { get; private set; }

    /// <summary>Công trình phẳng có phần cao (Ruộng + nhà kho): chỉ che cư dân đứng ngoài footprint.</summary>
    public bool OccludeOnlyOutsideFootprint { get; private set; }

    /// <summary>Toạ độ lưới liên tục (GridController.WorldToGridContinuous) có nằm trong footprint không.</summary>
    public bool ContainsGridPoint(Vector2 f) =>
        f.x >= Origin.x - 0.5f && f.x <= Origin.x + Footprint.x - 0.5f
        && f.y >= Origin.y - 0.5f && f.y <= Origin.y + Footprint.y - 0.5f;

    /// <summary>Có "đường đáy" hình vẽ để xét cư dân trước / sau theo art thật.</summary>
    public bool HasArtProfile => _cover != null;

    private SpriteRenderer[] renderers;
    private Color[] baseColors;
    private int[] orderOffsets;

    public ushort BuildingId { get; private set; }
    public BuildingType Type { get; private set; }
    public Vector2Int Origin { get; private set; }
    public Vector2Int Footprint { get; private set; }

    public SpriteRenderer[] Renderers
    {
        get
        {
            if (renderers == null)
            {
                renderers = GetComponentsInChildren<SpriteRenderer>(true);
            }

            return renderers;
        }
    }

    public void Init(ushort buildingId, BuildingType type, Vector2Int origin, Vector2Int footprint, string sortingLayerName, int sortingOrder)
    {
        BuildingId = buildingId;
        Type = type;
        Origin = origin;
        Footprint = footprint;
        gameObject.name = $"{type}_{buildingId}_{origin.x}_{origin.y}";

        BaseOrder = sortingOrder;
        SetSorting(sortingLayerName, sortingOrder);
        if (buildingId != 0)
            ById[buildingId] = this;

        // Đường nằm sát đất: không che cư dân. Ruộng: mặt ruộng phẳng nhưng có nhà kho / hàng rào cao ->
        // chỉ che người đứng NGOÀI ô ruộng (đi trên đường sau nhà kho), người làm đồng trong ô vẫn vẽ trên
        OccludeOnlyOutsideFootprint = type == BuildingType.Farm || type == BuildingType.HerbFarm;
        if (type != BuildingType.Road)
        {
            BuildArtProfile();
            if (_cover != null && !_registered)
            {
                Occluders.Add(this);
                _registered = true;
            }
        }
    }

    private void OnDestroy()
    {
        if (BuildingId != 0 && ById.TryGetValue(BuildingId, out BuildingView view) && view == this)
            ById.Remove(BuildingId);
        if (_registered)
        {
            Occluders.Remove(this);
            _registered = false;
        }
    }

    /// <summary>
    /// Cư dân có chân tại <paramref name="feet"/> đứng trước hay sau hình vẽ công trình (None = không chồng lên nhau).
    /// Chân đứng trên phần CÓ hình vẽ (tường, đá, trụ…) -> đứng sau phần đó -> Behind (bị che).
    /// Chân đứng trên chỗ trống (cỏ lộ ra giữa đá và đường ray, trước công trình) -> mọi phần hình chồng lên
    /// thân người đều nằm phía sau -> Front. Không dùng "đáy thấp nhất" của cột vì phần phẳng phía trước
    /// (đường ray, pallet) sẽ kéo cả người đứng trên bãi trống ra sau núi đá.
    /// </summary>
    public ResidentSide ClassifyResident(Vector2 feet)
    {
        if (_cover == null || feet.x < _artMinX || feet.x > _artMaxX
            || feet.y > _artMaxY || feet.y < _artMinY - ResidentHeight)
            return ResidentSide.None;

        int col = Mathf.Clamp((int)((feet.x - _artMinX) / (_artMaxX - _artMinX) * ProfileColumns), 0, ProfileColumns - 1);
        float[] spans = _cover[col];
        if (spans == null)
            return ResidentSide.None;   // cột trống (khe giữa hai phần hình)

        float top = float.MinValue;
        for (int i = 0; i + 1 < spans.Length; i += 2)
        {
            if (feet.y >= spans[i] && feet.y <= spans[i + 1])
                return ResidentSide.Behind;
            top = Mathf.Max(top, spans[i + 1]);
        }
        // Chân ở chỗ trống: có hình phía trên (chồng lên thân người) -> đứng trước; trên cả phần hình -> không chồng
        return feet.y < top ? ResidentSide.Front : ResidentSide.None;
    }

    /// <summary>Độ phủ của phần vẽ theo từng cột x (world): các đoạn y có hình, gộp mọi SpriteRenderer con.</summary>
    private void BuildArtProfile()
    {
        _cover = null;
        SpriteRenderer[] list = Renderers;
        bool any = false;
        float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;

        for (int r = 0; r < list.Length; r++)
        {
            SpriteRenderer sr = list[r];
            if (sr == null || sr.sprite == null)
                continue;
            Bounds b = sr.bounds;
            minX = Mathf.Min(minX, b.min.x);
            maxX = Mathf.Max(maxX, b.max.x);
            minY = Mathf.Min(minY, b.min.y);
            maxY = Mathf.Max(maxY, b.max.y);
            any = true;
        }

        if (!any || maxX - minX < 0.01f)
            return;

        _artMinX = minX;
        _artMaxX = maxX;
        _artMinY = minY;
        _artMaxY = maxY;

        var spans = new List<Vector2>[ProfileColumns];
        float colWidth = (maxX - minX) / ProfileColumns;
        Vector3[] tri = new Vector3[3];
        for (int r = 0; r < list.Length; r++)
        {
            SpriteRenderer sr = list[r];
            if (sr == null || sr.sprite == null)
                continue;

            Vector2[] verts = sr.sprite.vertices;
            ushort[] tris = sr.sprite.triangles;
            Matrix4x4 m = sr.transform.localToWorldMatrix;
            float flipX = sr.flipX ? -1f : 1f;
            float flipY = sr.flipY ? -1f : 1f;

            for (int t = 0; t + 2 < tris.Length; t += 3)
            {
                for (int k = 0; k < 3; k++)
                {
                    Vector2 v = verts[tris[t + k]];
                    tri[k] = m.MultiplyPoint3x4(new Vector3(v.x * flipX, v.y * flipY, 0f));
                }
                StampTriangle(tri, spans, minX, colWidth);
            }
        }

        _cover = new float[ProfileColumns][];
        for (int c = 0; c < ProfileColumns; c++)
            _cover[c] = MergeSpans(spans[c]);
    }

    /// <summary>Giao tam giác với đường dọc giữa mỗi cột nó phủ -> một đoạn y.</summary>
    private static void StampTriangle(Vector3[] tri, List<Vector2>[] spans, float minX, float colWidth)
    {
        float x0 = Mathf.Min(tri[0].x, Mathf.Min(tri[1].x, tri[2].x));
        float x1 = Mathf.Max(tri[0].x, Mathf.Max(tri[1].x, tri[2].x));
        int c0 = Mathf.Clamp(Mathf.FloorToInt((x0 - minX) / colWidth), 0, ProfileColumns - 1);
        int c1 = Mathf.Clamp(Mathf.FloorToInt((x1 - minX) / colWidth), 0, ProfileColumns - 1);
        for (int c = c0; c <= c1; c++)
        {
            float cx = Mathf.Clamp(minX + (c + 0.5f) * colWidth, x0, x1);
            float lo = float.MaxValue, hi = float.MinValue;
            for (int e = 0; e < 3; e++)
            {
                Vector3 a = tri[e], b = tri[(e + 1) % 3];
                float ex0 = Mathf.Min(a.x, b.x), ex1 = Mathf.Max(a.x, b.x);
                if (cx < ex0 || cx > ex1)
                    continue;
                float y = ex1 - ex0 < 1e-5f ? Mathf.Min(a.y, b.y) : Mathf.Lerp(a.y, b.y, (cx - a.x) / (b.x - a.x));
                float y2 = ex1 - ex0 < 1e-5f ? Mathf.Max(a.y, b.y) : y;
                lo = Mathf.Min(lo, y);
                hi = Mathf.Max(hi, y2);
            }
            if (lo > hi)
                continue;
            (spans[c] ??= new List<Vector2>()).Add(new Vector2(lo, hi));
        }
    }

    /// <summary>Gộp các đoạn chồng / sát nhau (khe nhỏ hơn GapTolerance coi như liền) -> mảng [min0, max0, min1, max1…].</summary>
    private static float[] MergeSpans(List<Vector2> list)
    {
        if (list == null || list.Count == 0)
            return null;
        list.Sort((a, b) => a.x.CompareTo(b.x));
        var merged = new List<float>(8);
        float lo = list[0].x, hi = list[0].y;
        for (int i = 1; i < list.Count; i++)
        {
            if (list[i].x <= hi + GapTolerance)
            {
                hi = Mathf.Max(hi, list[i].y);
                continue;
            }
            merged.Add(lo);
            merged.Add(hi);
            lo = list[i].x;
            hi = list[i].y;
        }
        merged.Add(lo);
        merged.Add(hi);
        return merged.ToArray();
    }

    public void SetSorting(string sortingLayerName, int sortingOrder)
    {
        SpriteRenderer[] list = Renderers;
        if (orderOffsets == null || orderOffsets.Length != list.Length)
        {
            // sortingOrder trong prefab = offset tương đối (vd: ruộng nằm trên khung Farm)
            orderOffsets = new int[list.Length];
            for (int i = 0; i < list.Length; i++)
            {
                orderOffsets[i] = list[i].sortingOrder;
            }
        }

        int top = sortingOrder;
        for (int i = 0; i < list.Length; i++)
        {
            list[i].sortingLayerName = sortingLayerName;
            list[i].sortingOrder = sortingOrder + orderOffsets[i];
            top = Mathf.Max(top, list[i].sortingOrder);
        }
        TopOrder = top;
    }

    private BuildingNightLight[] nightLights;

    public bool HasNightLight => NightLights.Length > 0;

    private BuildingNightLight[] NightLights => nightLights ??= GetComponentsInChildren<BuildingNightLight>(true);

    /// <summary>Bật/tắt đèn đêm của công trình (lửa trại, lò, cửa sổ nhà).</summary>
    public void SetLit(bool lit)
    {
        foreach (BuildingNightLight nightLight in NightLights)
            nightLight.SetLit(lit);
    }

    public void SetColor(Color color)
    {
        foreach (SpriteRenderer sr in Renderers)
        {
            sr.color = color;
        }
    }

    public void SetTint(Color tint)
    {
        SpriteRenderer[] list = Renderers;
        if (baseColors == null || baseColors.Length != list.Length)
        {
            baseColors = new Color[list.Length];
            for (int i = 0; i < list.Length; i++)
            {
                baseColors[i] = list[i].color;
            }
        }

        for (int i = 0; i < list.Length; i++)
        {
            list[i].color = baseColors[i] * tint;
        }
    }
}
