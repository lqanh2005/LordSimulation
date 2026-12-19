#if UNITY_INCLUDE_TESTS && UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

// ===== Popup thông tin công trình: Nông trại dùng chung popup, chọn cây ngay trong đó =====
public class PM_BuildingInfoPopupTests : GameSessionFixture
{
    private static IEnumerator ClickBuilding(ushort id)
    {
        GameEvents.Post(EventID.BuildingClicked, id);
        yield return null;
        yield return null;
    }

    private static Transform PopupRoot() => PopupManager.Find<BuildingInfoPopup>().transform;

    [UnityTest]
    public IEnumerator BI01_BamNongTrai_MoPopupChung_ChonCay()
    {
        ushort farm = PlaceAnywhere(BuildingType.Farm);
        Assert.AreNotEqual(0, farm);
        yield return ClickBuilding(farm);

        var popup = PopupManager.Find<BuildingInfoPopup>();
        Assert.IsNotNull(popup);
        Assert.IsTrue(popup.IsOpen, "Bấm Nông trại mở popup công trình");
        Transform crops = TutorialTargets.Find(PopupRoot(), "Crops");
        Assert.IsTrue(crops.gameObject.activeInHierarchy, "Có nút chọn cây");

        TutorialTargets.Find(crops, "Drug").GetComponent<Button>().onClick.Invoke();
        Assert.AreEqual(CropType.Drug, BuildingById(farm).cropType);
        TutorialTargets.Find(crops, "Rice").GetComponent<Button>().onClick.Invoke();
        Assert.AreEqual(CropType.Rice, BuildingById(farm).cropType);
        popup.Hide();
    }

    [UnityTest]
    public IEnumerator BI02_CongTrinhKhac_KhongCoNutChonCay()
    {
        ushort tent = PlaceAnywhere(BuildingType.Tent);
        yield return ClickBuilding(tent);

        var popup = PopupManager.Find<BuildingInfoPopup>();
        Assert.IsTrue(popup.IsOpen);
        Assert.IsFalse(TutorialTargets.Find(PopupRoot(), "Crops").gameObject.activeInHierarchy, "Lều không có nút chọn cây");
        popup.Hide();
    }
}
#endif
