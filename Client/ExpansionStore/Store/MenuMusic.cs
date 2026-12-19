using System.Reflection;
using Comfort.Common;
using EFT.UI;
using UnityEngine;
using UnityEngine.Audio;

namespace ExpansionStore.Store
{
    public static class MenuMusic
    {
        private const float FADE_SECONDS = 1f;
        private const float KEEP_QUIET_SECONDS = 0.25f;

        private static readonly FieldInfo _sourceField = typeof(GUISounds).GetField(
            "audioSource_3",
            BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public
        );

        private static AudioSource _source;
        private static float _quietUntil = -1f;
        private static float _level = 1f;
        private static float _normalVolume;
        private static float _lastVolume = -1f;

        public static AudioMixerGroup MixerGroup
        {
            get
            {
                AudioSource source = FindSource();
                return source == null ? null : source.outputAudioMixerGroup;
            }
        }

        public static void KeepQuiet()
        {
            _quietUntil = Time.unscaledTime + KEEP_QUIET_SECONDS;
        }

        internal static void Update()
        {
            bool quiet = Time.unscaledTime < _quietUntil;
            if (!quiet && _level >= 1f)
            {
                _lastVolume = -1f;
                return;
            }

            AudioSource source = FindSource();
            if (source == null)
            {
                _level = 1f;
                return;
            }

            if (_level >= 1f)
            {
                bool gameIsFading = source.volume != _lastVolume;
                _lastVolume = source.volume;
                if (gameIsFading)
                {
                    return;
                }

                _normalVolume = source.volume;
            }

            _level = Mathf.MoveTowards(_level, quiet ? 0f : 1f, Time.unscaledDeltaTime / FADE_SECONDS);
            source.volume = _normalVolume * _level;
        }

        private static AudioSource FindSource()
        {
            if (_source == null && _sourceField != null && Singleton<GUISounds>.Instantiated)
            {
                _source = _sourceField.GetValue(Singleton<GUISounds>.Instance) as AudioSource;
            }

            return _source;
        }
    }
}
