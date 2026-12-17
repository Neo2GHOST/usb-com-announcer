using System.Collections.Concurrent;
using System.Media;
using Windows.Media.SpeechSynthesis;

namespace OznameniHW;

public sealed record VoiceConfig(string VoiceId, double Rate, int Volume, string Language)
{
    public static VoiceConfig From(AppSettings s) => new(s.VoiceId, s.Rate, s.Volume, s.Lang);
}

/// <summary>Speaks queued texts one after another on a background thread (Windows OneCore voices).</summary>
public sealed class Speaker : IDisposable
{
    readonly BlockingCollection<(string Text, VoiceConfig? Config)> queue = new();
    readonly Thread worker;
    volatile VoiceConfig config;
    SpeechSynthesizer? synth;
    string lastText = "";
    DateTime lastTime;

    public Speaker(VoiceConfig config)
    {
        this.config = config;
        worker = new Thread(Run) { IsBackground = true, Name = "Speaker" };
        worker.Start();
    }

    public void Configure(VoiceConfig cfg) => config = cfg;

    public void Enqueue(string text, VoiceConfig? overrideConfig = null)
    {
        if (!string.IsNullOrWhiteSpace(text) && !queue.IsAddingCompleted)
            queue.Add((text, overrideConfig));
    }

    public static IReadOnlyList<VoiceInformation> Voices()
    {
        try { return SpeechSynthesizer.AllVoices.ToList(); }
        catch (Exception ex) { ErrorLog.Write("Seznam hlasů", ex); return Array.Empty<VoiceInformation>(); }
    }

    /// <summary>The configured voice, otherwise the first voice of the language, otherwise the system default.</summary>
    public static VoiceInformation? ResolveVoice(string voiceId, string language)
    {
        var all = Voices();
        return all.FirstOrDefault(v => v.Id == voiceId)
            ?? VoicesFor(language).FirstOrDefault()
            ?? VoicesFor("en").FirstOrDefault() // most widely understood fallback
            ?? SafeDefault();
    }

    /// <summary>Installed voices of a language ("zh": zh-CN first, then other Chinese variants).</summary>
    public static List<VoiceInformation> VoicesFor(string language) =>
        Voices().Where(v => v.Language.StartsWith(language, StringComparison.OrdinalIgnoreCase))
                .OrderBy(v => v.Language.Equals(language == "zh" ? "zh-CN" : "", StringComparison.OrdinalIgnoreCase) ? 0 : 1)
                .ThenBy(v => v.DisplayName)
                .ToList();

    public static bool HasVoiceFor(string language) => VoicesFor(language).Count > 0;

    static VoiceInformation? SafeDefault()
    {
        try { return SpeechSynthesizer.DefaultVoice; } catch { return null; }
    }

    void Run()
    {
        foreach (var (text, cfg) in queue.GetConsumingEnumerable())
        {
            try
            {
                // Skip an identical message repeated within two seconds (e.g. flapping device).
                if (text == lastText && DateTime.UtcNow - lastTime < TimeSpan.FromSeconds(2))
                    continue;
                lastText = text;
                lastTime = DateTime.UtcNow;

                TraceLog.Write($"Řeč: \"{text}\"");
                using var wav = Synthesize(text, cfg ?? config);
                using var player = new SoundPlayer(wav);
                player.PlaySync();
                TraceLog.Write($"Řeč dokončena ({wav.Length} B)");
            }
            catch (Exception ex)
            {
                ErrorLog.Write("Řeč", ex);
                synth?.Dispose();
                synth = null;
            }
        }
    }

    MemoryStream Synthesize(string text, VoiceConfig cfg)
    {
        synth ??= new SpeechSynthesizer();
        var voice = ResolveVoice(cfg.VoiceId, cfg.Language);
        if (voice != null && synth.Voice?.Id != voice.Id)
            synth.Voice = voice;
        synth.Options.SpeakingRate = Math.Clamp(cfg.Rate, 0.5, 3.0);
        var volume = Math.Clamp(cfg.Volume, 0, AppSettings.MaxVolume);
        synth.Options.AudioVolume = Math.Min(volume, 100) / 100.0;

        using var stream = synth.SynthesizeTextToStreamAsync(text).AsTask().GetAwaiter().GetResult();
        var ms = new MemoryStream();
        using (var input = stream.AsStreamForRead())
            input.CopyTo(ms);
        if (volume > 100)
            Amplify(ms.GetBuffer(), (int)ms.Length, volume / 100.0);
        ms.Position = 0;
        return ms;
    }

    /// <summary>
    /// Multiplies 16-bit PCM samples of a WAV image in place by <paramref name="gain"/>,
    /// clipping at full scale. Other formats are left unchanged.
    /// </summary>
    public static void Amplify(byte[] wav, int length, double gain)
    {
        if (length < 12 || BitConverter.ToUInt32(wav, 0) != 0x46464952 /*RIFF*/ || BitConverter.ToUInt32(wav, 8) != 0x45564157 /*WAVE*/)
            return;
        bool pcm16 = false;
        int pos = 12;
        while (pos + 8 <= length)
        {
            uint id = BitConverter.ToUInt32(wav, pos);
            int size = BitConverter.ToInt32(wav, pos + 4);
            int body = pos + 8;
            if (size < 0)
                return;
            if (id == 0x20746D66 /*fmt */ && body + 16 <= length)
            {
                ushort format = BitConverter.ToUInt16(wav, body);
                ushort bits = BitConverter.ToUInt16(wav, body + 14);
                pcm16 = (format == 1 || format == 0xFFFE) && bits == 16;
            }
            else if (id == 0x61746164 /*data*/)
            {
                if (!pcm16)
                    return;
                int end = Math.Min(length, body + size) & ~1;
                for (int i = body; i + 1 < end; i += 2)
                {
                    int v = (int)Math.Round(BitConverter.ToInt16(wav, i) * gain);
                    short s = (short)Math.Clamp(v, short.MinValue, short.MaxValue);
                    wav[i] = (byte)s;
                    wav[i + 1] = (byte)(s >> 8);
                }
                return;
            }
            pos = body + size + (size & 1);
        }
    }

    /// <summary>For tests: writes the synthesized WAV into a file.</summary>
    public static void SaveWav(string text, VoiceConfig cfg, string path)
    {
        using var s = new Speaker(cfg);
        using var wav = s.Synthesize(text, cfg);
        File.WriteAllBytes(path, wav.ToArray());
        s.synth?.Dispose();
    }

    /// <summary>For tests: waits until the queue is empty and the last text has been played.</summary>
    public void WaitIdle(TimeSpan timeout)
    {
        queue.CompleteAdding();
        worker.Join(timeout);
    }

    public void Dispose()
    {
        queue.CompleteAdding();
        worker.Join(TimeSpan.FromSeconds(1));
    }
}
