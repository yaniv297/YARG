using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;
using UnityEngine;
using YARG.Core.Input;

namespace BandCareer.Game.UI
{
    /// <summary>The band's business: getting records and gigs heard about, and the money.</summary>
    public sealed class ManagementScreen : CareerScreen
    {
        private const string MoneyKey = "money", MerchKey = "merch";

        private string _selected;
        private CareerList _list;
        private RectTransform _detail;

        public override CareerTab Tab => CareerTab.Management;
        public override string Eyebrow => "Management";

        private Recording Song => _list?.Selected?.Data as Recording;
        private Release Album => _list?.Selected?.Data as Release;
        private Booking Gig => _list?.Selected?.Data as Booking;
        private bool OnMoney => _list?.Selected?.Key == MoneyKey;
        private bool OnMerch => _list?.Selected?.Key == MerchKey;
        private static int ShirtsCost => CareerApp.World.Tuning.Money.ShirtsCost;
        private static bool CanMakeShirts => !CareerApp.State.ShirtsMadeOn.HasValue && Money.Available(CareerApp.State) >= ShirtsCost;

        protected override void Build(RectTransform body)
        {
            var state = CareerApp.State;
            _list = new CareerList(Ui.Rect(body, "List").Column(0f, CareerTheme.ListWidth));
            _detail = Ui.DetailPanel(body);
            var items = new List<ListItem>();

            var songs = state.Recordings.Where(CareerRecords.IsOut).OrderByDescending(r => r.ReleasedOn).ToList();
            var albums = state.Releases.Where(r => CareerAlbums.IsAlbum(r) && r.Date <= state.Today).OrderByDescending(r => r.Date).ToList();
            items.Add(ListItem.Heading(songs.Count + albums.Count == 0 ? "Nothing out to promote" : "Promote a record", songs.Count + albums.Count == 0 ? null : "Listens"));
            items.AddRange(albums.Select(r => new ListItem { Key = "album" + r.Id, Data = r, Title = r.Title, Sub = r.Kind == ReleaseKind.EP ? "EP" : "Album" }));
            items.AddRange(songs.Select(r => new ListItem
            {
                Key = "song" + r.Id, Data = r, Title = CareerRecords.Song(r).Title, Sub = Promoted(r) ? "Being promoted" : "Not being promoted",
                Right = CareerText.Number(r.LastListens) + " this week",
            }));

            var gigs = state.Bookings.Where(b => b.Status == BookingStatus.Booked && b.Date > state.Today && b.VenueId != null && b.Special == null).OrderBy(b => b.Date).ToList();
            items.Add(ListItem.Heading(gigs.Count == 0 ? "No gigs to promote" : "Promote a gig"));
            items.AddRange(gigs.Select(b => new ListItem { Key = "gig" + b.Id, Data = b, Title = CareerText.WhereName(b), Sub = CareerApp.LongDate(b.Date) }));

            items.Add(ListItem.Heading("The merch table"));
            items.Add(new ListItem
            {
                Key = MerchKey, Title = "T-shirts", Sub = state.ShirtsMadeOn.HasValue ? "On sale at every gig" : "None made yet",
                Right = state.ShirtsMadeOn.HasValue ? null : CareerApp.Money(ShirtsCost),
            });

            items.Add(ListItem.Heading("The money"));
            items.Add(new ListItem { Key = MoneyKey, Title = "Month by month", Right = CareerApp.Money(state.Funds) });

            _list.SetItems(items, _selected);
            _list.SelectionChanged += ShowDetail;
            _list.Confirmed += Open;
            ShowDetail();
        }

        private static bool Promoted(Recording r) => CareerRecords.Promotions(r).Any(CareerRecords.IsRunning);

