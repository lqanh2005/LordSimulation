using UnityEngine;

/// <summary>
/// Gửi thư vào MailBox theo diễn biến của ván (tạo trong PlacementManager.Start):
///  - Đầu ván: thư chào của Hội đồng thành (mục tiêu ván).
///  - Đợt di cư / tị nạn tới Cổng: thư "Những vị khách mới" của Đội gác cổng (ImmigrationManager.EnqueueWaves gọi PostWave).
///  - Đầu mỗi mùa: báo cáo kho của Quản lý kho.
///  - Tháng 9: Hội đồng nhắc chuẩn bị mùa đông.
/// Nạp bản lưu thì hộp thư làm lại từ đầu (thư chưa lưu vào bản lưu).
/// </summary>
public class MailPoster : MonoBehaviour
{
    public static MailPoster Instance { get; private set; }

    public static void EnsureInstance()
    {
        if (Instance != null)
            return;
        new GameObject("MailPoster").AddComponent<MailPoster>();
    }

    private void Awake()
    {
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void OnEnable()
    {
        GameEvents.Listen(EventID.MonthChanged, OnMonthChanged);
        GameEvents.Listen(EventID.LoadCompleted, OnLoadCompleted);
    }

    private void OnDisable()
    {
        GameEvents.Unlisten(EventID.MonthChanged, OnMonthChanged);
        GameEvents.Unlisten(EventID.LoadCompleted, OnLoadCompleted);
    }

    private void Start()
    {
        if (MailBox.Letters.Count == 0)
            PostWelcome();
    }

    private static GlobalSystemManager Global =>
        GamePlayController.Instance != null && GamePlayController.Instance.playerContain != null
            ? GamePlayController.Instance.playerContain.globalSystemManager
            : null;

    private static void Today(out int year, out int month)
    {
        GlobalSystemManager g = Global;
        year = g != null ? g.GetGlobalDataRef().currentYear : 1;
        month = g != null ? g.GetGlobalDataRef().currentMonth : 1;
    }

    private void OnLoadCompleted(object param)
    {
        MailBox.Clear();
        PostWelcome();
    }

    private static void PostWelcome()
    {
        Today(out int year, out int month);
        MailBox.Post("Chào Thành Chủ", "Hội đồng thành", "Tòa thị chính",
            "Thưa ngài Thành Chủ,\n" +
            "Thành bang biên giới giờ đặt trong tay ngài.\n" +
            "Hãy giữ thành sống sót qua mùa đông đầu tiên với ít nhất 20 dân.\n" +
            "Dân tị nạn sẽ tới Cổng theo từng đợt - mỗi quyết định đều có cái giá của nó.\n" +
            "Chúng tôi tin ở ngài.",
            year, month);
    }

    /// <summary>Đợt người mới tới Cổng (ImmigrationManager.EnqueueWaves).</summary>
    public static void PostWave(int people, bool refugee)
    {
        Today(out int year, out int month);
        MailBox.Post(refugee ? "Đoàn tị nạn ngoài tường" : "Những vị khách mới", "Đội gác cổng", "Cổng thành",
            "Thưa người đứng đầu thành phố,\n" +
            (refugee
                ? $"Sau cơn bão, {people} người tị nạn đang dồn về trước Cổng.\nHọ đói, lạnh và có thể mang bệnh.\n"
                : $"Một nhóm {people} người sống sót vừa tìm đến khu định cư.\n") +
            "Họ mong có một nơi trú ẩn và sẵn sàng góp sức xây dựng thành phố.\n" +
            "Mong ngài sớm ra Cổng xem xét hồ sơ từng gia đình.",
            year, month);
    }

    private void OnMonthChanged(object param)
    {
        if (!(param is MonthChangedPayload p) || !p.isSimulationTick)
            return;

        GlobalSystemManager g = Global;
        if (g == null)
            return;
        ref GlobalSystemData d = ref g.GetGlobalDataRef();

        // Đầu mùa (tháng 1, 4, 7, 10): báo cáo kho
        if ((p.month - 1) % 3 == 0)
        {
            MailBox.Post($"Báo cáo kho đầu mùa {SeasonName(p.month)}", "Quản lý kho", "Kho thành",
                "Thưa ngài, kho hiện còn:\n" +
                $"• Lương thực: {d.stockFood}\n" +
                $"• Than: {d.stockCoal}\n" +
                $"• Gỗ: {d.stockWood}\n" +
                $"• Thuốc men: {d.stockMedicine}\n" +
                $"• Thảo dược: {d.stockHerb}\n" +
                $"• Vàng: {d.treasuryGold}\n" +
                $"Dân số hiện tại: {d.totalPopulation} người.",
                p.year, p.month);
        }

        // Tháng 9: còn một tháng tới mùa đông
        if (p.month == 9)
        {
            MailBox.Post("Mùa đông sắp tới", "Hội đồng thành", "Tòa thị chính",
                "Thưa ngài Thành Chủ,\n" +
                "Chỉ còn một tháng nữa là vào đông.\n" +
                "Than sưởi, chỗ ở kín gió và lương thực dự trữ sẽ quyết định bao nhiêu người còn sống tới mùa xuân.\n" +
                "Xin ngài chuẩn bị sớm.",
                p.year, p.month);
        }
    }

    private static string SeasonName(int month) => (month - 1) switch
    {
        >= 0 and <= 2 => "Xuân",
        >= 3 and <= 5 => "Hạ",
        >= 6 and <= 8 => "Thu",
        _ => "Đông"
    };
}
