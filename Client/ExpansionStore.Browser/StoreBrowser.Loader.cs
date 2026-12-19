using System.IO;
using System.Reflection;
using Comfort.Common;
using UnityEngine;
using UnityEngine.Video;

namespace ExpansionStore.Store
{
    public partial class StoreBrowser
    {
        private void BuildLoader(RectTransform root)
        {
            _loaderImage = Ui.Picture("Loader", root);
            RectTransform rect = _loaderImage.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(LOADER_SIZE, LOADER_SIZE);
            rect.anchoredPosition = Vector2.zero;

            StartLoaderSound();

            string clip = Path.Combine(BrowserFolder, LOADER_CLIP);
            if (!File.Exists(clip))
            {
                Plugin.Log.LogWarning("store loader clip missing: " + clip);
                return;
            }

            _loaderTexture = new RenderTexture(500, 500, 0, RenderTextureFormat.ARGB32);
            _loaderImage.texture = _loaderTexture;
            _loaderImage.color = Color.white;

            _loader = gameObject.AddComponent<VideoPlayer>();
            _loader.playOnAwake = false;
            _loader.isLooping = true;
            _loader.renderMode = VideoRenderMode.RenderTexture;
            _loader.targetTexture = _loaderTexture;
            _loader.audioOutputMode = VideoAudioOutputMode.None;
            _loader.source = VideoSource.Url;
            _loader.url = clip;
            _loader.Play();
        }

        private void StartLoaderSound()
        {
            AudioClip clip = EmbeddedAssets.Clip("animation_karuseli");
            if (clip == null)
            {
                return;
            }

            _loaderSound = gameObject.AddComponent<AudioSource>();
            _loaderSound.clip = clip;
            _loaderSound.loop = true;
            _loaderSound.playOnAwake = false;
            _loaderSound.spatialBlend = 0f;
            _loaderSound.volume = 0f;
            _loaderSound.outputAudioMixerGroup = UiMixerGroup();
            _loaderSound.Play();
            _loaderSoundTarget = LOADER_SOUND_VOLUME;
        }

        private void UpdateLoaderSound()
        {
            if (_loaderSound == null || !_loaderSound.isPlaying)
            {
                return;
            }

            float speed = LOADER_SOUND_VOLUME / LOADER_SOUND_FADE_SECONDS;
            _loaderSound.volume = Mathf.MoveTowards(_loaderSound.volume, _loaderSoundTarget, Time.unscaledDeltaTime * speed);
            if (_loaderSoundTarget <= 0f && _loaderSound.volume <= 0f)
            {
                _loaderSound.Stop();
            }
        }

        private static UnityEngine.Audio.AudioMixerGroup UiMixerGroup()
        {
            if (!Singleton<EFT.UI.GUISounds>.Instantiated)
            {
                return null;
            }

            EFT.UI.GUISounds sounds = Singleton<EFT.UI.GUISounds>.Instance;
            FieldInfo field = typeof(EFT.UI.GUISounds).GetField(
                "audioMixerGroup_0",
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public
            );
            if (field != null)
            {
                UnityEngine.Audio.AudioMixerGroup group = field.GetValue(sounds) as UnityEngine.Audio.AudioMixerGroup;
                if (group != null)
                {
                    return group;
                }
            }

            return sounds.GetCommonSoundsMixerGroup();
        }
    }
}
