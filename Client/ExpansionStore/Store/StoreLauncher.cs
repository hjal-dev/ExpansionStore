using System;
using System.IO;
using System.Reflection;
using Comfort.Common;
using EFT;
using EFT.Communications;

namespace ExpansionStore.Store
{
    public static class StoreLauncher
    {
        private const string BROWSER_DLL = "ExpansionStore.Browser.dll";
        private const string BROWSER_TYPE = "ExpansionStore.Store.StoreBrowser";

        private static Type _browserType;
        private static bool _browserBroken;
        private static bool _resolverAdded;
        private static PropertyInfo _browserIsOpen;

        public static bool StoreOpen
        {
            get { return _browserIsOpen != null && (bool)_browserIsOpen.GetValue(null); }
        }

        private static Assembly ResolveFromBrowserFolder(object sender, ResolveEventArgs args)
        {
            string name = new AssemblyName(args.Name).Name;
            string path = Path.Combine(BrowserFolder, name + ".dll");
            if (!File.Exists(path))
            {
                return null;
            }

            foreach (Assembly loaded in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (loaded.GetName().Name == name)
                {
                    return loaded;
                }
            }

            return Assembly.LoadFrom(path);
        }

        public static bool InRaid
        {
            get
            {
                if (!Singleton<GameWorld>.Instantiated)
                {
                    return false;
                }

                return !(Singleton<GameWorld>.Instance is HideoutGameWorld);
            }
        }

        public static string BrowserFolder
        {
            get { return Path.Combine(Path.GetDirectoryName(typeof(Plugin).Assembly.Location), "Browser"); }
        }

        public static void Open()
        {
            OpenPage(null);
        }

        public static void OpenStash()
        {
            OpenPage("69fde1cffa4973367f66a663");
        }

        private static void OpenPage(string pageId)
        {
            if (StoreLauncher.InRaid)
            {
                return;
            }

            try
            {
                if (!_browserBroken && TryOpenBrowser(pageId))
                {
                    return;
                }
            }
            catch (Exception error)
            {
                _browserBroken = true;
                Plugin.Log.LogError("the store couldn't open: " + error);
            }

            ShowProblem("The Expansion Store can't open. Restart the game and try again.");
        }

        public static void ShowProblem(string message)
        {
            NotificationManager.DisplayWarningNotification(message, ENotificationDurationType.Long);
        }

        private static bool TryOpenBrowser(string pageId)
        {
            if (_browserType == null)
            {
                string path = Path.Combine(BrowserFolder, BROWSER_DLL);
                if (!File.Exists(path))
                {
                    Plugin.Log.LogWarning("the store can't open, this file is missing: " + BROWSER_DLL);
                    return false;
                }

                if (!_resolverAdded)
                {
                    AppDomain.CurrentDomain.AssemblyResolve += ResolveFromBrowserFolder;
                    _resolverAdded = true;
                }

                Assembly browser = Assembly.LoadFrom(path);
                _browserType = browser.GetType(BROWSER_TYPE, true);
                _browserIsOpen = _browserType.GetProperty("IsOpen", BindingFlags.Public | BindingFlags.Static);
            }

            bool installed = (bool)_browserType.GetProperty("EngineInstalled", BindingFlags.Public | BindingFlags.Static).GetValue(null);
            if (!installed)
            {
                Plugin.Log.LogWarning("the store can't open: Duckium is missing, used by another mod, or stopped earlier");
                return false;
            }

            try
            {
                if (string.IsNullOrEmpty(pageId))
                {
                    _browserType.GetMethod("Open", BindingFlags.Public | BindingFlags.Static).Invoke(null, null);
                }
                else
                {
                    _browserType.GetMethod("OpenPage", BindingFlags.Public | BindingFlags.Static).Invoke(null, new object[] { pageId });
                }
            }
            catch (TargetInvocationException wrapped)
            {
                throw wrapped.InnerException ?? wrapped;
            }

            return true;
        }
    }
}
