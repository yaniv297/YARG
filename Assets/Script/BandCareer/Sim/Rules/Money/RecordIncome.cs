using System;
using System.Collections.Generic;
using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>
    /// MONEY T129: what records earn. Every Monday, after the week's listening: a little per listen of every recording (credited to
    /// the release it first came out on), and copies sold. Copies are people: each record has so many who would own it (deeper
    /// fans who have heard it, more of them when the record is loved, and anyone who keeps coming back to it), a good share of
    /// the missing ones buy in its first weeks and a few each week after that for good, as new fans find it. Reads the listening,
    /// never changes it. The money is paid on the first Monday of each month: one line per release while it is fresh, one line
    /// for the whole back catalogue; every release keeps its own lifetime totals (Release.Income).
    /// </summary>
    internal static class RecordIncome
    {
        public static void Week(World world, CareerState s)
        {
            var t = world.Tuning.Money;
            var outNow = s.Releases.Where(r => r.Date <= s.Today).ToList();
            if (outNow.Count == 0) return;
            var byId = new Dictionary<int, Release>();
            foreach (var r in outNow) byId[r.Id] = r;
            var recordings = new Dictionary<int, Recording>();
            foreach (var rec in s.Recordings) recordings[rec.Id] = rec;

            foreach (var rel in outNow) Sell(t, s, rel, recordings);

            foreach (var rec in s.Recordings)
            {
                if (!rec.IsOut(s.Today) || rec.LastListens <= 0) continue;
                if (rec.FirstReleaseId.HasValue && byId.TryGetValue(rec.FirstReleaseId.Value, out var rel)) rel.Income.StreamingOwed += rec.LastListens * t.PerListen;
            }

            if (s.Today.Calendar.Day <= 7) Pay(t, s, outNow);
        }

        private static void Sell(MoneyTuning t, CareerState s, Release rel, Dictionary<int, Recording> recordings)
        {
            int age = s.Today.DaysSince(rel.Date);
            double buyers = WouldOwn(t, s, rel, recordings);
            // A record that was out before this existed (an older save) has already sold to the people who wanted it.
            rel.Income ??= new ReleaseIncome { Owners = age >= 7 ? buyers : 0 };
            var inc = rel.Income;
            // A few owners drift off every week. While the record still has that many takers somebody new buys in their place, so
            // sales never quite stop; on top of that, some of the people who would own it and don't yet.
            double drifted = inc.Owners * t.OwnersLostPerWeek;
            double sold = Math.Min(drifted, buyers * t.OwnersLostPerWeek)
                          + Math.Max(0, buyers - inc.Owners) * (age < 7 * t.FreshSalesWeeks ? t.FreshSalesRate : t.CatalogueSalesRate);
            inc.Owners += sold - drifted;
            inc.Copies += sold;
            inc.LastCopies = sold;
            inc.SalesOwed += sold * (rel.Kind == ReleaseKind.Album ? t.AlbumPrice : rel.Kind == ReleaseKind.EP ? t.EpPrice : t.SinglePrice);
        }

        /// <summary>How many people would own this record by now.</summary>
        private static double WouldOwn(MoneyTuning t, CareerState s, Release rel, Dictionary<int, Recording> recordings)
        {
            double total = 0;
            if (rel.Kind != ReleaseKind.Single)
            {
                if (rel.Album == null) return 0;
                foreach (var kv in rel.Album.Scenes)
                    total += Buyers(t, s, kv.Key, kv.Value.FansHeard, kv.Value.PublicHeard, kv.Value.Committed, kv.Value.Core);
                return total;
            }

            // A single taken from a record that is already out isn't sold on its own: it sends people to the record.
            if (!recordings.TryGetValue(rel.ASide, out var rec) || rec.FirstReleaseId.HasValue && rec.FirstReleaseId != rel.Id) return 0;
            foreach (var kv in rec.Scenes)
                total += Buyers(t, s, kv.Key, kv.Value.FansHeard, kv.Value.PublicAware, kv.Value.Engaged, kv.Value.Core);
            return total * t.SingleBuyShare;
        }

        private static double Buyers(MoneyTuning t, CareerState s, string sceneId, double fansHeard, double publicHeard, double keen, double core)
        {
            double heard = fansHeard + publicHeard;
            if (heard <= 0) return 0;
            double love = Math.Min(1, core / heard / t.LovedCoreShare); // 1 = a beloved record
            double deeper = 0;
            if (fansHeard > 0 && s.Fans.TryGetValue(sceneId, out var f) && f.Everywhere > 0)
            {
                deeper = Math.Min(1, fansHeard / f.Everywhere)
                         * ((f.Devoted + f.ElsewhereDevoted) * t.BuyDevoted + (f.Established + f.ElsewhereEstablished) * t.BuyEstablished);
            }

            return deeper * (t.BuyUnloved + (1 - t.BuyUnloved) * love) + (keen + core) * t.BuyKeepers;
        }

        private static void Pay(MoneyTuning t, CareerState s, List<Release> outNow)
        {
            int oldStreaming = 0, oldSales = 0;
            foreach (var rel in outNow)
            {
                var inc = rel.Income;
                int streaming = (int) Math.Floor(inc.StreamingOwed), sales = (int) Math.Floor(inc.SalesOwed);
                inc.StreamingOwed -= streaming;
                inc.SalesOwed -= sales;
                inc.Streaming += streaming;
                inc.Sales += sales;
                if (s.Today.DaysSince(rel.Date) < 7 * t.OwnLineWeeks)
                {
                    if (streaming > 0) Money.Record(s, LedgerKinds.Streaming, streaming, release: rel.Id);
                    if (sales > 0) Money.Record(s, LedgerKinds.DirectSales, sales, release: rel.Id);
                }
                else
                {
                    oldStreaming += streaming;
                    oldSales += sales;
                }
            }

            if (oldStreaming > 0) Money.Record(s, LedgerKinds.Streaming, oldStreaming);
            if (oldSales > 0) Money.Record(s, LedgerKinds.DirectSales, oldSales);
        }
    }
}
