using ExpansionStore.Api;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Routers;

namespace ExpansionStore.Server;

[Injectable(TypePriority = int.MaxValue - 1000)]
public class StoreImages(
    ImageRouter imageRouter,
    StoreCatalog catalog,
    StoreExtensions extensions,
    WeaponPresets weaponPresets,
    TokenOffers tokenOffers,
    CodeAddons codeAddons,
    StoreApi api,
    ISptLogger<StoreImages> logger
) : IOnLoad
{
    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        HashSet<string> registered = new HashSet<string>();

        string folder = Path.Combine(catalog.StoreFolder, "images");
        if (!Directory.Exists(folder))
        {
            logger.Warning("[ExpansionStore] no store images at " + folder + ". Reinstall the mod");
            return Task.CompletedTask;
        }

        foreach (string file in Directory.GetFiles(folder))
        {
            string id = Path.GetFileNameWithoutExtension(file);
            imageRouter.AddRoute("/files/shop/" + id, file);
            registered.Add(id);
        }

        RegisterExtensionImages(registered);

        string standIn = Path.Combine(catalog.ModFolderWwwRoot, "shop", "transparent.png");
        if (File.Exists(standIn))
        {
            imageRouter.AddRoute("/files/shop/" + CodeAddons.BlankPicture, standIn);
            foreach (string path in StoreCatalog.FindMissingImages(catalog.StoreFolder))
            {
                imageRouter.AddRoute(Path.ChangeExtension(path, null), standIn);
            }
        }

        return Task.CompletedTask;
    }

    private void RegisterExtensionImages(HashSet<string> registered)
    {
        foreach (string extensionFolder in extensions.FindFolders())
        {
            string imagesFolder = Path.Combine(extensionFolder, "images");
            if (!Directory.Exists(imagesFolder))
            {
                continue;
            }

            string name = extensions.NameFor(extensionFolder);
            foreach (string file in Directory.GetFiles(imagesFolder))
            {
                string id = Path.GetFileNameWithoutExtension(file);
                if (!registered.Add(id))
                {
                    logger.Warning("[ExpansionStore] extension '" + name + "': image " + id + " already exists, skipped");
                    continue;
                }

                imageRouter.AddRoute("/files/shop/" + id, file);
            }
        }

        foreach (AddonInfo addon in extensions.FindCodeAddons())
        {
            foreach (KeyValuePair<string, string> image in codeAddons.FindImages(addon))
            {
                if (registered.Add(image.Key))
                {
                    imageRouter.AddRoute("/files/shop/" + image.Key, image.Value);
                }
            }
        }

        List<KeyValuePair<string, string>> codeImages = weaponPresets.FindImages();
        codeImages.AddRange(tokenOffers.FindImages());
        foreach (TokenKind kind in api.GetTokenKinds())
        {
            if (kind.Icon.Length > 0 && File.Exists(kind.Icon))
            {
                codeImages.Add(new KeyValuePair<string, string>(TokenOffers.PictureFor(kind.Id), kind.Icon));
            }
        }
        foreach (KeyValuePair<string, string> image in codeImages)
        {
            if (registered.Add(image.Key))
            {
                imageRouter.AddRoute("/files/shop/" + image.Key, image.Value);
            }
        }
    }
}
