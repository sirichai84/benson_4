using System.Text;
using System.Text.RegularExpressions;

namespace Benson.Core.Audio;

/// <summary>
/// English names and terms that the Thai voice pack writes in Thai letters, put back as English. The pack has no English
/// letters at all, so "Chrome" arrives as "โครม".
///
/// Only names and technical terms are listed. Words that Thai has taken in and writes its own way (ไฟล์, เมนู, เมาส์,
/// โปรเจกต์) stay Thai, and so do the words for what to do, such as เปิด, ปิด or "โคลส": a wrong word there would do the
/// wrong thing. The user adds words in a text file, without a new build (see <see cref="UserFileHeader"/>).
/// </summary>
public sealed partial class ThaiWords
{
    /// <summary>A spelling shorter than this is too easily a part of a Thai word.</summary>
    private const int ShortestSpelling = 3;

    private static readonly string[] BuiltIn =
    [
        "Chrome = โครม, กูเกิลโครม, กูเกิ้ลโครม",
        "Google = กูเกิล, กูเกิ้ล",
        "YouTube = ยูทูบ, ยูทูป",
        "Visual Studio Code = วิชวลสตูดิโอโค้ด, วิชัวสตูดิโอโค้ด, วิชาสตูดิโอโค้ด",
        "Excel = เอ็กเซล, เอกเซล, เอ็กซ์เซล, เอ็กเซลล์",
        "PowerPoint = พาวเวอร์พอยต์, พาวเวอร์พอยท์, พาวเวอร์พ้อยท์, พาเวอร์พอยต์",
        "Word = ไมโครซอฟท์เวิร์ด",
        "Outlook = เอาท์ลุค, เอาต์ลุก, เอาท์ลุก",
        "Notepad = โน้ตแพด, โน๊ตแพด, โนแพด",
        "calculator = แคลคูเลเตอร์",
        "GitHub = กิตฮับ, กิทฮับ, กิตฮั้บ",
        "Windows = วินโดวส์, วินโดว์ส",
        "Teams = ไมโครซอฟท์ทีมส์",
        "Facebook = เฟซบุ๊ก, เฟสบุ๊ค, เฟสบุ๊ก",
        "ChatGPT = แชตจีพีที, แชทจีพีที",
        "MCP = เอ็มซีพี",
        "database = ดาต้าเบส, เดต้าเบส, ดาตาเบส",
        "browser = บราวเซอร์, เบราว์เซอร์, เบราเซอร์, บราเซอร์",
        "machine learning = แมชชีนเลิร์นนิ่ง, แมชีนเลิร์นนิ่ง, แมนชีนเลิร์นนิ่ง",
        "PDF = พีดีเอฟ",
        "JPG = เจพีจี",
        "PNG = พีเอ็นจี",
        "MP3 = เอ็มพีสาม, เอ็มพีทรี, เอ็มพี3",
        "MP4 = เอ็มพีสี่, เอ็มพีโฟร์, เอ็มพี4",
    ];

    /// <summary>What a new word file starts with.</summary>
    public const string UserFileHeader =
        "# คำศัพท์ภาษาอังกฤษที่ Benson ควรเขียนเป็นอังกฤษ (โหมดภาษาไทย)\r\n" +
        "# หนึ่งบรรทัดต่อหนึ่งคำ:  คำอังกฤษ = คำที่ Benson เขียนเป็นตัวไทย, อีกแบบ\r\n" +
        "# ดูว่า Benson เขียนว่าอะไรได้จากบรรทัด STT ใน log แล้วคัดลอกมาใส่ทางขวา\r\n" +
        "# ใส่เฉพาะชื่อและศัพท์ อย่าใส่คำสั่ง เช่น close หรือ delete เพราะถ้าฟังผิดอาจสั่งผิดงาน\r\n" +
        "# คำไทยต้องยาวอย่างน้อย 3 ตัวอักษร บันทึกไฟล์แล้วใช้ได้ในคำสั่งถัดไป ไม่ต้องเปิดโปรแกรมใหม่\r\n" +
        "#\r\n" +
        "# ตัวอย่าง (ลบ # ข้างหน้าเพื่อใช้):\r\n" +
        "# Skill = สกิล\r\n" +
        "# Power BI = พาวเวอร์บีไอ\r\n";

    private readonly Dictionary<string, string> _words = new(StringComparer.Ordinal);
    private int _longest;

