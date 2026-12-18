using UnityEngine;

/// <summary>
/// Bộ art mùa đông (nhóm art, Drive "map mùa đông"): mảng tuyết phủ đất + bông tuyết rơi.
/// Asset nằm ở Resources/WinterArt để <see cref="WinterEffects"/> nạp lúc chạy, ảnh gốc ở Assets/Texture/Map/Winter.
/// Tạo / cập nhật bằng menu LordSim/Art/10. Create Winter Art Set.
/// </summary>
[CreateAssetMenu(menuName = "LordSim/Winter Art Set", fileName = "WinterArt")]
public class WinterArtSet : ScriptableObject
{
    public const string ResourcePath = "WinterArt";

    [Tooltip("Mảng tuyết rải trên ô đất (SnowOnGround/tuyetspawn_xx)")]
    public Sprite[] groundPatches;

    [Tooltip("Hạt tuyết nhỏ, rơi dày (SnowFall/hat_tuyet)")]
    public Sprite smallFlake;

    [Tooltip("Bông tuyết vừa (SnowFall/bongtuyetbe)")]
    public Sprite mediumFlake;

    [Tooltip("Bông tuyết lớn, thưa (SnowFall/bongtuyet)")]
    public Sprite largeFlake;
}
