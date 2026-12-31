using Benson.Core.Audio;
using Benson.Core.Models;
using Benson.Core.Security;
using NUnit.Framework;

namespace Benson.Tests;

/// <summary>Speaking Thai: what the Thai voice pack writes, what stops, what says yes, and which Thai buttons ask first.</summary>
[TestFixture]
public sealed class ThaiSpeechTests
{
    private static VoiceLexicon.Resolved Lexicon => new(VoiceLexicon.BuiltIn);

    [Test]
    public void WhatTheModelWritesIsSpelledAsAppsSpellIt()
    {
        // The model writes "ำ" as two characters, and the tone mark stands between consonant and the two.
        Assert.That(ThaiSpeech.Normalize("ส\u0E4D\u0E32หรับ"), Is.EqualTo("ส\u0E33หรับ"));
        Assert.That(ThaiSpeech.Normalize("น\u0E4D\u0E49\u0E32"), Is.EqualTo("น\u0E49\u0E33"));
        Assert.That(ThaiSpeech.Normalize("ประเทศที่ ๑๐"), Is.EqualTo("ประเทศที่ 10"));
        Assert.That(ThaiSpeech.HasThai("open Notepad"), Is.False);
    }

    [TestCase("หยุด")]
    [TestCase("หยุดครับ")]
    [TestCase("หยุด ก่อน นะคะ")]
    [TestCase("ยกเลิก")]
    [TestCase("เบนสัน หยุด")]
    public void ThaiStopWordsStop(string said)
    {
        Assert.That(VoiceTurnPolicy.IsExplicitStopIntent(said, "benson", Lexicon), Is.True);
        Assert.That(VoiceCommandParsers.IsExplicitStopIntent(said), Is.True);
    }

    [TestCase("กดปุ่มหยุด")]
    [TestCase("อย่าหยุด")]
    [TestCase("หยุดเพลงให้หน่อย")]
    [TestCase("ยกเลิกการสมัครสมาชิก")]
    public void ACommandWithAStopWordInItIsNotAStop(string said) =>
        Assert.That(VoiceTurnPolicy.IsExplicitStopIntent(said, "benson", Lexicon), Is.False);

    [TestCase("ยืนยัน")]
    [TestCase("อนุญาตครับ")]
    [TestCase("ส่งเลยค่ะ")]
    public void AClearThaiYes(string said)
    {
        Assert.That(VoiceTurnPolicy.ConfirmationAnswer(said, Lexicon), Is.True);
        Assert.That(VoiceTurnPolicy.IsClearGoAhead(said, "benson", Lexicon), Is.True);
        Assert.That(MessageAnswer.IsGoAhead(said, "benson", Lexicon), Is.True);
    }

    [TestCase("ใช่")]
    [TestCase("ใช่ครับ")]
    [TestCase("ตกลง")]
    public void APlainThaiYesWaitsForWhatMayFollow(string said)
    {
        Assert.That(VoiceTurnPolicy.ConfirmationAnswer(said, Lexicon), Is.Null);
        Assert.That(VoiceTurnPolicy.IsPlainYes(said, "benson", Lexicon), Is.True);
        Assert.That(MessageAnswer.IsGoAhead(said, "benson", Lexicon), Is.False);
    }

    [TestCase("ไม่")]
    [TestCase("ไม่ใช่ครับ")]
    [TestCase("อย่าเพิ่งส่ง")]
    [TestCase("ยกเลิกค่ะ")]
    public void AThaiNo(string said)
    {
        Assert.That(VoiceTurnPolicy.ConfirmationAnswer(said, Lexicon), Is.False);
        Assert.That(VoiceTurnPolicy.IsPlainNo(said, "benson", Lexicon), Is.True);
        Assert.That(MessageAnswer.Read(said, "benson", Lexicon).Kind, Is.EqualTo(MessageAnswerKind.No));
    }

    /// <summary>A sentence with a yes in it is never a yes: the model reads it.</summary>
    [TestCase("ส่งเลยแต่แก้ชื่อก่อน")]
    [TestCase("ใช่หรือเปล่า")]
    [TestCase("ยืนยันว่าอะไร")]
    [TestCase("โอเค")]
    public void ASentenceIsNotAYes(string said)
    {
        Assert.That(VoiceTurnPolicy.ConfirmationAnswer(said, Lexicon), Is.Not.True);
        Assert.That(VoiceTurnPolicy.IsPlainYes(said, "benson", Lexicon), Is.False);
        var answer = MessageAnswer.Read(said, "benson", Lexicon);
        Assert.That(answer.Kind, Is.EqualTo(MessageAnswerKind.Words));
        Assert.That(answer.MayMeanYes, Is.False);
    }

