using System;
using System.Collections.Generic;
using System.Reflection;
using Comfort.Common;
using EFT;
using EFT.Communications;
using EFT.Quests;
using EFT.UI;
using HarmonyLib;
using Newtonsoft.Json;
using SPT.Common.Http;
using SPT.Reflection.Patching;
using TMPro;
using UnityEngine;

namespace ExpansionStore.Patches
{
    public class TokenUseResult
    {
        [JsonProperty("ok")]
        public bool Ok;

        [JsonProperty("message")]
        public string Message;

        [JsonProperty("remaining")]
        public int Remaining;

        [JsonProperty("tokens")]
        public Dictionary<string, int> Tokens;
    }

    public static class Skipper
    {
        public const string GUID = "com.terkoiz.skipper";

        public static bool Installed
        {
            get { return BepInEx.Bootstrap.Chainloader.PluginInfos.ContainsKey(GUID); }
        }

        public static bool UsesTokens
        {
            get { return Installed && Plugin.TaskSkipTokens.Value; }
        }
    }

    public class HideSkipperButtonPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(QuestObjectiveView), "Show");
        }

        [PatchPostfix]
        [HarmonyPriority(Priority.Last)]
        public static void Postfix(DefaultUIButton ____handoverButton)
        {
            if (!Skipper.UsesTokens || ____handoverButton == null)
            {
                return;
            }

            Transform parent = ____handoverButton.transform.parent;
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                Transform child = parent.GetChild(i);
                if (child.name == "SkipButton")
                {
                    child.name = "SkipButtonRemoved";
                    child.gameObject.SetActive(false);
                    UnityEngine.Object.Destroy(child.gameObject);
                }
            }
        }
    }

    public class SkippedTaskStaysReadyPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(
                typeof(Quest),
                "CheckForStatusChange",
                new Type[] { typeof(EQuestStatus), typeof(bool), typeof(bool), typeof(bool), typeof(Action<Quest>), typeof(bool) }
            );
        }

        [PatchPrefix]
        public static bool Prefix(Quest __instance, EQuestStatus status)
        {
            if (status != EQuestStatus.AvailableForFinish || __instance.QuestStatus != EQuestStatus.AvailableForFinish)
            {
                return true;
            }

            ServerState.LoadOnce();
            return !ServerState.IsTaskSkipped(__instance.Id);
        }
    }

    public class TaskSkipPatch : ModulePatch
    {
        private const string BUTTON_NAME = "ExpansionStoreSkipTask";
        private const string TOKEN_KIND = "taskSkip";
        private const string TITLE = "Task Skip token";
        private const int TEXT_SIZE = 24;

        private static bool _asking;

        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(QuestView), "ShowButtonBlock");
        }

        [PatchPostfix]
        public static void Postfix(Quest ____quest, DefaultUIButton ____button, DefaultUIButton ____buttonReRoll)
        {
            try
            {
                TokenButton.SetTextSize(____button, TEXT_SIZE);
                TokenButton.SetTextSize(____buttonReRoll, TEXT_SIZE);
                Show(____quest, ____button);
            }
            catch (Exception error)
            {
                Plugin.WarnOnce("couldn't add the SKIP button", error);
            }
        }

        private static void Show(Quest quest, DefaultUIButton complete)
        {
            Transform parent = complete.transform.parent;
            Transform existing = parent.Find(BUTTON_NAME);

            if (!CanSkip(quest))
            {
                if (existing != null)
                {
                    existing.gameObject.SetActive(false);
                }
                return;
            }

            DefaultUIButton skip;
            if (existing != null)
            {
                skip = existing.GetComponent<DefaultUIButton>();
            }
            else
            {
                skip = TokenButton.CreateText(complete, parent, BUTTON_NAME);
                skip.transform.SetSiblingIndex(complete.transform.GetSiblingIndex() + 1);
            }

            int tokens = ServerState.TokenCount(TOKEN_KIND);
            skip.gameObject.SetActive(true);
            skip.SetRawText("Skip", TEXT_SIZE);
            TokenButton.SetTextSize(skip, TEXT_SIZE);
            skip.SetEnabledTooltip("Uses 1 Task Skip token. You have " + tokens, true);
            skip.SetDisabledTooltip("Buy Task Skip tokens in the Expansion Store", true);
            skip.Interactable = tokens > 0;
            skip.OnClick.RemoveAllListeners();
            skip.OnClick.AddListener(
                delegate
                {
                    Ask(quest);
                }
            );
        }

        private static bool CanSkip(Quest quest)
        {
            if (!Skipper.UsesTokens || !ServerState.HasServer || quest == null)
            {
                return false;
            }

            if (quest is DailyQuest || quest.QuestStatus != EQuestStatus.Started)
            {
                return false;
            }

            return !Singleton<GameWorld>.Instantiated || Singleton<GameWorld>.Instance is HideoutGameWorld;
        }

        private static void Ask(Quest quest)
        {
            if (_asking)
            {
                return;
            }

            _asking = true;
            string requestId = Guid.NewGuid().ToString("N");
            string question =
                "Use 1 Task Skip token to finish every objective of this task? You have "
                + ServerState.TokenCount(TOKEN_KIND)
                + ". You get the normal rewards when you complete it, but no TarCoins.";
            ItemUiContext.Instance.ShowMessageWindow(
                question,
                delegate
                {
                    _asking = false;
                    Skip(quest, requestId);
                },
                delegate
                {
                    _asking = false;
                },
                TITLE,
                0f,
                false,
                TextAlignmentOptions.Center
            );
        }

        private static void Skip(Quest quest, string requestId)
        {
            if (quest.QuestStatus != EQuestStatus.Started)
            {
                return;
            }

            TokenUseResult result = Send(quest.Id, requestId);
            if (result == null)
            {
                NotificationManager.DisplayWarningNotification("Couldn't reach the Expansion Store server");
                return;
            }

            if (!result.Ok)
            {
                NotificationManager.DisplayWarningNotification(result.Message ?? "This task can't be skipped");
                return;
            }

            ServerState.SetTokens(result.Tokens);
            ServerState.AddSkippedTask(quest.Id);

            try
            {
                foreach (Condition objective in quest.Template.Conditions[EQuestStatus.AvailableForFinish])
                {
                    quest.CompletedConditions.Add(objective.id);
                }
                quest.SetStatus(EQuestStatus.AvailableForFinish, true, false);
                NotificationManager.DisplayMessageNotification(
                    "Task skipped, press Complete to hand it in. " + result.Remaining + " Task Skip token(s) left"
                );
            }
            catch (Exception error)
            {
                NotificationManager.DisplayWarningNotification("The task is skipped and saved. Restart the game to see it");
                Plugin.Log.LogError("task skipped on the server but the screen couldn't update: " + error);
            }
        }

        private static TokenUseResult Send(string taskId, string requestId)
        {
            try
            {
                Dictionary<string, string> body = new Dictionary<string, string> { { "taskId", taskId }, { "requestId", requestId } };
                string json = RequestHandler.PostJson("/expansionstore/tasks/skip", JsonConvert.SerializeObject(body));
                return JsonConvert.DeserializeObject<TokenUseResult>(json);
            }
            catch (Exception error)
            {
                Plugin.Log.LogWarning("task skip failed: " + error.Message);
                return null;
            }
        }
    }
}
