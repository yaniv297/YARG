using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;
using UnityEngine;
using YARG.Core.Input;
using YARG.Menu.Persistent;

namespace BandCareer.Game.UI
{
    /// <summary>The gigs that are booked, and every venue in the city with what it would say to the band today.</summary>
    public sealed class LiveScreen : CareerScreen
    {
        private static VenueFilter _filter = VenueFilter.Everything;

        private const string Good = "cat:good", Small = "cat:small", Big = "cat:big", Earlier = "cat:earlier", Cities = "cat:cities", Festivals = "cat:festivals";

        /// <summary>Another city's venues, or null for home.</summary>
        private readonly string _city;

        public LiveScreen(string cityId = null) => _city = cityId;

        private CityDef City => _city == null ? null : CareerApp.World.AllCities.FirstOrDefault(c => c.Id == _city);

        /// <summary>The category being looked through, or null on the front page.</summary>
        private string _section;
        private string _selected;
        /// <summary>The venue's yes, shown once on the booking it made.</summary>
        private string _answer, _answerKey;
        private CareerList _list;
        private RectTransform _detail;

        public override CareerTab Tab => CareerTab.Live;
        public override string Eyebrow => City == null ? "Live" : "Live · " + City.Name;

        private Booking Gig => _list?.Selected?.Data as Booking;
        private GigRecord Played => _list?.Selected?.Data as GigRecord;
        /// <summary>Where the selected gig was played, when there's a free date there.</summary>
        private VenueOutlook Again => Played == null ? null : CareerVenues.All.FirstOrDefault(v => v.Venue.Id == Played.VenueId && v.FirstDate != null);
        private VenueOutlook Venue => _list?.Selected?.Data as VenueOutlook;
        private const string BandsKey = "local-bands", ActsKey = "acts";
        private bool OnBands => _list?.Selected?.Key == BandsKey;

        protected override void Build(RectTransform body)
        {
            _list = new CareerList(Ui.Rect(body, "List").Column(0f, CareerTheme.ListWidth));
            _detail = Ui.DetailPanel(body);
            var items = new List<ListItem>();
            var today = CareerApp.State.Today;
            if (City != null)
            {
                BuildCity(items);
                return;
            }

            int known = CareerApp.Career.LocalBands(CareerApp.State).Count;
            if (known > 0) items.Add(new ListItem { Key = BandsKey, Title = "Local bands", Sub = "Ask to support, share a night or have one open", Right = CareerText.Number(known) });
            if (CareerApp.State.Gigs.Count > 0 && CareerApp.Career.AskableActs(CareerApp.State).Count > 0)
                items.Add(new ListItem { Key = ActsKey, Data = ActsKey, Title = "Bigger acts", Sub = "Ask a real act to take you on tour" });

            if (CareerApp.State.Gigs.Count > 0)
                items.Add(new ListItem { Key = "history", Data = "history", Title = "Setlist history", Sub = "Past sets, and how often each song was played", Right = CareerApp.Count(CareerApp.State.Gigs.Count, "gig") });

            var upcoming = CareerApp.State.Bookings.Where(b => b.Status == BookingStatus.Booked && b.Date >= today).OrderBy(b => b.Date).ToList();
            if (upcoming.Count > 0) items.Add(ListItem.Heading("Upcoming · " + upcoming.Count));
            items.AddRange(upcoming.Select(b => new ListItem
            {
                Key = Key(b), Title = CareerText.WhereName(b), Sub = CareerApp.LongDate(b.Date), Right = CareerText.DaysAway(b.Date.DaysSince(today)),
                TitleColor = CareerTheme.Pink, RightColor = b.Date == today ? CareerTheme.Pink : (Color?) null, Data = b,
            }));

            var played = CareerApp.State.Gigs.AsEnumerable().Reverse().Select(PlayedRow).ToList();
            var venues = CareerVenues.All.Where(_filter.Includes).OrderBy(v => v.Venue.Capacity).ThenBy(v => v.Venue.Name).ToList();
            // Sent to a particular venue (from the inbox, a nudge or the filter): open the category it's in.
            var wanted = venues.FirstOrDefault(v => v.Venue.Id == _selected);
            if (_section == null && wanted != null) _section = !wanted.Accepts ? Big : Fits(wanted) ? Good : Small;

            if (_section == Good || _section == Small)
            {
                items.Clear();
                Section(items, _section == Good ? "Would book you, your size" : "Would book you, small for you now",
                    AtTheBandsLevel(venues.Where(v => v.Accepts && Fits(v) == (_section == Good))));
            }
            else if (_section == Big)
            {
                items.Clear();
                Section(items, "Costs more than the band has", venues.Where(v => v.TooExpensive));
                Section(items, "Not yet", venues.Where(v => v.Answer != null && !v.Accepts && !v.TooExpensive));
                Section(items, "No free dates", venues.Where(v => v.Answer == null));
            }
            else if (_section == Earlier)
            {
                items.Clear();
                items.Add(ListItem.Heading("Earlier gigs · " + played.Count, "Crowd"));
                items.AddRange(played);
            }
            else
            {
                if (played.Count > 0)
                {
                    items.Add(ListItem.Heading("Last gig", "Crowd"));
                    items.Add(played[0]);
                }

                items.Add(ListItem.Heading("Venues", "How many"));
                Category(items, Good, "Would book you", "Places your size", venues.Count(v => v.Accepts && Fits(v)));
                Category(items, Small, "Small for you now", "They'd have you, but you'd more than fill them", venues.Count(v => v.Accepts && !Fits(v)));
                Category(items, Big, "Bigger venues", "Not ready for you yet, or no free date", venues.Count(v => !v.Accepts));
                if (played.Count > 1) Category(items, Earlier, "Earlier gigs", "Every report", played.Count);
                if (CareerApp.World.City.Elsewhere.Count > 0)
                    items.Add(new ListItem { Key = Cities, Data = Cities, Title = "Gigs in other cities", Sub = "Get out of " + CareerApp.World.City.Name, Right = CareerText.Number(CareerApp.World.City.Elsewhere.Count) });
                if (CareerApp.World.Festivals.Count > 0)
                    items.Add(new ListItem { Key = Festivals, Data = Festivals, Title = "Festivals", Sub = "Apply to the small ones", Right = CareerText.Number(CareerApp.World.Festivals.Count) });
            }

            _list.SetItems(items, _selected);
            _list.SelectionChanged += ShowDetail;
            _list.Confirmed += Choose;
            ShowDetail();
        }