        public override IEnumerable<CareerButton> Buttons()
        {
            if (Song != null || Album != null) yield return new CareerButton(MenuAction.Green, "Promote", Open);
            else if (Gig != null) yield return new CareerButton(MenuAction.Green, "PromoteGig", Open);
            else if (OnMerch && CanMakeShirts) yield return new CareerButton(MenuAction.Green, "MakeShirts", Open);
            else if (OnMoney) yield return new CareerButton(MenuAction.Green, "Open", Open);
        }

        public override void Move(int step, bool repeat) => _list.Move(step, repeat);
        public override void Tick() => _list?.Tick();

        private void Open()
        {
            if (Song != null) Host.Go(new PromoteScreen(Song.Id));
            else if (Album != null) Host.Go(PromoteScreen.ForRecord(Album.Id));
            else if (Gig != null) Host.Go(new PromoteShowScreen(Gig));
            else if (OnMerch && CanMakeShirts)
            {
                CareerApp.Save.Run("shirts", s => CareerApp.Career.MakeShirts(s));
                Redraw();
            }
            else if (OnMoney) Host.Go(new MoneyScreen());
        }

        private void ShowDetail()
        {
            _selected = _list.Selected?.Key;
            Ui.Clear(_detail);
            var stack = new CareerStack(_detail, CareerTheme.PanelPadding, 36f, CareerTheme.DetailTextWidth);
            var state = CareerApp.State;
            if (Song is Recording r)
            {
                stack.Eyebrow("Out since " + CareerText.DateAndYear(r.ReleasedOn.Value)).Title(CareerRecords.Song(r).Title);
                stack.Body("Posters, the music papers, the radio stations, or a video. It brings people to the song. Whether they like it is up to the song.");
                stack.Space(8f).Fact("Listens so far", r.TotalListens.ToString("N0", System.Globalization.CultureInfo.InvariantCulture)).Fact("Best week", CareerText.Number(r.PeakListens)).Fact("Fans it has won", CareerText.Number(r.FansWon));
                stack.Fact("Promotion now", Promoted(r) ? "Running" : "None");
            }
            else if (Album is Release a)
            {
                stack.Eyebrow("Out since " + CareerText.DateAndYear(a.Date)).Title(a.Title);
                stack.Body("Posters, the music papers or the national press. Stations play songs, so a song from it goes to the radio on its own.");
            }
            else if (Gig is Booking b)
            {
                stack.Eyebrow(CareerApp.LongDate(b.Date)).Title(CareerText.WhereName(b));
                stack.Body("Posters and flyers, so more people turn up on the night.");
                stack.Space(8f).Fact("Holds", CareerText.Number(CareerText.Where(b).Capacity));
            }
            else if (OnMerch)
            {
                stack.Eyebrow("The merch table").Title("T-shirts");
                if (state.ShirtsMadeOn is GameDate made)
                {
                    int sold = state.Ledger.Where(e => e.Kind == LedgerKinds.Merch).Sum(e => e.Amount);
                    stack.Body("The band's name on a black shirt. Somebody always wants one after a gig.");
                    stack.Space(8f).Fact("Made on", CareerText.DateAndYear(made)).Fact("Sold so far", CareerApp.Money(sold), CareerTheme.Green);
                }
                else
                {
                    stack.Body("There's nothing on the merch table yet. Shirts have to be paid for before anybody can buy one, and then they sell at every gig.");
                    stack.Space(8f).Fact("They cost", CareerApp.Money(ShirtsCost)).Fact("Money available", CareerApp.Money(Money.Available(state)));
                }
            }
            else
            {
                stack.Eyebrow("The money").Title(CareerApp.Money(state.Funds));
                var m = CareerMoney.ThisMonth();
                int aside = state.Funds - Money.Available(state);
                if (aside > 0) stack.Fact("Set aside for gigs", CareerApp.Money(aside));
                stack.Fact("In this month", CareerApp.Money(m.In.Where(k => k.Key != LedgerKinds.Start).Sum(k => k.Value)), CareerTheme.Green);
                stack.Fact("Out this month", CareerApp.Money(m.Out.Sum(k => k.Value)));
            }
        }
    }
}
