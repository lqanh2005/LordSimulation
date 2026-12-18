#if UNITY_INCLUDE_TESTS && UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEngine.TestTools;

// ===== Sưởi ấm: Lửa trại đốt gỗ, Lò sưởi (nâng cấp) đốt than, sưởi người vô gia cư trước (HT) =====
public class PM_HeatingTests : GameSessionFixture
{
    /// <summary>Đưa ván về đầu mùa đông, mọi cư dân vô gia cư, dân số thật = số mẫu (hệ số 1).</summary>
    private void PrepareWinterHomeless(int wood, int coal)
    {
        var rm = Contain.residentManager;
        for (int i = 0; i < rm.activeCount; i++)
        {
            if (!rm.allResidents[i].isAlive)
                continue;
            rm.allResidents[i].assignedHouseID = -1;
            rm.allResidents[i].coldMonths = 0;
        }
        Data.totalPopulation = CountAliveResidents();
        Data.currentMonth = 10;   // tháng 10 -> 11, cả hai đều mùa đông
        Data.currentWeather = WeatherEvent.Clear;
        Data.stockFood = 1000;
        Data.stockWood = wood;
        Data.stockCoal = coal;
    }

    private int CountColdHomeless()
    {
        int n = 0;
        var rm = Contain.residentManager;
        for (int i = 0; i < rm.activeCount; i++)
        {
            ref ResidentData r = ref rm.allResidents[i];
            if (r.isAlive && r.assignedHouseID < 0 && r.coldMonths > 0)
                n++;
        }
        return n;
    }

    [UnityTest]
    public IEnumerator HT01_LuaTrai_DotGo_SuoiNguoiVoGiaCu()
    {
        yield return BuildAndComplete(BuildingType.Campfire, _ => { });
        PrepareWinterHomeless(wood: 100, coal: 0);
        int people = Data.totalPopulation;
        Assert.LessOrEqual(people, BuildingEffectRules.CampfireWarmPeople, "Ván mới phải ít người hơn sức sưởi 1 Lửa trại");

        yield return AdvanceMonths(1);

        Assert.AreEqual(100 - BuildingEffectRules.CampfireWoodPerMonth, Data.stockWood, "Lửa trại đốt gỗ mỗi tháng mùa đông");
        Assert.AreEqual(BuildingEffectRules.CampfireWarmPeople, GlobalSystem.LastHeaterWarmPeople);
        Assert.AreEqual(1f, GlobalSystem.LastHomelessWarmRate, 0.001f, "Đủ sức sưởi -> mọi người vô gia cư được sưởi");
        Assert.AreEqual(0, CountColdHomeless(), "Không ai vô gia cư bị lạnh");
    }

    [UnityTest]
    public IEnumerator HT02_LuaTrai_HetGo_VoGiaCuBiLanh()
    {
        yield return BuildAndComplete(BuildingType.Campfire, _ => { });
        PrepareWinterHomeless(wood: 0, coal: 0);

        yield return AdvanceMonths(1);

        Assert.AreEqual(0, GlobalSystem.LastHeaterWarmPeople, "Không có gỗ thì Lửa trại không sưởi");
        Assert.AreEqual(Data.totalPopulation > 0 ? CountAliveResidents() : 0, CountColdHomeless(), "Mọi người vô gia cư bị lạnh");
    }

    [UnityTest]
    public IEnumerator HT03_LoSuoi_DotThan_KhongCanNguoiTrong()
    {
        GrantResearch(ResearchID.Insulation);
        ushort id = 0;
        yield return BuildAndComplete(BuildingType.Furnace, x => id = x);
        Assert.AreEqual(0, BuildingById(id).maxWorkers, "Lò sưởi không cần người trông");
        PrepareWinterHomeless(wood: 0, coal: 100);

        yield return AdvanceMonths(1);

        Assert.AreEqual(100 - BuildingEffectRules.FireplaceCoalPerMonth, Data.stockCoal, "Chỉ Lò sưởi đốt than (không ai có nhà)");
        Assert.AreEqual(BuildingEffectRules.FireplaceWarmPeople, GlobalSystem.LastHeaterWarmPeople);
        Assert.AreEqual(0, CountColdHomeless());
    }

    [UnityTest]
    public IEnumerator HT04_NgoaiMuaDong_KhongDot()
    {
        yield return BuildAndComplete(BuildingType.Campfire, _ => { });
        PrepareWinterHomeless(wood: 100, coal: 0);
        Data.currentMonth = 4;   // mùa hè

        yield return AdvanceMonths(1);

        Assert.AreEqual(100, Data.stockWood, "Ngoài mùa đông Lửa trại không đốt gỗ");
        Assert.AreEqual(0, GlobalSystem.LastHeaterWarmPeople);
    }
}
#endif
