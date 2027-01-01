using System.Text.RegularExpressions;

namespace Benson.Core.Audio;

/// <summary>
/// The everyday commands in Thai, or Thai with English in it, put as the English words that Benson carries out at once.
/// Only the wording changes: what follows, and every check before it, is the same as for the English command. Anything
/// that is not wholly one of these is left as it is, for the model. Pure, so it can be tested.
/// </summary>
public static partial class ThaiCommands
{
    /// <summary>Spaces and polite words are not looked at (see <see cref="ThaiSpeech.Tight"/>).</summary>
    private static readonly Dictionary<string, string> Whole = Table(
        ["copy", "คัดลอก", "ก๊อปปี้", "ก็อปปี้", "ก๊อป", "ก็อป", "copy"],
        ["paste", "วาง", "แปะ", "เพสต์", "paste"],
        ["undo", "เลิกทำ", "อันดู", "undo"],
        ["redo", "ทำซ้ำ", "รีดู", "redo"],
        ["select all", "เลือกทั้งหมด"],
        ["save", "บันทึก", "บันทึกไฟล์", "เซฟ", "เซฟไฟล์", "save"],
        ["new tab", "แท็บใหม่", "เปิดแท็บใหม่", "tabใหม่", "เปิดtabใหม่"],
        ["new window", "หน้าต่างใหม่", "เปิดหน้าต่างใหม่"],
        ["close tab", "ปิดแท็บ", "ปิดแท็บนี้", "ปิดtab", "ปิดtabนี้"],
        ["next tab", "แท็บถัดไป", "tabถัดไป"],
        ["previous tab", "แท็บก่อนหน้า", "tabก่อนหน้า"],
        ["go back", "ย้อนกลับ", "กลับหน้าก่อน", "ถอยกลับ"],
        ["go forward", "ไปข้างหน้า", "หน้าถัดไป"],
        ["refresh", "รีเฟรช", "โหลดใหม่", "รีโหลด", "refresh"],
        ["zoom in", "ซูมเข้า"],
        ["zoom out", "ซูมออก"],
        ["press enter", "กดเอ็นเทอร์", "กดenter"],
        ["press escape", "กดเอสเคป", "กดesc", "กดescape"],
        ["minimize", "ย่อหน้าต่าง", "ย่อหน้าต่างนี้", "มินิไมซ์", "มินิไมซ์หน้าต่าง", "minimizeหน้าต่าง", "minimizeหน้าต่างนี้"],
        ["maximize window", "ขยายหน้าต่าง", "ขยายเต็มจอ"],
        ["screenshot", "ถ่ายภาพหน้าจอ", "ถ่ายรูปหน้าจอ", "แคปหน้าจอ", "แคปจอ"],
        ["volume up", "เพิ่มเสียง", "เสียงดังขึ้น", "ดังขึ้น"],
        ["volume down", "ลดเสียง", "เสียงเบาลง", "เบาลง"],
        ["mute", "ปิดเสียง"],
        ["play pause", "เล่นเพลง", "พักเพลง", "หยุดเพลงชั่วคราว", "เล่นต่อ"],
        ["scroll down", "เลื่อนลง", "เลื่อนลงอีก", "เลื่อนหน้าลง", "เลื่อนจอลง"],
        ["scroll up", "เลื่อนขึ้น", "เลื่อนขึ้นอีก", "เลื่อนหน้าขึ้น", "เลื่อนจอขึ้น"],
        ["scroll down a little", "เลื่อนลงนิดหนึ่ง", "เลื่อนลงนิดนึง", "เลื่อนลงนิดหน่อย", "เลื่อนลงนิด"],
        ["scroll up a little", "เลื่อนขึ้นนิดหนึ่ง", "เลื่อนขึ้นนิดนึง", "เลื่อนขึ้นนิดหน่อย", "เลื่อนขึ้นนิด"],
        ["scroll all the way down", "เลื่อนลงล่างสุด", "เลื่อนไปล่างสุด", "ลงล่างสุด"],
        ["scroll all the way up", "เลื่อนขึ้นบนสุด", "เลื่อนไปบนสุด", "ขึ้นบนสุด"]);