        /// <summary>The row to be on when the screen is next drawn.</summary>
        /// <summary>A city's venues: the same three kinds as at home, without the band's own history there.</summary>
        private void BuildCity(List<ListItem> items)
        {
            var venues = CareerVenues.In(_city).OrderBy(v => v.Venue.Capacity).ThenBy(v => v.Venue.Name).ToList();
            if (_section == Good || _section == Small)
                Section(items, _section == Good ? "Would book you, your size" : "Would book you, small for you now",
                    AtTheBandsLevel(venues.Where(v => v.Accepts && Fits(v) == (_section == Good))));
            else if (_section == Big)
            {
                Section(items, "Costs more than the band has", venues.Where(v => v.TooExpensive));
                Section(items, "Not yet", venues.Where(v => v.Answer != null && !v.Accepts && !v.TooExpensive));
                Section(items, "No free dates", venues.Where(v => v.Answer == null));
            }
            else
            {
                items.Add(ListItem.Heading("Venues in " + City.Name, "How many"));
                Category(items, Good, "Would book you", "Places your size", venues.Count(v => v.Accepts && Fits(v)));
                Category(items, Small, "Small for you now", "They'd have you, but you'd more than fill them", venues.Count(v => v.Accepts && !Fits(v)));
                Category(items, Big, "Bigger venues", "Not ready for you yet, or no free date", venues.Count(v => !v.Accepts));
            }

            _list.SetItems(items, _selected);
            _list.SelectionChanged += ShowDetail;
            _list.Confirmed += Choose;
            ShowDetail();
        }

        public void Select(string venueId) => (_section, _selected) = (null, venueId);

        private static ListItem PlayedRow(GigRecord gig) => new ListItem
        {
            Key = "played" + gig.Id, Title = CareerApp.World.City.Venue(gig.VenueId)?.Name ?? "A gig", Sub = CareerText.DateAndYear(gig.Date), Data = gig,
            Right = CareerText.Number(gig.Attendance) + " of " + CareerText.Number(gig.Capacity), Tag = gig.SoldOut ? "Sold out" : null, TagColor = CareerTheme.Pink,
        };

        private static string Key(Booking booking) => "gig" + booking.Id;

        private static bool Fits(VenueOutlook v) => v.Estimate != null && v.Estimate.ExpectedAttendance * 2 >= v.Venue.Capacity;

