using System.IO;
using System.Text;
using Benson.Core.Audio;
using Benson.Core.Models;
using NAudio.Wave;

namespace Benson.Windows.Audio;

/// <summary>
/// <c>Benson.exe --thai-speech-check a.wav b.wav</c>: fetches the Thai voice pack if it is missing, as Settings does, and
/// writes down what it hears in each 16 kHz mono recording, then in all of them as one long one, forwards and backwards.
/// No microphone.
/// </summary>
internal static class ThaiSpeechCheck
{
    public static int Run(IReadOnlyList<string> paths)
    {
        using var output = new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false)) { AutoFlush = true };
        using var stt = new SherpaParakeetStt(output.WriteLine);
        stt.SetActiveModelChoice(ParakeetModelChoice.ThaiZipformer);
        if (!stt.DownloadModelAsync().GetAwaiter().GetResult())
        {
            output.WriteLine("thai speech: download failed");
            return 1;
        }

        var each = new List<short[]>();
        bool heardAll = paths.Count > 0;
        foreach (string path in paths)
        {
            short[] pcm = Read(path);
            each.Add(pcm);
            heardAll &= Hear(stt, output, Path.GetFileName(path), pcm);
        }
        // Several sentences at once is where the model leaves one out (see AudioParts).
        if (paths.Count > 1)
        {
            heardAll &= Hear(stt, output, "all", [.. each.SelectMany(p => p)]);
            heardAll &= Hear(stt, output, "reversed", [.. Enumerable.Reverse(each).SelectMany(p => p)]);
        }
        output.WriteLine(heardAll ? "thai speech: ok" : "thai speech: nothing heard");
        return heardAll ? 0 : 1;
    }

    private static bool Hear(SherpaParakeetStt stt, TextWriter output, string name, short[] pcm)
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();
        string text = stt.TranscribePcm16Async(pcm, string.Empty).GetAwaiter().GetResult();
        output.WriteLine($"{name} ({pcm.Length / 16000.0:F1}s audio, {clock.Elapsed.TotalSeconds:F2}s): {text}");
        return ThaiSpeech.HasThai(text);
    }

    private static short[] Read(string path)
    {
        using var reader = new WaveFileReader(path);
        var format = reader.WaveFormat;
        if (format.SampleRate != 16000 || format.Channels != 1 || format.BitsPerSample != 16)
            throw new InvalidDataException($"{path} is not 16 kHz, 16-bit, mono.");
        var bytes = new byte[reader.Length];
        reader.ReadExactly(bytes);
        var samples = new short[bytes.Length / 2];
        Buffer.BlockCopy(bytes, 0, samples, 0, samples.Length * 2);
        return samples;
    }
}
