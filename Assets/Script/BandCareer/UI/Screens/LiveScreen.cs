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
            if (known > 0) items.Add(new ListItem { Key = BandsKey, Icon = Glyph.Fans, Title = "Local bands", Sub = "Ask to support, share a night or have one open", Right = CareerText.Number(known) });
            if (CareerApp.State.Gigs.Count > 0 && CareerApp.Career.AskableActs(CareerApp.State).Count > 0)
                items.Add(new ListItem { Key = ActsKey, Data = ActsKey, Icon = Glyph.Arena, Title = "Bigger acts", Sub = "Ask a real act to take you on tour" });

            if (CareerApp.State.Gigs.Count > 0)
                items.Add(new ListItem { Key = "history", Data = "history", Icon = Glyph.Again, Title = "Setlist history", Sub = "Past sets, and how often each song was played", Right = CareerApp.Count(CareerApp.State.Gigs.Count, "gig") });

            var upcoming = CareerApp.State.Bookings.Where(b => b.Status == BookingStatus.Booked && b.Date >= today).OrderBy(b => b.Date).ToList();
            if (upcoming.Count > 0) items.Add(ListItem.Heading("Upcoming · " + upcoming.Count));
            items.AddRange(upcoming.Select(b => new ListItem
            {
                Key = Key(b), Title = CareerText.WhereName(b), Sub = CareerApp.LongDate(b.Date), Right = CareerText.DaysAway(b.Date.DaysSince(today)),
                TitleColor = CareerTheme.Pink, RightColor = b.Date == today ? CareerTheme.Pink : (Color?) null, Data = b,
                Art = Picture(BandCareer.Game.CareerVenues.Preview(b)), ArtWide = true,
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
                    items.Add(new ListItem { Key = Cities, Data = Cities, Icon = Glyph.Tour, Title = "Gigs in other cities", Sub = "Get out of " + CareerApp.World.City.Name, Right = CareerText.Number(CareerApp.World.City.Elsewhere.Count) });
                if (CareerApp.World.Festivals.Count > 0)
                    items.Add(new ListItem { Key = Festivals, Data = Festivals, Icon = Glyph.Festival, Title = "Festivals", Sub = "Apply to the small ones", Right = CareerText.Number(CareerApp.World.Festivals.Count) });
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
            Right = CareerText.Number(gig.Attendance) + " of " + CareerText.Number(gig.Capacity), Tag = gig.SoldOut ? "Sold out" : null, TagColor = CareerTheme.FansColor,
            Meter = gig.Capacity <= 0 ? 0f : gig.Attendance / (float) gig.Capacity, MeterColor = CareerTheme.Cyan,
            Art = CareerApp.World.City.Venue(gig.VenueId) is VenueDef v ? Picture(BandCareer.Game.CareerVenues.Preview(v)) : null, ArtWide = true,
        };

        /// <summary>A row's picture of a room, loaded when the row is drawn.</summary>
        private static System.Func<Texture> Picture(string path) => path == null ? null : () => CareerPictures.Load(path);

        private static string Key(Booking booking) => "gig" + booking.Id;

        private static bool Fits(VenueOutlook v) => v.Estimate != null && v.Estimate.ExpectedAttendance * 2 >= v.Venue.Capacity;

        private static void Category(List<ListItem> items, string key, string title, string sub, int count)
        {
            var icon = key == Good ? Glyph.Done : key == Small ? Glyph.Bar : key == Big ? Glyph.Arena : Glyph.Date;
            if (count > 0) items.Add(new ListItem { Key = key, Data = key, Icon = icon, Title = title, Sub = sub, Right = CareerText.Number(count) });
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
                Meter = crowd && v.Venue.Capacity > 0 ? Mathf.Clamp01(v.Estimate.ExpectedAttendance / (float) v.Venue.Capacity) : (float?) null, MeterColor = CareerTheme.Cyan,
                Art = Picture(BandCareer.Game.CareerVenues.Preview(v.Venue)), ArtWide = true,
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

        private const float HeroHeight = 250f;

        private void ShowGig(CareerStack stack, Booking gig)
        {
            var venue = CareerText.Where(gig);
            stack.Hero(BandCareer.Game.CareerVenues.Preview(gig), HeroHeight);
            stack.Over(CareerApp.LongDate(gig.Date) + " · " + CareerText.DaysAway(gig.Date.DaysSince(CareerApp.State.Today)), CareerText.WhereName(gig), CareerTheme.Cyan, CareerTheme.Pink);
            if (venue != null) stack.Small(CareerWho.Kind(venue), CareerTheme.Cyan);
            if (_answer != null) stack.Quote(_answer).Space(6f);
            if (venue == null) return;
            var billing = CareerApp.Career.BillingOf(CareerApp.State, gig);
            var others = gig.VenueId == null ? null : CareerApp.Career.AlsoOn(CareerApp.State, gig.VenueId, gig.Date, billing);
            var also = others == null || others.Count == 0 ? null : CareerText.List(others);
            if (gig.VenueId == null || gig.Special != null)
            {
                stack.Facts((Glyph.Time, CareerText.SetMinutes(gig) + " minutes"), (Glyph.Ticket, CareerText.Bill(billing)), (Glyph.Person, also == null ? null : "With " + also));
                return;
            }

            var estimate = CareerApp.Career.EstimateGig(CareerApp.State, gig.VenueId, gig.Date);
            CareerText.EstimateCard(stack, estimate, venue, CareerText.SetMinutes(gig));
            stack.Facts(
                (Glyph.Deal, CareerText.Deal(estimate.Deal)),
                (Glyph.Ticket, CareerText.Bill(billing)),
                (Glyph.Person, also == null ? null : "With " + also),
                (Glyph.Done, estimate.Reserved > 0 ? CareerApp.Money(estimate.Reserved) + " paid already" : null),
                (Glyph.Promotion, gig.PromoSpend > 0 ? CareerApp.Money(gig.PromoSpend) + " on promotion" : null),
                (Glyph.Again, History(venue)));
        }

        private static readonly string[] HowItWent = { "cold", "flat", "decent", "warm", "a storm" };

        /// <summary>Where a crowd's reaction sits on <see cref="HowItWent"/>.</summary>
        public static int HowItWentStep(double reaction) => Words.ReactionBandOf(CareerApp.World.Tuning.Words, reaction) switch
        {
            ReactionBand.Storm => 4,
            ReactionBand.Warm => 3,
            ReactionBand.Fine => 2,
            ReactionBand.Flat => 1,
            _ => 0,
        };

        /// <summary>A night that's been played: the crowd, the money and the new fans as figures, and how it went as a word on its scale.</summary>
        public static void NightCard(CareerStack stack, GigRecord gig)
        {
            int made = gig.Fee + gig.Merch - gig.Costs;
            stack.Figures(
                (Glyph.Fans, CareerText.Number(gig.Attendance), "of " + CareerText.Number(gig.Capacity), CareerTheme.Bright),
                (Glyph.Money, (made > 0 ? "+" : made < 0 ? "-" : "") + CareerApp.Money(System.Math.Abs(made)), made < 0 ? "The night lost" : "The night made", made < 0 ? CareerTheme.Amber : CareerTheme.Green),
                (Glyph.NewFans, gig.NewFans > 0 ? "+" + CareerText.Number(gig.NewFans) : "None", "New fans", CareerTheme.FansColor));
            int step = HowItWentStep(gig.Reaction);
            stack.Scale(HowItWent, step, CareerStack.Reaction(gig.Reaction).Color, "How it went");
        }

        private static void ShowPlayed(CareerStack stack, GigRecord gig)
        {
            var venue = CareerApp.World.City.Venue(gig.VenueId);
            if (venue != null) stack.Hero(BandCareer.Game.CareerVenues.Preview(venue), HeroHeight);
            if (gig.SoldOut) stack.Stamp("Sold out", CareerTheme.FansColor);
            stack.Over(CareerText.DateAndYear(gig.Date) + (gig.CutShort ? " · cut short" : ""), venue?.Name ?? "A gig", CareerTheme.Cyan, CareerTheme.Pink);
            if (venue != null) stack.Small(CareerWho.Kind(venue), CareerTheme.Cyan);
            NightCard(stack, gig);

            // The set in two columns, as much as there's room for. The report has it all.
            var titles = new List<string>();
            for (int i = 0; i < gig.SongKeys.Count; i++)
            {
                if (i < gig.Outcomes.Count && gig.Outcomes[i] == SlotOutcome.NotReached) continue;
                titles.Add(CareerApp.State.Repertoire.TryGetValue(gig.SongKeys[i], out var entry) ? entry.Song.Title : "A song");
            }

            if (titles.Count == 0) return;
            stack.Eyebrow("The set · " + CareerApp.Count(titles.Count, "song"), CareerTheme.Eyebrow);
            stack.Columns(titles.Select((t, i) => (i + 1) + ".  " + t).ToList(), 2);
        }

        private static void ShowVenue(CareerStack stack, VenueOutlook outlook)
        {
            var venue = outlook.Venue;
            stack.Hero(BandCareer.Game.CareerVenues.Preview(venue), HeroHeight);
            stack.Over(CareerText.Room(venue), venue.Name, CareerTheme.Cyan).Small(CareerWho.Kind(venue), CareerTheme.Cyan);
            if (outlook.Answer != null && !outlook.Accepts)
            {
                stack.Heading(outlook.TooExpensive ? "Costs more than the band has" : "Not yet", CareerTheme.Amber);
                stack.Quote(Words.RefusalReason(CareerApp.World, CareerApp.State, venue, outlook.FirstDate.Value, outlook.Answer.Reason)).Space(6f);
            }

            var night = outlook.FirstDate ?? CareerApp.State.Today;
            var billing = CareerApp.Career.BillingOf(CareerApp.State, night);
            var others = CareerApp.Career.AlsoOn(CareerApp.State, venue.Id, night, billing);
            int minutes = CareerApp.Career.SlotMinutes(CareerApp.State, venue, night);
            if (outlook.Estimate != null) CareerText.EstimateCard(stack, outlook.Estimate, venue, minutes);
            else
            {
                var scenes = venue.Scenes.Where(x => x.Value > 0).OrderByDescending(x => x.Value).ToList();
                if (scenes.Count > 0) stack.Parts("Who comes", CareerText.WhoComes(venue), scenes.Select(x => (x.Value, CareerWho.Genre(x.Key))));
            }

            var papers = CareerApp.World.Papers(venue, night);
            string money = CareerApp.Exchange(CareerApp.World.CountryOf(venue), night);
            stack.Facts(
                (Glyph.Date, outlook.FirstDate == null ? "No free date the band could play" : "Free " + CareerApp.LongDate(outlook.FirstDate.Value)),
                (Glyph.Deal, CareerText.Deal(outlook.Estimate?.Deal)),
                (Glyph.Ticket, CareerText.Bill(billing) ?? "Your own show"),
                (Glyph.Time, outlook.Estimate == null ? minutes + " minutes" : null),
                (Glyph.Person, others.Count == 0 ? null : "With " + CareerText.List(others)),
                (Glyph.Tour, CareerApp.World.IsAway(venue) ? "Getting there " + CareerApp.Money(CareerApp.World.TravelCost(venue, CareerApp.State.Today)) : null),
                (Glyph.World, papers == null ? null : CareerApp.Papers(papers)),
                (Glyph.Money, money),
                (Glyph.Again, History(venue)));
        }

        /// <summary>"Played here twice, last 18 December · sold out once", or null if never.</summary>
        private static string History(VenueDef venue)
        {
            var gigs = CareerApp.State.Gigs.Where(g => g.VenueId == venue.Id).ToList();
            if (gigs.Count == 0) return "Never played here";
            int soldOut = gigs.Count(g => g.SoldOut);
            return "Played here " + CareerText.Times(gigs.Count).ToLowerInvariant() + (gigs.Count == 1 ? ", " : ", last ") + CareerText.DateAndYear(gigs[gigs.Count - 1].Date)
                + (soldOut > 0 ? " · sold out " + CareerText.Times(soldOut).ToLowerInvariant() : "");
        }

    }
}
