using Benson.Core.Audio;

namespace Benson.Core.Security;

/// <summary>
/// Thai buttons and menu items that send, delete, pay or otherwise cannot be taken back. Without these, "ส่ง" (send) or
/// "ชำระเงิน" (pay) would be pressed without a question. Thai has no spaces between words, so they match anywhere in a
/// label; a wrong match only costs a question. They apply whatever language the user speaks.
/// </summary>
internal static class ThaiLabels
{
    private static readonly string[] Unambiguous =
    [
        "ลบบัญชี", "ปิดบัญชี", "ลบถาวร", "ลบอย่างถาวร", "ล้างถังขยะ", "ชำระเงิน", "จ่ายเงิน", "โอนเงิน", "สั่งซื้อ",
        "ยืนยันการชำระ", "ฟอร์แมต", "รีเซ็ตเป็นค่าโรงงาน", "ปิดเครื่อง", "อนุญาตเสมอ"
    ];

    private static readonly string[] Risky =
    [
        "ส่ง", "ตอบกลับทั้งหมด", "ลบ", "ทิ้ง", "ไม่บันทึก", "ชำระ", "จ่าย", "ซื้อ", "เช็คเอาท์", "เช็กเอาต์", "สมัคร", "โอน",
        "ถอน", "บริจาค", "โพสต์", "เผยแพร่", "แชร์", "เชิญ", "ยืนยัน", "อนุมัติ", "ยอมรับ", "ยินยอม", "อนุญาต", "ให้สิทธิ์",
        "ติดตั้ง", "รีเซ็ต", "รีสตาร์ท", "เริ่มระบบใหม่", "ออกจากระบบ", "ลงชื่อออก", "เขียนทับ", "ล้างทั้งหมด"
    ];

    private static string Tight(string label) => ThaiSpeech.Normalize(label).Replace(" ", string.Empty).Replace("\u00A0", string.Empty);

    private static bool Holds(string label, string[] words) =>
        ThaiSpeech.HasThai(label) && Tight(label) is var s && words.Any(w => s.Contains(w, StringComparison.Ordinal));

    public static bool IsUnambiguous(string label) => Holds(label, Unambiguous);

    public static bool IsRisky(string label) => Holds(label, Risky);

    public static bool NamesSend(string label) => Holds(label, ["ส่ง"]);

    /// <summary>"ส่ง", "ส่งข้อความ": the button that sends what was typed.</summary>
    public static bool IsPlainSend(string label) =>
        ThaiSpeech.HasThai(label) && Tight(label) is "ส่ง" or "ส่งเลย" or "ส่งข้อความ" or "ส่งอีเมล" or "ส่งความคิดเห็น";

    public static bool IsPost(string label) => ThaiSpeech.HasThai(label) && Tight(label) is "โพสต์" or "เผยแพร่" or "ทวีต";

    public static bool IsReply(string label) => ThaiSpeech.HasThai(label) && Tight(label) is "ตอบกลับ" or "ตอบกลับทั้งหมด" or "แสดงความคิดเห็น";
}
