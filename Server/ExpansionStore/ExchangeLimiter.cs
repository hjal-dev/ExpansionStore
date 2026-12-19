using System.Globalization;
using SPTarkov.DI.Annotations;

namespace ExpansionStore.Server;

[Injectable(InjectionType.Singleton)]
public class ExchangeLimiter(ModSettings settings, StoreCatalog catalog)
{
    public int Limit
    {
        get { return Math.Max(0, settings.Config.ExchangeLimitTarCoins); }
    }

    public TimeSpan Window
    {
        get { return TimeSpan.FromHours(Math.Max(0.01, settings.Config.ExchangeWindowHours)); }
    }

    public bool IsExchange(string offerId)
    {
        OfferGrant? grant = catalog.GetGrant(offerId);
        return grant != null && grant.Exchange;
    }

    public long GetRemaining(LedgerData data, DateTime nowUtc)
    {
        long used = 0;
        foreach (ActiveExchange exchange in GetActive(data, nowUtc))
        {
            used += exchange.Amount;
        }

        return Math.Max(0, Limit - used);
    }

    public DateTime? WhenAffordable(LedgerData data, long price, DateTime nowUtc)
    {
        if (price > Limit)
        {
            return null;
        }

        List<ActiveExchange> active = GetActive(data, nowUtc);
        long remaining = Limit;
        foreach (ActiveExchange exchange in active)
        {
            remaining -= exchange.Amount;
        }

        if (remaining >= price)
        {
            return null;
        }

        active.Sort(
            delegate(ActiveExchange a, ActiveExchange b)
            {
                return a.At.CompareTo(b.At);
            }
        );
        foreach (ActiveExchange exchange in active)
        {
            remaining += exchange.Amount;
            if (remaining >= price)
            {
                return exchange.At + Window;
            }
        }

        return null;
    }

    public static string FormatWait(TimeSpan wait)
    {
        if (wait.TotalMinutes < 1)
        {
            return "under a minute";
        }

        int hours = (int)wait.TotalHours;
        int minutes = (int)Math.Ceiling(wait.TotalMinutes - hours * 60);
        if (minutes == 60)
        {
            hours++;
            minutes = 0;
        }

        if (hours == 0)
        {
            return minutes + " min";
        }

        return minutes == 0 ? hours + " h" : hours + " h " + minutes + " min";
    }

    public DateTime? NextFree(LedgerData data, DateTime nowUtc)
    {
        DateTime? oldest = null;
        foreach (ActiveExchange exchange in GetActive(data, nowUtc))
        {
            if (!oldest.HasValue || exchange.At < oldest.Value)
            {
                oldest = exchange.At;
            }
        }

        return oldest.HasValue ? oldest.Value + Window : (DateTime?)null;
    }

    private class ActiveExchange
    {
        public DateTime At;
        public long Amount;
    }

    private List<ActiveExchange> GetActive(LedgerData data, DateTime nowUtc)
    {
        List<ActiveExchange> active = new List<ActiveExchange>();
        DateTime windowStart = nowUtc - Window;

        foreach (LedgerEntry entry in data.History)
        {
            bool counts = entry.Kind == "exchange" || (entry.Kind == "purchase" && entry.OfferId != null && IsExchange(entry.OfferId));
            if (!counts)
            {
                continue;
            }

            if (!DateTime.TryParse(entry.Time, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTime at))
            {
                continue;
            }

            at = at.ToUniversalTime();
            if (at > windowStart)
            {
                ActiveExchange exchange = new ActiveExchange();
                exchange.At = at;
                exchange.Amount = entry.Amount;
                active.Add(exchange);
            }
        }

        return active;
    }
}
