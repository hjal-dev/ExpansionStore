using System;
using BepInEx.Configuration;
using Newtonsoft.Json;
using SPT.Common.Http;
using UnityEngine;

namespace ExpansionStore
{
    public static class TarCoinReset
    {
        private const string ROUTE = "/expansionstore/balance/reset";

        private static bool _asking;
        private static string _status = "";

        public static void Draw(ConfigEntryBase entry)
        {
            GUILayout.BeginVertical();

            if (_asking)
            {
                DrawQuestion();
            }
            else if (GUILayout.Button("Reset to 0", GUILayout.ExpandWidth(false)))
            {
                _asking = true;
                _status = "";
            }

            if (_status.Length > 0)
            {
                GUILayout.Label(_status);
            }

            GUILayout.EndVertical();
        }

        private static void DrawQuestion()
        {
            GUILayout.Label("Are you sure? You lose all your TarCoins, and this can't be undone.");
            GUILayout.BeginHorizontal();

            if (GUILayout.Button("Yes, reset", GUILayout.ExpandWidth(false)))
            {
                _asking = false;
                ResetBalance();
            }

            if (GUILayout.Button("Cancel", GUILayout.ExpandWidth(false)))
            {
                _asking = false;
            }

            GUILayout.EndHorizontal();
        }

        private static void ResetBalance()
        {
            try
            {
                string json = RequestHandler.PostJson(ROUTE, "{}");
                BalanceResult result = JsonConvert.DeserializeObject<BalanceResult>(json);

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

                _status = "Done, you have " + result.Balance.ToString("N0") + " TarCoins";
                ServerState.Refresh();
            }
            catch (Exception error)
            {
                _status = "Failed: " + error.Message;
                Plugin.Log.LogWarning("couldn't reset the TarCoins: " + error);
            }
        }
    }
}
