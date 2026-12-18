using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Đặt chế độ import cho art mùa đông (Assets/Texture/Map/Winter) và tạo / cập nhật Resources/WinterArt.asset
/// cho <see cref="WinterEffects"/>. Chạy lại an toàn sau khi thay ảnh.
/// </summary>
public static class WinterArtSetup
{
    private const string WinterRoot = "Assets/Texture/Map/Winter";
    private const string GroundFolder = WinterRoot + "/SnowOnGround";
    private const string FallFolder = WinterRoot + "/SnowFall";
    private const string AssetPath = "Assets/Resources/WinterArt.asset";

    [MenuItem("LordSim/Art/10. Create Winter Art Set")]
    public static void Run()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { WinterRoot }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!(AssetImporter.GetAtPath(path) is TextureImporter ti))
                continue;

            bool dirty = false;
            if (ti.textureType != TextureImporterType.Sprite) { ti.textureType = TextureImporterType.Sprite; dirty = true; }
            if (ti.spriteImportMode != SpriteImportMode.Single) { ti.spriteImportMode = SpriteImportMode.Single; dirty = true; }
            if (!ti.alphaIsTransparency) { ti.alphaIsTransparency = true; dirty = true; }
            if (ti.mipmapEnabled) { ti.mipmapEnabled = false; dirty = true; }
            if (ti.wrapMode != TextureWrapMode.Clamp) { ti.wrapMode = TextureWrapMode.Clamp; dirty = true; }
            if (dirty)
                ti.SaveAndReimport();
        }

        var patches = new List<Sprite>();
        foreach (string guid in AssetDatabase.FindAssets("t:Sprite", new[] { GroundFolder }))
        {
            Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GUIDToAssetPath(guid));
            if (s != null)
                patches.Add(s);
        }
        patches.Sort((a, b) => string.CompareOrdinal(a.name, b.name));

        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            AssetDatabase.CreateFolder("Assets", "Resources");

        WinterArtSet set = AssetDatabase.LoadAssetAtPath<WinterArtSet>(AssetPath);
        if (set == null)
        {
            set = ScriptableObject.CreateInstance<WinterArtSet>();
            AssetDatabase.CreateAsset(set, AssetPath);
        }

        set.groundPatches = patches.ToArray();
        set.smallFlake = AssetDatabase.LoadAssetAtPath<Sprite>(FallFolder + "/hat_tuyet.png");
        set.mediumFlake = AssetDatabase.LoadAssetAtPath<Sprite>(FallFolder + "/bongtuyetbe.png");
        set.largeFlake = AssetDatabase.LoadAssetAtPath<Sprite>(FallFolder + "/bongtuyet.png");
        EditorUtility.SetDirty(set);
        AssetDatabase.SaveAssets();

        Debug.Log($"[WinterArtSetup] {patches.Count} mảng tuyết, bông tuyết: " +
                  $"{(set.smallFlake != null)}/{(set.mediumFlake != null)}/{(set.largeFlake != null)} -> {AssetPath}");
    }
}
