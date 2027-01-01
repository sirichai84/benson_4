using System.Text;
using System.Text.RegularExpressions;

namespace Benson.Core.Audio;

/// <summary>
/// Thai, as the Thai voice pack writes it and as a user says stop, yes and no. Thai puts no spaces between words, and its
/// vowel and tone marks are not letters to .NET, so the word-by-word rules that serve other languages split Thai words apart.
/// Everything here looks at the whole utterance. Pure, so it can be tested.
/// </summary>
public static partial class ThaiSpeech
{
    /// <summary>What the model is told about a command of a user who speaks Thai.</summary>
    public const string NoteForModel =
        "The user speaks Thai with English words mixed in, and spoken commands are written down by an on-device recognizer. " +
        "English app names and technical terms in them may be spelled wrongly or written in Thai letters: read those by their " +
        "sound, with what is on screen. When the words could mean two different actions, ask.";

    public static bool HasThai(string? text) => text?.Any(c => c is >= '\u0E01' and <= '\u0E5B') == true;

    /// <summary>
    /// What the recognizer wrote, spelled the way apps and keyboards spell it: "ำ" as one character (the model writes it as two)
    /// and Thai digits as 0-9.
    /// </summary>
    public static string Normalize(string? text)
    {
        var s = SplitAm().Replace(text ?? string.Empty, "$1\u0E33");
        if (!s.Any(c => c is >= '\u0E50' and <= '\u0E59')) return s;
        return string.Create(s.Length, s, static (into, from) =>
        {
            for (int i = 0; i < from.Length; i++)
                into[i] = from[i] is >= '\u0E50' and <= '\u0E59' ? (char)('0' + (from[i] - '\u0E50')) : from[i];
        });
    }

    [GeneratedRegex("\u0E4D([\u0E48-\u0E4B]?)\u0E32")]
    private static partial Regex SplitAm();

    /// <summary>Words that only make a sentence polite, at its end.</summary>
    private static readonly string[] Polite =
        ["นะครับ", "นะคะ", "ครับผม", "ครับ", "ค่ะ", "คะ", "คับ", "จ้า", "จ้ะ", "ฮะ", "นะ", "หน่อย", "ด้วย"];

    /// <summary>Sounds and Benson's name, at the start.</summary>
    private static readonly string[] Leading = ["เอ่อ", "อืม", "เฮ้", "เบนสัน", "benson", "hey"];

    /// <summary>The utterance with no spaces or punctuation and without what is said around it.</summary>
    public static string Tight(string? text)
    {
        var sb = new StringBuilder();
        foreach (char c in Normalize(text).ToLowerInvariant())
            if (!char.IsWhiteSpace(c) && !char.IsPunctuation(c)) sb.Append(c);
        var s = sb.ToString();
        for (bool cut = true; cut;)
        {
            cut = false;
            foreach (var word in Polite)
                if (s.Length > word.Length && s.EndsWith(word, StringComparison.Ordinal)) { s = s[..^word.Length]; cut = true; break; }
            foreach (var word in Leading)
                if (s.Length > word.Length && s.StartsWith(word, StringComparison.Ordinal)) { s = s[word.Length..]; cut = true; break; }
        }
        return s;
    }

    private static readonly HashSet<string> Stops = new(StringComparer.Ordinal)
    {
        "หยุด", "หยุดก่อน", "หยุดเลย", "หยุดที", "หยุดทำ", "หยุดทำงาน", "หยุดได้แล้ว", "ยกเลิก", "ยกเลิกเลย",
        "พอแล้ว", "ไม่เอาแล้ว", "ช่างมัน", "สต็อป", "สตอป"
    };

    /// <summary>The whole utterance asks to stop. "กดปุ่มหยุด" (press the stop button) does not.</summary>
    public static bool IsStop(string? text) => Stops.Contains(Tight(text));

    /// <summary>A yes that nobody starts another sentence with.</summary>
    private static readonly HashSet<string> ClearYes = new(StringComparer.Ordinal)
    {
        "ยืนยัน", "ยืนยันเลย", "อนุญาต", "อนุมัติ", "ส่งเลย", "ส่งได้เลย", "ทำเลย", "ทำได้เลย", "ดำเนินการ", "ดำเนินการเลย"
    };

    /// <summary>A plain yes. Like "yes", it counts only when nothing follows it. "โอเค" is left out, as "okay" is in English.</summary>
    private static readonly HashSet<string> PlainYes = new(StringComparer.Ordinal) { "ใช่", "ใช่แล้ว", "ตกลง" };

    private static readonly HashSet<string> Noes = new(StringComparer.Ordinal)
    {
        "ไม่", "ไม่ใช่", "ไม่เอา", "ไม่ต้อง", "ไม่ได้", "ไม่ตกลง", "ไม่อนุญาต", "ไม่อนุมัติ", "ไม่ยืนยัน", "ไม่ส่ง", "ไม่ต้องส่ง",
        "อย่า", "อย่าส่ง", "อย่าเพิ่ง", "อย่าเพิ่งส่ง", "ปฏิเสธ"
    };

    private static readonly string[] Negations = ["ไม่", "อย่า", "ยกเลิก", "หยุด", "ห้าม", "ปฏิเสธ"];

    public static bool IsClearYes(string? text) => ClearYes.Contains(Tight(text));

    public static bool IsYes(string? text) => Tight(text) is var s && (ClearYes.Contains(s) || PlainYes.Contains(s));

    /// <summary>A no and nothing else.</summary>
    public static bool IsPlainNo(string? text) => Tight(text) is var s && (Noes.Contains(s) || Stops.Contains(s));

    /// <summary>A "not" anywhere in it. Asking again is better than doing something unwanted.</summary>
    public static bool SaysNot(string? text) => Tight(text) is var s && Negations.Any(n => s.Contains(n, StringComparison.Ordinal));
}
