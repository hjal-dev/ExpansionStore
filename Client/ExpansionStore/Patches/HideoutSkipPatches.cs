using System;
using System.Collections.Generic;
using System.Reflection;
using EFT;
using EFT.Hideout;
using EFT.UI;
using HarmonyLib;
using Newtonsoft.Json;
using SPT.Reflection.Patching;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ExpansionStore.Patches
{
    public class HideoutSkipResult
    {
        [JsonProperty("ok")]
        public bool Ok;

        [JsonProperty("error")]
        public string Error;

        [JsonProperty("message")]
        public string Message;

        [JsonProperty("remaining")]
        public int Remaining;

        [JsonProperty("cost")]
        public int Cost;

        [JsonProperty("secondsLeft")]
        public long SecondsLeft;

        [JsonProperty("tokens")]
        public Dictionary<string, int> Tokens;
    }

    public static class HideoutSkipClient
    {
        private static bool _busy;

        private static void Send(string kind, int area, string recipeId, bool quote, string requestId, Action<HideoutSkipResult> onAnswer)
        {
            Dictionary<string, object> body = new Dictionary<string, object>
            {
                { "kind", kind },
                { "area", area },
                { "recipeId", recipeId },
                { "quote", quote },
                { "requestId", requestId },
            };

            _busy = true;
            ServerRequest.Send<HideoutSkipResult>(
                "/expansionstore/hideout/skip",
                body,
                "hideout skip request failed",
                delegate(HideoutSkipResult result)
                {
                    _busy = false;
                    onAnswer(result);
                }
            );
        }

        public static string Duration(long seconds)
        {
            TimeSpan span = TimeSpan.FromSeconds(seconds);
            if (span.TotalHours >= 1)
            {
                return (int)span.TotalHours + "h " + span.Minutes + "m";
            }

            return span.Minutes + "m " + span.Seconds + "s";
        }

        public static void Ask(DefaultUIButton button, string kind, string tokenName, int area, string recipeId, Action onSkipped)
        {
            if (_busy)
            {
                return;
            }

            Send(
                kind,
                area,
                recipeId,
                true,
                null,
                delegate(HideoutSkipResult quote)
                {
                    if (button != null && button.isActiveAndEnabled)
                    {
                        ShowQuestion(quote, kind, tokenName, area, recipeId, onSkipped);
                    }
                }
            );
        }

        private static void ShowQuestion(
            HideoutSkipResult quote,
            string kind,
            string tokenName,
            int area,
            string recipeId,
            Action onSkipped
        )
        {
            if (quote == null)
            {
                EFT.Communications.NotificationManager.DisplayWarningNotification("Couldn't reach the Expansion Store server");
                return;
            }

            if (!quote.Ok)
            {
                EFT.Communications.NotificationManager.DisplayWarningNotification(quote.Message ?? "This can't be skipped");
                return;
            }

            if (quote.Remaining < quote.Cost)
            {
                EFT.Communications.NotificationManager.DisplayWarningNotification(
                    "This needs " + quote.Cost + " " + tokenName + "(s), you have " + quote.Remaining
                );
                return;
            }

            string question =
                "Use "
                + quote.Cost
                + " "
                + tokenName
                + "(s) to finish now? "
                + Duration(quote.SecondsLeft)
                + " left, you have "
                + quote.Remaining
                + ".";
            string requestId = Guid.NewGuid().ToString("N");
            ItemUiContext.Instance.ShowMessageWindow(
                question,
                delegate
                {
                    Send(
                        kind,
                        area,
                        recipeId,
                        false,
                        requestId,
                        delegate(HideoutSkipResult result)
                        {
                            Finish(result, tokenName, onSkipped);
                        }
                    );
                },
                delegate { },
                tokenName,
                0f,
                false,
                TextAlignmentOptions.Center
            );
        }

        private static void Finish(HideoutSkipResult result, string tokenName, Action onSkipped)
        {
            if (result == null || !result.Ok)
            {
                EFT.Communications.NotificationManager.DisplayWarningNotification(
                    result != null && result.Message != null ? result.Message : "The skip didn't go through"
                );
                return;
            }

            ServerState.SetTokens(result.Tokens);
            try
            {
                onSkipped();
                EFT.Communications.NotificationManager.DisplayMessageNotification(
                    "Skipped, " + result.Remaining + " " + tokenName + "(s) left"
                );
            }
            catch (Exception error)
            {
                EFT.Communications.NotificationManager.DisplayWarningNotification("Skipped on the server. Log in again to see it");
                Plugin.Log.LogError("skip applied on the server but the screen couldn't update: " + error);
            }
        }
    }

    public class UpgradeSkipPatch : ModulePatch
    {
        private const string BUTTON_NAME = "ExpansionStoreUpgradeSkip";

        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(AreaScreenSubstrate), "method_5");
        }

        [PatchPostfix]
        public static void Postfix(DefaultUIButton ____actionButton, LayoutElement ____contentLayout, AreaData ____dataToShow)
        {
            try
            {
                if (____actionButton == null || ____contentLayout == null || ____dataToShow == null)
                {
                    return;
                }

                Transform parent = ____contentLayout.transform;
                Transform existing = parent.Find(BUTTON_NAME);
                if (!IsBuilding(____dataToShow))
                {
                    if (existing != null)
                    {
                        existing.gameObject.SetActive(false);
                    }
                    return;
                }

                DefaultUIButton button;
                if (existing != null)
                {
                    button = existing.GetComponent<DefaultUIButton>();
                }
                else
                {
                    button = TokenButton.Create(____actionButton, parent, BUTTON_NAME, "UpgradeSkip_Icon", 80f);
                    button.GetComponent<LayoutElement>().ignoreLayout = true;
                    RectTransform place = button.GetComponent<RectTransform>();
                    place.anchorMin = new Vector2(1f, 0f);
                    place.anchorMax = new Vector2(1f, 0f);
                    place.pivot = new Vector2(1f, 0f);
                    place.anchoredPosition = new Vector2(-20f, 0f);
                }

                TokenButton.Show(
                    button,
                    ServerState.TokenCount("upgradeSkip"),
                    "Skip upgrade. Uses Upgrade Skip tokens",
                    "Skip upgrade. Buy Upgrade Skip tokens in the Expansion Store"
                );
                button.OnClick.RemoveAllListeners();
                AreaData area = ____dataToShow;
                button.OnClick.AddListener(
                    delegate
                    {
                        HideoutSkipClient.Ask(
                            button,
                            "upgradeSkip",
                            "Upgrade Skip token",
                            (int)area.Template.Type,
                            null,
                            delegate
                            {
                                if (IsBuilding(area))
                                {
                                    System.Threading.Tasks.Task finish = area.InitConstructing(DateTimeExtensions.UtcNowUnixInt, false);
                                }
                            }
                        );
                    }
                );
            }
            catch (Exception error)
            {
                Plugin.WarnOnce("couldn't add the upgrade skip button", error);
            }
        }

        private static bool IsBuilding(AreaData area)
        {
            EAreaStatus status = area.Status;
            return status == EAreaStatus.Constructing || status == EAreaStatus.Upgrading || status == EAreaStatus.AutoUpgrading;
        }
    }

    public class CraftSkipPatch : ModulePatch
    {
        private const string BUTTON_NAME = "ExpansionStoreCraftSkip";

        private static readonly HashSet<EAreaType> NoSkip = new HashSet<EAreaType>
        {
            EAreaType.WaterCollector,
            EAreaType.ScavCase,
            EAreaType.BitcoinFarm,
            EAreaType.CircleOfCultists,
        };

        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(ProduceView), "UpdateButtonsActiveness");
        }

        [PatchPostfix]
        public static void Postfix(ProduceView __instance, DefaultUIButton ____startButton)
        {
            try
            {
                if (____startButton == null || __instance.Scheme == null || __instance.Producer == null)
                {
                    return;
                }

                string recipeId = __instance.Scheme._id;
                EAreaType areaType = (EAreaType)__instance.Scheme.areaType;
                ProducingItemController producing;
                bool running =
                    __instance.Producer.ProducingItems.TryGetValue(recipeId, out producing)
                    && producing.Progress < 1.0
                    && !__instance.Scheme.continuous
                    && !NoSkip.Contains(areaType);

                Transform parent = ____startButton.transform.parent;
                Transform existing = parent.Find(BUTTON_NAME);
                if (!running)
                {
                    if (existing != null)
                    {
                        existing.gameObject.SetActive(false);
                    }
                    return;
                }

                DefaultUIButton button;
                if (existing != null)
                {
                    button = existing.GetComponent<DefaultUIButton>();
                }
                else
                {
                    button = TokenButton.Create(____startButton, parent, BUTTON_NAME, "CraftSkip_Icon", 70f);
                }

                button.transform.SetAsLastSibling();
                TokenButton.Show(
                    button,
                    ServerState.TokenCount("craftSkip"),
                    "Skip craft. Uses Craft Skip tokens",
                    "Skip craft. Buy Craft Skip tokens in the Expansion Store"
                );
                button.OnClick.RemoveAllListeners();
                ItemsProducerBase producer = __instance.Producer;
                button.OnClick.AddListener(
                    delegate
                    {
                        HideoutSkipClient.Ask(
                            button,
                            "craftSkip",
                            "Craft Skip token",
                            (int)areaType,
                            recipeId,
                            delegate
                            {
                                ProducingItemController controller;
                                if (producer.ProducingItems.TryGetValue(recipeId, out controller))
                                {
                                    controller._producingProcess.Progress = 1.0;
                                    controller._producingProcess.UpdateEndTime();
                                }
                            }
                        );
                    }
                );
            }
            catch (Exception error)
            {
                Plugin.WarnOnce("couldn't add the craft skip button", error);
            }
        }
    }
}