        private static void Category(List<ListItem> items, string key, string title, string sub, int count)
        {
            if (count > 0) items.Add(new ListItem { Key = key, Data = key, Title = title, Sub = sub, Right = CareerText.Number(count) });
        }

        private static void Section(List<ListItem> items, string title, IEnumerable<VenueOutlook> venues)
        {
            var list = venues.ToList();
            if (list.Count == 0) return;
            bool crowd = list[0].Estimate != null;
            items.Add(ListItem.Heading(title + " · " + list.Count, crowd ? "Expected crowd" : null, "Holds"));
            items.AddRange(list.Select(v => new ListItem
            {
                Key = v.Venue.Id, Title = v.Venue.Name, Sub = CareerText.MainScenes(v.Venue) + " · " + v.Venue.Area, Middle = CareerText.Number(v.Venue.Capacity),
                Right = crowd ? CareerText.Crowd(v.Estimate.ExpectedAttendance, v.Venue.Capacity) : null, Data = v,
            }));
        }

        public override IEnumerable<CareerButton> Buttons()
        {
            if (Gig != null) yield return new CareerButton(MenuAction.Green, "Setlist", Choose);
            if (Played != null) yield return new CareerButton(MenuAction.Green, "GigReport", Choose);
            if (Again != null) yield return new CareerButton(MenuAction.Yellow, "PlayAgain", () => AskFor(Again.Venue));
            if (Venue?.FirstDate != null) yield return new CareerButton(MenuAction.Green, "FreeDates", Choose);
            if (Gig != null && Gig.VenueId != null) yield return new CareerButton(MenuAction.Yellow, "CancelGig", () => Host.Go(new CancelGigScreen(Gig)));
            if (Gig != null && Gig.VenueId != null && Gig.Special == null) yield return new CareerButton(MenuAction.Blue, "PromoteGig", () => Host.Go(new PromoteShowScreen(Gig)));
            yield return new CareerButton(MenuAction.Orange, "Filter", Filter);
            if (OnBands) yield return new CareerButton(MenuAction.Green, "LocalBands", Choose);
            if (_list?.Selected?.Data is string) yield return new CareerButton(MenuAction.Green, "Open", Choose);
        }

        public override Breakdown Numbers() => Venue?.FirstDate == null ? null : DesignerScreen.Booking(Venue.Venue, Venue.FirstDate.Value);

        public override void Move(int step, bool repeat) => _list.Move(step, repeat);
        public override void Tick() => _list?.Tick();
        public override void Back()
        {
            if (_section == null)
            {
                if (City != null) Host.Back();
                else Host.GoTab(CareerTab.Home);
                return;
            }

            _selected = _section;
            _section = null;
            Redraw();
        }

        private void Choose()
        {
            if (_list.Selected?.Data as string == "history") Host.Go(new SetHistoryScreen());
            else if (_list.Selected?.Data as string == ActsKey) Host.Go(new ActsScreen());
            else if (_list.Selected?.Data as string == Cities) Host.Go(new CitiesScreen());
            else if (_list.Selected?.Data as string == Festivals) Host.Go(new FestivalsScreen());
            else if (_list.Selected?.Data is string category)
            {
                _section = category;
                _selected = null;
                Redraw();
                return;
            }
            if (OnBands) Host.Go(new LocalBandsScreen());
            if (Gig != null) Host.Go(new SetlistScreen(Gig));
            if (Played != null) OpenReport(Host, Played);
            if (Venue?.FirstDate != null) AskFor(Venue.Venue);
        }

        /// <summary>The free dates at a venue, and back here with its answer.</summary>
        private void AskFor(VenueDef venue) => Host.Go(new BookingScreen(venue, (booking, words) =>
        {
            _section = null;
            _selected = _answerKey = Key(booking);
            _answer = words;
        }));

        /// <summary>An old gig's report, written again from the save.</summary>
        public static void OpenReport(CareerMenu host, GigRecord gig)
        {
            var row = CareerApp.Save.Gigs().LastOrDefault(g => g.GigRecordId == gig.Id);
            var result = row == null ? null : CareerApp.Save.LoadGigResult(row.Id);
            if (result == null) ToastManager.ToastInformation("There's no report for that gig.");
            else host.Go(new GigReportScreen(result, false));
        }

