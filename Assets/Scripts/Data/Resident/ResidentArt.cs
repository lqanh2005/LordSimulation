using System;
using UnityEngine;

/// <summary>Tư thế đứng của chân dung cư dân (popup Cổng): bình thường hoặc theo bệnh tình / hoàn cảnh.</summary>
public enum ResidentPose : byte { Normal, Flu, Cold, Homeless, Sick }

/// <summary>
/// Sprite theo nhân vật (Jerry = trẻ em, Henrry = người lớn nam, Marry = người lớn nữ, Tom = người già):
/// chân dung đứng, 4 tư thế trạng thái và các tư thế chết. Mọi sprite cùng khung chuẩn (Tools > Resident > Setup Sprites & Animations)
/// nên dùng thẳng cho cả bản đồ lẫn UI.
/// </summary>
[CreateAssetMenu(menuName = "LordSimulation/Resident Art")]
public class ResidentArt : ScriptableObject
{
    [Serializable]
    public class Character
    {
        public Sprite normal;      // Khung Idle đầu tiên
        public Sprite flu;         // Ho
        public Sprite cold;        // Ôm người vì lạnh
        public Sprite homeless;    // Tay nải vô gia cư
        public Sprite sick;        // Sốt, ôm bụng
        public Sprite[] die;

        public Sprite Get(ResidentPose pose)
        {
            Sprite sprite = pose switch
            {
                ResidentPose.Flu => flu,
                ResidentPose.Cold => cold,
                ResidentPose.Homeless => homeless,
                ResidentPose.Sick => sick,
                _ => normal
            };
            return sprite != null ? sprite : normal;
        }

        public Sprite RandomDie() =>
            die != null && die.Length > 0 ? die[UnityEngine.Random.Range(0, die.Length)] : null;
    }

    public Character kid = new Character();
    public Character adultMale = new Character();
    public Character adultFemale = new Character();
    public Character elderly = new Character();

    /// <summary>Người già và trẻ em chỉ có một nhân vật (Tom / Jerry) cho cả hai giới.</summary>
    public Character For(AgeGroupType age, GenderType gender) => age switch
    {
        AgeGroupType.Child => kid,
        AgeGroupType.Elderly => elderly,
        _ => gender == GenderType.Female ? adultFemale : adultMale
    };
}