    /// <summary>Thai names of common apps, as Windows calls them in English.</summary>
    private static readonly Dictionary<string, string> Apps = Table(
        ["calculator", "เครื่องคิดเลข"],
        ["notepad", "โน้ตแพด", "โน๊ตแพด"],
        ["paint", "เพนต์", "โปรแกรมวาดรูป"],
        ["word", "เวิร์ด"],
        ["excel", "เอ็กเซล", "เอกเซล"],
        ["powerpoint", "พาวเวอร์พอยต์", "พาวเวอร์พอยท์"],
        ["outlook", "เอาท์ลุค", "เอาต์ลุก"],
        ["chrome", "โครม", "กูเกิลโครม"],
        ["edge", "เอดจ์", "เอ็ดจ์"],
        ["file explorer", "ไฟล์เอ็กซ์พลอเรอร์", "ตัวจัดการไฟล์"],
        ["settings", "ตั้งค่า", "การตั้งค่า"],
        ["camera", "กล้อง", "กล้องถ่ายรูป"],
        ["calendar", "ปฏิทิน"]);

    /// <summary>The command in English, or null when it is not one of the commands above.</summary>
    public static string? AsEnglish(string? heard)
    {
        var text = ThaiSpeech.Normalize(heard).Trim(' ', '\t', '\r', '\n', '.', '!', '?', ',');
        // Words that ask, at the start, and words that soften, at the end.
        for (string before = string.Empty; before != text;)
        {
            before = text;
            text = Soft().Replace(Asking().Replace(text, string.Empty), string.Empty).Trim();
        }
        if (text.Length == 0) return null;
        // Plain English is Benson's own already.
        if (!ThaiSpeech.HasThai(heard)) return null;
        if (Whole.TryGetValue(ThaiSpeech.Tight(text), out var command)) return command;

        var open = OpenApp().Match(text);
        if (!open.Success) return null;
        var app = open.Groups["app"].Value.Trim();
        if (Apps.TryGetValue(ThaiSpeech.Tight(app), out var known)) return $"open {known}";
        // An English name is passed on as it was said: Benson looks it up among the apps and sites it knows.
        return EnglishName().IsMatch(app) && app.Split(' ', StringSplitOptions.RemoveEmptyEntries) is { Length: <= 4 } words &&
               !words.Any(w => w.Equals("and", StringComparison.OrdinalIgnoreCase) || w.Equals("then", StringComparison.OrdinalIgnoreCase))
            ? $"open {app}" : null;
    }

    /// <summary>In each row: what Benson is told, then the ways to say it.</summary>
    private static Dictionary<string, string> Table(params string[][] rows)
    {
        var table = new Dictionary<string, string>(StringComparer.Ordinal);
        // Without their polite words two ways of a row can be the same one.
        foreach (var row in rows)
            foreach (var said in row.Skip(1))
                table[ThaiSpeech.Tight(said)] = row[0];
        return table;
    }

    [GeneratedRegex("^(benson|เบนสัน|เฮ้|ช่วย|กรุณา|โปรด|รบกวน|ลอง|ขอ)[\\s,]*", RegexOptions.IgnoreCase)]
    private static partial Regex Asking();

    [GeneratedRegex("\\s*(ให้หน่อย|ให้ที|ให้ด้วย|หน่อย|ด้วย|ครับ|คับ|ค่ะ|คะ|นะ|ที|เลย|ขึ้นมา)$")]
    private static partial Regex Soft();

    [GeneratedRegex("^(เปิด|รัน)\\s*(โปรแกรม|แอปพลิเคชัน|แอปพลิเคชั่น|แอป|แอพ)?\\s*(?<app>.+)$")]
    private static partial Regex OpenApp();

    [GeneratedRegex("^[A-Za-z0-9][A-Za-z0-9 .+#-]*$")]
    private static partial Regex EnglishName();
}