    [Test]
    public void WhilePlayingAThaiYesNeedsBensonsName()
    {
        Assert.That(MessageAnswer.Read("ยืนยัน", "benson", Lexicon, isHeldForMedia: true).Kind, Is.EqualTo(MessageAnswerKind.NotForBenson));
        Assert.That(VoiceTurnPolicy.ApprovesWhileMediaPlays("ยืนยัน", "benson", Lexicon), Is.False);
    }

    [TestCase("ส่ง")]
    [TestCase("ส่งข้อความ")]
    [TestCase("ลบ")]
    [TestCase("ลบบัญชี")]
    [TestCase("ชำระเงิน")]
    [TestCase("โอน เงิน")]
    [TestCase("ยืนยันการสั่งซื้อ")]
    [TestCase("ไม่บันทึก")]
    public void ThaiButtonsThatCannotBeTakenBackAskFirst(string label) =>
        Assert.That(SafetyGate.EvaluateRisk(new ActionStep { Op = "click", X = 10, Y = 10, Label = label }), Is.Not.Null);

    [TestCase("บันทึก")]
    [TestCase("ค้นหา")]
    [TestCase("ถัดไป")]
    [TestCase("ยกเลิก")]
    [TestCase("กลับ")]
    public void OrdinaryThaiButtonsDoNotAsk(string label) =>
        Assert.That(SafetyGate.EvaluateRisk(new ActionStep { Op = "click", X = 10, Y = 10, Label = label }), Is.Null);

    [Test]
    public void ALongRecordingIsCutAtItsPausesAndNothingIsLeftOut()
    {
        var audio = new float[16_000 * 40];
        Array.Fill(audio, 0.5f);
        // A pause 7 seconds in.
        Array.Clear(audio, 16_000 * 7, 16_000 / 2);
        var parts = AudioParts.Split(audio);
        Assert.That(parts.Sum(p => p.Length), Is.EqualTo(audio.Length));
        Assert.That(parts.Select(p => p.Start), Is.EqualTo(parts.Select((_, i) => parts.Take(i).Sum(p => p.Length))));
        Assert.That(parts.Max(p => p.Length), Is.LessThanOrEqualTo(16_000 * 10));
        Assert.That(parts[0].Length, Is.InRange(16_000 * 7, 16_000 * 7 + 16_000 / 2));
        Assert.That(AudioParts.Split(new float[100]), Is.EqualTo(new[] { (0, 100) }));
    }

    [Test]
    public void ChoosingThaiPicksTheThaiVoiceWhateverTheComputersLanguagesAre()
    {
        foreach (string computer in new[] { "en-US", "th-TH", "de-DE" })
        {
            var plan = new SpeechLanguagePlan([computer], new HashSet<string> { "th" }, ThaiVoice: true);
            Assert.That(plan.ParakeetChoice(true, true), Is.EqualTo(ParakeetModelChoice.ThaiZipformer));
            Assert.That(plan.LiveWordsFitTheLanguage, Is.False);
            Assert.That(plan.UsesSystemEngineForCommands, Is.False);
            Assert.That(plan.PrimaryLanguageTag, Is.EqualTo("th-TH"));
        }
        // Without the choice, nothing changes for anyone.
        Assert.That(new SpeechLanguagePlan(["th-TH"], new HashSet<string>()).ParakeetChoice(false, false),
            Is.EqualTo(ParakeetModelChoice.MultilingualV3));
    }

    [Test]
    public void ChoosingThaiAlsoGivesAKeyToHold()
    {
        using var ears = new NameCheckTests.Ears();
        Assert.That(ears.State.PushToTalkTrigger, Is.EqualTo(PushToTalkTrigger.Off));
        ears.State.SpeechLanguage = SpeechLanguageChoice.Thai;
        Assert.That(ears.State.PushToTalkTrigger, Is.EqualTo(PushToTalkTrigger.RightCtrlAlt));
        Assert.That(ears.State.ParakeetModelChoice, Is.EqualTo(ParakeetModelChoice.ThaiZipformer));
        ears.State.SpeechLanguage = SpeechLanguageChoice.Automatic;
        Assert.That(ears.State.ParakeetModelChoice, Is.Not.EqualTo(ParakeetModelChoice.ThaiZipformer));
    }