    /// <summary>The built-in words with the user's lines over them. A line of the user's wins for the same spelling.</summary>
    public ThaiWords(IEnumerable<string>? userLines = null)
    {
        foreach (var line in BuiltIn.Concat(userLines ?? []))
        {
            var text = line.Trim();
            int equals = text.IndexOf('=');
            if (text.StartsWith('#') || equals <= 0) continue;
            var english = text[..equals].Trim();
            if (english.Length == 0) continue;
            foreach (var spelling in text[(equals + 1)..].Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                var said = ThaiSpeech.Normalize(spelling);
                if (said.Length < ShortestSpelling || !ThaiSpeech.HasThai(said)) continue;
                _words[said] = english;
                _longest = Math.Max(_longest, said.Length);
            }
        }
    }

    public int Count => _words.Count;

    /// <summary>The words of a transcript with the listed Thai spellings in English, the longest spelling first.</summary>
    public string Apply(string? heard)
    {
        var text = ThaiSpeech.Normalize(heard);
        if (!ThaiSpeech.HasThai(text)) return text;
        var said = new StringBuilder(text.Length);
        bool afterEnglish = false;
        for (int at = 0; at < text.Length;)
        {
            int taken = 0;
            string? english = null;
            for (int length = Math.Min(_longest, text.Length - at); length >= ShortestSpelling; length--)
                if (_words.TryGetValue(text.Substring(at, length), out english) && EndsASyllable(text, at + length))
                {
                    taken = length;
                    break;
                }
            if (taken == 0)
            {
                if (afterEnglish && !char.IsWhiteSpace(text[at]) && !char.IsPunctuation(text[at])) said.Append(' ');
                afterEnglish = false;
                said.Append(text[at++]);
                continue;
            }
            if (said.Length > 0 && !char.IsWhiteSpace(said[^1])) said.Append(' ');
            said.Append(english);
            afterEnglish = true;
            at += taken;
        }
        return Extensions().Replace(said.ToString(), m => "." + Extension(m.Groups["ext"].Value));
    }

    /// <summary>A match that a vowel or tone mark goes on from is only the front of another word.</summary>
    private static bool EndsASyllable(string text, int end) =>
        end >= text.Length || text[end] is not ('\u0E30' or '\u0E31' or '\u0E32' or '\u0E33' or >= '\u0E34' and <= '\u0E3A' or >= '\u0E47' and <= '\u0E4E');

    /// <summary>"จุดพีดีเอฟ", "ดอต PDF" and "dot pdf" are an ending of a file name or an address. Without the dot word nothing is changed.</summary>
    [GeneratedRegex(@"\s*(?<![A-Za-z])(จุด|ดอตท์|ดอต|ดอท|ดอด|dot(?![A-Za-z]))\s*(?<ext>(PDF|JPG|PNG|MP3|MP4|DOCX|XLSX|pdf|docx|xlsx|jpg|png|wav|mp3|mp4|md|com)(?![A-Za-z0-9])|ดอกเอ็กซ์|ด็อกเอ็กซ์|เอ็กซ์แอลเอสเอ็กซ์|เอ็มดี|เวฟ|คอม(?!พ|เม|มิ))", RegexOptions.CultureInvariant)]
    private static partial Regex Extensions();

    private static string Extension(string said) => said switch
    {
        "ดอกเอ็กซ์" or "ด็อกเอ็กซ์" => "docx",
        "เอ็กซ์แอลเอสเอ็กซ์" => "xlsx",
        "เอ็มดี" => "md",
        "เวฟ" => "wav",
        "คอม" => "com",
        _ => said.ToLowerInvariant(),
    };

    private static readonly object FileLock = new();
    private static ThaiWords? _loaded;
    private static (string Path, DateTime Written, long Length) _from;

    /// <summary>The words with the user's file as it is now. The file is read again only after it has changed.</summary>
    public static ThaiWords From(string path)
    {
        lock (FileLock)
        {
            try
            {
                var file = new FileInfo(path);
                var now = file.Exists ? (path, file.LastWriteTimeUtc, file.Length) : (path, default(DateTime), 0L);
                if (_loaded is not null && _from == now) return _loaded;
                // A file far larger than any word list is not one.
                _loaded = new ThaiWords(file.Exists && file.Length <= 2_000_000 ? File.ReadAllLines(path) : null);
                _from = now;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Open in an editor that keeps it to itself: go on with what was read last.
                _loaded ??= new ThaiWords();
            }
            return _loaded;
        }
    }
}
