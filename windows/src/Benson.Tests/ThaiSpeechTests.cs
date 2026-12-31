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
        // A pause 12 seconds in.
        Array.Clear(audio, 16_000 * 12, 16_000 / 2);
        var parts = AudioParts.Split(audio);
        Assert.That(parts.Sum(p => p.Length), Is.EqualTo(audio.Length));
        Assert.That(parts.Select(p => p.Start), Is.EqualTo(parts.Select((_, i) => parts.Take(i).Sum(p => p.Length))));
        Assert.That(parts.Max(p => p.Length), Is.LessThanOrEqualTo(16_000 * 15));
        Assert.That(parts[0].Length, Is.InRange(16_000 * 12, 16_000 * 12 + 16_000 / 2));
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
        Assert.That(ears.Heard[0].Command, Is.EqualTo("เปิดโน้ตแพด"));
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
