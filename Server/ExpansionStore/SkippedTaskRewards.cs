using System.Reflection;
using ExpansionStore.Api;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Reflection.Patching;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Helpers.Quest;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Enums;

namespace ExpansionStore.Server;

[Injectable(InjectionType.Singleton, TypePriority = OnLoadOrder.PostLoad)]
public class SkippedTaskRewards(TarCoinLedger ledger, ISptLogger<SkippedTaskRewards> logger) : IOnLoad
{
    public static SkippedTaskRewards? Instance { get; private set; }

    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        Instance = this;
        new SkippedTaskRewardPatch().Enable();
        return Task.CompletedTask;
    }

    public List<Item> WithoutTarCoins(MongoId sessionId, PmcData pmc, MongoId taskId, IEnumerable<Item> rewards)
    {
        List<Item> all = new List<Item>(rewards);
        List<Item> kept = new List<Item>();
        foreach (Item item in all)
        {
            if (!ContentBackportCoin.IsTarCoin(item.Template))
            {
                kept.Add(item);
            }
        }

        if (kept.Count == all.Count)
        {
            return all;
        }

        HashSet<string> skipped = TaskSkips.StillSkipped(pmc, ledger.Load(sessionId.ToString()));
        if (!skipped.Contains(taskId.ToString()))
        {
            return all;
        }

        logger.Info(
            "[ExpansionStore] " + PlayerName.Of(sessionId) + " handed in skipped task " + taskId + ", its TarCoin reward was left out"
        );
        return kept;
    }
}

public class SkippedTaskRewardPatch : AbstractPatch
{
    protected override MethodBase? GetTargetMethod()
    {
        return typeof(QuestRewardHelper).GetMethod("ApplyQuestReward", BindingFlags.Public | BindingFlags.Instance);
    }

    [PatchPostfix]
    public static void Postfix(
        PmcData profileData,
        MongoId questId,
        QuestStatusEnum state,
        MongoId sessionId,
        ref IEnumerable<Item> __result
    )
    {
        if (state != QuestStatusEnum.Success || __result == null || SkippedTaskRewards.Instance == null)
        {
            return;
        }

        __result = SkippedTaskRewards.Instance.WithoutTarCoins(sessionId, profileData, questId, __result);
    }
}
