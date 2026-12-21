using System.Collections.Generic;
using System.Globalization;
using EFT.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ExpansionStore.Store
{
    public static class ExpansionsButton
    {
        private const string OBJECT_NAME = "ExpansionStore_ExpansionsButton";

        private const float BASE_X = 0f;
        private const float BASE_Y = 32f + 12f;

        private static readonly Color Orange = new Color32(0xFF, 0xA8, 0x00, 0xFF);
        private static readonly Color OrangeText = new Color32(0xFF, 0xA8, 0x00, 0xCC);

        private static GameObject _button;
        private static TextMeshProUGUI _balance;
        private static TextMeshProUGUI _label;

        public static void Show(MenuScreen screen)
        {
            if (screen == null)
            {
                return;
            }

            if (_button == null || _button.transform.parent != screen.transform)
            {
                Create(screen);
            }

            Refresh();

            ServerState.Refresh();
            RefreshAll();
            TarCoinNotices.Check();
        }

        private static void Create(MenuScreen screen)
        {
            if (_button != null)
            {
                Object.Destroy(_button);
            }

            Ui.FindFont();

            RectTransform root = Ui.Rect(OBJECT_NAME, screen.transform);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.zero;
            root.pivot = Vector2.zero;
            root.sizeDelta = Vector2.zero;
            _button = root.gameObject;

            root.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            root.gameObject.AddComponent<ExpansionsButtonKeeper>();

            _glows.Clear();
            Image glow = Glow("GlowBackground", root, "Static_glow_PVP", Orange);
            Image glowHover = Glow("GlowBackgroundHover", root, "Hover_glow_Store_PVE", new Color(1f, 1f, 1f, 0f));
            _glows.Add(glow.rectTransform);
            _glows.Add(glowHover.rectTransform);

            RectTransform content = Ui.Rect("Content", root);
            content.anchorMin = Vector2.zero;
            content.anchorMax = Vector2.zero;
            content.pivot = Vector2.zero;
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(218f, 88.4f);
            HorizontalLayoutGroup row = content.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.padding = new RectOffset(10, 0, 0, 10);
            row.spacing = 0f;
            row.childAlignment = TextAnchor.MiddleLeft;
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = false;
            ContentSizeFitter fitWidth = content.gameObject.AddComponent<ContentSizeFitter>();
            fitWidth.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitWidth.verticalFit = ContentSizeFitter.FitMode.Unconstrained;

            RectTransform clickArea = Ui.Rect("ClickHandler", content);
            clickArea.anchorMin = Vector2.zero;
            clickArea.anchorMax = Vector2.one;
            clickArea.offsetMin = Vector2.zero;
            clickArea.offsetMax = Vector2.zero;
            clickArea.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Image hitArea = clickArea.gameObject.AddComponent<Image>();
            hitArea.color = new Color(0f, 0f, 0f, 0f);
            hitArea.raycastTarget = true;

            List<Sprite> frames = LoadFrames();
            RectTransform figureRect = Ui.Rect("PMCanimation", content);
            Image figure = figureRect.gameObject.AddComponent<Image>();
            figure.sprite = frames.Count > 0 ? frames[0] : null;
            figure.color = figure.sprite != null ? Color.white : new Color(1f, 1f, 1f, 0f);
            figure.preserveAspect = true;
            figure.raycastTarget = false;
            LayoutElement figureSize = figureRect.gameObject.AddComponent<LayoutElement>();
            figureSize.minWidth = 60f;
            figureSize.minHeight = 60f;

            RectTransform textGroup = Ui.Rect("TextGroup", content);
            VerticalLayoutGroup column = textGroup.gameObject.AddComponent<VerticalLayoutGroup>();
            column.spacing = 0f;
            column.childAlignment = TextAnchor.MiddleLeft;
            column.childControlWidth = true;
            column.childControlHeight = true;
            column.childForceExpandWidth = false;
            column.childForceExpandHeight = false;

            RectTransform notifications = Ui.Rect("Notifications", textGroup);
            LayoutElement notificationsSize = notifications.gameObject.AddComponent<LayoutElement>();
            notificationsSize.minWidth = 30f;
            notificationsSize.minHeight = 15f;

            RectTransform mainContainer = Ui.Rect("MainTextContainer", textGroup);
            LayoutElement mainSize = mainContainer.gameObject.AddComponent<LayoutElement>();
            mainSize.preferredHeight = 26.4f;
            VerticalLayoutGroup mainColumn = mainContainer.gameObject.AddComponent<VerticalLayoutGroup>();
            mainColumn.childAlignment = TextAnchor.LowerLeft;
            mainColumn.childControlWidth = true;
            mainColumn.childControlHeight = true;
            mainColumn.childForceExpandWidth = false;
            mainColumn.childForceExpandHeight = false;
            TextMeshProUGUI label = Text("MainText", mainContainer, "EXPANSIONS", 24f, OrangeText);
            _label = label;

            RectTransform description = Ui.Rect("Description", textGroup);
            CanvasGroup descriptionFade = description.gameObject.AddComponent<CanvasGroup>();
            descriptionFade.alpha = 0.8f;
            descriptionFade.blocksRaycasts = false;
            HorizontalLayoutGroup descriptionRow = description.gameObject.AddComponent<HorizontalLayoutGroup>();
            descriptionRow.spacing = 4f;
            descriptionRow.childAlignment = TextAnchor.MiddleLeft;
            descriptionRow.childControlWidth = true;
            descriptionRow.childControlHeight = true;
            descriptionRow.childForceExpandWidth = false;
            descriptionRow.childForceExpandHeight = false;

            RectTransform coinRect = Ui.Rect("DescriptionIcon", description);
            Image coin = coinRect.gameObject.AddComponent<Image>();
            coin.sprite = EmbeddedAssets.Sprite("EFT_ExpansionsHub_Tarcoin_Icon_16");
            coin.color = coin.sprite != null ? Orange : new Color(1f, 1f, 1f, 0f);
            coin.preserveAspect = true;
            coin.raycastTarget = false;
            LayoutElement coinSize = coinRect.gameObject.AddComponent<LayoutElement>();
            coinSize.minWidth = 20f;
            coinSize.minHeight = 20f;

            _balance = Text("DescriptionText", description, "", 12f, OrangeText);

            ExpansionsHeroHover hover = clickArea.gameObject.AddComponent<ExpansionsHeroHover>();
            hover.GlowHover = glowHover;
            hover.Label = label;
            hover.Description = descriptionFade;
            hover.Figure = figure;
            hover.Frames = frames.ToArray();
            EmbeddedAssets.Clip("shop_entrance_hover"); // warm the cache so the first hover doesn't decode the WAV
            EmbeddedAssets.Clip("shop_entrance_click");

            clickArea.SetAsFirstSibling();
        }

        public static void Place()
        {
            if (_button == null)
            {
                return;
            }

            RectTransform root = (RectTransform)_button.transform;
            RectTransform parent = (RectTransform)root.parent;
            Camera camera = CameraOf(parent.GetComponentInParent<Canvas>());

            float pixelsPer50Unit = Screen.height / 1080f;
            float parentPixelsPerUnit = PixelsPerUnit(parent, camera);
            if (parentPixelsPerUnit <= 0f)
            {
                parentPixelsPerUnit = pixelsPer50Unit;
            }

            float scale = pixelsPer50Unit / parentPixelsPerUnit;
            root.localScale = new Vector3(scale, scale, 1f);
            float buttonY = BASE_Y + Plugin.ExpansionsButtonOffsetY.Value;
            root.anchoredPosition = new Vector2((BASE_X + Plugin.ExpansionsButtonOffsetX.Value) * scale, buttonY * scale);

            foreach (RectTransform glow in _glows)
            {
                if (glow != null)
                {
                    glow.anchoredPosition = new Vector2(0f, GLOW_BOTTOM - buttonY);
                }
            }
        }

        private const float GLOW_BOTTOM = 30f;

        private static readonly List<RectTransform> _glows = new List<RectTransform>();

        public static void Refresh()
        {
            Place();
            ApplyTextStyles();
        }

        private static Camera CameraOf(Canvas canvas)
        {
            if (canvas == null)
            {
                return null;
            }

            Canvas rootCanvas = canvas.rootCanvas;
            return rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : rootCanvas.worldCamera;
        }

        private static float PixelsPerUnit(RectTransform rect, Camera camera)
        {
            Vector3 a = rect.TransformPoint(Vector3.zero);
            Vector3 b = rect.TransformPoint(new Vector3(0f, 100f, 0f));
            Vector2 screenA = RectTransformUtility.WorldToScreenPoint(camera, a);
            Vector2 screenB = RectTransformUtility.WorldToScreenPoint(camera, b);
            return Vector2.Distance(screenA, screenB) / 100f;
        }

        private static Image Glow(string name, Transform parent, string sprite, Color colour)
        {
            RectTransform rect = Ui.Rect(name, parent);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.zero;
            rect.pivot = new Vector2(1f, 0f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(469f, 387f);
            rect.localScale = new Vector3(-1f, 1f, 1f);

            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = EmbeddedAssets.Sprite(sprite);
            image.color = image.sprite != null ? colour : new Color(1f, 1f, 1f, 0f);
            image.raycastTarget = false;
            return image;
        }

        private static TextMeshProUGUI Text(string name, Transform parent, string value, float size, Color colour)
        {
            RectTransform rect = Ui.Rect(name, parent);
            TextMeshProUGUI text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.text = value;
            text.color = colour;
            text.raycastTarget = false;
            Style(text, size);
            return text;
        }

        private static void Style(TextMeshProUGUI text, float size)
        {
            if (text == null)
            {
                return;
            }

            if (Ui.Font != null)
            {
                text.font = Ui.Font;
                text.fontSharedMaterial = Ui.Font.material;
            }
            text.fontSize = size;
            text.fontStyle = FontStyles.UpperCase;
            text.characterSpacing = 5f;
            text.alignment = TextAlignmentOptions.TopLeft;
            text.enableWordWrapping = false;
            text.overflowMode = TextOverflowModes.Overflow;
        }

        private static void ApplyTextStyles()
        {
            Style(_label, 24f);
            Style(_balance, 12f);
        }

        private static List<Sprite> LoadFrames()
        {
            List<Sprite> frames = new List<Sprite>();
            for (int i = 0; i < 20; i++)
            {
                Sprite frame = EmbeddedAssets.Sprite("ExpansionsHub_animate_sprite_" + i);
                if (frame != null)
                {
                    frames.Add(frame);
                }
            }
            return frames;
        }

        private static string FormatAmount(long amount)
        {
            NumberFormatInfo format = new NumberFormatInfo();
            format.NumberGroupSeparator = " ";
            return amount.ToString("#,0", format);
        }

        public static void RefreshAll()
        {
            if (_balance == null)
            {
                return;
            }

            _balance.text = ServerState.HasServer ? FormatAmount(ServerState.Current.Balance) : "";
        }

        public static void SetVisible(bool visible)
        {
            if (_button != null)
            {
                _button.SetActive(visible);
            }
        }
    }
}
