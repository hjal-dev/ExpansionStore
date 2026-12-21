using UnityEngine;

namespace ExpansionStore.Store
{
    public partial class StoreBrowser
    {
        private void OnPageSound(string name)
        {
            lock (_sounds)
            {
                if (_sounds.Count < 8)
                {
                    _sounds.Enqueue(name ?? "");
                }
            }
        }

        private AudioSource LoopSource(string clipName, UnityEngine.Audio.AudioMixerGroup group)
        {
            AudioClip clip = Store.EmbeddedAssets.Clip(clipName);
            if (clip == null)
            {
                return null;
            }

            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f;
            source.volume = 0f;
            source.outputAudioMixerGroup = group;
            source.clip = clip;
            source.Play();
            Plugin.Log.LogInfo("store loop '" + clipName + "' group='" + (group != null ? group.name : "null") + "' playing=" + source.isPlaying);
            return source;
        }

        private void StartPageAudio()
        {
            _pageAudioStarted = true;
            _ambient = LoopSource("shop_Ambient", UiMixerGroup());
            Store.EmbeddedAssets.Clip("shop_PurchaseTimerLoop");
            Store.EmbeddedAssets.Clip("shop_PurchaseAnimation");
            Store.EmbeddedAssets.Clip("shop_PurchaseAnimationStart");
        }

        private void UpdateMusic()
        {
            if (!_pageAudioStarted)
            {
                return;
            }

            bool wanted = Plugin.StoreMusic != null && Plugin.StoreMusic.Value;
            if (wanted && _music == null && !_musicMissing)
            {
                UnityEngine.Audio.AudioMixerGroup group = MenuMusic.MixerGroup;
                _music = LoopSource("shop_Music" + UnityEngine.Random.Range(1, 4), group != null ? group : UiMixerGroup());
                _musicMissing = _music == null;
            }

            if (_music == null)
            {
                return;
            }

            _music.volume = Mathf.MoveTowards(_music.volume, wanted ? MusicVolume : 0f, Time.unscaledDeltaTime / MusicFadeSeconds);
            if (wanted)
            {
                MenuMusic.KeepQuiet();
            }
            else if (_music.volume <= 0f)
            {
                _music.Stop();
                Destroy(_music);
                _music = null;
            }
        }

        private void FadeInPageAudio()
        {
            if (_ambient != null)
            {
                _ambient.volume = Mathf.MoveTowards(_ambient.volume, AmbientVolume, Time.unscaledDeltaTime * AmbientVolume);
            }
        }

        private void StartTimerLoop()
        {
            AudioClip clip = Store.EmbeddedAssets.Clip("shop_PurchaseTimerLoop");
            if (clip == null)
            {
                return;
            }

            if (_timerLoop == null)
            {
                _timerLoop = gameObject.AddComponent<AudioSource>();
                _timerLoop.playOnAwake = false;
                _timerLoop.loop = true;
                _timerLoop.spatialBlend = 0f;
                _timerLoop.outputAudioMixerGroup = UiMixerGroup();
            }

            _timerStopping = false;
            _timerLoop.volume = 1f;
            _timerLoop.clip = clip;
            _timerLoop.Play();
        }

        private void StopTimerLoop()
        {
            _timerStopping = true;
        }

        private void FadeOutTimerLoop()
        {
            if (!_timerStopping || _timerLoop == null || !_timerLoop.isPlaying)
            {
                return;
            }

            _timerLoop.volume = Mathf.MoveTowards(_timerLoop.volume, 0f, Time.unscaledDeltaTime / TimerFadeSeconds);
            if (_timerLoop.volume <= 0f)
            {
                _timerLoop.Stop();
            }
        }
    }
}
