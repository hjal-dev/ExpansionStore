using System;
using System.IO;
using System.Reflection;
using Comfort.Common;
using Duckium;
using EFT.Settings;
using SPT.Common.Http;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace ExpansionStore.Store
{
    public partial class StoreBrowser : MonoBehaviour
    {
        private const string LOADER_CLIP = "Animation_Karuseli.webm";

        private const float PAGE_WIDTH = 1920f;
        private const float PAGE_HEIGHT = 1080f;
        private const float LOADER_SIZE = 500f;

        private const float MIN_LOADER_SECONDS = 2.5f;

        private const float LOAD_TIMEOUT_SECONDS = 25f;

        public static StoreBrowser Instance { get; private set; }

        private Canvas _canvas;
        private RawImage _loaderImage;
        private VideoPlayer _loader;
        private RenderTexture _loaderTexture;

        private const float LOADER_SOUND_VOLUME = 0.2f;
        private const float LOADER_SOUND_FADE_SECONDS = 0.1f;
        private AudioSource _loaderSound;
        private float _loaderSoundTarget;
        private CanvasGroup _browserGroup;
        private DuckiumPage _duckium;
        private static bool _duckiumBroken;

        private bool _pageLoaded;
        private bool _closing;
        private float _openedAt;

        public static bool IsOpen
        {
            get { return Instance != null && !Instance._closing; }
        }

        public static string BrowserFolder
        {
            get { return Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location); }
        }

        public static bool EngineInstalled
        {
            get { return !_duckiumBroken && DuckiumPage.IsInstalled && !DuckiumPage.IsInUse; }
        }

        public static void Open()
        {
            OpenPage(null);
        }

        public static void OpenPage(string pageId)
        {
            if (Instance != null)
            {
                return;
            }

            GameObject host = new GameObject("ExpansionStore_StoreBrowser");
            DontDestroyOnLoad(host);
            Instance = host.AddComponent<StoreBrowser>();

            try
            {
                Instance.Build(pageId);
            }
            catch
            {
                Instance = null;
                Destroy(host);
                throw;
            }
        }

        public static void Close()
        {
            if (Instance != null)
            {
                Instance.CloseNow();
            }
        }

        private void Build(string pageId)
        {
            _openedAt = Time.unscaledTime;
            gameObject.layer = 5;

            _canvas = gameObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = FindTopSortingOrder() + 1;

            CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(PAGE_WIDTH, PAGE_HEIGHT);
            scaler.matchWidthOrHeight = 1f;
            gameObject.AddComponent<GraphicRaycaster>();

            RectTransform root = GetComponent<RectTransform>();

            Image black = Ui.Panel("Black", root, Color.black);
            black.raycastTarget = true;
            Ui.Fill(black.rectTransform, 0f, 0f, 0f, 0f);

            BuildPage(root, pageId);
            BuildLoader(root);
        }

        private void BuildPage(RectTransform root, string pageId)
        {
            RawImage view = Ui.Picture("Browser", root);
            view.color = Color.white;
            view.raycastTarget = true;
            Ui.Fill(view.rectTransform, 0f, 0f, 0f, 0f);

            CanvasGroup group = view.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;

            DuckiumPage duckium = view.gameObject.AddComponent<DuckiumPage>();
            duckium.View = view;
            duckium.Loaded = OnLoadFinish;
            duckium.SmoothScrolling = Plugin.StoreScrollEasing.Value;
            duckium.Message = OnDuckiumMessage;
            duckium.AcceptInput = false;

            duckium.Scale = Mathf.Min(Screen.width / PAGE_WIDTH, Screen.height / PAGE_HEIGHT);

            string url = BuildStoreUrl(pageId);
            if (!duckium.Begin(url, Screen.width, Screen.height))
            {
                _duckiumBroken = true;
                throw new InvalidOperationException("Duckium couldn't start: " + duckium.FailReason);
            }

            _browserGroup = group;
            _duckium = duckium;
        }

        private void UpdateDuckium()
        {
            if (_duckium == null || !_duckium.Failed)
            {
                return;
            }

            _duckiumBroken = true;
            Plugin.Log.LogWarning("store: Duckium stopped (" + _duckium.FailReason + ")");
            CloseNow();
            StoreLauncher.ShowProblem("The Expansion Store stopped working. Restart the game to open it again.");
        }

        private static string BuildStoreUrl(string pageId)
        {
            string host = RequestHandler.Host.TrimEnd('/');
            string url = host + "/shop/" + RequestHandler.SessionId + "?code=" + Uri.EscapeDataString(GetLanguage());
            return string.IsNullOrEmpty(pageId) ? url : url + "&pageId=" + Uri.EscapeDataString(pageId);
        }

        private static string GetLanguage()
        {
            try
            {
                return Singleton<SettingsManager>.Instance.Game.Settings.Language.Value;
            }
            catch
            {
                return "en";
            }
        }

        private void OnLoadFinish()
        {
            const string bridge =
                "(function () {"
                + "  function call(name, arg) {"
                + "    var duckium = window.duckium; if (!duckium) { return; }"
                + "    duckium.send(name, arg);"
                + "  }"
                + "  var skip = { needTransactionSign: 1, shopHideLoader: 1, shopChangeSoundThemeEvent: 1 };"
                + "  window.vuplex = { postMessage: function (message) {"
                + "    if (!message || !message.type) { return; }"
                + "    var t = message.type;"
                + "    if (t === 'closeShop') { call('CloseShop'); return; }"
                + "    if (t === 'playSoundPreview') { call('VoicePreview', message.soundId); return; }"
                + "    if (t === 'expansionPurchased') { call('Purchased', (message.name || '') + ((message.count || 1) > 1 ? ' x' + message.count : '') + ' purchased'); return; }"
                + "    if (t === 'expansionNotify') { call('Purchased', message.text || ''); return; }"
                + "    if (t === 'shopNotification') { call('Notify', (message.summary || '') + (message.detail ? '\\n' + message.detail : '')); return; }"
                + "    if (skip[t]) { return; }"
                + "    call('Sound', t);"
                + "  } };"
                + "  if (window.__aoPurchaseWatch) { return; }"
                + "  var reported = new WeakSet(); var lastText = ''; var lastAt = 0;"
                + "  window.__aoPurchaseWatch = new MutationObserver(function (changes) {"
                + "    changes.forEach(function (change) { change.addedNodes.forEach(function (node) {"
                + "      if (!node.querySelector) { return; }"
                + "      var toast = node.matches && node.matches('.s-toast__item--success') ? node : node.querySelector('.s-toast__item--success');"
                + "      if (!toast || reported.has(toast)) { return; }"
                + "      reported.add(toast);"
                + "      var summary = toast.querySelector('.s-toast__summary');"
                + "      if (!summary) { return; }"
                + "      var text = summary.textContent; var now = Date.now();"
                + "      if (text === lastText && now - lastAt < 2000) { return; }"
                + "      lastText = text; lastAt = now;"
                + "      call('Purchased', text);"
                + "    }); });"
                + "  });"
                + "  window.__aoPurchaseWatch.observe(document.body, { childList: true, subtree: true });"
                + "})();";

            try
            {
                _duckium.RunScript(bridge);
            }
            catch (Exception error)
            {
                Plugin.Log.LogWarning("couldn't wire the store's EXIT button (Escape still works): " + error.Message);
            }

            _pageLoaded = true;
            float seconds = Time.unscaledTime - _openedAt;
            Plugin.Log.LogInfo(
                "store page loaded with Duckium in " + seconds.ToString("0.0") + " s (" + Screen.width + "x" + Screen.height + ")"
            );
        }

        private volatile bool _closeRequested;

        private readonly System.Collections.Generic.Queue<string> _purchases = new System.Collections.Generic.Queue<string>();

        private string _lastPurchaseText = "";
        private float _lastPurchaseAt = -10f;

        private readonly System.Collections.Generic.Queue<string> _notices = new System.Collections.Generic.Queue<string>();
        private readonly System.Collections.Generic.Queue<string> _sounds = new System.Collections.Generic.Queue<string>();

        private AudioSource _uiSound;
        private AudioSource _timerLoop;
        private bool _timerStopping;
        private AudioSource _ambient;
        private AudioSource _music;
        private bool _musicMissing;
        private bool _pageAudioStarted;
        private int _audioResets;

        private const float AmbientVolume = 0.05f;
        private const float MusicVolume = 1f;
        private const float MusicFadeSeconds = 1f;
        private const float TimerFadeSeconds = 0.1f;

        private void Update()
        {
            if (_closing)
            {
                return;
            }

            UpdateDuckium();
            if (_closing)
            {
                return;
            }

            ShowPurchaseNotifications();
            PlayPageSoundsAndNotices();

            if (_pageLoaded && !_pageAudioStarted)
            {
                StartPageAudio();
            }
            RestartPageAudioAfterReset();
            FadeInPageAudio();
            UpdateMusic();
            FadeOutTimerLoop();

            if (_closeRequested || (!_duckium.AcceptInput && Input.GetKeyDown(KeyCode.Escape)))
            {
                CloseNow();
                return;
            }

            float elapsed = Time.unscaledTime - _openedAt;

            UpdateLoaderSound();

            if (_pageLoaded && elapsed >= MIN_LOADER_SECONDS && _browserGroup.alpha < 1f)
            {
                _loaderSoundTarget = 0f;

                _browserGroup.alpha = Mathf.MoveTowards(_browserGroup.alpha, 1f, Time.unscaledDeltaTime * 4f);
                if (_browserGroup.alpha >= 1f)
                {
                    _duckium.AcceptInput = true;
                    if (_loader != null)
                    {
                        _loader.Stop();
                        _loaderImage.gameObject.SetActive(false);
                    }
                }
                return;
            }

            if (!_pageLoaded && elapsed > LOAD_TIMEOUT_SECONDS)
            {
                Plugin.Log.LogError("the store page didn't load in " + LOAD_TIMEOUT_SECONDS + " s");
                CloseNow();
                StoreLauncher.ShowProblem("The Expansion Store took too long to load. Try again.");
            }
        }

        private void CloseNow()
        {
            if (_closing)
            {
                return;
            }

            _closing = true;
            ReleaseVoicePreview();
            Instance = null;

            Destroy(gameObject);

            if (_loaderTexture != null)
            {
                _loaderTexture.Release();
                Destroy(_loaderTexture);
            }

            ServerState.Refresh();
            ExpansionsButton.RefreshAll();
        }

        private static int FindTopSortingOrder()
        {
            int highest = 0;
            foreach (Canvas canvas in FindObjectsOfType<Canvas>())
            {
                if (canvas.isRootCanvas && canvas.sortingOrder > highest && canvas.sortingOrder < 32000)
                {
                    highest = canvas.sortingOrder;
                }
            }
            return highest;
        }
    }
}