        /// <summary>The places worth the band's while first: those its crowd would at least half fill, biggest first. Then the
        /// rest, smallest first.</summary>
        private static IEnumerable<VenueOutlook> AtTheBandsLevel(IEnumerable<VenueOutlook> venues)
        {
            var all = venues.ToList();
            return all.Where(Fits).OrderByDescending(v => v.Venue.Capacity).ThenBy(v => v.Venue.Name)
                .Concat(all.Where(v => !Fits(v)).OrderBy(v => v.Venue.Capacity).ThenBy(v => v.Venue.Name));
        }

        private void Filter()
        {
            Host.Go(new VenueFilterScreen(_filter.Key, filter =>
            {
                _filter = filter;
                _selected = AtTheBandsLevel(CareerVenues.All.Where(filter.Includes).Where(v => v.Accepts)).FirstOrDefault()?.Venue.Id;
            }));
        }

        private void ShowDetail()
        {
            _selected = _list.Selected?.Key;
            if (_selected != _answerKey) _answer = _answerKey = null;
            Ui.Clear(_detail);
            var stack = new CareerStack(_detail, CareerTheme.PanelPadding, 36f, CareerTheme.DetailTextWidth);
            if (OnBands) stack.Title("Local bands").Body("The other bands around town. Get to know them and there are nights to share.");
            else if (_list.Selected?.Data as string == ActsKey) stack.Title("Bigger acts").Body("Real acts in your music. Ask one to take you on its next tour: the closer you are in size and sound, the better your chances.");
            else if (Gig != null) ShowGig(stack, Gig);
            else if (Played != null) ShowPlayed(stack, Played);
            else if (Venue != null) ShowVenue(stack, Venue);
            else if (_list.Selected?.Data is string && _list.Selected.Key.StartsWith("cat:")) stack.Title(_list.Selected.Title).Body(_list.Selected.Sub + ".", CareerTheme.Title);
            else if (_list.Selected?.Key == "history") stack.Title("Setlist history").Body(_list.Selected.Sub + ".", CareerTheme.Title);
            else stack.Title("No venues here");
        }

        private void ShowGig(CareerStack stack, Booking gig)
        {
            var venue = CareerText.Where(gig);
            stack.Picture(BandCareer.Game.CareerVenues.Preview(gig), 130f, 18f);
            stack.Eyebrow(CareerApp.LongDate(gig.Date) + " · " + CareerText.DaysAway(gig.Date.DaysSince(CareerApp.State.Today)), CareerTheme.Pink);
            stack.Place(CareerText.WhereName(gig));
            if (_answer != null) stack.Quote(_answer).Space(6f);
            if (venue == null) return;
            stack.Fact("Where", CareerText.Room(venue)).Fact("Who comes", CareerText.WhoComes(venue)).Fact("The bill", CareerText.Bill(CareerApp.Career.BillingOf(CareerApp.State, gig)))
                .Fact("Also on", gig.VenueId == null ? null : CareerText.List(CareerApp.Career.AlsoOn(CareerApp.State, gig.VenueId, gig.Date, CareerApp.Career.BillingOf(CareerApp.State, gig))))
                .Fact("Set length", CareerText.SetMinutes(gig) + " minutes");
            if (gig.VenueId == null || gig.Special != null) return;
            var estimate = CareerApp.Career.EstimateGig(CareerApp.State, gig.VenueId, gig.Date);
            CareerText.Estimate(stack, estimate, venue);
            if (estimate.Reserved > 0) stack.Fact("Already paid for it", CareerApp.Money(estimate.Reserved));
            if (gig.PromoSpend > 0) stack.Fact("Spent promoting it", CareerApp.Money(gig.PromoSpend));
            History(stack, venue);
        }

