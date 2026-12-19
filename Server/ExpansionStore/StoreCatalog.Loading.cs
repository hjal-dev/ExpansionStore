using System.Text.Json;
using SPTarkov.Server.Core.Models.Common;

namespace ExpansionStore.Server;

public partial class StoreCatalog
{
    private void EnsureLoaded()
    {
        if (_loaded)
        {
            return;
        }

        lock (_loadLock)
        {
            if (_loaded)
            {
                return;
            }

            string contentPath = Path.Combine(StoreFolder, "content.json");
            LoadContent(contentPath);
            LoadGrants(Path.Combine(StoreFolder, "grants.json"));
            MergeExtensions();
            WorkOutAvailability();
            _missingImages = FindMissingImages(StoreFolder);

            _loaded = true;
        }
    }

    private void LoadContent(string path)
    {
        using (JsonDocument document = JsonDocument.Parse(File.ReadAllText(path)))
        {
            JsonElement root = document.RootElement;

            foreach (JsonElement item in root.GetProperty("menu").EnumerateArray())
            {
                string id = GetString(item, "id");
                string parentId = GetString(item, "parentId");
                if (HiddenTabs.Contains(id) || HiddenTabs.Contains(parentId))
                {
                    continue;
                }
                _menu.Add(item.Clone());
            }

            foreach (JsonElement page in root.GetProperty("pages").EnumerateArray())
            {
                _pages.Add(page.Clone());
            }

            foreach (JsonElement offer in root.GetProperty("offers").EnumerateArray())
            {
                _offers.Add(offer.Clone());
            }

            foreach (JsonElement price in root.GetProperty("prices").EnumerateArray())
            {
                _prices.Add(price.Clone());
            }

            foreach (JsonProperty language in root.GetProperty("locale").EnumerateObject())
            {
                Dictionary<string, string> strings = new Dictionary<string, string>();
                foreach (JsonProperty entry in language.Value.EnumerateObject())
                {
                    if (entry.Value.ValueKind == JsonValueKind.String)
                    {
                        strings[entry.Name] = entry.Value.GetString() ?? "";
                    }
                }
                _locale[language.Name] = strings;
            }
        }
    }

    private void LoadGrants(string path)
    {
        GrantsFile? file = JsonSerializer.Deserialize<GrantsFile>(File.ReadAllText(path));
        if (file == null)
        {
            throw new InvalidDataException("grants.json is empty");
        }

        _grants = file.Offers;
    }

    private void MergeExtensions()
    {
        HashSet<string> menuIds = CollectIds(_menu);
        HashSet<string> pageIds = CollectIds(_pages);
        HashSet<string> offerIds = CollectIds(_offers);
        HashSet<string> priceIds = CollectIds(_prices);

        foreach (string hidden in HiddenTabs)
        {
            menuIds.Add(hidden);
        }

        foreach (ExtensionContent extension in extensions.LoadAll())
        {
            ExtensionContent accepted = new ExtensionContent();
            accepted.Name = extension.Name;
            accepted.Folder = extension.Folder;
            accepted.Addon = extension.Addon;
            accepted.Placements = extension.Placements;

            MergeById(extension.Name, "tab", extension.Menu, menuIds, _menu, accepted.Menu);
            MergeById(extension.Name, "page", extension.Pages, pageIds, _pages, accepted.Pages);
            MergeById(extension.Name, "offer", extension.Offers, offerIds, _offers, accepted.Offers);
            MergeById(extension.Name, "price", extension.Prices, priceIds, _prices, accepted.Prices);

            foreach (KeyValuePair<string, OfferGrant> entry in extension.Grants)
            {
                if (_grants.ContainsKey(entry.Key))
                {
                    logger.Warning("[ExpansionStore] extension '" + extension.Name + "': grant " + entry.Key + " already exists, skipped");
                    continue;
                }

                if (!offerIds.Contains(entry.Key))
                {
                    logger.Warning("[ExpansionStore] extension '" + extension.Name + "': grant " + entry.Key + " has no offer");
                }

                _grants[entry.Key] = entry.Value;
                accepted.Grants[entry.Key] = entry.Value;
            }

            MergeLocale(extension, accepted);

            _extensions.Add(accepted);
        }
    }

    private void MergeById(
        string extensionName,
        string what,
        List<JsonElement> from,
        HashSet<string> takenIds,
        List<JsonElement> into,
        List<JsonElement> accepted
    )
    {
        foreach (JsonElement item in from)
        {
            string id = GetString(item, "id");

            if (!MongoId.IsValidMongoId(id))
            {
                logger.Warning("[ExpansionStore] extension '" + extensionName + "': " + what + " '" + id + "' isn't a valid id, skipped");
                continue;
            }

            if (!takenIds.Add(id))
            {
                logger.Warning("[ExpansionStore] extension '" + extensionName + "': " + what + " " + id + " already exists, skipped");
                continue;
            }

            into.Add(item);
            accepted.Add(item);
        }
    }

    private void MergeLocale(ExtensionContent extension, ExtensionContent accepted)
    {
        int clashes = 0;

        foreach (KeyValuePair<string, Dictionary<string, string>> language in extension.Locale)
        {
            if (!_locale.TryGetValue(language.Key, out Dictionary<string, string>? strings))
            {
                strings = new Dictionary<string, string>();
                _locale[language.Key] = strings;
            }

            Dictionary<string, string> acceptedStrings = new Dictionary<string, string>();
            accepted.Locale[language.Key] = acceptedStrings;

            foreach (KeyValuePair<string, string> entry in language.Value)
            {
                if (strings.ContainsKey(entry.Key))
                {
                    clashes++;
                    continue;
                }

                strings[entry.Key] = entry.Value;
                acceptedStrings[entry.Key] = entry.Value;
            }
        }

        if (clashes > 0)
        {
            logger.Warning(
                "[ExpansionStore] extension '" + extension.Name + "': " + clashes + " text key(s) already existed, kept the old text"
            );
        }
    }

    private static HashSet<string> CollectIds(List<JsonElement> items)
    {
        HashSet<string> ids = new HashSet<string>();
        foreach (JsonElement item in items)
        {
            ids.Add(GetString(item, "id"));
        }
        return ids;
    }
}
