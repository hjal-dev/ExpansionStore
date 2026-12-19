using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ExpansionStore.Store
{
    public class PurchaseNotice : MonoBehaviour
    {
        private const float WIDTH = 500f;
        private const float HEIGHT = 45f;
        private const float BOTTOM = 4f;
        private const float GAP = 4f;
        private const float TEXT_LEFT = 64f;
        private const float TEXT_WIDTH = 420f;
        private const float TEXT_SIZE = 17.5f;
        private const float FADE_SECONDS = 0.2f;
        private const float SHOW_SECONDS = 5.1f;
        private const int SORTING_ORDER = 32001;

        private static readonly Color TitleColor = new Color32(0xFF, 0xF4, 0xD2, 0xFF);
        private static readonly Color IconColor = new Color32(0xB5, 0xBC, 0xC1, 0xFF);
        private static readonly Color ErrorTint = new Color(1f, 0.25f, 1f, 1f);

        private static readonly List<PurchaseNotice> _shown = new List<PurchaseNotice>();
        private static RectTransform _root;

        private CanvasGroup _group;
        private RectTransform _rect;
        private float _startedAt;

        public static void ShowPurchase(string name)
        {
            Show("Purchase", "Purchased " + name, false);
        }

        public static void ShowError(string title, string detail)
        {
            Show(title, detail, true);
        }

        private static void Show(string title, string detail, bool error)
        {
            Ui.FindFont();
            BuildRoot();

            Image bar = Ui.Panel("PurchaseNotice", _root, error ? ErrorTint : Color.white);
            bar.sprite = EmbeddedAssets.Sprite("ExpansionsHub_Notification_Gold");

            PurchaseNotice notice = bar.gameObject.AddComponent<PurchaseNotice>();
            notice._rect = bar.rectTransform;
            notice._group = bar.gameObject.AddComponent<CanvasGroup>();
            notice._group.alpha = 0f;
            notice._group.blocksRaycasts = false;
            notice._startedAt = Time.unscaledTime;

            if (!error)
            {
                Image icon = Ui.Panel("Icon", bar.transform, IconColor);
                icon.sprite = EmbeddedAssets.Sprite("ExpansionsHub_Notification_Wallet");
                Ui.TopLeft(icon.rectTransform, 14.5f, 0f, HEIGHT, HEIGHT);
            }

            float left = error ? 24f : TEXT_LEFT;
            TextMeshProUGUI top = Ui.Text("Title", bar.transform, title, TEXT_SIZE, TitleColor, TextAlignmentOptions.Left);
            Ui.TopLeft(top.rectTransform, left, 2.5f, TEXT_WIDTH, 20f);
            TextMeshProUGUI bottom = Ui.Text("Detail", bar.transform, detail, TEXT_SIZE, Color.white, TextAlignmentOptions.Left);
            Ui.TopLeft(bottom.rectTransform, left, 22.5f, TEXT_WIDTH, 20f);

            _shown.Insert(0, notice);
            PlaceAll();
        }

        private static void BuildRoot()
        {
            if (_root != null)
            {
                return;
            }

            GameObject host = new GameObject("ExpansionStoreNotices", typeof(RectTransform));
            host.layer = 5;
            DontDestroyOnLoad(host);

            Canvas canvas = host.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = SORTING_ORDER;

            CanvasScaler scaler = host.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f;

            _root = host.GetComponent<RectTransform>();
        }

        private static void PlaceAll()
        {
            for (int i = 0; i < _shown.Count; i++)
            {
                Ui.BottomRight(_shown[i]._rect, 0f, BOTTOM + i * (HEIGHT + GAP), WIDTH, HEIGHT);
            }
        }

        private void Update()
        {
            float age = Time.unscaledTime - _startedAt;
            float end = FADE_SECONDS + SHOW_SECONDS;
            if (age >= end + FADE_SECONDS)
            {
                Destroy(gameObject);
                return;
            }

            float fadeIn = age / FADE_SECONDS;
            float fadeOut = (end + FADE_SECONDS - age) / FADE_SECONDS;
            _group.alpha = Mathf.Clamp01(Mathf.Min(fadeIn, fadeOut));
        }

        private void OnDestroy()
        {
            _shown.Remove(this);
            PlaceAll();
        }
    }
}
