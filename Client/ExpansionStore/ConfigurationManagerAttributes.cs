using System;
using BepInEx.Configuration;

namespace ExpansionStore
{
    internal sealed class ConfigurationManagerAttributes
    {
        public Action<ConfigEntryBase> CustomDrawer;
        public bool? HideDefaultButton;
        public bool? Browsable;
    }
}
