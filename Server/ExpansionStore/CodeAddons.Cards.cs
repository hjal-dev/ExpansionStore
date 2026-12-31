using System.Text.Json;
using ExpansionStore.Api;
using ExpansionStore.Server.Shop;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Spt.Tables;

namespace ExpansionStore.Server;

public partial class CodeAddons
{
    private static void AddVoicePreview(List<ShopDemonstrationItem> gallery, StoreAddon addon, string faction, List<string> files)
    {
        ShopDemonstrationItem preview = new ShopDemonstrationItem { Type = ShopDemonstrationItemType.Sound, Faction = faction };
        foreach (string file in files)
        {
            if (IsVoiceClip(file))
            {
                preview.Clips.Add(PicturePath + PictureId(addon, file) + ".wav");
            }
        }
        if (preview.Clips.Count > 0)
        {
            gallery.Add(preview);
        }
    }

    private static List<object> BuildBlocks(StoreAddon addon, List<StoreCard> cards)
    {
        List<object> blocks = new List<object>();
        HashSet<string> taken = new HashSet<string>();
        foreach (StoreCard card in cards)
        {
            (int columns, int rows) = PageLayout.Size(card.Size);
            columns = Math.Min(columns, PageLayout.Columns);
            int x = 0;
            int y = 0;
            while (!PageLayout.Fits(taken, x, y, columns, rows))
            {
                x++;
                if (x + columns > PageLayout.Columns)
                {
                    x = 0;
                    y++;
                }
            }
            for (int dy = 0; dy < rows; dy++)
            {
                for (int dx = 0; dx < columns; dx++)
                {
                    taken.Add((x + dx) + "," + (y + dy));
                }
            }

            string key = "offer." + card.OfferId + ".";
            string picture = PictureUrl(addon, card.Picture);
            string purchasePicture = picture;
            if (!string.IsNullOrEmpty(card.PurchasePicture))
            {
                purchasePicture = PictureUrl(addon, card.PurchasePicture);
            }
            else if (!string.IsNullOrEmpty(card.ProductPicture))
            {
                purchasePicture = PictureUrl(addon, card.ProductPicture);
            }

            List<string> tags = new List<string>();
            if (!string.IsNullOrEmpty(card.Tag))
            {
                tags.Add(card.Tag);
            }

            blocks.Add(
                new Dictionary<string, object>
                {
                    { "offerId", card.OfferId },
                    { "nameKey", key + "name" },
                    { "subtitleKey", key + "subtitle" },
                    { "additionalSubtitleKey", key + "additionalSubtitle" },
                    { "additionalSubtitleLabelKey", key + "additionalSubtitleLabel" },
                    { "purchasePopupImage", purchasePicture },
                    {
                        "images",
                        new List<string> { picture }
                    },
                    { "movingImage", string.IsNullOrEmpty(card.MovingPicture) ? "" : PictureUrl(addon, card.MovingPicture) },
                    { "movingMode", card.MovingPictureRepeats ? "loop" : "hover" },
                    {
                        "position",
                        new Dictionary<string, int> { { "x", x }, { "y", y } }
                    },
                    { "aspectRatio", card.Size },
                    { "purchaseMethod", "INTERNAL_CURRENCY" },
                    { "itemsCount", 1 },
                    { "countable", !card.BuyOnce },
                    { "tags", tags },
                    {
                        "scope",
                        new List<string> { "EFT" }
                    },
                    { "type", "OFFER" },
                }
            );
        }

        return blocks;
    }

