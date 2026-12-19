using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BandCareer.Sim;
using UnityEngine;
using YARG.Core.Input;

namespace BandCareer.Game.UI
{
    /// <summary>Every payment in and out, newest first, with what it was for.</summary>
    public sealed class PaymentsScreen : CareerScreen
    {
        private string _selected;
        private CareerList _list;
        private RectTransform _detail;
        private readonly Dictionary<int, int> _after = new Dictionary<int, int>();

        public override string Title => "Money in and out";
        public override string Eyebrow => CareerApp.State.BandName;

        private LedgerEntry Entry => _list?.Selected?.Data as LedgerEntry;

        /// <summary>Opens on the month's latest payment.</summary>
        public PaymentsScreen(MoneyMonth month)
        {
            var entry = Newest().FirstOrDefault(e => e.Date.Calendar.Year == month.Year && e.Date.Calendar.Month == month.Month);
            if (entry != null) _selected = Key(entry);
        }

        private static IEnumerable<LedgerEntry> Newest() => CareerApp.State.Ledger.OrderByDescending(e => e.Date).ThenByDescending(e => e.Id);
        private static string Key(LedgerEntry e) => e.Id.ToString(CultureInfo.InvariantCulture);

        protected override void Build(RectTransform body)
        {
            _list = new CareerList(Ui.Rect(body, "List").Column(0f, CareerTheme.ListWidth));
            _detail = Ui.DetailPanel(body);
            var items = new List<ListItem>();
            string month = null;
            int funds = BandCareer.Sim.Money.Available(CareerApp.State);
            foreach (var e in Newest())
            {
                string next = e.Date.Calendar.ToString("MMMM", CultureInfo.InvariantCulture) + ", Year " + e.Date.Year;
                if (next != month) items.Add(ListItem.Heading(next));
                month = next;
                _after[e.Id] = funds;
                funds -= e.Amount;
                string what = CareerMoney.What(e), about = CareerMoney.For(e);
                items.Add(new ListItem
                {
                    Key = Key(e), Data = e, Title = about ?? what, Sub = (about == null ? "" : what + " · ") + CareerApp.ShortDate(e.Date),
                    Right = CareerMoney.Signed(e.Amount), RightColor = e.Amount > 0 ? CareerTheme.Green : (Color?) null,
                });
            }

            _list.SetItems(items, _selected);
            _list.SelectionChanged += ShowDetail;
            _list.Confirmed += Open;
            ShowDetail();
        }

        // ---- Where it leads ----

        private static GigRecord Gig(LedgerEntry e) => e == null ? null : CareerMoney.Gig(e);

        private static Release Album(LedgerEntry e) =>
            e != null && CareerMoney.Release(e) is Release r && CareerAlbums.IsAlbum(r) ? r : null;

        private static Recording Song(LedgerEntry e) =>
            e == null ? null : CareerMoney.Recording(e) ?? (CareerMoney.Release(e) is Release r && !CareerAlbums.IsAlbum(r) ? CareerRecords.Recording(r.ASide) : null);

        private static Booking Coming(LedgerEntry e) => e != null && CareerMoney.Booking(e) is Booking b && b.Status == BookingStatus.Booked ? b : null;

        public override IEnumerable<CareerButton> Buttons()
        {
            if (Gig(Entry) != null) yield return new CareerButton(MenuAction.Green, "GigReport", Open);
            else if (Album(Entry) != null) yield return new CareerButton(MenuAction.Green, "AlbumPage", Open);
            else if (Song(Entry) != null) yield return new CareerButton(MenuAction.Green, "SongPage", Open);
            else if (Coming(Entry) != null) yield return new CareerButton(MenuAction.Green, "Setlist", Open);
            yield return new CareerButton(MenuAction.Left, "Month", () => _list.JumpSection(-1));
            yield return new CareerButton(MenuAction.Right, "Month", () => _list.JumpSection(1));
        }

        public override void Move(int step, bool repeat) => _list.Move(step, repeat);
        public override void Tick() => _list?.Tick();

        private void Open()
        {
            if (Gig(Entry) is GigRecord gig) LiveScreen.OpenReport(Host, gig);
            else if (Album(Entry) is Release album) Host.Go(new AlbumPageScreen(album.Id));
            else if (Song(Entry) is Recording song) Host.Go(new SongPageScreen(song.Id));
            else if (Coming(Entry) is Booking booking) Host.Go(new SetlistScreen(booking));
        }

        private void ShowDetail()
        {
            _selected = _list.Selected?.Key;
            Ui.Clear(_detail);
            var stack = new CareerStack(_detail, CareerTheme.PanelPadding, 36f, CareerTheme.DetailTextWidth);
            var e = Entry;
            if (e == null)
            {
                stack.Title("No money yet");
                return;
            }

            stack.Eyebrow(CareerApp.LongDate(e.Date) + ", Year " + e.Date.Year).Title(CareerMoney.For(e) ?? CareerMoney.What(e)).Space(4f);
            stack.Fact(CareerMoney.For(e) != null ? CareerMoney.What(e) : e.Amount > 0 ? "Came in" : "Went out", CareerMoney.Signed(e.Amount), e.Amount > 0 ? CareerTheme.Green : CareerTheme.Bright);
            stack.Fact("The band had, after that", CareerApp.Money(_after[e.Id])).Space(14f);

            if (Gig(e) is GigRecord gig)
            {
                stack.Eyebrow("The night", CareerTheme.Pink);
                stack.Fact("The venue paid", CareerApp.Money(gig.Fee));
                stack.Fact("Merch", CareerApp.Money(gig.Merch));
                stack.Fact("Costs", CareerApp.Money(gig.Costs));
                int promotion = CareerMoney.Booking(e)?.PromoSpend ?? 0;
                if (promotion > 0) stack.Fact("Promotion", CareerApp.Money(promotion));
                stack.Fact("So it's", CareerMoney.UpOrDown(gig.Fee + gig.Merch - gig.Costs - promotion).ToLowerInvariant(), CareerTheme.Bright);
            }
            else if (Album(e) is Release album) Record(stack, album, "The record");
            else if (Song(e) is Recording song)
            {
                if (e.Kind == LedgerKinds.Recording) stack.Fact("Where", CareerRecords.Studio(song.Studio)).Space(14f);
                if (CareerRecords.Single(song) is Release single) Record(stack, single, "The single");
            }
        }

        /// <summary>What a record has cost the band and what it's brought in.</summary>
        public static void Record(CareerStack stack, Release release, string title)
        {
            var money = CareerApp.Career.ReleaseMoney(CareerApp.State, release.Id);
            stack.Eyebrow(title, CareerTheme.Pink);
            stack.Fact("Recording", CareerApp.Money(money.Recording));
            stack.Fact("Promotion", CareerApp.Money(money.Promotion));
            if (release.Date > CareerApp.State.Today) return;
            stack.Fact("Earned so far", CareerApp.Money(money.Earned));
            stack.Fact("So it's", CareerMoney.UpOrDown(money.Net).ToLowerInvariant(), CareerTheme.Bright);
        }
    }
}
