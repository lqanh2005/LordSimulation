#if UNITY_INCLUDE_TESTS && UNITY_EDITOR
using NUnit.Framework;

// ===== Nghề: chia đều thợ tay chân giữa các chỗ làm (logic thuần, không nạp scene) =====
public class ResidentProfessionBalanceTests
{
    private static ResidentData Commoner(int id, ProfessionType profession) => new ResidentData
    {
        residentID = (ushort)id,
        isAlive = true,
        age = ResidentData.AdultAge + 2,
        factionType = FactionType.Commoner,
        healthStatus = HealthStatus.Healthy,
        professionType = profession,
        assignedHouseID = ResidentAssignmentRules.UnassignedId,
        assignedWorkID = ResidentAssignmentRules.UnassignedId
    };

    private static BuildingData Building(int id, BuildingType type) => new BuildingData
    {
        buildingID = (ushort)id,
        buildingType = type,
        buildingState = BuildingState.Active,
        isOperational = true,
        isAllocated = true,
        maxWorkers = BuildingRules.GetDefaultMaxWorkers(type)
    };

    private static void Tick(ResidentData[] residents, BuildingData[] buildings, int buildingCount)
    {
        ResidentProfessionSystem.ProcessMonthly(residents, residents.Length, buildings, buildingCount);
        ResidentAssignmentSystem.ProcessMonthly(residents, residents.Length, buildings, buildingCount);
    }

    [Test]
    public void NongTraiXayTruoc_KhongGianhHetNguoi()
    {
        var residents = new ResidentData[5];
        for (int i = 0; i < residents.Length; i++)
            residents[i] = Commoner(i + 1, ProfessionType.None);
        var buildings = new BuildingData[3];
        buildings[0] = Building(1, BuildingType.Farm);
        Tick(residents, buildings, 1);
        Assert.AreEqual(5, buildings[0].currentWorkers, "Chỉ có Nông trại thì cả 5 làm ruộng");

        buildings[1] = Building(2, BuildingType.LumberCamp);
        Tick(residents, buildings, 2);
        buildings[2] = Building(3, BuildingType.Mine);
        Tick(residents, buildings, 3);

        for (int b = 0; b < 3; b++)
            Assert.GreaterOrEqual(buildings[b].currentWorkers, 1, $"{buildings[b].buildingType} phải có người");
        Assert.AreEqual(5, buildings[0].currentWorkers + buildings[1].currentWorkers + buildings[2].currentWorkers);
    }

    [Test]
    public void DaDeu_KhongDoiNgheQuaLai()
    {
        var residents = new[]
        {
            Commoner(1, ProfessionType.Farmer), Commoner(2, ProfessionType.Farmer),
            Commoner(3, ProfessionType.Lumberjack), Commoner(4, ProfessionType.Lumberjack),
            Commoner(5, ProfessionType.Miner)
        };
        var buildings = new[]
        {
            Building(1, BuildingType.Farm), Building(2, BuildingType.LumberCamp), Building(3, BuildingType.Mine)
        };
        Tick(residents, buildings, 3);
        Assert.AreEqual(0, ResidentProfessionSystem.ProcessMonthly(residents, residents.Length, buildings, 3),
            "Chênh 1 người thì giữ nguyên");
    }

    [Test]
    public void NgheChuyenMon_KhongBiDieuDi()
    {
        var residents = new[]
        {
            Commoner(1, ProfessionType.Doctor), Commoner(2, ProfessionType.Doctor), Commoner(3, ProfessionType.Doctor)
        };
        var buildings = new[] { Building(1, BuildingType.Clinic), Building(2, BuildingType.Farm) };
        Tick(residents, buildings, 2);
        Assert.AreEqual(3, buildings[0].currentWorkers, "Bác sĩ vẫn ở Phòng khám");
        Assert.AreEqual(0, buildings[1].currentWorkers);
    }
}
#endif
