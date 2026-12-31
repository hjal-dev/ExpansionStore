using System;
using System.Collections.Generic;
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

        private static bool _loadTried;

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
        }

        internal static void ReportClientMods()
        {
            List<string> mods = new List<string>();
            if (Patches.Skipper.Installed)
            {
                mods.Add(Plugin.TaskSkipTokens.Value ? "Skipper" : "TaskSkipOff");
            }

            try
            {
                RequestHandler.PostJson(
                    "/expansionstore/client/mods",
                    JsonConvert.SerializeObject(new Dictionary<string, object> { { "mods", mods } })
                );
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
            Refresh();
        }

        public static void Refresh()
        {
            ReportClientMods();
            ExpansionStoreClient.Refresh();
            try
            {
                string json = RequestHandler.GetJson(ROUTE);
                StateSnapshot snapshot = JsonConvert.DeserializeObject<StateSnapshot>(json);

                if (snapshot == null)
                {
                    Plugin.Log.LogWarning("server state came back empty, keeping what we had");
                    return;
                }

                if (!snapshot.Ok)
                {
                    Plugin.Log.LogWarning("server couldn't build state: " + snapshot.Error);
                    return;
                }

                Current = snapshot;
                Plugin.ShowDebugSettings(snapshot.Debug);
            }
            catch (Exception error)
            {
                Plugin.Log.LogWarning("could not reach " + ROUTE + " (is the server mod installed?): " + error.Message);
            }
        }
    }
}