    [Test]
    [CancelAfter(60_000)]
    public async Task HoldingTheKeyGivesTheCommandAsTheThaiVoiceHeardIt()
    {
        using var ears = new NameCheckTests.Ears(withVoicePack: true);
        ears.State.SpeechLanguage = SpeechLanguageChoice.Thai;
        ears.Voice.BeginPushToTalkCapture();
        ears.Hum();
        // What the English model makes of Thai speech.
        ears.Voice.TakeLiveWords(new EarlybirdUpdate(1, "delete the file", [new EarlybirdWord("delete", 0.99f)], []));
        ears.Voice.EndPushToTalkCapture();
        ears.Pack.Answer.SetResult("เปิดโน้ตแพด");
        Assert.That(await Until(() => ears.Heard.Count == 1), Is.True);
        // The listed name comes back in English letters.
        Assert.That(ears.Heard[0].Command, Is.EqualTo("เปิด Notepad"));
    }

    [Test]
    [CancelAfter(60_000)]
    public async Task WhenTheThaiVoiceHearsNothingTheEnglishGuessIsNotCarriedOut()
    {
        using var ears = new NameCheckTests.Ears(withVoicePack: true);
        ears.State.SpeechLanguage = SpeechLanguageChoice.Thai;
        ears.Pack.Hears = string.Empty;
        ears.Voice.BeginPushToTalkCapture();
        ears.Hum();
        ears.Voice.TakeLiveWords(new EarlybirdUpdate(1, "delete the file", [new EarlybirdWord("delete", 0.99f)], []));
        ears.Voice.EndPushToTalkCapture();
        Assert.That(await Until(() => ears.Pack.Passes > 0), Is.True);
        await Task.Delay(1_500);
        Assert.That(ears.Heard, Is.Empty);
        Assert.That(ears.Notes, Is.Empty);
    }

    [Test]
    [CancelAfter(60_000)]
    public async Task InThaiTheEnglishLiveWordsStartNothing()
    {
        using var ears = new NameCheckTests.Ears(withVoicePack: true) { Awake = true };
        ears.State.SpeechLanguage = SpeechLanguageChoice.Thai;
        ears.Hum();
        ears.Say("Benson, delete the file");
        await Task.Delay(2_500);
        Assert.That(ears.Heard, Is.Empty);
        Assert.That(ears.Pack.IsBusy, Is.False);
    }

    [Test]
    public void WithoutTheThaiVoiceTheKeySaysWhatIsMissing()
    {
        using var ears = new NameCheckTests.Ears();
        ears.State.SpeechLanguage = SpeechLanguageChoice.Thai;
        ears.Voice.BeginPushToTalkCapture();
        Assert.That(ears.State.LiveStatusText, Does.Contain("โมเดลเสียงไทย"));
    }

    [TestCase("บันทึก", "save")]
    [TestCase("คัดลอกให้หน่อยครับ", "copy")]
    [TestCase("ช่วยคัดลอกทั้งหมด", null)]
    [TestCase("เลือกทั้งหมด", "select all")]
    [TestCase("เปิด tab ใหม่", "new tab")]
    [TestCase("ปิด tab นี้ครับ", "close tab")]
    [TestCase("เลื่อนลงอีกหน่อย", "scroll down")]
    [TestCase("เลื่อนลงนิดหน่อย", "scroll down a little")]
    [TestCase("เปิด Chrome ให้หน่อย", "open Chrome")]
    [TestCase("ช่วยเปิดโปรแกรม Visual Studio Code", "open Visual Studio Code")]
    [TestCase("เปิดเครื่องคิดเลข", "open calculator")]
    [TestCase("Benson เปิดโน้ตแพด", "open notepad")]
    // More than a single command, or a name that is not one: the model takes these.
    [TestCase("เปิด YouTube แล้วค้นหาเพลง", null)]
    [TestCase("เปิดไฟล์ Excel ล่าสุด", null)]
    [TestCase("ส่ง email หาทีม", null)]
    [TestCase("ลบไฟล์ทั้งหมด", null)]
    [TestCase("open Chrome", null)]
    public void EverydayThaiCommandsArePutAsTheEnglishOnes(string heard, string? english) =>
        Assert.That(ThaiCommands.AsEnglish(heard), Is.EqualTo(english));

