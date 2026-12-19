using ExpansionStore.Api;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.Models.Eft.Common;

namespace ExpansionStore.Server;

[Injectable(InjectionType.Singleton)]
public class TarCoinEarningsReader(StoreApi store, ISptLogger<TarCoinEarningsReader> logger)
{
    public long Earned(PmcData? pmc)
    {
        long total = 0;
        if (pmc == null)
        {
            return total;
        }

        foreach (TarCoinEarnings earnings in store.GetEarnings())
        {
            try
            {
                total += Math.Max(0, earnings.Calculate(pmc));
            }
            catch (Exception error)
            {
                logger.Error("[ExpansionStore] couldn't read the TarCoins earned through '" + earnings.Name + "': " + error);
            }
        }

        return total;
    }
}
