using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Một lá thư trong Hộp thư (Mockup_Mail / Mockup_Letter).</summary>
public sealed class Letter
{
    public int id;
    public string title;      // "Những vị khách mới"
    public string sender;     // "Đội gác cổng"
    public string place;      // "Khu định cư"
    public string body;
    public int year;
    public int month;
    public bool read;

    public string DateLabel => year > 0 ? $"Tháng {month}, Năm {year}" : string.Empty;
}

/// <summary>
/// Hộp thư của Thành Chủ: thư do các bên trong thành gửi lên theo sự kiện (MailPoster). Mới nhất ở đầu danh sách.
/// Chỉ giữ trong ván đang chơi (chưa lưu vào bản lưu), tối đa MaxLetters lá.
/// </summary>
public static class MailBox
{
    public const int MaxLetters = 40;

    private static readonly List<Letter> _letters = new List<Letter>();
    private static int _nextId = 1;

    /// <summary>Hộp thư thay đổi (thư mới / đã đọc / xoá hết).</summary>
    public static event Action Changed;

    public static IReadOnlyList<Letter> Letters => _letters;

    public static int UnreadCount
    {
        get
        {
            int n = 0;
            foreach (Letter l in _letters)
                if (!l.read) n++;
            return n;
        }
    }

    // Project tắt Domain Reload: xoá thư của lần Play trước
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _letters.Clear();
        _nextId = 1;
        Changed = null;
    }

    public static Letter Post(string title, string sender, string place, string body, int year, int month)
    {
        var letter = new Letter
        {
            id = _nextId++,
            title = title,
            sender = sender,
            place = place,
            body = body,
            year = year,
            month = month,
        };
        _letters.Insert(0, letter);
        if (_letters.Count > MaxLetters)
            _letters.RemoveAt(_letters.Count - 1);
        Changed?.Invoke();
        return letter;
    }

    public static void MarkRead(Letter letter)
    {
        if (letter == null || letter.read)
            return;
        letter.read = true;
        Changed?.Invoke();
    }

    public static void Clear()
    {
        _letters.Clear();
        Changed?.Invoke();
    }
}