    [TestCase("บันทึก", "ctrl+s")]
    [TestCase("เปิด tab ใหม่ครับ", "ctrl+t")]
    [TestCase("ย้อนกลับ", "alt+left")]
    [CancelAfter(30_000)]
    public async Task AThaiCommandIsDoneAtOnceWithNoModel(string command, string keys)
    {
        using var desk = new LoopTests.Desk(_ => [new(0, """{"say":"Done.","actions":[],"more_steps":false}""")]);
        await desk.Do(command);
        Assert.That(desk.Input.Hotkeys, Is.EqualTo(new[] { keys }));
        Assert.That(desk.Model.Requests, Is.Zero);
    }

    [Test, CancelAfter(30_000)]
    public async Task AnAppNamedInEnglishInsideThaiOpensAtOnce()
    {
        using var desk = new LoopTests.Desk(_ => [new(0, """{"say":"Done.","actions":[],"more_steps":false}""")]);
        var opened = new List<string>();
        desk.Tools.WhenAppOpened = name => { opened.Add(name); return new(true, "ok"); };
        await desk.Do("เปิด Notepad ให้หน่อย");
        Assert.That(opened, Has.Count.EqualTo(1));
        Assert.That(opened[0], Does.Contain("notepad").IgnoreCase);
        Assert.That(desk.Model.Requests, Is.Zero);
    }

    [Test]
    [CancelAfter(60_000)]
    public async Task HoldingTheKeyWorksWithoutTheEnglishLiveEngine()
    {
        using var ears = new NameCheckTests.Ears(withVoicePack: true, liveEngine: false);
        ears.State.SpeechLanguage = SpeechLanguageChoice.Thai;
        ears.Pack.Hears = "เปิด Chrome";
        ears.Voice.BeginPushToTalkCapture();
        ears.Hum();
        ears.Voice.EndPushToTalkCapture();
        Assert.That(await Until(() => ears.Heard.Count == 1), Is.True);
        Assert.That(ears.Heard[0].Command, Is.EqualTo("เปิด Chrome"));
    }

    // What the voice packs wrote for these words when they were measured, and the English they stand for.
    [TestCase("เปิดโครมให้หน่อย", "เปิด Chrome ให้หน่อย")]
    [TestCase("เปิดโปรแกรมวิชาสตูดิโอโค้ด", "เปิดโปรแกรม Visual Studio Code")]
    [TestCase("เปิดไฟล์เอ็กซ์เซลล่าสุด", "เปิดไฟล์ Excel ล่าสุด")]
    [TestCase("ช่วยพุชขึ้นกิตฮับ", "ช่วยพุชขึ้น GitHub")]
    [TestCase("เปิดไฟล์รีพอร์ตดอทพีดีเอฟ", "เปิดไฟล์รีพอร์ต.pdf")]
    [TestCase("เข้าเว็บกูเกิลดอตคอม", "เข้าเว็บ Google.com")]
    [TestCase("บันทึกเป็นจุดเอ็มดี", "บันทึกเป็น.md")]
    [TestCase("แปลงเป็นพีเอ็นจี", "แปลงเป็น PNG")]
    public void EnglishNamesComeBackInEnglishLetters(string heard, string meant) =>
        Assert.That(new ThaiWords().Apply(heard), Is.EqualTo(meant));

    // Ordinary Thai that looks a little like a listed word, a word for what to do, or an ending with no dot before it.
    [TestCase("จุดประสงค์ของการประชุมคืออะไร")]
    [TestCase("จุดคอมพิวเตอร์อยู่ตรงไหน")]
    [TestCase("ซื้อคอมใหม่")]
    [TestCase("ออนไลน์อยู่ไหม")]
    [TestCase("โครงการนี้ถึงไหนแล้ว")]
    [TestCase("คลอดลูกเมื่อไร")]
    [TestCase("ปิดโคลสไทม์ฟูล")]
    [TestCase("เปิดไฟล์ในโฟลเดอร์โปรเจกต์แล้วคลิกเมนู")]
    [TestCase("ทีมงานประชุมกันที่จุดนัดพบ")]
    public void OrdinaryThaiIsNotTurnedIntoEnglish(string heard) => Assert.That(new ThaiWords().Apply(heard), Is.EqualTo(heard));

