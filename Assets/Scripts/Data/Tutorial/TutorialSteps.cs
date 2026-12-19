/// <summary>Các bước của tutorial ván mới (thứ tự = thứ tự đi; TutorialDirector so sánh theo giá trị).</summary>
public enum TutorialStepID : byte
{
    Intro,
    Tents,        // 1. Xây 2 Lều
    GateRoad,     // 2. Đường từ Cổng tới Lều -> dân khởi đầu đi vào
    Arrival,      //    "Những người dân đầu tiên đã tới!"
    Campfire,     // 3
    Farm,         // 4
    LumberCamp,   // 5a
    Mine,         // 5b
    GateFamily,   // 6. Gia đình ở Cổng (bước con: nút Cổng, các phần popup, phán quyết)
    HouseFamily,  // 6i. Cho vào -> xây thêm Lều
    Hud,          // 7. Từng ô HUD
    Outro,        // 8. Mục tiêu ván
    Done
}

/// <summary>Chữ của tutorial (tiếng Việt, ≤ 2 câu, phím tắt in đậm).</summary>
public static class TutorialSteps
{
    public const int TotalSteps = 8;

    public static int Number(TutorialStepID step) => step switch
    {
        TutorialStepID.Intro => 0,
        TutorialStepID.Tents => 1,
        TutorialStepID.GateRoad or TutorialStepID.Arrival => 2,
        TutorialStepID.Campfire => 3,
        TutorialStepID.Farm => 4,
        TutorialStepID.LumberCamp or TutorialStepID.Mine => 5,
        TutorialStepID.GateFamily or TutorialStepID.HouseFamily => 6,
        TutorialStepID.Hud => 7,
        _ => 8
    };

    public static string Title(TutorialStepID step) =>
        step == TutorialStepID.Intro ? "Chào mừng Thành Chủ" : $"Hướng dẫn {Number(step)}/{TotalSteps}";

    public const string Intro =
        "Thành bang biên giới này đang chờ bàn tay của ngài. Hãy dựng chỗ ở, mở đường cho dân vào và chuẩn bị cho mùa đông.";

    public const string Arrival = "Những người dân đầu tiên đã tới! Họ đi theo Đường từ Cổng vào Lều.";

    public const string Outro =
        "Mục tiêu: sống qua mùa đông đầu tiên (tháng 10-12) với ít nhất 20 dân. Tích trữ than và lương thực.\n" +
        "<b>Space</b>: dừng, <b>Tab</b>: đổi tốc độ. Khi xây Tòa thị chính, mọi công trình phải có đường nối tới nó.";

    /// <summary>Lời dẫn khi phải mở nhóm xây dựng (phím số = thứ tự nhóm).</summary>
    public static string OpenCategory(string building, string category, int key) =>
        $"Bấm nhóm <b>{category}</b> (phím <b>{key}</b>) để tìm {building}.";

    public static string PickOption(string building) => $"Chọn <b>{building}</b>.";

    public static string Place(TutorialStepID step) => step switch
    {
        TutorialStepID.Tents => "Dân cần chỗ ở: đặt <b>2 Lều</b> lên chỗ trống (mỗi Lều 3 người). Chuột phải để thôi đặt.",
        TutorialStepID.GateRoad => "Giữ chuột trái và kéo <b>Đường</b> từ Cổng thành tới cả hai Lều.",
        TutorialStepID.Campfire => "Đặt <b>Lửa trại</b>: mùa đông nó đốt gỗ sưởi ấm cho người không có nhà.",
        TutorialStepID.Farm => "Đặt <b>Nông trại</b> để có lương thực. Sau đó bấm vào nó để chọn cây trồng.",
        TutorialStepID.LumberCamp => "Đặt <b>Trại gỗ</b>: gỗ dùng để xây và đốt Lửa trại.",
        TutorialStepID.Mine => "Đặt <b>Mỏ</b>: than sưởi ấm nhà dân mùa đông.",
        TutorialStepID.HouseFamily => "Gia đình mới chưa có chỗ ở vì 2 Lều đã đầy. Đặt thêm <b>1 Lều</b> cho họ.",
        _ => ""
    };

    public const string GateButton =
        "Một gia đình vừa tới Cổng. Bấm <b>Cổng thành</b> (phím <b>G</b>) để kiểm duyệt.";

    /// <summary>Các phần chỉ đọc đầu popup Cổng (bước con 1..N, có nút Tiếp).</summary>
    public static readonly string[] GateParts =
    {
        "Người đứng đầu gia đình đang chờ. \"Đang chờ\" là số gia đình ngoài tường - chờ lâu họ sẽ đói và bỏ đi.",
        "Tên hộ và <b>cấp hồ sơ</b>. Nghiên cứu Khám sơ bộ để thấy thêm ghi chú như sốt, ho, đi qua vùng có dịch.",
        "Thông tin gia đình: số người, tài sản, ghi chú sức khỏe. Phát ban đỏ là dấu hiệu Sốt Đỏ.",
    };

    public const string GateMembers =
        "Danh sách thành viên. Bấm <b>Xem</b> ở một người để xem tuổi, nghề và sức khỏe.";

    public const string GateMemberDetail =
        "Chi tiết từng người: tuổi, nghề và ghi chú sức khỏe. Bấm <b>Quay lại hồ sơ</b> để tiếp tục.";

    public const string GateEntryTax =
        "Thuế nhập thành: thu một phần tài sản của người mới vào. Thuế cao thì đầy kho nhưng mất Uy tín.";

    public const string GateVerdict =
        "Quyết định cho cả nhà: <b>Cho vào</b> (thêm dân, +Uy tín) hoặc <b>Từ chối</b> (-Uy tín). Cách ly cần Trạm cách ly - hiện chưa có.";

    public static string Hud(HUDStatType type) => type switch
    {
        HUDStatType.Population => "<b>Dân số</b> / sức chứa nhà. Dân số về 0 là thua.",
        HUDStatType.Infection => "<b>Dịch bệnh</b>: số người đang nhiễm Sốt Đỏ. Từ 3 người là dịch bùng phát.",
        HUDStatType.Reputation => "<b>Uy tín</b>: cao thì nhiều người di cư tới hơn. Cho vào tăng, từ chối giảm.",
        HUDStatType.Riot => "<b>Bạo loạn</b>: dân bất mãn. Tới 100% là thua.",
        HUDStatType.Happiness => "<b>Hạnh phúc</b>: dân vui làm việc tốt hơn; đói, lạnh, vô gia cư làm giảm.",
        HUDStatType.Food => "<b>Lương thực</b>: mỗi người ăn hằng tháng. Hết là đói.",
        HUDStatType.Wood => "<b>Gỗ</b>: để xây và đốt Lửa trại.",
        HUDStatType.Coal => "<b>Than</b>: sưởi nhà dân mùa đông. Thiếu than là chết cóng.",
        HUDStatType.Gold => "<b>Vàng</b>: trả lương, nghiên cứu, mua hàng. Bấm vào để mở Ngân khố.",
        HUDStatType.Herb => "<b>Thảo dược</b>: Phòng khám bào chế thành thuốc.",
        HUDStatType.Medicine => "<b>Thuốc</b>: chữa người bệnh ở Phòng khám.",
        HUDStatType.Iron => "<b>Sắt</b>: vật liệu cho Lò rèn.",
        _ => ""
    };

    public const string SkipHeadline = "Bỏ qua hướng dẫn?";
    public const string SkipMessage = "Ván chơi sẽ chạy bình thường ngay. Có thể bật lại hướng dẫn cho ván mới trong Cài đặt.";
}
