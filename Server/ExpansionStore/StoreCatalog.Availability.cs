using System.Text.Json;
using SPTarkov.Server.Core.Models.Common;

namespace ExpansionStore.Server;

public partial class StoreCatalog
{
    private void WorkOutAvailability()
    {
        Dictionary<string, int> prices = new Dictionary<string, int>();
        foreach (JsonElement price in _prices)
        {
            string id = GetString(price, "id");
            int amount = 0;
            if (price.TryGetProperty("amountWithDiscount", out JsonElement value) && value.ValueKind == JsonValueKind.Number)
            {
                value.TryGetInt32(out amount);
            }
            prices[id] = amount;
        }

        int buyable = 0;
        int missingClothing = 0;

        foreach (KeyValuePair<string, OfferGrant> entry in _grants)
        {
            string id = entry.Key;
            OfferGrant grant = entry.Value;

            OfferAvailability availability = new OfferAvailability();
            prices.TryGetValue(id, out int amount);
            availability.Price = amount;
            _availability[id] = availability;

            int missing = CountMissingCustomizations(grant);
            int missingItems = CountMissingItems(grant);
            string? customProblem = FindCustomProblem(grant);

            if (grant.Problem != null)
            {
                availability.Reason = grant.Problem;
            }
            else if (amount <= 0)
            {
                availability.Reason = "No price";
            }
            else if (customProblem != null)
            {
                availability.Reason = customProblem;
                logger.Warning("[ExpansionStore] '" + grant.Name + "' (" + id + ") isn't for sale: " + customProblem);
            }
            else if (missing > 0)
            {
                availability.Reason = missing + " item(s) don't exist in this game version";
                missingClothing++;
            }
            else if (grant.Gift != null && !giftService.GiftExists(grant.Gift))
            {
                availability.Reason = "Gift '" + grant.Gift + "' doesn't exist on this server";
                logger.Warning(
                    "[ExpansionStore] '"
                        + grant.Name
                        + "' ("
                        + id
                        + ") names gift '"
                        + grant.Gift
                        + "', which isn't in configs/gifts.json, so it's not for sale"
                );
            }
            else if (missingItems > 0)
            {
                availability.Reason = missingItems + " item(s) don't exist in this game version";
                logger.Warning(
                    "[ExpansionStore] '"
                        + grant.Name
                        + "' ("
                        + id
                        + ") names "
                        + missingItems
                        + " item(s) this server doesn't have, or a count below 1, so it's not for sale"
                );
            }
            else
            {
                availability.Purchasable = true;
                buyable++;
            }
        }

        logger.Info(
            "[ExpansionStore] "
                + buyable
                + " of "
                + _grants.Count
                + " cards can be bought, "
                + missingClothing
                + " need clothing this server doesn't have. Add-ons: "
                + extensions.DescribeAddons()
        );

        string changes = settings.DescribeChanges();
        if (changes.Length > 0)
        {
            logger.Info("[ExpansionStore] changed in config.json: " + changes);
        }
    }

    public static List<string> FindMissingImages(string storeFolder)
    {
        List<string> missing = new List<string>();
        string contentPath = Path.Combine(storeFolder, "content.json");
        if (!File.Exists(contentPath))
        {
            return missing;
        }

        string contentText = File.ReadAllText(contentPath);
        HashSet<string> available = new HashSet<string>();
        string folder = Path.Combine(storeFolder, "images");
        if (Directory.Exists(folder))
        {
            foreach (string file in Directory.GetFiles(folder))
            {
                available.Add(Path.GetFileNameWithoutExtension(file));
            }
        }

        HashSet<string> seen = new HashSet<string>();
        foreach (
            System.Text.RegularExpressions.Match match in System.Text.RegularExpressions.Regex.Matches(contentText, "/files/shop/[^\"/?]+")
        )
        {
            string path = match.Value;
            if (!seen.Add(path))
            {
                continue;
            }

            if (!available.Contains(Path.GetFileNameWithoutExtension(path)))
            {
                missing.Add(path);
            }
        }

        return missing;
    }

    private string? FindCustomProblem(OfferGrant grant)
    {
        bool givesNothing =
            grant.Items.Count == 0
            && grant.Customizations.Count == 0
            && grant.StashRows == 0
            && grant.Gift == null
            && !grant.ItemTree.HasValue
            && grant.Tokens.Count == 0
            && grant.Custom.Count == 0
            && grant.CoveredOffers.Count == 0
            && grant.TraderUnlocks.Count == 0
            && !grant.Feature;
        if (givesNothing)
        {
            return "This offer doesn't give anything";
        }

        foreach (CustomKindUse reward in grant.Custom)
        {
            if (api.FindReward(reward.Kind ?? "") == null)
            {
                return "No installed mod adds the reward '" + reward.Kind + "'";
            }
        }

        if (grant.Requirements != null)
        {
            foreach (CustomKindUse requirement in grant.Requirements.Custom)
            {
                if (api.FindRequirement(requirement.Kind ?? "") == null)
                {
                    return "No installed mod adds the lock '" + requirement.Kind + "'";
                }
            }
        }

        foreach (KeyValuePair<string, int> token in grant.Tokens)
        {
            if (token.Value < 1 || (!TokenService.Names.ContainsKey(token.Key) && api.FindToken(token.Key) == null))
            {
                return "Unknown token '" + token.Key + "', or a count below 1";
            }
        }

        if (grant.StashRows < 0)
        {
            return "Stash lines can't be negative";
        }

        return null;
    }

    private int CountMissingCustomizations(OfferGrant grant)
    {
        int missing = 0;

        foreach (CustomizationGrant customization in grant.Customizations)
        {
            if (!MongoId.IsValidMongoId(customization.Id) || !templateTable.Customization.ContainsKey(new MongoId(customization.Id)))
            {
                missing++;
            }
        }

        return missing;
    }

    private int CountMissingItems(OfferGrant grant)
    {
        int missing = 0;

        foreach (ItemGrant item in grant.Items)
        {
            if (item.Count < 1 || !MongoId.IsValidMongoId(item.Tpl) || !templateTable.Items.ContainsKey(new MongoId(item.Tpl)))
            {
                missing++;
            }
        }

        if (grant.ItemTree.HasValue && grant.ItemTree.Value.ValueKind == JsonValueKind.Array)
        {
            foreach (JsonElement treeItem in grant.ItemTree.Value.EnumerateArray())
            {
                string tpl = GetString(treeItem, "_tpl");
                if (!MongoId.IsValidMongoId(tpl) || !templateTable.Items.ContainsKey(new MongoId(tpl)))
                {
                    missing++;
                }
            }
        }

        return missing;
    }
}
