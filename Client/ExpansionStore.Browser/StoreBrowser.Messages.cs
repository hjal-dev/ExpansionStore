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
            else if (name == "VoicePreview")
            {
                PlayVoicePreview(argument);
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
                    continue;
                }

                if (name == "PurchaseAnimationStart")
                {
                    PlayPageSound("shop_PurchaseAnimation");
                }

                PlayPageSound("shop_" + name);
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
