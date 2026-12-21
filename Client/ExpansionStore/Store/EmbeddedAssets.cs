using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace ExpansionStore.Store
{
    public static class EmbeddedAssets
    {
        private const string PREFIX = "ExpansionStore.Expansions5.";

        private static readonly Dictionary<string, Sprite> _sprites = new Dictionary<string, Sprite>();
        private static readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();

        // EFT calls AudioSettings.Reset at raid end (TarkovApplication.OnGameEnd -> AudioUtils.ResetAudioBuffer).
        // Clips made with AudioClip.Create have no asset behind them, so a reset may leave them silent.
        // Each reset bumps the generation; Clip() rebuilds clips from an older generation on next use (main thread).
        private static int _audioGeneration;
        private static readonly Dictionary<string, int> _clipGeneration = new Dictionary<string, int>();
        private static readonly HashSet<string> _probed = new HashSet<string>();
        private const int PROBE_WINDOW = 65536;

        static EmbeddedAssets()
        {
            AudioSettings.OnAudioConfigurationChanged += OnAudioConfigurationChanged;
        }

        private static void OnAudioConfigurationChanged(bool deviceWasChanged)
        {
            // May run off the main thread: only bump the counter and log, no Unity object calls here.
            _audioGeneration++;
            Plugin.Log.LogInfo("audio reset (deviceChanged=" + deviceWasChanged + ") - dropping " + _clips.Count + " clips on next use");
        }

        public static Sprite Sprite(string name)
        {
            if (_sprites.TryGetValue(name, out Sprite cached) && cached != null)
            {
                return cached;
            }

            byte[] bytes = Read(name + ".png");
            if (bytes == null)
            {
                return null;
            }

            Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!texture.LoadImage(bytes))
            {
                Plugin.Log.LogWarning("embedded image " + name + " is unreadable");
                return null;
            }
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.hideFlags = HideFlags.DontUnloadUnusedAsset;

            Sprite sprite = UnityEngine.Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f));
            sprite.name = name;
            sprite.hideFlags = HideFlags.DontUnloadUnusedAsset;
            _sprites[name] = sprite;
            return sprite;
        }

        public static AudioClip Clip(string name)
        {
            int generation = _audioGeneration;
            if (_clips.TryGetValue(name, out AudioClip cached) && cached != null)
            {
                if (_clipGeneration.TryGetValue(name, out int built) && built == generation)
                {
                    if (_probed.Add(name))
                    {
                        Plugin.Log.LogInfo("sound " + name + " cache hit: " + Probe(cached));
                    }
                    return cached;
                }

                // Evidence: shows whether the reset really wiped the old clip's data.
                Plugin.Log.LogInfo("sound " + name + " stale after audio reset, rebuilding. old clip: " + Probe(cached));
                UnityEngine.Object.Destroy(cached);
                _clips.Remove(name);
                _probed.Remove(name);
            }

            byte[] bytes = Read(name + ".wav");
            if (bytes == null)
            {
                return null;
            }

            try
            {
                int channels = 0;
                int rate = 0;
                int bits = 0;
                int dataStart = -1;
                int dataLength = 0;

                int position = 12;
                while (position + 8 <= bytes.Length)
                {
                    string chunk = System.Text.Encoding.ASCII.GetString(bytes, position, 4);
                    int length = BitConverter.ToInt32(bytes, position + 4);
                    if (chunk == "fmt ")
                    {
                        channels = BitConverter.ToInt16(bytes, position + 10);
                        rate = BitConverter.ToInt32(bytes, position + 12);
                        bits = BitConverter.ToInt16(bytes, position + 22);
                    }
                    else if (chunk == "data")
                    {
                        dataStart = position + 8;
                        dataLength = Math.Min(length, bytes.Length - dataStart);
                        break;
                    }
                    position += 8 + length;
                }

                if (dataStart < 0 || bits != 16 || channels <= 0 || rate <= 0)
                {
                    Plugin.Log.LogWarning("embedded sound " + name + " isn't 16-bit PCM WAV");
                    return null;
                }

                int sampleCount = dataLength / 2;
                float[] samples = new float[sampleCount];
                for (int i = 0; i < sampleCount; i++)
                {
                    samples[i] = BitConverter.ToInt16(bytes, dataStart + i * 2) / 32768f;
                }

                AudioClip clip = AudioClip.Create(name, sampleCount / channels, channels, rate, false);
                clip.SetData(samples, 0);
                clip.hideFlags = HideFlags.DontUnloadUnusedAsset;
                _clips[name] = clip;
                _clipGeneration[name] = generation;
                Plugin.Log.LogInfo("sound " + name + " built (audio gen " + generation + "): " + Probe(clip));
                return clip;
            }
            catch (Exception error)
            {
                Plugin.Log.LogWarning("embedded sound " + name + " failed to load: " + error.Message);
                return null;
            }
        }

        // Diagnostic only, runs once per clip per audio generation: load state, size, peak of a window mid-clip.
        private static string Probe(AudioClip clip)
        {
            try
            {
                int channels = Math.Max(1, clip.channels);
                int length = Math.Min(PROBE_WINDOW, clip.samples * channels);
                float peak = 0f;
                bool read = false;
                if (length > 0)
                {
                    float[] window = new float[length];
                    int offset = Math.Max(0, (clip.samples - length / channels) / 2);
                    read = clip.GetData(window, offset);
                    for (int i = 0; i < window.Length; i++)
                    {
                        float value = Math.Abs(window[i]);
                        if (value > peak)
                        {
                            peak = value;
                        }
                    }
                }
                return "loadState=" + clip.loadState + " samples=" + clip.samples + " ch=" + clip.channels
                    + " hz=" + clip.frequency + " getData=" + read + " peak=" + peak.ToString("0.000");
            }
            catch (Exception error)
            {
                return "probe failed: " + error.Message;
            }
        }

        private static byte[] Read(string file)
        {
            using (Stream stream = typeof(EmbeddedAssets).Assembly.GetManifestResourceStream(PREFIX + file))
            {
                if (stream == null)
                {
                    string loose = Path.Combine(Path.GetDirectoryName(typeof(EmbeddedAssets).Assembly.Location), "audio", file);
                    if (File.Exists(loose))
                    {
                        return File.ReadAllBytes(loose);
                    }

                    Plugin.Log.LogWarning("" + file + " isn't embedded in the DLL or in audio\\");
                    return null;
                }

                MemoryStream copy = new MemoryStream();
                stream.CopyTo(copy);
                return copy.ToArray();
            }
        }
    }
}
