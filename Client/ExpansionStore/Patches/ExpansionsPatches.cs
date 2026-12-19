using System;
using System.Reflection;
using EFT;
using EFT.UI;
using EFT.UI.Matchmaker;
using ExpansionStore.Store;
using HarmonyLib;
using SPT.Reflection.Patching;

namespace ExpansionStore.Patches
{
    public class MenuScreenShowPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(
                typeof(MenuScreen),
                "Show",
                new Type[] { typeof(Profile), typeof(MatchmakerPlayersController), typeof(ESessionMode) }
            );
        }

        [PatchPostfix]
        public static void Postfix(MenuScreen __instance)
        {
            try
            {
                ExpansionsButton.Show(__instance);
            }
            catch (Exception error)
            {
                Plugin.WarnOnce("couldn't add the EXPANSIONS button", error);
            }
        }
    }

    public class MenuScreenInGameStatusPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(MenuScreen), "ChangeScreenInGameStatus");
        }

        [PatchPostfix]
        public static void Postfix(bool minimized)
        {
            ExpansionsButton.SetVisible(!minimized);
        }
    }

    public class MenuTaskBarAwakePatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(MenuTaskBar), "Awake");
        }

        [PatchPostfix]
        public static void Postfix(MenuTaskBar __instance)
        {
            try
            {
                ExpansionsTab.Create();
            }
            catch (Exception error)
            {
                Plugin.WarnOnce("couldn't add the EXPANSIONS tab", error);
            }
        }
    }

    public class StoreBlocksGameInputPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(EFT.InputSystem.InputManager), "DispatchInput");
        }

        [PatchPrefix]
        public static void Prefix(System.Collections.Generic.List<EFT.InputSystem.ECommand> commandsList)
        {
            if (commandsList != null && commandsList.Count > 0 && StoreLauncher.StoreOpen)
            {
                commandsList.Clear();
            }
        }
    }
}