    /// <summary>
    /// What the voice pack wrote for synthetic speech (two Thai voices, 31 December 2026), and the English names in each
    /// sentence. Without the word list none is in English letters. The list was written with such output in view, so this
    /// is no measure of new words; it keeps what works from being lost.
    /// </summary>
    [Test]
    public void SomeOfTheEnglishNamesInMeasuredSentencesComeBack()
    {
        (string Heard, string[] English)[] measured =
        [
            ("เปิดโครมให้หน่อย", ["Chrome"]),
            ("ส่งอีเมลหาทีมมาร์เก็ตติ้ง", ["email", "marketing"]),
            ("เปิดยูทูปแล้วเสิร์ชคําว่าแมนชีเลินนิ่ง", ["YouTube", "search", "machine learning"]),
            ("เปิดบราเซอร์แล้วเข้าอินเทอร์เน็ต", ["browser", "internet"]),
            ("เปิดแคลเคเลเทอร์ให้หน่อย", ["calculator"]),
            ("เปิดไฟรีพอร์ตดอทพีดีเอฟ", ["report", ".pdf"]),
            ("แก้ไฟรีมีดอทเอ็มดี", ["readme", ".md"]),
            ("แปลงไฟล์เวย์เป็นเอ็มพีสาม", ["wav", "MP3"]),
        ];
        var words = new ThaiWords();
        var back = measured.SelectMany(m => m.English.Where(e => words.Apply(m.Heard).Contains(e, StringComparison.Ordinal))).ToList();
        Assert.That(back, Is.EquivalentTo(new[] { "Chrome", "YouTube", "browser", ".pdf", ".md", "MP3" }));
    }

    [Test]
    public void TheUsersOwnWordsAreAddedFromAFileWithoutARestart()
    {
        using var folder = new NameCheckTests.TempFolder();
        string path = Path.Combine(folder.Path, "thai-words.txt");
        Assert.That(ThaiWords.From(path).Apply("เปิดพาวเวอร์บีไอ"), Is.EqualTo("เปิดพาวเวอร์บีไอ"));
        File.WriteAllText(path, ThaiWords.UserFileHeader + "Power BI = พาวเวอร์บีไอ\r\nab = กข\r\n");
        Assert.That(ThaiWords.From(path).Apply("เปิดพาวเวอร์บีไอ"), Is.EqualTo("เปิด Power BI"));
        // Too short to be told from a part of a Thai word.
        Assert.That(ThaiWords.From(path).Apply("กขค"), Is.EqualTo("กขค"));
    }

    [Test]
    public void TwentyThousandWordsTakeNoTimeToSpeakOf()
    {
        var lines = Enumerable.Range(0, 20_000).Select(i => $"name{i} = คำเฉพาะ{i:D5}").ToList();
        var words = new ThaiWords(lines);
        Assert.That(words.Count, Is.GreaterThan(20_000));
        string heard = string.Concat(Enumerable.Repeat("ช่วยเปิดคำเฉพาะ19999ในเครื่องแล้วสรุปให้หน่อย ", 10));
        var clock = System.Diagnostics.Stopwatch.StartNew();
        for (int i = 0; i < 100; i++) words.Apply(heard);
        // A hundred long sentences. The bound is wide, for a busy test machine.
        Assert.That(clock.ElapsedMilliseconds, Is.LessThan(5_000));
        Assert.That(words.Apply(heard), Does.Contain("name19999"));
    }

    [Test]
    [CancelAfter(60_000)]
    public async Task ACommandWithAnEnglishNameArrivesInEnglishLetters()
    {
        using var ears = new NameCheckTests.Ears(withVoicePack: true);
        ears.State.SpeechLanguage = SpeechLanguageChoice.Thai;
        ears.Pack.Hears = "เปิดยูทูบ";
        ears.Voice.BeginPushToTalkCapture();
        ears.Hum();
        ears.Voice.EndPushToTalkCapture();
        Assert.That(await Until(() => ears.Heard.Count == 1), Is.True);
        Assert.That(ears.Heard[0].Command, Is.EqualTo("เปิด YouTube"));
    }

    private static async Task<bool> Until(Func<bool> done, int ms = 8_000)
    {
        for (int waited = 0; waited < ms; waited += 20)
        {
            if (done()) return true;
            await Task.Delay(20);
        }
        return done();
    }
}
