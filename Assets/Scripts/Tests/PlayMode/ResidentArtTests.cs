#if UNITY_INCLUDE_TESTS && UNITY_EDITOR
using NUnit.Framework;
using UnityEditor;

// ===== Sprite nhân vật: tư thế chân dung ở Cổng + asset ResidentArt (logic thuần, không nạp scene) =====
public class ResidentArtTests
{
    [Test]
    public void TuThe_TheoGhiChuDangThay()
    {
        Assert.AreEqual(ResidentPose.Normal, FamilyRules.PortraitPose(NoteFlags.None));
        Assert.AreEqual(ResidentPose.Sick, FamilyRules.PortraitPose(NoteFlags.Rash));
        Assert.AreEqual(ResidentPose.Sick, FamilyRules.PortraitPose(NoteFlags.Fever | NoteFlags.Cough), "Sốt ưu tiên hơn ho");
        Assert.AreEqual(ResidentPose.Flu, FamilyRules.PortraitPose(NoteFlags.Cough));
        Assert.AreEqual(ResidentPose.Cold, FamilyRules.PortraitPose(NoteFlags.Exhausted | NoteFlags.Destitute));
        Assert.AreEqual(ResidentPose.Homeless, FamilyRules.PortraitPose(NoteFlags.Destitute));
        Assert.AreEqual(ResidentPose.Normal, FamilyRules.PortraitPose(NoteFlags.Injured | NoteFlags.PlagueRoute));
    }

    [Test]
    public void ResidentArt_DuNhanVat_TuThe_VaTuTheChet()
    {
        var art = AssetDatabase.LoadAssetAtPath<ResidentArt>("Assets/Data/ResidentArt.asset");
        Assert.IsNotNull(art, "Chạy Tools > Resident > Setup Sprites & Animations");
        foreach (ResidentArt.Character c in new[] { art.kid, art.adultMale, art.adultFemale, art.elderly })
        {
            Assert.IsNotNull(c.normal);
            Assert.IsNotNull(c.flu);
            Assert.IsNotNull(c.cold);
            Assert.IsNotNull(c.homeless);
            Assert.IsNotNull(c.sick);
            Assert.AreEqual(3, c.die.Length);
            Assert.IsNotNull(c.RandomDie());
            // Khung chuẩn: cao 1 unit, tư thế trạng thái cùng cỡ với khung đứng
            Assert.AreEqual(1f, c.normal.bounds.size.y, 0.02f);
            Assert.AreEqual(1f, c.sick.bounds.size.y, 0.02f);
        }
        Assert.AreSame(art.adultFemale, art.For(AgeGroupType.Adult, GenderType.Female));
        Assert.AreSame(art.adultMale, art.For(AgeGroupType.Adult, GenderType.Male));
        Assert.AreSame(art.kid, art.For(AgeGroupType.Child, GenderType.Female));
        Assert.AreSame(art.elderly, art.For(AgeGroupType.Elderly, GenderType.Female));
    }
}
#endif
