using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ExpansionStore.Store
{
    public static class Ui
    {
        public static TMP_FontAsset Font;
        public static Material FontMaterial;

        public static void FindFont()
        {
            if (Font != null)
            {
                return;
            }

            TextMeshProUGUI[] texts = Resources.FindObjectsOfTypeAll<TextMeshProUGUI>();
            foreach (TextMeshProUGUI text in texts)
            {
                if (text.font != null && text.font.name.IndexOf("bender", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    Font = text.font;
                    FontMaterial = text.fontSharedMaterial;
                    return;
                }
            }

            foreach (TextMeshProUGUI text in texts)
            {
                if (text.font != null)
                {
                    Font = text.font;
                    FontMaterial = text.fontSharedMaterial;
                    return;
                }
            }
        }

        public static RectTransform Rect(string name, Transform parent)
        {
            GameObject host = new GameObject(name, typeof(RectTransform));
            host.transform.SetParent(parent, false);
            host.layer = parent.gameObject.layer;
            return host.GetComponent<RectTransform>();
        }

        public static void TopLeft(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
        }

        public static void BottomRight(RectTransform rect, float right, float bottom, float width, float height)
        {
            Vector2 corner = new Vector2(1f, 0f);
            Place(rect, corner, corner, corner, new Vector2(-right, bottom), new Vector2(width, height));
        }

        private static void Place(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        public static void Fill(RectTransform rect, float left, float top, float right, float bottom)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
        }

        public static Image Panel(string name, Transform parent, Color color)
        {
            RectTransform rect = Rect(name, parent);
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        public static RawImage Picture(string name, Transform parent)
        {
            RectTransform rect = Rect(name, parent);
            RawImage image = rect.gameObject.AddComponent<RawImage>();
            image.color = new Color(1f, 1f, 1f, 0f);
            image.raycastTarget = false;
            return image;
        }

        public static TextMeshProUGUI Text(
            string name,
            Transform parent,
            string value,
            float size,
            Color color,
            TextAlignmentOptions alignment
        )
        {
            RectTransform rect = Rect(name, parent);
            TextMeshProUGUI text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            if (Font != null)
            {
                text.font = Font;
                text.fontSharedMaterial = FontMaterial;
            }
            text.text = value;
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.raycastTarget = false;
            text.enableWordWrapping = false;
            text.overflowMode = TextOverflowModes.Ellipsis;
            return text;
        }
    }
}
