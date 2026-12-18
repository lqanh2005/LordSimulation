using UnityEngine;

/// <summary>
/// Hiệu ứng thụ động hàng tháng của công trình không cần thợ (CityHall, WaterWell, Lửa trại, Lò sưởi, trang trí).
/// Áp dụng trong GlobalSystemManager khi sang tháng.
/// </summary>
public static class BuildingEffectRules
{
    // Tòa thị chính: thu thuế + uy tín (chỉ được xây 1)

    // Giếng nước: giảm áp lực dịch bệnh + nơi dân tụ tập, giảm nguy cơ bạo loạn (nhận lại từ Xe goòng cũ)
    public const float WellDiseaseReduction = 0.004f;
    public const float WellDiseaseReductionMax = 0.012f;
    public const float WellRiotReduction = 0.3f;

    // Lửa trại (đốt gỗ) và Lò sưởi (BuildingType.Furnace - bản nâng cấp, đốt than): mùa đông đốt nhiên liệu,
    // sưởi người vô gia cư trước (đêm họ tụ quanh lửa), còn dư chỗ thì bớt người lạnh trong nhà.
    // Thiếu nhiên liệu thì sưởi được phần tương ứng. Ngoài mùa đông không đốt.
    public const int CampfireWarmPeople = 5;
    public const int CampfireWoodPerMonth = 4;
    public const int FireplaceWarmPeople = 15;
    public const int FireplaceCoalPerMonth = 8;

    public static bool IsHeater(BuildingType type) => type == BuildingType.Campfire || type == BuildingType.Furnace;

    // Trang trí (Xe goòng trong save cũ): giảm nguy cơ bạo loạn. Trần chung với Giếng nước.
    public const float DecorRiotReduction = 0.3f;
    public const float DecorRiotReductionMax = 2f;

    public struct MonthlyEffects
    {
        public int gold;
        public float reputation;
        public bool hasTaxOffice;
        public float diseaseReduction;
        public int warmPeople;   // Sưởi miễn phí (nghiên cứu Cách nhiệt), cộng cho người có nhà
        public int campfires;    // Lửa trại đang hoạt động
        public int fireplaces;   // Lò sưởi đang hoạt động
        public float riotReduction;
        public int wells;   // Số Giếng nước đang hoạt động -> sức cấp nước (WaterRules)
    }

    public static bool IsUnique(BuildingType type) => type == BuildingType.CityHall;

    public static bool IsDecoration(BuildingType type) => type == BuildingType.CoalCart;

    public static bool IsEffectActive(in BuildingData building) =>
        building.isAllocated
        && building.buildingState == BuildingState.Active
        && building.isOperational;

    public static MonthlyEffects Collect(BuildingData[] buildings, int count)
    {
        MonthlyEffects fx = default;
        if (buildings == null)
            return fx;

        bool hasCityHall = false;
        for (int i = 0; i < count; i++)
        {
            ref BuildingData b = ref buildings[i];
            if (!IsEffectActive(in b) || !RoadNetwork.IsLinked(buildings, count, in b))
                continue;   // Giếng chưa nối đường thì không cấp nước

            switch (b.buildingType)
            {
                case BuildingType.CityHall:
                    hasCityHall = true;
                    break;
                case BuildingType.WaterWell:
                    fx.diseaseReduction += WellDiseaseReduction;
                    fx.riotReduction += WellRiotReduction;
                    fx.wells++;
                    break;
                case BuildingType.Campfire:
                    fx.campfires++;
                    break;
                case BuildingType.Furnace:
                    fx.fireplaces++;
                    break;
                default:
                    if (IsDecoration(b.buildingType))
                        fx.riotReduction += DecorRiotReduction;
                    break;
            }
        }

        // GDD v0.3 mục 6.4: Tòa thị chính đóng vai Tax Office — mở thuế thu nhập (EconomySystem),
        // không còn tự sinh vàng / uy tín mỗi tháng
        fx.hasTaxOffice = hasCityHall;

        fx.diseaseReduction = Mathf.Min(fx.diseaseReduction, WellDiseaseReductionMax);
        fx.riotReduction = Mathf.Min(fx.riotReduction, DecorRiotReductionMax);
        return fx;
    }
}
