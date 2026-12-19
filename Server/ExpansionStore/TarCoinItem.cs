using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Loaders;
using SPTarkov.Server.Core.Models.Spt.Bundles;
using SPTarkov.Server.Core.Models.Spt.Mod;
using SPTarkov.Server.Core.Services.Modding.Custom;
using SPTarkov.Server.Core.Services.Server;
using SPTarkov.Server.Core.Utils;

namespace ExpansionStore.Server;

[Injectable(TypePriority = OnLoadOrder.Preload + 50)]
public class TarCoinItem(CustomItemService customItems, ModSettings settings, JsonUtil jsonUtil, ISptLogger<TarCoinItem> logger) : IOnLoad
{
    public static bool Added { get; private set; }

    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        string path = Path.Combine(settings.ModFolder, "tarcoin", "item.json");
        try
        {
            NewItemFromCloneDetails? details = jsonUtil.Deserialize<NewItemFromCloneDetails>(File.ReadAllText(path));
            if (details == null)
            {
                logger.Error("[ExpansionStore] TarCoin: " + path + " is empty, the TarCoin item is missing");
                return Task.CompletedTask;
            }

            CreateItemResult result = customItems.CreateItemFromClone(details);
            if (!result.Success)
            {
                logger.Error("[ExpansionStore] TarCoin: couldn't add the item: " + string.Join(", ", result.Errors));
                return Task.CompletedTask;
            }

            Added = true;
        }
        catch (Exception error)
        {
            logger.Error("[ExpansionStore] TarCoin: couldn't add the item: " + error);
        }

        return Task.CompletedTask;
    }
}

[Injectable(TypePriority = OnLoadOrder.PostLoad)]
public class TarCoinBundle(
    BundleLoader bundleLoader,
    BundleHashCacheService bundleHashes,
    ModSettings settings,
    JsonUtil jsonUtil,
    ISptLogger<TarCoinBundle> logger
) : IOnLoad
{
    public async Task OnLoadAsync(CancellationToken cancellationToken)
    {
        if (!TarCoinItem.Added)
        {
            return;
        }

        try
        {
            BundleManifestEntry? entry = jsonUtil.Deserialize<BundleManifestEntry>(
                await File.ReadAllTextAsync(Path.Combine(settings.ModFolder, "tarcoin", "bundle.json"), cancellationToken)
            );
            if (entry == null)
            {
                logger.Error("[ExpansionStore] TarCoin: tarcoin/bundle.json is empty, the coin will have no model");
                return;
            }

            if (bundleLoader.GetBundle(entry.Key) != null)
            {
                return;
            }

            string modPath = Path.GetRelativePath(Directory.GetCurrentDirectory(), settings.ModFolder).Replace('\\', '/');
            string file = Path.Join(modPath, "bundles", entry.Key).Replace('\\', '/');
            BundleHashCacheEntry? hash = await bundleHashes.GetOrCalculateHashAsync(file, cancellationToken);
            if (hash == null)
            {
                logger.Error("[ExpansionStore] TarCoin: " + file + " is missing or not a Unity bundle, the coin will have no model");
                return;
            }

            BundleInfo info = new BundleInfo
            {
                ModPath = modPath,
                Bundle = entry,
                Crc = hash.Crc,
                Size = hash.Size,
                ModifiedUtcTicks = hash.ModifiedUtcTicks,
            };
            bundleLoader.AddBundle(entry.Key, info);
            await bundleHashes.WriteCacheAsync(cancellationToken);
        }
        catch (Exception error)
        {
            logger.Error("[ExpansionStore] TarCoin: couldn't add the coin's model: " + error);
        }
    }
}
