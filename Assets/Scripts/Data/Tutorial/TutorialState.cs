using UnityEngine;

/// <summary>
/// Cờ toàn cục của tutorial ván mới - các hệ thống sẵn có đọc để đổi hành vi trong lúc hướng dẫn
/// (Docs/superpowers/specs/2026-12-18-tutorial-design.md mục 4.3). Không lưu vào bản lưu.
/// </summary>
public static class TutorialState
{
    /// <summary>Đang chạy tutorial: chặn lưu, chặn đổi tốc độ.</summary>
    public static bool Active;
    /// <summary>Tháng đứng yên (không cộng timeTickProgress), dân vẫn đi bộ.</summary>
    public static bool FreezeMonth;
    /// <summary>Xây miễn phí và xong ngay.</summary>
    public static bool FreeBuild;
    /// <summary>Ép ván mới kế tiếp chạy tutorial dù đã xong / mở thẳng scene (dùng cho test).</summary>
    public static bool ForceNextRun;

    public static void Clear()
    {
        Active = false;
        FreezeMonth = false;
        FreeBuild = false;
        ForceNextRun = false;
    }

    // Project tắt Domain Reload: không giữ cờ của lần Play trước
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => Clear();
}
