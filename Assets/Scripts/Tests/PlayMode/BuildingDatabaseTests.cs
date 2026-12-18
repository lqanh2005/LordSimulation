#if UNITY_INCLUDE_TESTS && UNITY_EDITOR
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// ===== Database công trình: mọi loại phải có prefab hình (prefab bị xoá -> thẻ xây dựng trống, công trình vô hình) =====
public class BuildingDatabaseTests
{
    private const string DatabasePath = "Assets/Data/MainBuildingDatabase.asset";

    [Test]
    public void MoiCongTrinh_CoPrefabCoSprite()
    {
        var db = AssetDatabase.LoadAssetAtPath<BuildingDatabase>(DatabasePath);
        Assert.IsNotNull(db, "Không thấy " + DatabasePath);
        foreach (BuildingType type in System.Enum.GetValues(typeof(BuildingType)))
        {
            if (type == BuildingType.None)
                continue;
            BuildingConfig config = db.GetConfig(type);
            if (config == null)
                continue;
            Assert.IsNotNull(config.visualPrefab, $"{type} ({config.displayName}) mất prefab hình");
            SpriteRenderer sr = config.visualPrefab.GetComponentInChildren<SpriteRenderer>(true);
            Assert.IsTrue(sr != null && sr.sprite != null, $"{type} ({config.displayName}) không có sprite");
        }
    }

    [Test]
    public void Duong_CoRoadTileView()
    {
        var db = AssetDatabase.LoadAssetAtPath<BuildingDatabase>(DatabasePath);
        GameObject road = db.GetConfig(BuildingType.Road).visualPrefab;
        Assert.IsNotNull(road);
        Assert.IsNotNull(road.GetComponent<RoadTileView>(), "Đường cần RoadTileView để ghép hình theo ô kề");
    }
}
#endif
