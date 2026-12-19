using EFT.UI;
using ExpansionStore.Store;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ExpansionStore.Patches
{
    public class TokenIconColor : MonoBehaviour
    {
        public Image Icon;
        public TextMeshProUGUI Count;

        private void LateUpdate()
        {
            if (Icon.color != Count.color)
            {
                Icon.color = Count.color;
            }
        }
    }

    public static class TokenButton
    {
        private const int COUNT_SIZE = 16;
        private const float HEIGHT = 50f;
        private const float ICON_SIZE = 28f;

        public static DefaultUIButton Create(DefaultUIButton source, Transform parent, string name, string iconName, float width)
        {
            DefaultUIButton button = UnityEngine.Object.Instantiate(source, parent, false);
            button.name = name;
            button.enabled = true;
            button.SetIcon(null);
            RemoveUiFixesListener(button);
            SetSize(button, width);
            PlaceCount(button);
            AddIcon(button, iconName);
            return button;
        }

        public static void Show(DefaultUIButton button, int tokens, string tooltip, string noTokensTooltip)
        {
            button.gameObject.SetActive(true);
            button.SetRawText(tokens.ToString(), COUNT_SIZE);
            button.SetEnabledTooltip(tooltip, true);
            button.SetDisabledTooltip(noTokensTooltip, true);
            button.Interactable = tokens > 0;
        }

        public static DefaultUIButton CreateText(DefaultUIButton source, Transform parent, string name)
        {
            DefaultUIButton button = UnityEngine.Object.Instantiate(source, parent, false);
            button.name = name;
            button.enabled = true;
            button.SetIcon(null);
            RemoveUiFixesListener(button);
            return button;
        }

        public static void SetTextSize(DefaultUIButton button, int size)
        {
            button._headerLabel.enableAutoSizing = false;
            button._headerLabel.overflowMode = TextOverflowModes.Overflow;
            button.SetText(button._text, size, button._rawText);
        }

        private static void RemoveUiFixesListener(DefaultUIButton button)
        {
            foreach (MonoBehaviour part in button.GetComponents<MonoBehaviour>())
            {
                if (part != null && part.GetType().FullName == "UIFixes.QuestKeysPatches+ButtonListener")
                {
                    part.enabled = false;
                    UnityEngine.Object.Destroy(part);
                }
            }
        }

        private static void SetSize(DefaultUIButton button, float width)
        {
            HorizontalLayoutGroup row = button.GetComponent<HorizontalLayoutGroup>();
            if (row != null)
            {
                row.enabled = false;
            }

            button._minWidth = width;
            LayoutElement layout = button.GetComponent<LayoutElement>();
            if (layout == null)
            {
                layout = button.gameObject.AddComponent<LayoutElement>();
            }
            layout.minWidth = width;
            layout.preferredWidth = width;
            layout.minHeight = HEIGHT;
            layout.preferredHeight = HEIGHT;
            button.GetComponent<RectTransform>().sizeDelta = new Vector2(width, HEIGHT);
        }

        private static void PlaceCount(DefaultUIButton button)
        {
            RectTransform area = button._sizeLabel.rectTransform;
            area.anchorMin = Vector2.zero;
            area.anchorMax = Vector2.one;
            area.offsetMin = Vector2.zero;
            area.offsetMax = Vector2.zero;

            TextMeshProUGUI count = button._headerLabel;
            count.enableAutoSizing = false;
            count.alignment = TextAlignmentOptions.Center;
            RectTransform countArea = count.rectTransform;
            countArea.anchorMin = new Vector2(0f, 0f);
            countArea.anchorMax = new Vector2(1f, 0f);
            countArea.pivot = new Vector2(0.5f, 0f);
            countArea.anchoredPosition = new Vector2(0f, 1f);
            countArea.sizeDelta = new Vector2(0f, 18f);
        }

        private static void AddIcon(DefaultUIButton button, string iconName)
        {
            GameObject holder = new GameObject("TokenIcon", typeof(RectTransform), typeof(Image));
            RectTransform iconArea = holder.GetComponent<RectTransform>();
            iconArea.SetParent(button.transform, false);
            iconArea.anchorMin = new Vector2(0.5f, 1f);
            iconArea.anchorMax = new Vector2(0.5f, 1f);
            iconArea.pivot = new Vector2(0.5f, 1f);
            iconArea.anchoredPosition = new Vector2(0f, -2f);
            iconArea.sizeDelta = new Vector2(ICON_SIZE, ICON_SIZE);

            Image icon = holder.GetComponent<Image>();
            icon.sprite = EmbeddedAssets.Sprite(iconName);
            icon.preserveAspect = true;
            icon.raycastTarget = false;

            TokenIconColor color = holder.AddComponent<TokenIconColor>();
            color.Icon = icon;
            color.Count = button._headerLabel;
        }
    }
}
