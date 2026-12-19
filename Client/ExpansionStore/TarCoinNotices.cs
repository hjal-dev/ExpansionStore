using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using EFT.Communications;
using HarmonyLib;
using Newtonsoft.Json;
using SPT.Common.Http;
using SPT.Reflection.Patching;

namespace ExpansionStore
{
    public class NoticesSnapshot
    {
        [JsonProperty("ok")]
        public bool Ok;

        [JsonProperty("notices")]
        public List<string> Notices;

        [JsonProperty("balance")]
        public long Balance;
    }

    public static class TarCoinNotices
    {
        private const string ROUTE = "/expansionstore/notices";
        private const int MOST_AT_ONCE = 5;

        private static readonly ConcurrentQueue<NoticesSnapshot> _received = new ConcurrentQueue<NoticesSnapshot>();
        private static int _checking;
        private static volatile bool _checkAgain;

        public static void Check()
        {
            _checkAgain = true;
            if (Interlocked.Exchange(ref _checking, 1) == 1)
            {
                return;
            }

            Task.Run(Fetch);
        }

        public static void ShowReceived()
        {
            NoticesSnapshot snapshot;
            while (_received.TryDequeue(out snapshot))
            {
                Show(snapshot);
            }
        }

        private static async Task Fetch()
        {
            try
            {
                while (_checkAgain)
                {
                    _checkAgain = false;
                    await Task.Delay(500);
                    string json = await RequestHandler.PostJsonAsync(ROUTE, "{}");
                    NoticesSnapshot snapshot = JsonConvert.DeserializeObject<NoticesSnapshot>(json);
                    if (snapshot != null && snapshot.Ok)
                    {
                        _received.Enqueue(snapshot);
                    }
                }
            }
            catch (Exception error)
            {
                Plugin.Log.LogWarning("couldn't read the TarCoin messages: " + error.Message);
            }
            finally
            {
                Interlocked.Exchange(ref _checking, 0);
            }
        }

        private static void Show(NoticesSnapshot snapshot)
        {
            if (ServerState.Current != null)
            {
                ServerState.Current.Balance = snapshot.Balance;
                Store.ExpansionsButton.RefreshAll();
            }

            if (snapshot.Notices == null)
            {
                return;
            }

            int shown = 0;
            foreach (string text in snapshot.Notices)
            {
                if (shown == MOST_AT_ONCE)
                {
                    int left = snapshot.Notices.Count - shown;
                    NotificationManager.DisplayMessageNotification(
                        left + " more TarCoin changes",
                        ENotificationDurationType.Default,
                        ENotificationIconType.Default
                    );
                    break;
                }

                NotificationManager.DisplayMessageNotification(text, ENotificationDurationType.Long, ENotificationIconType.Default);
                shown++;
            }
        }
    }

    public class TarCoinPingPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(NotificationManager), "ProcessMessage", new Type[] { typeof(string) });
        }

        [PatchPrefix]
        public static void Prefix(string message)
        {
            if (message != null && message.Contains("\"expansionStore\""))
            {
                TarCoinNotices.Check();
                ExpansionStoreClient.Refresh();
            }
        }
    }
}
