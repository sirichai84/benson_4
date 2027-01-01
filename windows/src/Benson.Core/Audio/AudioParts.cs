namespace Benson.Core.Audio;

/// <summary>
/// Cuts a long recording at its quietest moments. The Thai voice pack is made for one utterance at a time: given several
/// sentences at once it can leave a whole one out without a word about it. Measured on the model's own test recordings on
/// 31 December 2026, parts of up to 15 s still lost up to 59% of the characters and parts of up to 10 s at most 5%.
/// Every sample goes into one of the parts.
/// </summary>
public static class AudioParts
{
    public static IReadOnlyList<(int Start, int Length)> Split(
        ReadOnlySpan<float> audio, int rate = 16_000, double mostSeconds = 10, double leastSeconds = 4)
    {
        var parts = new List<(int, int)>();
        int most = (int)(mostSeconds * rate), least = (int)(leastSeconds * rate), window = rate / 5, step = rate / 50;
        int start = 0;
        while (audio.Length - start > most)
        {
            int cut = start + most;
            double quietest = double.MaxValue;
            for (int at = start + least; at + window <= start + most; at += step)
            {
                double energy = 0;
                for (int k = at; k < at + window; k++) energy += audio[k] * audio[k];
                if (energy < quietest) (quietest, cut) = (energy, at + window / 2);
            }
            parts.Add((start, cut - start));
            start = cut;
        }
        if (audio.Length > start || parts.Count == 0) parts.Add((start, audio.Length - start));
        return parts;
    }
}
