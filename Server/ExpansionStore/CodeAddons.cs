using System.Text.Json;
using ExpansionStore.Api;
using ExpansionStore.Server.Shop;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Services.Locales;
using SPTarkov.Server.Core.Utils;

namespace ExpansionStore.Server;

[Injectable(InjectionType.Singleton)]
public partial class CodeAddons(
    StoreApi api,
    TemplateTable templateTable,
    GlobalTable globalTable,
    LocaleService localeService,
    HideoutKits hideoutKits,
    JsonUtil jsonUtil,
    ISptLogger<CodeAddons> logger
)
{
    public const string FolderPrefix = "code:";
    public const string BlankPicture = "blank";

    private const int FirstOrder = 100;
    private const string PicturePath = "/files/shop/";

    private readonly object _lock = new object();
    private Dictionary<string, StoreAddon>? _addons;

    public List<AddonInfo> FindInfos()
    {
        List<AddonInfo> infos = new List<AddonInfo>();
        foreach (StoreAddon addon in GetAll().Values)
        {
            AddonInfo info = new AddonInfo();
            info.Id = addon.Id;
            info.Name = string.IsNullOrWhiteSpace(addon.Name) ? addon.Id : addon.Name;
            info.Author = addon.Author;
            info.Version = addon.Version;
            info.Description = addon.Description ?? "";
            info.Folder = FolderPrefix + addon.Id;
            info.FromCode = true;
            if (addon.Problems.Count > 0)
            {
                info.Problem = string.Join(", ", addon.Problems);
            }
            infos.Add(info);
        }

        return infos;
    }

    public ExtensionContent Build(AddonInfo info)
    {
        StoreAddon addon = GetAll()[info.Id];
        ExtensionContent content = new ExtensionContent();
        content.Name = info.Name;
        content.Addon = info;
        content.Folder = info.Folder;
        Dictionary<string, string> text = new Dictionary<string, string>();
        content.Locale["en"] = text;

        HashSet<string> parents = new HashSet<string>();
        foreach (StoreTab tab in addon.Tabs)
        {
            if (tab.ParentTabId.Length == 0)
            {
                parents.Add(tab.TabId);
            }
        }

        HashSet<string> written = new HashSet<string>();
        int order = FirstOrder;
        foreach (StoreTab tab in addon.Tabs)
        {
            if (tab.ParentTabId.Length > 0 && !parents.Contains(tab.ParentTabId) && !StorePlacements.CanHoldSubTabs(tab.ParentTabId))
            {
                logger.Warning(
                    "[ExpansionStore] add-on '"
                        + addon.Id
                        + "': sub-tab '"
                        + tab.Id
                        + "' skipped, nothing can go under tab "
                        + tab.ParentTabId
                );
                continue;
            }

            string? pageId = tab.Cards.Count > 0 ? StoreIds.Page(addon.Id, tab.Id) : null;
            string icon = PictureUrl(addon, tab.Icon);
            string selected = tab.SelectedIcon.Length > 0 ? PictureUrl(addon, tab.SelectedIcon) : icon;
            content.Menu.Add(
                JsonSerializer.SerializeToElement(
                    new Dictionary<string, object?>
                    {
                        { "id", tab.TabId },
                        { "pageId", pageId },
                        { "parentId", tab.ParentTabId.Length > 0 ? tab.ParentTabId : null },
                        { "nameKey", "menu." + tab.TabId + ".name" },
                        { "order", order },
                        { "iconUrl", icon },
                        { "selectedIconUrl", selected },
                        { "soundTheme", null },
                        { "backgroundUrl", tab.Background.Length > 0 ? PictureUrl(addon, tab.Background) : null },
                        { "labels", new List<string>() },
                    }
                )
            );
            text["menu." + tab.TabId + ".name"] = tab.Name ?? "";
            AddTranslations(content, "menu." + tab.TabId + ".name", tab.Names);
            order++;

            if (pageId != null)
            {
                content.Pages.Add(
                    JsonSerializer.SerializeToElement(
                        new Dictionary<string, object> { { "id", pageId }, { "blocks", BuildBlocks(addon, tab.Cards) } }
                    )
                );
                AddCards(content, addon, tab.Cards, text, written);
            }
        }

        foreach (StoreSection section in addon.Placements)
        {
            if (section.Cards.Count == 0)
            {
                continue;
            }

            content.Placements.Add(
                JsonSerializer.SerializeToElement(
                    new Dictionary<string, object>
                    {
                        { "tabId", section.TabId },
                        { "position", section.Position == StorePosition.Top ? ShopPlacement.Top : ShopPlacement.Bottom },
                        { "blocks", BuildBlocks(addon, section.Cards) },
                    }
                )
            );
            AddCards(content, addon, section.Cards, text, written);
        }

        return content;
    }

    public List<KeyValuePair<string, string>> FindImages(AddonInfo info)
    {
        StoreAddon addon = GetAll()[info.Id];
        List<string> files = new List<string>();
        foreach (StoreTab tab in addon.Tabs)
        {
            files.Add(tab.Icon);
            files.Add(tab.SelectedIcon);
            files.Add(tab.Background);
            AddPictures(tab.Cards, files);
        }
        foreach (StoreSection section in addon.Placements)
        {
            AddPictures(section.Cards, files);
        }

        List<KeyValuePair<string, string>> images = new List<KeyValuePair<string, string>>();
        HashSet<string> seen = new HashSet<string>();
        foreach (string file in files)
        {
            if (string.IsNullOrEmpty(file) || !seen.Add(file))
            {
                continue;
            }

            if (!File.Exists(file))
            {
                logger.Warning("[ExpansionStore] add-on '" + addon.Id + "': there's no picture at " + file);
                continue;
            }

            images.Add(new KeyValuePair<string, string>(PictureId(addon, file), file));
        }

        return images;
    }

    private Dictionary<string, StoreAddon> GetAll()
    {
        lock (_lock)
        {
            if (_addons == null)
            {
                api.ReportTo(
                    delegate(string problem)
                    {
                        logger.Warning("[ExpansionStore] " + problem);
                    }
                );
                _addons = new Dictionary<string, StoreAddon>();
                foreach (StoreAddon addon in api.CloseRegistration())
                {
                    _addons[addon.Id] = addon;
                }
            }

            return _addons;
        }
    }

    private static void AddPictures(List<StoreCard> cards, List<string> files)
    {
        foreach (StoreCard card in cards)
        {
            files.Add(card.Picture);
            files.Add(card.ProductPicture);
            files.Add(card.PurchasePicture);
            files.AddRange(card.MorePictures);
            files.Add(card.MovingPicture);
            foreach (string file in card.BearVoicePreviews)
            {
                if (IsVoiceClip(file))
                {
                    files.Add(file);
                }
            }
            foreach (string file in card.UsecVoicePreviews)
            {
                if (IsVoiceClip(file))
                {
                    files.Add(file);
                }
            }
        }
    }

    private static bool IsVoiceClip(string file)
    {
        return string.Equals(Path.GetExtension(file), ".wav", StringComparison.OrdinalIgnoreCase)
            && File.Exists(file)
            && new FileInfo(file).Length <= 16 * 1024 * 1024;
    }

    private static string PictureId(StoreAddon addon, string file)
    {
        return StoreIds.Picture(addon.Id, file + "|" + File.GetLastWriteTimeUtc(file).Ticks);
    }

    private static string PictureUrl(StoreAddon addon, string? file)
    {
        if (string.IsNullOrEmpty(file) || !File.Exists(file))
        {
            return PicturePath + BlankPicture + ".webp";
        }

        return PicturePath + PictureId(addon, file) + ".webp";
    }
}
