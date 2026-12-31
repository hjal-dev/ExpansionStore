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
                return clip;
            }
            catch (Exception error)
            {
                Plugin.Log.LogWarning("embedded sound " + name + " failed to load: " + error.Message);
                return null;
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
