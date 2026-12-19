using System;
using BepInEx.Configuration;
using Newtonsoft.Json;
using SPT.Common.Http;
using UnityEngine;

namespace ExpansionStore
{
    public static class TarCoinGrant
    {
        private const string ROUTE = "/expansionstore/debug/grant";

        private static string _amountText;
        private static string _status = "";

        private class GrantResult
        {
            [JsonProperty("ok")]
            public bool Ok { get; set; }

            [JsonProperty("error")]
            public string Error { get; set; }

            [JsonProperty("message")]
            public string Message { get; set; }

            [JsonProperty("balance")]
            public long Balance { get; set; }
        }

        public static void Draw(ConfigEntryBase entry)
        {
            ConfigEntry<int> amountEntry = (ConfigEntry<int>)entry;
            if (_amountText == null)
            {
                _amountText = amountEntry.Value.ToString();
            }

            GUILayout.BeginVertical();
            GUILayout.BeginHorizontal();

            _amountText = GUILayout.TextField(_amountText, GUILayout.Width(90));

            if (GUILayout.Button("Grant", GUILayout.ExpandWidth(false)))
            {
                int amount;
                if (int.TryParse(_amountText, out amount) && amount > 0)
                {
                    amountEntry.Value = amount;
                    Grant(amount);
                }
                else
                {
                    _status = "Type a whole number above 0";
                }
            }

            GUILayout.EndHorizontal();

            if (_status.Length > 0)
            {
                GUILayout.Label(_status);
            }

            GUILayout.EndVertical();
        }

        private static void Grant(int amount)
        {
            try
            {
                string json = RequestHandler.PostJson(ROUTE, "{\"amount\":" + amount + "}");
                GrantResult result = JsonConvert.DeserializeObject<GrantResult>(json);

                if (result == null)
                {
                    _status = "No answer. Is the server mod installed and up to date?";
                    return;
                }

                if (!result.Ok)
                {
                    _status = "Refused: " + result.Message;
                    return;
                }

                _status = "Granted " + amount.ToString("N0") + ", balance " + result.Balance.ToString("N0");
                Plugin.Log.LogInfo("debug grant: " + _status);

                ServerState.Refresh();
            }
            catch (Exception error)
            {
                _status = "Failed: " + error.Message;
                Plugin.Log.LogWarning("debug grant failed: " + error);
            }
        }
    }
}
