using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace ExpansionStore.Store
{
    public static class EmbeddedAssets
    {
        private const string PREFIX = "ExpansionStore.Expansions5.";
        private const int SAMPLES_AT_ONCE = 65536;

        private static readonly Dictionary<string, Sprite> _sprites = new Dictionary<string, Sprite>();
        private static readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
        private static int _clipsLoadedAfter;

        public static int AudioResets { get; private set; }

        static EmbeddedAssets()
        {
            AudioSettings.OnAudioConfigurationChanged += delegate(bool deviceChanged)
            {
                AudioResets++;
            };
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
            if (_clipsLoadedAfter != AudioResets)
            {
                _clipsLoadedAfter = AudioResets;
                foreach (AudioClip old in _clips.Values)
                {
                    UnityEngine.Object.Destroy(old);
                }
                _clips.Clear();
            }

            if (_clips.TryGetValue(name, out AudioClip cached) && cached != null)
            {
                return cached;
            }

            byte[] bytes = Read(name + ".wav");
            if (bytes == null)
            {
                return null;
            }

            AudioClip clip = ReadWave(name, bytes);
            if (clip == null)
            {
                Plugin.Log.LogWarning("embedded sound " + name + " is unreadable");
                return null;
            }

            clip.hideFlags = HideFlags.DontUnloadUnusedAsset;
            _clips[name] = clip;
            return clip;
        }

        public static AudioClip ReadWave(string name, byte[] bytes)
        {
            if (
                bytes == null
                || bytes.Length < 44
                || BitConverter.ToUInt32(bytes, 0) != 0x46464952
                || BitConverter.ToUInt32(bytes, 8) != 0x45564157
            )
            {
                return null;
            }

            int channels = 0;
            int rate = 0;
            int position = 12;
            while (position <= bytes.Length - 8)
            {
                uint chunk = BitConverter.ToUInt32(bytes, position);
                int length = BitConverter.ToInt32(bytes, position + 4);
                position += 8;
                if (length < 0 || length > bytes.Length - position)
                {
                    return null;
                }
                if (chunk == 0x20746D66 && length >= 16)
                {
                    if (BitConverter.ToUInt16(bytes, position) != 1 || BitConverter.ToUInt16(bytes, position + 14) != 16)
                    {
                        return null;
                    }
                    channels = BitConverter.ToUInt16(bytes, position + 2);
                    rate = BitConverter.ToInt32(bytes, position + 4);
                }
                else if (chunk == 0x61746164 && channels >= 1 && channels <= 2 && rate >= 8000 && rate <= 96000)
                {
                    int sampleCount = length / 2;
                    if (sampleCount == 0 || sampleCount % channels != 0)
                    {
                        return null;
                    }
                    AudioClip clip = AudioClip.Create(name, sampleCount / channels, channels, rate, false);
                    float[] samples = new float[Math.Min(SAMPLES_AT_ONCE, sampleCount)];
                    for (int start = 0; start < sampleCount; start += samples.Length)
                    {
                        if (samples.Length > sampleCount - start)
                        {
                            samples = new float[sampleCount - start];
                        }
                        for (int i = 0; i < samples.Length; i++)
                        {
                            samples[i] = BitConverter.ToInt16(bytes, position + (start + i) * 2) / 32768f;
                        }
                        clip.SetData(samples, start / channels);
                    }
                    return clip;
                }
                position += length + (length & 1);
            }
            return null;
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
