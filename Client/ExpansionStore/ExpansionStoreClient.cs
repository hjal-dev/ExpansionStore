using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using SPT.Common.Http;

namespace ExpansionStore
{
    public class TokenResult
    {
        [JsonProperty("ok")]
        public bool Ok { get; internal set; }

        [JsonProperty("error")]
        public string Error { get; internal set; } = "";

        [JsonProperty("message")]
        public string Message { get; internal set; } = "";

        [JsonProperty("tokens")]
        internal Dictionary<string, int> Tokens { get; set; }
    }

    public static class ExpansionStoreClient
    {
        private class ClientState
        {
            [JsonProperty("ok")]
            public bool Ok;

            [JsonProperty("apiVersion")]
            public int ApiVersion;

            [JsonProperty("cards")]
            public Dictionary<string, List<string>> Cards;

            [JsonProperty("tokens")]
            public Dictionary<string, int> Tokens;
        }

        private const string STATE_ROUTE = "/expansionstore/client/state";
        private const string TOKEN_ROUTE = "/expansionstore/client/token";

        private static readonly ConcurrentQueue<Action> _mainThread = new ConcurrentQueue<Action>();
        private static volatile ClientState _state;
        private static int _fetching;
        private static volatile bool _fetchAgain;

        public static event Action Changed;

        public static event Action<string, string> CardUnlocked;

        public static bool IsReady
        {
            get { return _state != null; }
        }

        public static int ApiVersion
        {
            get
            {
                ClientState state = _state;
                return state == null ? 0 : state.ApiVersion;
            }
        }

        public static bool Owns(string addonId, string cardId)
        {
            return Has(_state, addonId, cardId);
        }

        public static bool IsTaskSkipped(string taskId)
        {
            return ServerState.IsTaskSkipped(taskId);
        }

        public static int GetTokens(string tokenId)
        {
            ClientState state = _state;
            if (state == null || tokenId == null)
            {
                return 0;
            }

            state.Tokens.TryGetValue(tokenId, out int count);
            return count;
        }

        public static void UseToken(string tokenId, int count, Action<TokenResult> onDone)
        {
            string requestId = Guid.NewGuid().ToString("N");
            Task.Run(() => SendUse(tokenId, count, requestId, onDone));
        }

        public static void Refresh()
        {
            _fetchAgain = true;
            if (Interlocked.Exchange(ref _fetching, 1) == 1)
            {
                return;
            }

            Task.Run(Fetch);
        }

        internal static void RunOnMainThread(Action action)
        {
            _mainThread.Enqueue(action);
        }

        internal static void RunWaiting()
        {
            while (_mainThread.TryDequeue(out Action action))
            {
                action();
            }
        }

        private static bool Has(ClientState state, string addonId, string cardId)
        {
            if (state == null || addonId == null || cardId == null)
            {
                return false;
            }

            return state.Cards.TryGetValue(addonId, out List<string> cards) && cards.Contains(cardId);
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
                        string json = await RequestHandler.PostJsonAsync(STATE_ROUTE, "{}");
                        ClientState state = JsonConvert.DeserializeObject<ClientState>(json);
                        if (state != null && state.Ok)
                        {
                            state.Cards = state.Cards ?? new Dictionary<string, List<string>>();
                            state.Tokens = state.Tokens ?? new Dictionary<string, int>();
                            _mainThread.Enqueue(() => Apply(state));
                        }
                    }
                }
                catch (Exception error)
                {
                    Plugin.Log.LogWarning("couldn't read cards and tokens for other plugins: " + error.Message);
                }
                finally
                {
                    Interlocked.Exchange(ref _fetching, 0);
                }
            } while (_fetchAgain && Interlocked.Exchange(ref _fetching, 1) == 0);
        }

        private static void Apply(ClientState state)
        {
            ClientState before = _state;
            _state = state;

            if (before != null)
            {
                foreach (KeyValuePair<string, List<string>> addon in state.Cards)
                {
                    foreach (string cardId in addon.Value)
                    {
                        if (!Has(before, addon.Key, cardId))
                        {
                            TellUnlocked(addon.Key, cardId);
                        }
                    }
                }
            }

            if (before == null || !IsSame(before, state))
            {
                TellChanged();
            }
        }

        private static bool IsSame(ClientState a, ClientState b)
        {
            return JsonConvert.SerializeObject(a) == JsonConvert.SerializeObject(b);
        }

        private static async Task SendUse(string tokenId, int count, string requestId, Action<TokenResult> onDone)
        {
            TokenResult result = null;
            string body = JsonConvert.SerializeObject(
                new Dictionary<string, object>
                {
                    { "token", tokenId },
                    { "count", count },
                    { "requestId", requestId },
                }
            );

            for (int attempt = 0; attempt < 2 && result == null; attempt++)
            {
                try
                {
                    string json = await RequestHandler.PostJsonAsync(TOKEN_ROUTE, body);
                    result = JsonConvert.DeserializeObject<TokenResult>(json);
                }
                catch (Exception error)
                {
                    Plugin.Log.LogWarning("couldn't use a '" + tokenId + "' token: " + error.Message);
                }
            }

            if (result == null)
            {
                result = new TokenResult();
                result.Error = "no_answer";
                result.Message = "the server didn't answer";
            }

            _mainThread.Enqueue(() => FinishUse(result, onDone));
        }

        private static void FinishUse(TokenResult result, Action<TokenResult> onDone)
        {
            if (result.Ok && result.Tokens != null && _state != null)
            {
                _state.Tokens = result.Tokens;
                TellChanged();
            }

            if (onDone == null)
            {
                return;
            }

            try
            {
                onDone(result);
            }
            catch (Exception error)
            {
                Plugin.Log.LogError("a plugin failed after using a token: " + error);
            }
        }

        private static void TellChanged()
        {
            Action changed = Changed;
            if (changed == null)
            {
                return;
            }

            foreach (Delegate listener in changed.GetInvocationList())
            {
                try
                {
                    ((Action)listener)();
                }
                catch (Exception error)
                {
                    Plugin.Log.LogError("a plugin failed in ExpansionStoreClient.Changed: " + error);
                }
            }
        }

        private static void TellUnlocked(string addonId, string cardId)
        {
            Action<string, string> unlocked = CardUnlocked;
            if (unlocked == null)
            {
                return;
            }

            foreach (Delegate listener in unlocked.GetInvocationList())
            {
                try
                {
                    ((Action<string, string>)listener)(addonId, cardId);
                }
                catch (Exception error)
                {
                    Plugin.Log.LogError("a plugin failed in ExpansionStoreClient.CardUnlocked: " + error);
                }
            }
        }
    }
}
