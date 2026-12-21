using System;
using UnityEngine;

namespace ExpansionStore.Store
{
    public partial class StoreBrowser
    {
        private void OnDuckiumMessage(string name, string argument)
        {
            if (name == "CloseShop")
            {
                OnPageClose();
            }
            else if (name == "Purchased")
            {
                OnPagePurchased(argument);
            }
            else if (name == "Notify")
            {
                OnPageNotify(argument);
            }
            else if (name == "Sound")
            {
                OnPageSound(argument);
            }
        }

        private void OnPageClose()
        {
            _closeRequested = true;
        }

        private void OnPagePurchased(string summary)
        {
            lock (_purchases)
            {
                _purchases.Enqueue(summary ?? "");
            }
        }

        private void OnPageNotify(string text)
        {
            lock (_notices)
            {
                _notices.Enqueue(text ?? "");
            }
        }

        private void PlayPageSoundsAndNotices()
        {
            while (true)
            {
                string notice;
                lock (_notices)
                {
                    if (_notices.Count == 0)
                    {
                        break;
                    }
                    notice = _notices.Dequeue();
                }

                string[] parts = notice.Split(new char[] { '\n' }, 2);
                PurchaseNotice.ShowError(parts[0], parts.Length > 1 ? parts[1] : "");
            }

            while (true)
            {
                string name;
                lock (_sounds)
                {
                    if (_sounds.Count == 0)
                    {
                        return;
                    }
                    name = _sounds.Dequeue();
                }

                if (name == "PurchaseTimerStart")
                {
                    StartTimerLoop();
                    continue;
                }

                if (name == "PurchaseTimerStop" || name == "PurchaseAnimationStop")
                {
                    StopTimerLoop();
                    if (name == "PurchaseTimerStop")
                    {
                        continue;
                    }
                }

                if (name == "PurchaseAnimationStart")
                {
                    AudioClip animation = Store.EmbeddedAssets.Clip("shop_PurchaseAnimation");
                    if (animation != null && _uiSound != null)
                    {
                        _uiSound.PlayOneShot(animation);
                    }
                }

                AudioClip clip = Store.EmbeddedAssets.Clip("shop_" + name);
                if (clip == null)
                {
                    continue;
                }

                if (_uiSound == null)
                {
                    _uiSound = gameObject.AddComponent<AudioSource>();
                    _uiSound.playOnAwake = false;
                    _uiSound.spatialBlend = 0f;
                    _uiSound.outputAudioMixerGroup = UiMixerGroup();
                }

                UnityEngine.Audio.AudioMixerGroup uiGroup = _uiSound.outputAudioMixerGroup;
                Plugin.Log.LogInfo("store sound '" + name + "' group='" + (uiGroup != null ? uiGroup.name : "null") + "'");
                _uiSound.PlayOneShot(clip);
            }
        }

        private void ShowPurchaseNotifications()
        {
            while (true)
            {
                string summary;
                lock (_purchases)
                {
                    if (_purchases.Count == 0)
                    {
                        return;
                    }
                    summary = _purchases.Dequeue();
                }

                string name = summary.Trim();

                if (name == _lastPurchaseText && Time.unscaledTime - _lastPurchaseAt < 2f)
                {
                    continue;
                }
                _lastPurchaseText = name;
                _lastPurchaseAt = Time.unscaledTime;

                const string suffix = " purchased";
                if (name.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
                {
                    name = name.Substring(0, name.Length - suffix.Length);
                }

                PurchaseNotice.ShowPurchase(name);

                ServerState.Refresh();
                ExpansionsButton.RefreshAll();
            }
        }
    }
}
