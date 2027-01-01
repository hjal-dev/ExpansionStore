using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;

namespace ExpansionStore
{
    [BepInPlugin("com.hj.expansionstore", "Expansion Store", StoreReleaseVersion.Value)]
    [BepInDependency("com.hj.duckium", "1.0.0")]
    [BepInDependency(FIKA_HEADLESS, BepInDependency.DependencyFlags.SoftDependency)]
    public class Plugin : BaseUnityPlugin
    {
        private const string FIKA_HEADLESS = "com.fika.headless";

        public static ManualLogSource Log;

        public static ConfigEntry<bool> EnableStore;
        public static ConfigEntry<bool> StoreMusic;
        public static ConfigEntry<bool> TaskSkipTokens;
        public static ConfigEntry<bool> StoreScrollEasing;
        public static ConfigEntry<float> ExpansionsButtonOffsetX;
        public static ConfigEntry<float> ExpansionsButtonOffsetY;
        public static ConfigEntry<int> DebugGrantAmount;

        private void Awake()
        {
            Log = Logger;

            SetupConfig();

            if (!EnableStore.Value)
            {
                Log.LogInfo("switched off in F12, nothing added");
                return;
            }

            if (BepInEx.Bootstrap.Chainloader.PluginInfos.ContainsKey(FIKA_HEADLESS))
            {
                Log.LogInfo("this is a Fika headless client, nothing added");
                return;
            }

            TryEnable(
                "expansions button",
                delegate
                {
                    new Patches.MenuScreenShowPatch().Enable();
                }
            );
            TryEnable(
                "expansions button hiding",
                delegate
                {
                    new Patches.MenuScreenInGameStatusPatch().Enable();
                }
            );
            TryEnable(
                "expansions tab",
                delegate
                {
                    new Patches.MenuTaskBarAwakePatch().Enable();
                }
            );
            TryEnable(
                "stash lines shortcut",
                delegate
                {
                    new Patches.StashLinesPatch().Enable();
                }
            );
            TryEnable(
                "store blocks game keys",
                delegate
                {
                    new Patches.StoreBlocksGameInputPatch().Enable();
                }
            );
            TryEnable(
                "skipped tasks stay ready",
                delegate
                {
                    new Patches.SkippedTaskStaysReadyPatch().Enable();
                }
            );
            TryEnable(
                "task skip tokens",
                delegate
                {
                    new Patches.HideSkipperButtonPatch().Enable();
                    new Patches.TaskSkipPatch().Enable();
                }
            );
            TryEnable(
                "prestige tokens",
                delegate
                {
                    new Patches.PrestigeTokenPatch().Enable();
                }
            );
            TryEnable(
                "upgrade skip tokens",
                delegate
                {
                    new Patches.UpgradeSkipPatch().Enable();
                }
            );
            TryEnable(
                "craft skip tokens",
                delegate
                {
                    new Patches.CraftSkipPatch().Enable();
                }
            );
            TryEnable(
                "TarCoin messages from other mods",
                delegate
                {
                    new TarCoinPingPatch().Enable();
                }
            );
        }

        private void SetupConfig()
        {
            EnableStore = Config.Bind(
                "1. General",
                "Enable Expansion Store",
                true,
                "Adds the EXPANSIONS button to the main menu and the toolbar. Needs a game restart."
            );

            StoreMusic = Config.Bind(
                "1. General",
                "Store music",
                false,
                "Plays the store's music instead of the menu music while the store is open. Uses the game's Music volume."
            );

            TaskSkipTokens = Config.Bind(
                "1. General",
                "Task Skip tokens",
                true,
                "Only matters if you use Skipper. On: tasks are skipped with Task Skip tokens, and Skipper's own buttons are hidden. Off: Skipper works like normal, and you can't buy or use Task Skip tokens."
            );
            TaskSkipTokens.SettingChanged += delegate
            {
                ServerState.ReportClientMods();
            };

            StoreScrollEasing = Config.Bind("1. General", "Smooth scrolling", true, "Scrolling glides a little instead of jumping.");

            ExpansionsButtonOffsetX = Config.Bind(
                "1. General",
                "Corner button X offset",
                0f,
                "Moves the EXPANSIONS button right, or left with a negative number. Applies the next time the menu opens."
            );

            ExpansionsButtonOffsetY = Config.Bind(
                "1. General",
                "Corner button Y offset",
                0f,
                "Moves the EXPANSIONS button up, or down with a negative number. Applies the next time the menu opens."
            );

            ConfigurationManagerAttributes resetDrawer = new ConfigurationManagerAttributes();
            resetDrawer.CustomDrawer = TarCoinReset.Draw;
            resetDrawer.HideDefaultButton = true;

            Config.Bind(
                "1. General",
                "Reset TarCoins",
                false,
                new ConfigDescription(
                    "Sets your TarCoins to 0, for a fresh start. You keep everything you bought and your tokens. This can't be undone.",
                    null,
                    resetDrawer
                )
            );

            ConfigurationManagerAttributes grantDrawer = DebugAttributes();
            grantDrawer.CustomDrawer = TarCoinGrant.Draw;
            grantDrawer.HideDefaultButton = true;

            DebugGrantAmount = Config.Bind(
                "2. Debug",
                "Grant TarCoins",
                5000,
                new ConfigDescription(
                    "Gives you TarCoins for testing the store. debugGrantEnabled in the server's config.json switches this off.",
                    null,
                    grantDrawer
                )
            );
        }

        private static readonly List<ConfigurationManagerAttributes> _debugEntries = new List<ConfigurationManagerAttributes>();

        private static ConfigurationManagerAttributes DebugAttributes()
        {
            ConfigurationManagerAttributes attributes = new ConfigurationManagerAttributes();
            attributes.Browsable = false;
            _debugEntries.Add(attributes);
            return attributes;
        }

        public static void ShowDebugSettings(bool show)
        {
            foreach (ConfigurationManagerAttributes attributes in _debugEntries)
            {
                attributes.Browsable = show;
            }
        }

        private void Update()
        {
            TarCoinNotices.ShowReceived();
            Store.MenuMusic.Update();
            ExpansionStoreClient.RunWaiting();
        }

        private static readonly HashSet<string> _warned = new HashSet<string>();

        public static void WarnOnce(string problem, Exception error)
        {
            if (_warned.Add(problem))
            {
                Log.LogWarning(problem + ": " + error);
            }
        }

        private void TryEnable(string what, Action enable)
        {
            try
            {
                enable();
            }
            catch (Exception error)
            {
                Log.LogWarning("'" + what + "' patch failed, that feature is off: " + error);
            }
        }
    }
}
