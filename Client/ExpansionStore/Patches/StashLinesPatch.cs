using System;
using System.Reflection;
using EFT.UI;
using ExpansionStore.Store;
using HarmonyLib;
using SPT.Reflection.Patching;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ExpansionStore.Patches
{
    public class StashLinesPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(
                typeof(InventoryScreen),
                nameof(InventoryScreen.Show),
                new Type[] { typeof(InventoryScreen.InventoryScreenController) }
            );
        }

        [PatchPostfix]
        public static void Postfix(InventoryScreen __instance, InventoryScreen.InventoryScreenController controller)
        {
            try
            {
                if (__instance._simpleStashPanel != null)
                {
                    StashLinesShortcut.Show(__instance._simpleStashPanel, controller);
                }
            }
            catch (Exception error)
            {
                Plugin.WarnOnce("couldn't add the stash lines shortcut", error);
            }
        }
    }

    public class StashLinesShortcut : MonoBehaviour, IPointerClickHandler
    {
        private const string ObjectName = "ExpansionStore_StashLines";
        private bool _matching;

        public static void Show(SimpleStashPanel panel, InventoryScreen.InventoryScreenController controller)
        {
            if (panel._searchTab == null || !(panel._searchTab.transform is RectTransform search) || search.parent == null)
            {
                return;
            }

            Transform existing = search.Find(ObjectName);
            if (existing != null)
            {
                existing.GetComponent<StashLinesShortcut>().SetController(controller);
                return;
            }

            Image badge = Ui.Panel(ObjectName, search, new Color32(215, 164, 64, 255));
            RectTransform rect = badge.rectTransform;
            rect.anchorMin = new Vector2(0f, 0.5f);
            rect.anchorMax = rect.anchorMin;
            rect.pivot = new Vector2(1f, 0.5f);
            rect.anchoredPosition = new Vector2(-4f, 0f);
            rect.sizeDelta = new Vector2(34f, 23f);
            badge.raycastTarget = true;

            Ui.FindFont();
            Image icon = Ui.Panel("Store", rect, Color.black);
            icon.sprite = EmbeddedAssets.Sprite("EFT_ExpansionsHub_Footer_Icon");
            icon.enabled = icon.sprite != null;
            icon.preserveAspect = true;
            Ui.Fill(icon.rectTransform, 3f, 3f, 14f, 3f);
            TextMeshProUGUI plus = Ui.Text("Plus", rect, "+", 22f, Color.black, TextAlignmentOptions.Center);
            Ui.Fill(plus.rectTransform, 15f, 0f, 1f, 0f);

            StashLinesShortcut shortcut = badge.gameObject.AddComponent<StashLinesShortcut>();
            shortcut.SetController(controller);
            HoverTooltipArea tooltip = badge.gameObject.AddComponent<HoverTooltipArea>();
            tooltip.SetMessageText(shortcut.Tooltip);
        }

        private void SetController(InventoryScreen.InventoryScreenController controller)
        {
            _matching = controller is InventoryScreen.MatchmakingInventoryScreenController;
            gameObject.SetActive(_matching || controller is InventoryScreen.LobbyInventoryScreenController);
            GetComponent<Image>().color = _matching ? new Color32(128, 111, 63, 255) : new Color32(215, 164, 64, 255);
        }

        private string Tooltip()
        {
            if (_matching)
            {
                return "Unavailable during matching";
            }

            int? remaining = ServerState.Current?.StashLinesRemaining;
            return "Purchase in the Expansion Hub\nStash lines\n"
                + (remaining.HasValue ? "Available for purchase: " + remaining.Value : "Availability unavailable");
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!_matching && !StoreLauncher.InRaid && eventData.button == PointerEventData.InputButton.Left)
            {
                StoreLauncher.OpenStash();
            }
        }
    }
}