        private static void ShowPlayed(CareerStack stack, GigRecord gig)
        {
            var venue = CareerApp.World.City.Venue(gig.VenueId);
            bool picture = venue != null && BandCareer.Game.CareerVenues.Preview(venue) != null;
            if (picture) stack.Picture(BandCareer.Game.CareerVenues.Preview(venue), 130f, 18f);
            stack.Eyebrow(CareerText.DateAndYear(gig.Date), CareerTheme.Pink).Place(venue?.Name ?? "A gig");
            if (gig.SoldOut) stack.Chips(new[] { ("Sold out", CareerTheme.Pink) });
            stack.Crowd("Crowd", CareerText.Number(gig.Attendance) + " of " + CareerText.Number(gig.Capacity), gig.Capacity, gig.Attendance, 0, 0, CareerTheme.Cyan);
            int made = gig.Fee + gig.Merch - gig.Costs;
            stack.Fact("The night made", CareerApp.Money(made), made < 0 ? CareerTheme.Amber : CareerTheme.Green);
            if (gig.CutShort) stack.Fact("How it ended", "Cut short");
            stack.Space(10f).Heading("The set");
            // As many as the panel has room for. The report has them all.
            int most = (gig.CutShort ? 9 : 10) - (picture ? 4 : 0), played = Enumerable.Range(0, gig.SongKeys.Count).Count(i => i >= gig.Outcomes.Count || gig.Outcomes[i] != SlotOutcome.NotReached);
            if (played > most) most--;
            for (int i = 0, shown = 0; i < gig.SongKeys.Count && shown < most; i++)
            {
                if (i < gig.Outcomes.Count && gig.Outcomes[i] == SlotOutcome.NotReached) continue;
                string title = CareerApp.State.Repertoire.TryGetValue(gig.SongKeys[i], out var entry) ? entry.Song.Title : "A song";
                stack.Small(i + 1 + ".  " + title, CareerTheme.Text);
                shown++;
            }

            if (played > most) stack.Small("and " + (played - most) + " more");
        }

        private static void ShowVenue(CareerStack stack, VenueOutlook outlook)
        {
            var venue = outlook.Venue;
            stack.Picture(BandCareer.Game.CareerVenues.Preview(venue), 130f, 18f);
            stack.Eyebrow(CareerText.Room(venue)).Place(venue.Name);
            if (outlook.Answer != null && !outlook.Accepts)
            {
                stack.Heading(outlook.TooExpensive ? "Costs more than the band has" : "Not yet", CareerTheme.Amber);
                stack.Quote(Words.RefusalReason(CareerApp.World, CareerApp.State, venue, outlook.FirstDate.Value, outlook.Answer.Reason)).Space(6f);
            }

            var night = outlook.FirstDate ?? CareerApp.State.Today;
            var billing = CareerApp.Career.BillingOf(CareerApp.State, night);
            var others = CareerApp.Career.AlsoOn(CareerApp.State, venue.Id, night, billing);
            stack.Fact("Who comes", CareerText.WhoComes(venue))
                .Fact("The bill", CareerText.Bill(billing) ?? "Your own show").Fact("Also on", others.Count == 0 ? null : CareerText.List(others))
                .Fact("Set length", CareerApp.Career.SlotMinutes(CareerApp.State, venue, outlook.FirstDate ?? CareerApp.State.Today) + " minutes");
            if (CareerApp.World.IsAway(venue)) stack.Fact("Getting there", CareerApp.Money(CareerApp.World.TravelCost(venue, CareerApp.State.Today))
                + (CareerApp.World.AirLand(CareerApp.World.Where(venue)) ? " for flights, a van, rooms and hired gear, in the costs" : " there and back, in the costs"));
            var papers = CareerApp.World.Papers(venue, night);
            if (papers != null) stack.Fact("Papers", CareerApp.Papers(papers) + (BandCareer.Sim.World.PapersCost(papers) > 0 ? ", in the costs" : ""));
            string money = CareerApp.Exchange(CareerApp.World.CountryOf(venue), night);
            if (money != null) stack.Fact("Their money", money);
            stack.Fact("First free date", outlook.FirstDate == null ? "None the band could play" : CareerApp.LongDate(outlook.FirstDate.Value));
            if (outlook.Estimate != null) CareerText.Estimate(stack, outlook.Estimate, venue);
            if (papers?.Note != null) stack.Small(papers.Note);
            History(stack, venue);
        }

        private static void History(CareerStack stack, VenueDef venue)
        {
            var gigs = CareerApp.State.Gigs.Where(g => g.VenueId == venue.Id).ToList();
            if (gigs.Count == 0)
            {
                stack.Fact("Played here", "Never");
                return;
            }

            int soldOut = gigs.Count(g => g.SoldOut);
            stack.Fact("Played here", CareerText.Times(gigs.Count) + (gigs.Count == 1 ? ", on " : ", last on ") + CareerText.DateAndYear(gigs[gigs.Count - 1].Date));
            stack.Fact("Biggest crowd", CareerText.Number(gigs.Max(g => g.Attendance)) + (soldOut > 0 ? " · sold out " + CareerText.Times(soldOut).ToLowerInvariant() : ""));
        }
    }
}
