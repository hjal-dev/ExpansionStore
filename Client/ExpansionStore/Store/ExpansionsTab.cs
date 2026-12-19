using System;
using EFT.UI;
using UnityEngine;
using UnityEngine.UI;

namespace ExpansionStore.Store
{
    public static class ExpansionsTab
    {
        private const string TABS_PATH = "Preloader UI/Preloader UI/BottomPanel/Content/TaskBar/Tabs";
        private const string OBJECT_NAME = "ExpansionStore_Expansions";

        public static void Create()
        {
            GameObject tabs = GameObject.Find(TABS_PATH);
            if (tabs == null)
            {
                Plugin.Log.LogWarning("toolbar not found at " + TABS_PATH + ", no EXPANSIONS tab");
                return;
            }

            if (tabs.transform.Find(OBJECT_NAME) != null)
            {
                return;
            }

            Transform flea = tabs.transform.Find("FleaMarket");
            if (flea == null)
            {
                Plugin.Log.LogWarning("no FleaMarket tab to copy, no EXPANSIONS tab");
                return;
            }

            GameObject tab = UnityEngine.Object.Instantiate(flea.gameObject, tabs.transform, false);
            tab.name = OBJECT_NAME;
            PlaceBeforeSettings(tabs.transform, tab.transform);

            HoverTooltipArea tooltip = tab.GetComponent<HoverTooltipArea>();
            if (tooltip != null)
            {
                UnityEngine.Object.Destroy(tooltip);
            }

            LocalizedText label = tab.GetComponentInChildren<LocalizedText>(true);
            if (label != null)
            {
                label.LocalizationKey = "";
                label.SetLabelText("EXPANSIONS");
            }

            AnimatedToggle toggle = tab.GetComponentInChildren<AnimatedToggle>(true);
            if (toggle == null)
            {
                Plugin.Log.LogWarning("cloned tab has no toggle, removing it");
                UnityEngine.Object.Destroy(tab);
                return;
            }

            toggle.group = null;
            toggle.interactable = true;
            toggle.isOn = false;
            toggle.onValueChanged.AddListener(
                delegate(bool on)
                {
                    if (on)
                    {
                        toggle.isOn = false;
                    }
                }
            );

            toggle.gameObject.AddComponent<OpenStoreOnClick>();

            foreach (CanvasGroup group in tab.GetComponentsInChildren<CanvasGroup>(true))
            {
                group.interactable = true;
                group.blocksRaycasts = true;
            }

            SwapIcon(toggle);
        }

        private static void PlaceBeforeSettings(Transform tabs, Transform tab)
        {
            tab.SetAsLastSibling();

            foreach (Transform child in tabs)
            {
                if (child != tab && child.name.IndexOf("Settings", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    tab.SetSiblingIndex(child.GetSiblingIndex());
                    return;
                }
            }
        }

        private static void SwapIcon(AnimatedToggle toggle)
        {
            ExpansionsTabColors colors = toggle.gameObject.AddComponent<ExpansionsTabColors>();
            colors.Background = toggle.GetComponent<Image>();

            Transform text = toggle.transform.Find("Text");
            if (text != null)
            {
                colors.Label = text.GetComponent<TMPro.TMP_Text>();
            }

            Transform iconObject = toggle.transform.Find("Icon");
            if (iconObject == null)
            {
                Plugin.Log.LogWarning("toolbar tab has no Icon child, keeping the Flea Market icon");
                return;
            }

            Image icon = iconObject.GetComponent<Image>();
            Sprite footerIcon = EmbeddedAssets.Sprite("EFT_ExpansionsHub_Footer_Icon");
            if (icon == null || footerIcon == null)
            {
                Plugin.Log.LogWarning("couldn't swap the toolbar tab icon");
                return;
            }

            icon.sprite = footerIcon;
            icon.overrideSprite = null;
            icon.preserveAspect = true;
            colors.Icon = icon;
        }
    }
}
