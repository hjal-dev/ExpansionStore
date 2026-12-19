using System.Collections.Concurrent;
using System.Reflection;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Reflection.Patching;
using SPTarkov.Server.Core.Controllers;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Eft.Prestige;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Servers;
using SPTarkov.Server.Core.Utils;

namespace ExpansionStore.Server;

[Injectable(TypePriority = OnLoadOrder.PostLoad)]
public class PrestigeTokens(TokenService tokens, SaveServer saveServer, TemplateTable templateTable, ISptLogger<PrestigeTokens> logger)
    : IOnLoad
{
    private static readonly ConcurrentDictionary<string, DateTime> _armed = new ConcurrentDictionary<string, DateTime>();

    public static PrestigeTokens? Instance { get; private set; }

    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        Instance = this;
        new TokenPrestigePatch().Enable();
        return Task.CompletedTask;
    }

    public TokenUseResponse Arm(MongoId sessionId)
    {
        TokenUseResponse response = new TokenUseResponse();
        string profileId = sessionId.ToString();
        PmcData? pmc = saveServer.GetProfile(sessionId)?.CharacterData?.PmcData;
        if (pmc == null)
        {
            response.Error = "no_profile";
            response.Message = "Profile not found";
            return response;
        }

        int maxLevel = templateTable.Prestige?.Elements?.Count ?? 0;
        int level = pmc.Info?.PrestigeLevel ?? 0;
        if (level >= maxLevel)
        {
            response.Error = "max_prestige";
            response.Message = "You are already at the highest prestige";
            return response;
        }

        int owned = tokens.Count(profileId, "prestige");
        response.Remaining = owned;
        if (owned <= 0)
        {
            response.Error = "no_tokens";
            response.Message = "You have no Prestige tokens. Buy them in the Expansion Store";
            return response;
        }

        _armed[profileId] = DateTime.UtcNow.AddMinutes(15);
        response.Ok = true;
        return response;
    }

    public void OnObtain(MongoId sessionId, ref ObtainPrestigeRequestList request)
    {
        string profileId = sessionId.ToString();
        if (!_armed.TryRemove(profileId, out DateTime until) || DateTime.UtcNow > until)
        {
            return;
        }

        PmcData? pmc = saveServer.GetProfile(sessionId)?.CharacterData?.PmcData;
        if (pmc?.Inventory?.Items == null || pmc.Inventory.Stash == null)
        {
            logger.Error(
                "[ExpansionStore] prestige token: couldn't read the stash of "
                    + PlayerName.Of(sessionId)
                    + ", leaving the prestige as the game sent it"
            );
            return;
        }

        TokenUseResponse used = tokens.Consume(profileId, "prestige", "prestige-" + Guid.NewGuid().ToString("N"));
        if (!used.Ok)
        {
            logger.Warning(
                "[ExpansionStore] prestige token for "
                    + PlayerName.Of(sessionId)
                    + " couldn't be used ("
                    + used.Message
                    + "), leaving the prestige as the game sent it"
            );
            return;
        }

        ObtainPrestigeRequestList whole = new ObtainPrestigeRequestList();
        string stashId = pmc.Inventory.Stash.Value.ToString();
        foreach (Item item in pmc.Inventory.Items)
        {
            if (item.ParentId == stashId && item.SlotId == "hideout")
            {
                ObtainPrestigeRequest entry = new ObtainPrestigeRequest();
                entry.Id = item.Id;
                whole.Add(entry);
            }
        }

        request = whole;
        logger.Info(
            "[ExpansionStore] prestige token used by "
                + PlayerName.Of(sessionId)
                + ": "
                + whole.Count
                + " stash item(s) go to their messages"
        );
    }
}

[IgnoreAutoPatch]
public class TokenPrestigePatch : AbstractPatch
{
    protected override MethodBase? GetTargetMethod()
    {
        return typeof(PrestigeController).GetMethod("ObtainPrestige", BindingFlags.Public | BindingFlags.Instance);
    }

    [PatchPrefix]
    public static void Prefix(MongoId sessionId, ref ObtainPrestigeRequestList request)
    {
        try
        {
            PrestigeTokens.Instance?.OnObtain(sessionId, ref request);
        }
        catch (Exception) { }
    }
}

[Injectable(TypePriority = OnLoadOrder.Routers)]
public class PrestigeTokenRouter(JsonUtil jsonUtil, PrestigeTokenCallbacks callbacks)
    : StaticRouter(
        jsonUtil,
        [
            new RouteAction<ClientModsRequest>("/expansionstore/prestige/arm", async (url, info, sessionId, output, cancellationToken) =>
                callbacks.Arm(sessionId)
            ),
        ]
    ) { }

[Injectable]
public class PrestigeTokenCallbacks(PrestigeTokens prestige, HttpResponseUtil httpResponseUtil)
{
    public string Arm(MongoId sessionId)
    {
        return httpResponseUtil.NoBody(prestige.Arm(sessionId));
    }
}
