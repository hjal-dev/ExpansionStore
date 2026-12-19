namespace ExpansionStore.Server.Shop;

public partial class TarcoinStoreService
{
    public ShopContent BuildForStudio()
    {
        ShopContent result = new ShopContent();
        HashSet<string> shownOffers = new HashSet<string>();
        foreach (ShopMenuItem tab in GetMenu())
        {
            result.Menu.Add(tab);
            ShopPage? page = tab.PageId.HasValue ? GetPage(tab.PageId.Value.ToString()) : null;
            if (page != null)
            {
                result.Pages.Add(page);
                foreach (ShopBlock block in page.Blocks)
                {
                    shownOffers.Add(block.OfferId.ToString());
                }
            }
        }

        foreach (string offerId in shownOffers)
        {
            ShopOffer? offer = GetOffer(offerId);
            if (offer != null)
            {
                result.Offers.Add(offer);
            }
        }

        foreach (ShopPrice price in Content.Prices)
        {
            OfferAvailability? availability = catalog.GetAvailability(price.Id.ToString());
            if (shownOffers.Contains(price.Id.ToString()) && availability != null && availability.Purchasable)
            {
                result.Prices.Add(price);
            }
        }

        if (Content.Locale.TryGetValue("en", out Dictionary<string, string>? english))
        {
            result.Locale["en"] = english;
        }

        return result;
    }

    private static void AddIds(List<System.Text.Json.JsonElement> items, HashSet<string> into)
    {
        foreach (System.Text.Json.JsonElement item in items)
        {
            into.Add(StoreCatalog.GetString(item, "id"));
        }
    }

    private ShopContent Content
    {
        get
        {
            if (_content != null)
            {
                return _content;
            }

            lock (_loadLock)
            {
                if (_content == null)
                {
                    string path = Path.Combine(catalog.StoreFolder, "content.json");
                    ShopContent content = jsonUtil.Deserialize<ShopContent>(File.ReadAllText(path)) ?? new ShopContent();
                    AddExtensions(content);
                    StoreLayout.Apply(content);
                    _content = content;
                }
            }

            return _content;
        }
    }

    private T? ReadEntry<T>(ExtensionContent extension, System.Text.Json.JsonElement item)
        where T : class
    {
        try
        {
            return jsonUtil.Deserialize<T>(item.GetRawText());
        }
        catch (Exception error)
        {
            logger.Error(
                "[ExpansionStore] extension '" + extension.Name + "' has a broken " + typeof(T).Name + ", skipped: " + error.Message
            );
            return null;
        }
    }

    private void AddPlacement(ShopContent content, ExtensionContent extension, ShopPlacement placement)
    {
        string target =
            placement.TabId == StoreLayout.HideoutItems
                ? ExpansionStore.Api.StoreTabs.Hideout
                : StorePlacements.ResolvePlacement(placement.TabId);
        string? pageId = null;
        foreach (ShopMenuItem tab in content.Menu)
        {
            if (tab.Id.ToString() == target && tab.PageId.HasValue)
            {
                pageId = tab.PageId.Value.ToString();
            }
        }

        if (pageId == null || !StorePlacements.IsOpen(placement.TabId))
        {
            logger.Warning("[ExpansionStore] extension '" + extension.Name + "' can't add cards to tab " + placement.TabId + ", skipped");
            return;
        }

        HashSet<string> ownOffers = new HashSet<string>();
        AddIds(extension.Offers, ownOffers);
        List<ShopBlock> allowed = new List<ShopBlock>();
        foreach (ShopBlock block in placement.Blocks)
        {
            if (ownOffers.Contains(block.OfferId.ToString()))
            {
                allowed.Add(block);
            }
            else
            {
                logger.Warning(
                    "[ExpansionStore] extension '"
                        + extension.Name
                        + "' can only add its own offers to a store tab, skipped "
                        + block.OfferId
                );
            }
        }

        if (!_placements.TryGetValue(pageId, out List<ShopPlacement>? list))
        {
            list = new List<ShopPlacement>();
            _placements[pageId] = list;
        }
        list.Add(placement with { Blocks = allowed });
    }

    private void AddExtensions(ShopContent content)
    {
        foreach (ExtensionContent extension in catalog.GetExtensions())
        {
            foreach (System.Text.Json.JsonElement item in extension.Menu)
            {
                ShopMenuItem? menuItem = ReadEntry<ShopMenuItem>(extension, item);
                if (menuItem != null)
                {
                    content.Menu.Add(menuItem);
                }
            }

            foreach (System.Text.Json.JsonElement item in extension.Pages)
            {
                ShopPage? page = ReadEntry<ShopPage>(extension, item);
                if (page != null)
                {
                    content.Pages.Add(page);
                }
            }

            foreach (System.Text.Json.JsonElement item in extension.Offers)
            {
                ShopOffer? offer = ReadEntry<ShopOffer>(extension, item);
                if (offer != null)
                {
                    content.Offers.Add(offer);
                }
            }

            foreach (System.Text.Json.JsonElement item in extension.Prices)
            {
                ShopPrice? price = ReadEntry<ShopPrice>(extension, item);
                if (price != null)
                {
                    content.Prices.Add(price);
                }
            }

            foreach (KeyValuePair<string, Dictionary<string, string>> language in extension.Locale)
            {
                if (!content.Locale.TryGetValue(language.Key, out Dictionary<string, string>? strings))
                {
                    strings = new Dictionary<string, string>();
                    content.Locale[language.Key] = strings;
                }

                foreach (KeyValuePair<string, string> entry in language.Value)
                {
                    strings[entry.Key] = entry.Value;
                }
            }
        }

        foreach (ExtensionContent extension in catalog.GetExtensions())
        {
            foreach (System.Text.Json.JsonElement item in extension.Placements)
            {
                ShopPlacement? placement = ReadEntry<ShopPlacement>(extension, item);
                if (placement != null)
                {
                    AddPlacement(content, extension, placement);
                }
            }
        }
    }
}
