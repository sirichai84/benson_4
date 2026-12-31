using Benson.Core.Models;
using Benson.Core.Networking;

namespace Benson.Core.Audio;

/// <summary>
/// Where the voice pack and the speech detection come from. An address with a commit id in it always gives the same file.
/// The archives in the sherpa-onnx release that Benson used before were replaced on 25 December 2026, and from then on
/// nobody could install the pack.
/// </summary>
public static class VoicePackFiles
{
    private const string EnglishAt = "https://huggingface.co/csukuangfj/sherpa-onnx-nemo-parakeet-tdt-0.6b-v2-int8/resolve/1ab9323565ddb038682214b292f588070a538ce2/";
    private const string MultilingualAt = "https://huggingface.co/csukuangfj/sherpa-onnx-nemo-parakeet-tdt-0.6b-v3-int8/resolve/2bda32ec70b097a55adaa07d9a7173915b43cc78/";

    private static readonly PinnedFile[] English =
    [
        At(EnglishAt, "encoder.int8.onnx", 652_184_296, "a32b12d17bbbc309d0686fbbcc2987b5e9b8333a7da83fa6b089f0a2acd651ab"),
        At(EnglishAt, "decoder.int8.onnx", 7_257_753, "b6bb64963457237b900e496ee9994b59294526439fbcc1fecf705b31a15c6b4e"),
        At(EnglishAt, "joiner.int8.onnx", 1_739_080, "7946164367946e7f9f29a122407c3252b680dbae9a51343eb2488d057c3c43d2"),
        At(EnglishAt, "tokens.txt", 9_384, "ec182b70dd42113aff6c5372c75cac58c952443eb22322f57bbd7f53977d497d")
    ];

    private static readonly PinnedFile[] Multilingual =
    [
        At(MultilingualAt, "encoder.int8.onnx", 652_184_281, "acfc2b4456377e15d04f0243af540b7fe7c992f8d898d751cf134c3a55fd2247"),
        At(MultilingualAt, "decoder.int8.onnx", 11_845_275, "179e50c43d1a9de79c8a24149a2f9bac6eb5981823f2a2ed88d655b24248db4e"),
        At(MultilingualAt, "joiner.int8.onnx", 6_355_277, "3164c13fc2821009440d20fcb5fdc78bff28b4db2f8d0f0b329101719c0948b3"),
        At(MultilingualAt, "tokens.txt", 93_939, "d58544679ea4bc6ac563d1f545eb7d474bd6cfa467f0a6e2c1dc1c7d37e3c35d")
    ];

    /// <summary>
    /// Thai: the icefall Zipformer transducer trained on GigaSpeech 2 Thai (its model page says Apache-2.0). The encoder and
    /// joiner are int8; the decoder is not. Sizes and checksums were measured from this commit on 31 December 2026.
    /// </summary>
    private const string ThaiAt = "https://huggingface.co/yfyeung/icefall-asr-gigaspeech2-th-zipformer-2024-06-20/resolve/e33c75c3e75fd0830acec75bc41f4e5d711bbec9/";

    private static readonly PinnedFile[] Thai =
    [
        At(ThaiAt + "exp/", "encoder-epoch-12-avg-5.int8.onnx", 154_671_320, "9ceb14519103b854bafb41b952ac0aaedc037825c9d5aa991a8849f93d8cfc7d"),
        At(ThaiAt + "exp/", "decoder-epoch-12-avg-5.onnx", 5_165_084, "21ebb9302e1c72b352a4d14a4ae2cf0364dc741d1007dded5110e720b6e17ef4"),
        At(ThaiAt + "exp/", "joiner-epoch-12-avg-5.int8.onnx", 1_033_417, "6ee983924b39ed7d5a57a57963daeaaeafcfc2095f0eae5bb0446fbba34842cf"),
        At(ThaiAt + "data/lang_bpe_2000/", "tokens.txt", 39_142, "dd5fc99e7251a7dff28d459d812607c6dd4a3acfd248bdd8d869a5c251fc44f5")
    ];

    /// <summary>Silero speech detection.</summary>
    public static readonly PinnedFile SpeechDetection = new(
        "silero_vad.onnx", 643_854, "9e2449e1087496d8d4caba907f23e0bd3f78d91fa552479bb9c23ac09cbb1fd6",
        "https://huggingface.co/R4kSo1997/sherpa-onnx-silero-vad-v5/resolve/4a6e5a75370a3ca741c950f8feda0dbed11c18ac/silero_vad.onnx",
        "https://github.com/k2-fsa/sherpa-onnx/releases/download/asr-models/silero_vad.onnx");

    /// <summary>WeSpeaker ResNet34, which tells voices apart.</summary>
    public static readonly PinnedFile VoiceModel = new(
        "wespeaker_en_voxceleb_resnet34_LM.onnx", 26_530_589, "ce2c5db3fb2c438f1d58de35577c951bc27ea0d41ef74968de4a480a1a59e39b",
        "https://huggingface.co/csukuangfj/speaker-embedding-models/resolve/7829dca2f727a909e19d85983779c16db91a8f98/wespeaker_en_voxceleb_resnet34_LM.onnx",
        "https://github.com/k2-fsa/sherpa-onnx/releases/download/speaker-recongition-models/wespeaker_en_voxceleb_resnet34_LM.onnx");

    /// <summary>Encoder, decoder, joiner and tokens, in that order.</summary>
    public static IReadOnlyList<PinnedFile> For(ParakeetModelChoice choice) => choice switch
    {
        ParakeetModelChoice.MultilingualV3 => Multilingual,
        ParakeetModelChoice.ThaiZipformer => Thai,
        _ => English
    };

    private static PinnedFile At(string folder, string name, long bytes, string sha256) => new(name, bytes, sha256, folder + name);
}
