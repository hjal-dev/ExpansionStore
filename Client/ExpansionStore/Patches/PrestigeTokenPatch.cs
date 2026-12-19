using System;
using System.Reflection;
using EFT.Prestige;
using EFT.Quests;
using EFT.UI;
using EFT.UI.Prestige;
using HarmonyLib;
using Newtonsoft.Json;
using SPT.Common.Http;
using SPT.Reflection.Patching;
using TMPro;
using UnityEngine;

namespace ExpansionStore.Patches
{
    public class PrestigeTokenPatch : ModulePatch
    {
        private const string BUTTON_NAME = "ExpansionStorePrestigeToken";
        private const string TOKEN_KIND = "prestige";

        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(PrestigeScreen), "UpdateClaimButton");
        }

        [PatchPostfix]
        public static void Postfix(
            PrestigeScreen __instance,
            PrestigeLevel prestige,
            DefaultUiButtonNewStyle ____obtainPrestige,
            PrestigeTemplate ____nextPrestige,
            PrestigeController ____prestigeController,
            TMP_Text ____obtainErrorField
        )
        {
            try
            {
                if (____obtainPrestige == null)
                {
                    return;
                }

                Transform parent = ____obtainPrestige.transform.parent;
                Transform existing = parent.Find(BUTTON_NAME);
                DefaultUiButtonNewStyle button;
                if (existing != null)
                {
                    button = existing.GetComponent<DefaultUiButtonNewStyle>();
                }
                else
                {
                    GameObject clone = UnityEngine.Object.Instantiate(____obtainPrestige.gameObject, parent, false);
                    clone.name = BUTTON_NAME;
                    button = clone.GetComponent<DefaultUiButtonNewStyle>();
                    PrestigeScreen screen = __instance;
                    button.OnClick.Subscribe(
                        delegate
                        {
                            OnClicked(screen);
                        }
                    );
                }

                int tokens = ServerState.TokenCount(TOKEN_KIND);
                bool show =
                    tokens > 0
                    && prestige.QuestStatus != EQuestStatus.Success
                    && prestige.Template == ____nextPrestige
                    && ____prestigeController != null
                    && ____prestigeController.CanUpgrade;

                button.gameObject.SetActive(show);
                if (show)
                {
                    bool gameButtonShown = ____obtainPrestige.gameObject.activeSelf;
                    RectTransform rect = button.GetComponent<RectTransform>();
                    RectTransform source = ____obtainPrestige.GetComponent<RectTransform>();
                    float offset = gameButtonShown ? source.rect.width + 12f : 0f;
                    rect.anchoredPosition = source.anchoredPosition + new Vector2(offset, 0f);
                    button.transform.SetAsLastSibling();
                    button.SetLabel("USE TOKEN (" + tokens + ")");
                    button.SetAvailability(true, null);
                    if (!gameButtonShown && ____obtainErrorField != null)
                    {
                        ____obtainErrorField.text = string.Empty;
                    }
                }
            }
            catch (Exception error)
            {
                Plugin.WarnOnce("couldn't add the prestige token button", error);
            }
        }

        private static void OnClicked(PrestigeScreen screen)
        {
            int tokens = ServerState.TokenCount(TOKEN_KIND);
            if (tokens <= 0)
            {
                return;
            }

            string question =
                "Use 1 Prestige token? You don't need to meet the unlock conditions.\n\n"
                + "Your level, tasks and hideout are reset. Your whole stash arrives in your messages. "
                + "On the item transfer step, just press Next.";
            ItemUiContext.Instance.ShowMessageWindow(
                question,
                delegate
                {
                    Arm(screen);
                },
                delegate { },
                "Prestige token",
                0f,
                false,
                TextAlignmentOptions.Center
            );
        }

        private static void Arm(PrestigeScreen screen)
        {
            TokenUseResult result;
            try
            {
                string json = RequestHandler.PostJson("/expansionstore/prestige/arm", "{}");
                result = JsonConvert.DeserializeObject<TokenUseResult>(json);
            }
            catch (Exception error)
            {
                EFT.Communications.NotificationManager.DisplayWarningNotification("Couldn't reach the Expansion Store server");
                Plugin.Log.LogWarning("prestige arm failed: " + error.Message);
                return;
            }

            if (result == null || !result.Ok)
            {
                EFT.Communications.NotificationManager.DisplayWarningNotification(
                    result != null && result.Message != null ? result.Message : "The Prestige token couldn't be used"
                );
                return;
            }

            screen.ObtainPrestigeHandler();
        }
    }
}
