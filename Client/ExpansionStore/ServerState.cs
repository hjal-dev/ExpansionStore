using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using SPT.Common.Http;

namespace ExpansionStore
{
    public class StateSnapshot
    {
        [JsonProperty("ok")]
        public bool Ok;

        [JsonProperty("error")]
        public string Error;

        [JsonProperty("balance")]
        public long Balance;

        [JsonProperty("earnedTarCoins")]
        public long EarnedTarCoins;

        [JsonProperty("spent")]
        public long Spent;

        [JsonProperty("ownedOffers")]
        public List<string> OwnedOffers;

        [JsonProperty("tokens")]
        public Dictionary<string, int> Tokens;

        [JsonProperty("skippedTasks")]
        public List<string> SkippedTasks;

        [JsonProperty("debug")]
        public bool Debug;

        [JsonProperty("stashLinesRemaining")]
        public int? StashLinesRemaining;
    }

    public static class ServerState
    {
        private const string ROUTE = "/expansionstore/state";
        private const string MODS_ROUTE = "/expansionstore/client/mods";

        private static bool _loadTried;
        private static int _fetching;
        private static volatile bool _fetchAgain;
        private static volatile string _clientMods;
        private static volatile int _localChanges;

        public static StateSnapshot Current { get; private set; }

        public static bool HasServer
        {
            get { return Current != null && Current.Ok; }
        }

        public static int TokenCount(string kind)
        {
            if (Current == null || Current.Tokens == null)
            {
                return 0;
            }

            Current.Tokens.TryGetValue(kind, out int count);
            return count;
        }

        public static void SetTokens(Dictionary<string, int> tokens)
        {
            if (Current != null && tokens != null)
            {
                Current.Tokens = tokens;
                _localChanges++;
            }
        }

        public static bool IsTaskSkipped(string taskId)
        {
            return Current != null && Current.SkippedTasks != null && Current.SkippedTasks.Contains(taskId);
        }

        public static void AddSkippedTask(string taskId)
        {
            if (Current == null)
            {
                return;
            }

            if (Current.SkippedTasks == null)
            {
                Current.SkippedTasks = new List<string>();
            }
            Current.SkippedTasks.Add(taskId);
            _localChanges++;
        }

        private static string ListClientMods()
        {
            List<string> mods = new List<string>();
            if (Patches.Skipper.Installed)
            {
                mods.Add(Plugin.TaskSkipTokens.Value ? "Skipper" : "TaskSkipOff");
            }

            return JsonConvert.SerializeObject(new Dictionary<string, object> { { "mods", mods } });
        }

        internal static void ReportClientMods()
        {
            try
            {
                RequestHandler.PostJson(MODS_ROUTE, ListClientMods());
            }
            catch (Exception error)
            {
                Plugin.Log.LogWarning("could not report client mods: " + error.Message);
            }
        }

        public static void LoadOnce()
        {
            if (Current != null || _loadTried)
            {
                return;
            }

            _loadTried = true;
            ReportClientMods();
            try
            {
                StateSnapshot snapshot = Read(RequestHandler.GetJson(ROUTE));
                if (snapshot != null)
                {
                    Use(snapshot);
                }
            }
            catch (Exception error)
            {
                WarnUnreachable(error);
            }
        }

        public static void Refresh()
        {
            ExpansionStoreClient.Refresh();
            _clientMods = ListClientMods();
            _fetchAgain = true;
            if (Interlocked.Exchange(ref _fetching, 1) == 1)
            {
                return;
            }

            Task.Run(Fetch);
        }

        private static async Task Fetch()
        {
            do
            {
                try
                {
                    while (_fetchAgain)
                    {
                        _fetchAgain = false;
                        int localChanges = _localChanges;
                        await RequestHandler.PostJsonAsync(MODS_ROUTE, _clientMods);
                        StateSnapshot snapshot = Read(await RequestHandler.GetJsonAsync(ROUTE));
                        if (snapshot != null)
                        {
                            ExpansionStoreClient.RunOnMainThread(() => Apply(snapshot, localChanges));
                        }
                    }
                }
                catch (Exception error)
                {
                    WarnUnreachable(error);
                }
                finally
                {
                    Interlocked.Exchange(ref _fetching, 0);
                }
            } while (_fetchAgain && Interlocked.Exchange(ref _fetching, 1) == 0);
        }

        private static StateSnapshot Read(string json)
        {
            StateSnapshot snapshot = JsonConvert.DeserializeObject<StateSnapshot>(json);
            if (snapshot == null)
            {
                Plugin.Log.LogWarning("server state came back empty, keeping what we had");
                return null;
            }

            if (!snapshot.Ok)
            {
                Plugin.Log.LogWarning("server couldn't build state: " + snapshot.Error);
                return null;
            }

            return snapshot;
        }

        private static void Apply(StateSnapshot snapshot, int localChanges)
        {
            if (localChanges != _localChanges)
            {
                Refresh();
                return;
            }

            Use(snapshot);
            Store.ExpansionsButton.RefreshAll();
        }

        private static void Use(StateSnapshot snapshot)
        {
            Current = snapshot;
            Plugin.ShowDebugSettings(snapshot.Debug);
        }

        private static void WarnUnreachable(Exception error)
        {
            Plugin.Log.LogWarning("could not reach " + ROUTE + " (is the server mod installed?): " + error.Message);
        }
    }
}