    private void AddCards(
        ExtensionContent content,
        StoreAddon addon,
        List<StoreCard> cards,
        Dictionary<string, string> text,
        HashSet<string> written
    )
    {
        foreach (StoreCard card in cards)
        {
            string id = card.OfferId;
            if (!written.Add(id))
            {
                continue;
            }

            string key = "offer." + id + ".";
            HideoutKit? kit = FindKit(card);
            if (kit != null)
            {
                if (string.IsNullOrEmpty(card.Name))
                {
                    card.Name = kit.Name;
                }
                if (string.IsNullOrEmpty(card.Description))
                {
                    card.Description = kit.Description;
                }
            }
            if (string.IsNullOrEmpty(card.Name))
            {
                card.Name = FindGameName(card);
            }
            text[key + "name"] = card.Name ?? "";
            text[key + "subtitle"] = card.Subtitle ?? "";
            text[key + "description"] = card.Description ?? "";
            AddTranslations(content, key + "name", card.Names);
            AddTranslations(content, key + "subtitle", card.Subtitles);
            AddTranslations(content, key + "description", card.Descriptions);
            text[key + "additionalSubtitle"] = "";
            text[key + "additionalSubtitleLabel"] = card.Label ?? "";

            string picture = PictureUrl(addon, card.Picture);
            List<Dictionary<string, string>> pictures = new List<Dictionary<string, string>>();
            pictures.Add(
                new Dictionary<string, string>
                {
                    { "url", string.IsNullOrEmpty(card.ProductPicture) ? picture : PictureUrl(addon, card.ProductPicture) },
                    { "thumbUrl", picture },
                }
            );
            foreach (string more in card.MorePictures)
            {
                string url = PictureUrl(addon, more);
                pictures.Add(new Dictionary<string, string> { { "url", url }, { "thumbUrl", url } });
            }

            List<ShopDemonstrationItem> voicePreviews = new List<ShopDemonstrationItem>();
            AddVoicePreview(voicePreviews, addon, "BEAR", card.BearVoicePreviews);
            AddVoicePreview(voicePreviews, addon, "USEC", card.UsecVoicePreviews);
            if (voicePreviews.Count > 0)
            {
                int imageIndex = 0;
                foreach (Dictionary<string, string> detail in pictures)
                {
                    voicePreviews.Insert(imageIndex++, new ShopDemonstrationItem { Url = detail["url"], ThumbUrl = detail["thumbUrl"] });
                }
            }

            content.Offers.Add(
                JsonSerializer.SerializeToElement(
                    new Dictionary<string, object>
                    {
                        { "id", id },
                        { "nameKey", key + "name" },
                        { "descriptionKey", key + "description" },
                        { "subtitleKey", key + "subtitle" },
                        { "countable", !card.BuyOnce },
                        { "detailImages", pictures },
                        { "additionalDemonstrationItems", voicePreviews },
                        { "purchaseMethod", "INTERNAL_CURRENCY" },
                        { "items", new List<object>() },
                        { "tags", new List<string>() },
                        { "relatedOffers", new List<string>() },
                        { "showBundleComposition", false },
                        { "productTint", card.ProductTint ?? "" },
                    }
                )
            );

            content.Prices.Add(
                JsonSerializer.SerializeToElement(
                    new Dictionary<string, object>
                    {
                        { "id", id },
                        { "amount", Math.Max(card.Price, card.OldPrice) },
                        { "amountWithDiscount", card.Price },
                        { "multiplier", 1 },
                        { "status", "AVAILABLE" },
                    }
                )
            );

            content.Grants[id] = BuildGrant(card, kit);
        }
    }

    private static void AddTranslations(ExtensionContent content, string key, Dictionary<string, string> texts)
    {
        foreach (KeyValuePair<string, string> text in texts)
        {
            if (!content.Locale.TryGetValue(text.Key, out Dictionary<string, string>? language))
            {
                language = new Dictionary<string, string>();
                content.Locale[text.Key] = language;
            }
            language[key] = text.Value;
        }
    }

    private string FindGameName(StoreCard card)
    {
        Dictionary<string, string> locale = localeService.GetLocaleDb("en");
        string tpl = "";
        if (card.PresetId.Length > 0 && MongoId.IsValidMongoId(card.PresetId))
        {
            if (
                globalTable.ItemPresets.TryGetValue(new MongoId(card.PresetId), out Preset? preset)
                && preset.Items != null
                && preset.Items.Count > 0
            )
            {
                tpl = preset.Items[0].Template.ToString();
            }
        }
        else if (card.Items.Count > 0)
        {
            tpl = card.Items[0].ItemId ?? "";
        }
        else if (card.Customizations.Count > 0)
        {
            tpl = card.Customizations[0];
        }

        if (tpl.Length > 0 && locale.TryGetValue(tpl + " Name", out string? name) && !string.IsNullOrEmpty(name))
        {
            return card.Items.Count > 0 && card.Items[0].Count > 1 ? name + " x" + card.Items[0].Count : name;
        }

        return card.Id;
    }
}
