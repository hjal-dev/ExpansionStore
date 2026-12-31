using System;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Comfort.Common;
using EFT;
using EFT.Customization;
using SPT.Common.Http;
using UnityEngine;

namespace ExpansionStore.Store
{
    public partial class StoreBrowser
    {
        private static readonly Regex VoicePath = new Regex(@"\A/files/shop/[a-f0-9]{24}\.wav\z", RegexOptions.IgnoreCase);
        private static readonly Regex VoiceId = new Regex(@"\A[a-f0-9]{24}\z", RegexOptions.IgnoreCase);
        private const int MaxVoiceBytes = 16 * 1024 * 1024;

        private static Task _gameVoiceLoad = Task.CompletedTask;

        private AudioSource _voiceSource;
        private AudioClip _downloadedVoice;
        private int _voiceRequest;

        private async void PlayVoicePreview(string value)
        {
            int request = ++_voiceRequest;
            if (_voiceSource != null)
            {
                _voiceSource.Stop();
                _voiceSource.clip = null;
            }
            if (_downloadedVoice != null)
            {
                Destroy(_downloadedVoice);
                _downloadedVoice = null;
            }
            if (string.IsNullOrEmpty(value))
            {
                return;
            }

            try
            {
                AudioClip clip;
                if (VoicePath.IsMatch(value))
                {
                    byte[] data = await RequestHandler.GetDataAsync(value);
                    if (this == null || _closing || request != _voiceRequest || data == null || data.Length > MaxVoiceBytes)
                    {
                        return;
                    }
                    clip = EmbeddedAssets.ReadWave("voice preview", data);
                    _downloadedVoice = clip;
                }
                else if (VoiceId.IsMatch(value))
                {
                    Task<AudioClip> load = LoadGameVoice(value, _gameVoiceLoad);
                    _gameVoiceLoad = load;
                    clip = await load;
                    if (this == null || _closing || request != _voiceRequest)
                    {
                        return;
                    }
                }
                else
                {
                    return;
                }

                if (clip == null || _closing)
                {
                    return;
                }
                if (_voiceSource == null)
                {
                    _voiceSource = gameObject.AddComponent<AudioSource>();
                    _voiceSource.playOnAwake = false;
                    _voiceSource.spatialBlend = 0f;
                    _voiceSource.outputAudioMixerGroup = UiMixerGroup();
                }
                _voiceSource.clip = clip;
                _voiceSource.Play();
            }
            catch (Exception error)
            {
                Plugin.WarnOnce("couldn't play a voice preview", error);
            }
        }

        private static async Task<AudioClip> LoadGameVoice(string voiceId, Task previousLoad)
        {
            await Task.WhenAny(previousLoad);

            CustomizationPlayerVoice voice = Singleton<CustomizationSolver>.Instance.GetVoice(voiceId);
            if (voice == null)
            {
                throw new InvalidOperationException("the game doesn't have voice " + voiceId);
            }

            TagBank bank = await Singleton<PlayerVoiceLoader>.Instance.TakeVoice(voice.Name);
            if (bank == null || bank.Clips.Length == 0)
            {
                throw new InvalidOperationException("voice " + voice.Name + " has no preview sound");
            }
            return bank.Clips[UnityEngine.Random.Range(0, bank.Clips.Length)].Clip;
        }

        private void ReleaseVoicePreview()
        {
            PlayVoicePreview(null);
        }
    }
}
