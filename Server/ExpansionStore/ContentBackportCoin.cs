using ExpansionStore.Api;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Spt.Tables;

namespace ExpansionStore.Server;

[Injectable(TypePriority = int.MaxValue - 2000)]
public class ContentBackportCoin(TemplateTable templateTable) : IOnLoad
{
    private static readonly MongoId TheirCoin = new MongoId("69dd0de23dfe95d9e70b5ebb");
    private static readonly MongoId OurCoin = new MongoId(StoreItems.TarCoin);

    public static bool Hidden { get; private set; }

    public static bool IsTarCoin(MongoId id)
    {
        return id == OurCoin || id == TheirCoin;
    }

    public static bool IsHidden(string id)
    {
        return Hidden && id == TheirCoin.ToString();
    }

    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        if (!TarCoinItem.Added || !templateTable.Items.ContainsKey(TheirCoin))
        {
            return Task.CompletedTask;
        }

        foreach (TemplateItem item in templateTable.Items.Values)
        {
            if (item.Properties?.Grids == null)
            {
                continue;
            }

            foreach (Grid grid in item.Properties.Grids)
            {
                if (grid.Properties?.Filters == null)
                {
                    continue;
                }

                foreach (GridFilter filter in grid.Properties.Filters)
                {
                    CopyRule(filter.Filter);
                    CopyRule(filter.ExcludedFilter);
                }
            }
        }

        templateTable.Handbook.Items.RemoveAll(entry => entry.Id == TheirCoin);
        Hidden = true;
        return Task.CompletedTask;
    }

    private static void CopyRule(HashSet<MongoId>? items)
    {
        if (items != null && items.Contains(TheirCoin))
        {
            items.Add(OurCoin);
        }
    }
}
