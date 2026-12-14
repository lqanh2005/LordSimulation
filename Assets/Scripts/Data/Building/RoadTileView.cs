using UnityEngine;

/// <summary>
/// Hình một ô đường: chọn 1 trong 16 sprite theo các ô đường kề 4 hướng (autotile).
/// Bit: 1 = x+1, 2 = y+1, 4 = x-1, 8 = y-1 (khớp Road_00..Road_15 trong Assets/Texture/Road/Tiles,
/// sinh từ bảng màu của đường.ai). Hướng có đường bên cạnh thì mở gờ, không có thì dựng gờ.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class RoadTileView : MonoBehaviour
{
    public const int VariantCount = 16;

    [SerializeField] private Sprite[] variants = new Sprite[VariantCount];

    /// <summary>Đẩy z theo độ sâu ô để ô phía trước luôn vẽ đè ô phía sau (các ô đường chung sortingOrder).</summary>
    private const float DepthZ = 0.001f;

    private SpriteRenderer spriteRenderer;

    public int Mask { get; private set; } = -1;

    public static int GetMask(bool xPlus, bool yPlus, bool xMinus, bool yMinus) =>
        (xPlus ? 1 : 0) | (yPlus ? 2 : 0) | (xMinus ? 4 : 0) | (yMinus ? 8 : 0);

    public void Apply(int mask, Vector2Int cell)
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();

        Vector3 p = transform.position;
        transform.position = new Vector3(p.x, p.y, (cell.x + cell.y) * DepthZ);

        if (mask == Mask || variants == null || mask < 0 || mask >= variants.Length || variants[mask] == null)
            return;
        Mask = mask;
        spriteRenderer.sprite = variants[mask];
    }

#if UNITY_EDITOR
    public void EditorSetVariants(Sprite[] sprites) => variants = sprites;
#endif
}
