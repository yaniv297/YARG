using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BandCareer.Sim;
using UnityEngine;
using YARG.Core.Input;
using YARG.Menu.Persistent;

namespace BandCareer.Game.UI
{
    /// <summary>The band's records: what's being made, what's still to come, and everything that's out.</summary>
    public sealed class RecordsScreen : CareerScreen
    {
        private const string RecordKey = "record", StartKey = "start", ErasKey = "eras", ShelfKey = "shelf", SpotifyKey = "spotify", VideosKey = "videos", ChartKey = "chart", WorldKey = "world", ArrangeKey = "arrange";
        private const int SmallChartWeeks = 12;

        private static readonly Arrangement<Release> _arrangement = new Arrangement<Release>(Orders, Filters);

        private string _selected;
        private CareerList _list;
        private RectTransform _detail;
        private CareerMedia _media;

        public override CareerTab Tab => CareerTab.Records;
        public override string Eyebrow => "Records";

        private Recording Selected => _list?.Selected?.Data as Recording;
        private Release Album => _list?.Selected?.Data as Release;
        private AlbumProject Project => _list?.Selected?.Data as AlbumProject;

        public void Select(int recordingId) => _selected = Key(recordingId);
        public void SelectAlbum(int releaseId) => _selected = AlbumKey(releaseId);

        private static string AlbumKey(int releaseId) => "album:" + releaseId.ToString(CultureInfo.InvariantCulture);
        private static string Key(int recordingId) => recordingId.ToString(CultureInfo.InvariantCulture);

        protected override void Build(RectTransform body)
        {
            _media = new CareerMedia();
            _list = new CareerList(Ui.Rect(body, "List").Column(0f, CareerTheme.ListWidth));
            _detail = Ui.DetailPanel(body);
            var state = CareerApp.State;

            var items = new List<ListItem>
            {
                new ListItem { Key = RecordKey, Title = "+ Record a single", TitleColor = CareerTheme.Green, Right = "from " + CareerApp.Money(Cheapest()) + " a song" },
                new ListItem { Key = StartKey, Title = "+ Start an EP or album", TitleColor = CareerTheme.Green },
            };
            int shelf = DiscographyScreen.Out().Count();
            if (shelf > 0) items.Add(new ListItem { Key = ShelfKey, Title = "Everything that's out, cover by cover", Right = CareerApp.Count(shelf, "record") });
            if (shelf > 0) items.Add(new ListItem { Key = SpotifyKey, Title = "The band on Spotify" });
            items.Add(new ListItem { Key = ChartKey, Title = "Local chart" });
            items.Add(new ListItem { Key = WorldKey, Title = "National chart and music news" });
            if (state.Videos.Count > 0) items.Add(new ListItem { Key = VideosKey, Title = "Music videos", Right = CareerApp.Count(state.Videos.Count, "video") });

            var projects = state.Projects.Where(CareerAlbums.InTheWorks).OrderByDescending(p => p.StartedOn).ThenByDescending(p => p.Id).ToList();
            if (projects.Count > 0) items.Add(ListItem.Heading("In the works"));
            foreach (var p in projects)
            {
                int left = CareerAlbums.ToRecord(p.Id).Count;
                items.Add(new ListItem
                {
                    Key = "project:" + p.Id.ToString(CultureInfo.InvariantCulture), Data = p, Title = p.DisplayName(), Sub = CareerAlbums.Size(p),
                    Right = left == 0 ? null : left + " to record", Tag = CareerAlbums.Kind(p.Format), TagColor = CareerTheme.Cyan,
                    Art = () => CareerAlbums.CoverPicture(p),
                });
            }

            var coming = new List<ListItem>();
            foreach (var release in state.Releases.Where(r => r.Date > state.Today).OrderBy(r => r.Date).ThenBy(r => r.Id))
            {
                string day = "Out " + release.Date.Calendar.ToString("ddd d MMM", CultureInfo.InvariantCulture);
                if (CareerAlbums.IsAlbum(release)) coming.Add(AlbumRow(release, CareerRecords.InDays(release.Date), day, CareerTheme.Amber));
                else AddSingle(coming, release, r => (CareerRecords.InDays(release.Date), day, CareerTheme.Amber));
            }

            // What's on a record in the works is listed there, not here.
            foreach (var r in state.Recordings.Where(r => r.ReleasedOn == null && !projects.Any(p => p.Tracks.Contains(r.Id))).OrderByDescending(r => r.RecordedOn).ThenBy(r => r.Id))
                coming.Add(Row(r, "Recorded " + CareerApp.ShortDate(r.RecordedOn), null, "No date yet", CareerTheme.Muted));
            if (coming.Count > 0) items.Add(ListItem.Heading("Still to come"));
            items.AddRange(coming);

            var order = _arrangement.Order;
            items.Add(ListItem.Heading(_arrangement.IsPlain ? "Out now" : _arrangement.Filter.Name, order.Column));
            int before = items.Count;
            if (shelf > 1) items.Add(_arrangement.Row(ArrangeKey));
            foreach (var release in _arrangement.Apply(DiscographyScreen.Out()))
            {
                if (CareerAlbums.IsAlbum(release))
                {
                    var standing = CareerAlbums.Status(release);
                    items.Add(AlbumRow(release, order.Shows?.Invoke(release) ?? CareerRecords.WeeklyBare(release.Album.WeeklyListens), standing?.text, standing?.color ?? CareerTheme.Muted, order.Shows == null));
                    continue;
                }

                AddSingle(items, release, r =>
                {
                    var status = CareerRecords.Status(r);
                    string shown = r.Id == release.ASide ? order.Shows?.Invoke(release) : null;
                    return (order.Shows != null ? shown : CareerRecords.WeeklyBare(r.WeeklyListens), status?.text, status?.color ?? CareerTheme.Muted);
                });
            }

            if (items.Count == before) items[before - 1] = ListItem.Heading("Nothing out yet");

            if (state.Identity.Eras.Count > 0)
            {
                items.Add(ListItem.Heading("The story so far"));
                items.Add(new ListItem { Key = ErasKey, Title = "The band's eras", Right = CareerApp.Count(state.Identity.Eras.Count, "era") });
            }

            _list.SetItems(items, _selected);
            _list.SelectionChanged += ShowDetail;
            _list.Confirmed += Open;
            ShowDetail();
        }

        public override void Detach()
        {
            _media?.Dispose();
            _media = null;
            base.Detach();
        }

        private static ListItem AlbumRow(Release r, string right, string tag, Color color, bool weekly = false)
        {
            bool isOut = r.Date <= CareerApp.State.Today;
            return new ListItem
            {
                Key = AlbumKey(r.Id), Data = r, Title = r.Title, Right = right, Tag = tag, TagColor = color,
                Sub = CareerAlbums.Kind(r.Kind) + ", " + CareerText.DateAndYear(r.Date) + " · " + CareerAlbums.Size(r.Tracks.Count, CareerAlbums.Minutes(r)),
                RightColor = isOut ? CareerRecords.TrendColor(r.Album.WeeklyListens) : (Color?) null,
                Art = () => CareerAlbums.CoverPicture(r),
                Spark = isOut ? r.Album.WeeklyListens : null,
                Trend = isOut && weekly ? CareerRecords.Arrow(r.Album.WeeklyListens) : 0,
            };
        }

        private delegate (string right, string tag, Color color) Columns(Recording r);

        private static void AddSingle(List<ListItem> items, Release release, Columns columns)
        {
            var a = CareerRecords.Recording(release.ASide);
            var b = release.BSide == null ? null : CareerRecords.Recording(release.BSide.Value);
            var (right, tag, color) = columns(a);
            string date = "Single, " + release.Date.Calendar.ToString("d MMMM", CultureInfo.InvariantCulture) + ", Year " + release.Date.Year;
            items.Add(Row(a, CareerRecords.IsOut(a) ? date + Known(a) : date, right, tag, color));
            if (b == null) return;
            (right, tag, color) = columns(b);
            items.Add(Row(b, "B-side of " + CareerRecords.Song(a).Title + (CareerRecords.IsOut(b) ? Known(b) : ""), right, tag, color, true));
        }

        private static ListItem Row(Recording r, string sub, string right, string tag, Color color, bool inset = false)
        {
            bool isOut = CareerRecords.IsOut(r);
            var single = CareerRecords.Single(r);
            return new ListItem
            {
                Key = Key(r.Id), Data = r, Title = CareerRecords.Song(r).Title, Sub = sub, Right = right, Tag = tag, TagColor = color,
                RightColor = isOut ? CareerRecords.TrendColor(r) : (Color?) null, Indent = inset ? 34f : 0f,
                Art = single == null ? null : () => CareerAlbums.CoverPicture(single),
                Icon = single == null ? Glyph.Studio : (Glyph?) null,
                Spark = isOut ? r.WeeklyListens : null,
                Badges = isOut ? CareerRecords.Channels(r) : null,
                // Only when the number beside it is this week's.
                Trend = isOut && right != null && right == CareerRecords.WeeklyBare(r.WeeklyListens) ? CareerRecords.Arrow(r.WeeklyListens) : 0,
            };
        }

        // ---- Buttons ----

        public override IEnumerable<CareerButton> Buttons()
        {
            if (Selected == null)
            {
                string key = _list?.Selected?.Key;
                yield return new CareerButton(MenuAction.Green, Project != null ? "OpenProject" : Album != null ? "AlbumPage" : key == StartKey ? "StartRecord" : key == ErasKey ? "Open" : key == ShelfKey ? "Discography" : key == SpotifyKey ? "SpotifyPage" : key == VideosKey || key == ChartKey || key == WorldKey ? "Open" : key == ArrangeKey ? "SortOrFilter" : "RecordSingle", Open);
                if (key != RecordKey) yield return new CareerButton(MenuAction.Yellow, "RecordSingle", Record);
                if (Album != null) yield return new CareerButton(MenuAction.Blue, "Promote", () => Host.Go(PromoteScreen.ForRecord(Album.Id)));
                yield break;
            }

            if (Selected.ReleasedOn == null) yield return new CareerButton(MenuAction.Green, "ChooseDate", Open);
            else yield return new CareerButton(MenuAction.Green, "SongPage", Open);
            yield return new CareerButton(MenuAction.Yellow, "RecordSingle", Record);
            if (Selected.ReleasedOn != null) yield return new CareerButton(MenuAction.Blue, "Promote", () => Host.Go(new PromoteScreen(Selected.Id)));
            yield return new CareerButton(MenuAction.Orange, _media?.Playing != null ? "StopPreview" : "Preview", () => _media.Toggle(CareerApp.Song(Selected.SongKey)));
        }

        public override void Move(int step, bool repeat) => _list.Move(step, repeat);
        public override void Tick() => _list?.Tick();
        public override void Back() => Host.GoTab(CareerTab.Home);

        private void Open()
        {
            if (Project != null) Host.Go(new ProjectScreen(Project.Id));
            else if (Album != null) Host.Go(new AlbumPageScreen(Album.Id));
            else if (_list.Selected?.Key == StartKey) Host.Go(new NewRecordScreen());
            else if (_list.Selected?.Key == ShelfKey) Host.Go(new DiscographyScreen());
            else if (_list.Selected?.Key == SpotifyKey) Host.Go(new SpotifyScreen());
            else if (_list.Selected?.Key == VideosKey) Host.Go(new VideosScreen());
            else if (_list.Selected?.Key == ChartKey) Host.Go(new ChartScreen());
            else if (_list.Selected?.Key == WorldKey) Host.Go(new MusicWorldScreen());
            else if (_list.Selected?.Key == ArrangeKey)
            {
                _selected = ArrangeKey;
                _arrangement.Choose(Host, "Records", DiscographyScreen.Out().ToList(), "Records");
            }
            else if (_list.Selected?.Key == ErasKey) Host.Go(new ErasScreen());
            else if (Selected == null) Record();
            else if (Selected.ReleasedOn == null) Host.Go(ReleaseDateScreen.ForRecording(Selected.Id));
            else Host.Go(new SongPageScreen(Selected.Id));
        }

        private void Record()
        {
            string problem = WhyNot();
            if (problem != null)
            {
                _selected = RecordKey;
                Redraw();
                ToastManager.ToastWarning(problem);
                return;
            }

            Host.Go(new RecordPickScreen(null));
        }

        // ---- Sorting and filtering ----

        private static IEnumerable<Recording> Sides(Release r) =>
            (r.BSide == null ? new[] { r.ASide } : new[] { r.ASide, r.BSide.Value }).Select(CareerRecords.Recording).Where(x => x != null);

        /// <summary>What a record gets on its own: a single's two sides together, or the whole record's listens.</summary>
        private static long AllListens(Release r) => CareerAlbums.IsAlbum(r) ? r.Album.TotalListens : Sides(r).Sum(x => x.TotalListens);
        private static long LastListens(Release r) => CareerAlbums.IsAlbum(r) ? CareerAlbums.LastListens(r) : Sides(r).Sum(x => (long) x.LastListens);
        private static int BestWeek(Release r) => (CareerAlbums.IsAlbum(r) ? r.Album.WeeklyListens : CareerRecords.Recording(r.ASide).WeeklyListens).DefaultIfEmpty(0).Max();
        private static int FansWon(Release r) => CareerAlbums.IsAlbum(r) ? r.Album.FansWon : Sides(r).Sum(x => x.FansWon);

        private static List<ListOrder<Release>> Orders()
        {
            ListOrder<Release> Most(string key, string name, string column, Func<Release, long> of) =>
                new ListOrder<Release>(key, name, column, r => CareerRecords.AllTold(of(r)), all => all.OrderByDescending(of).ThenByDescending(r => r.Date));

            return new List<ListOrder<Release>>
            {
                new ListOrder<Release>("newest", "Newest", "Listens", null, all => all.Reverse()),
                new ListOrder<Release>("oldest", "Oldest", "Listens", null, all => all),
                Most("week", "Most listened to this week", "This week", LastListens),
                Most("ever", "Most listened to ever", "All told", AllListens),
                Most("best", "Biggest week", "Best week", r => BestWeek(r)),
                Most("fans", "Most fans won", "Fans won", r => FansWon(r)),
                new ListOrder<Release>("title", "Title", "Listens", null, all => all.OrderBy(r => SongPickerScreen.SortName(r.Title), StringComparer.OrdinalIgnoreCase)),
            };
        }

        private static List<ListFilter<Release>> Filters()
        {
            const string kinds = "Show", eras = "Era", years = "Year";
            var filters = new List<ListFilter<Release>>
            {
                new ListFilter<Release>(kinds, "all", "Everything that's out", r => true),
                new ListFilter<Release>(kinds, "albums", "Albums", r => r.Kind == ReleaseKind.Album),
                new ListFilter<Release>(kinds, "eps", "EPs", r => r.Kind == ReleaseKind.EP),
                new ListFilter<Release>(kinds, "singles", "Singles", r => r.Kind == ReleaseKind.Single),
                new ListFilter<Release>(kinds, "radio", "On the radio now", r => !CareerAlbums.IsAlbum(r) && Sides(r).Any(x => CareerRecords.Airplay(x).Any(a => a.OnAir))),
            };
            foreach (var era in Enumerable.Reverse(CareerApp.State.Identity.Eras))
                filters.Add(new ListFilter<Release>(eras, "era" + era.Id, ErasScreen.Named(era), r => era.Releases.Contains(r.Id) || era.Departures.Contains(r.Id)));
            foreach (int year in DiscographyScreen.Out().Select(r => r.Date.Year).Distinct().Reverse())
                filters.Add(new ListFilter<Release>(years, "year" + year, "Year " + year, r => r.Date.Year == year));
            return filters;
        }

        // ---- What recording takes ----

        private static IEnumerable<string> Unrecorded() =>
            CareerApp.State.Repertoire.Keys.Where(k => CareerRecords.RecordingOf(k) == null);

        private static int Cheapest() =>
            Unrecorded().Select(k => CareerApp.Career.RecordingCost(CareerApp.State, k, StudioLevel.Home)).DefaultIfEmpty(CareerApp.World.Tuning.Money.StudioPricePerSong[0]).Min();

        /// <summary>Why the band can't record today, or null.</summary>
        private static string WhyNot()
        {
            var state = CareerApp.State;
            if (!Unrecorded().Any()) return "Every song the band has is already recorded.";
            var days = Studio.Check(state, CareerApp.World.Tuning.Release.StudioDays);
            if (!days.Free) return Studio.Refusal(state, days, "single");
            int free = Money.Available(state), cost = Cheapest();
            return free < cost ? "Recording starts at " + CareerApp.Money(cost) + " a song, and the band has " + CareerApp.Money(free) + " to spend." : null;
        }

        // ---- Detail ----

        private void ShowDetail()
        {
            _selected = _list.Selected?.Key;
            _media.Stop();
            Ui.Clear(_detail);
            var stack = new CareerStack(_detail, CareerTheme.PanelPadding, 36f, CareerTheme.DetailTextWidth);
            var r = Selected;
            if (r == null)
            {
                if (Project != null) ShowProject(stack, Project);
                else if (Album != null) ShowAlbum(stack, Album);
                else if (_selected == StartKey) ShowStart(stack);
                else if (_selected == ErasKey) ShowEras(stack);
                else if (_selected == ShelfKey || _selected == SpotifyKey || _selected == VideosKey || _selected == ChartKey || _selected == WorldKey || _selected == ArrangeKey) ShowShelf(stack);
                else ShowRecord(stack);
                return;
            }

            var single = CareerRecords.Single(r);
            bool isOut = CareerRecords.IsOut(r);
            string when = r.ReleasedOn == null ? "No release date" : (isOut ? "Out " : "Comes out ") + CareerApp.ShortDate(r.ReleasedOn.Value) + (isOut ? ", Year " + r.ReleasedOn.Value.Year : "");
            SongCard.Draw(_detail, stack, _media, CareerRecords.Song(r), when, isOut ? CareerTheme.Green : CareerTheme.Amber);

            if (isOut)
            {
                if (r.WeeklyListens.Count > 0)
                {
                    const float height = 150f;
                    CareerChart.Small(_detail, r.WeeklyListens, CareerTheme.PanelPadding, stack.Y, CareerTheme.DetailTextWidth, height, SmallChartWeeks);
                    stack.Space(height + 10f).Small("Listens, the last " + SmallChartWeeks + " weeks").Space(6f);
                }

                Listens(stack, r.WeeklyListens, r.TotalListens, r.FansWon);
                CareerRecords.Level(stack, r.SongKey);
                stack.Facts((Glyph.Heart, Capital(Words.StandingWords(CareerApp.Career.Standing(CareerApp.State, r.SongKey)))));
            }
            else
            {
                if (single != null) stack.Fact(CareerRecords.IsBSide(r) ? "A-side" : "B-side", CareerRecords.OtherSide(r) is Recording other ? CareerRecords.Song(other).Title : "None");
                stack.Fact("Recorded", CareerText.DateAndYear(r.RecordedOn));
                stack.Fact("Where", CareerRecords.Studio(r.Studio));
                stack.Fact("The take", CareerRecords.Take(r));
                if (!CareerApp.State.Repertoire[r.SongKey].Debuted) stack.Fact("Played live", "Not yet");
                if (single == null) stack.Fact("Could come out", CareerApp.ShortDate(CareerApp.Career.EarliestRelease(CareerApp.State, r.Id)));
            }

            var now = CareerRecords.GoingOnWithIcons(r).ToList();
            if (now.Count == 0) return;
            stack.Space(8f).Eyebrow(isOut ? "Going on now" : "Booked for it");
            foreach (var line in now) stack.Facts(line);
        }

        /// <summary>A record's listens as three figures: this week with its arrow, all told, and the fans it won.</summary>
        public static void Listens(CareerStack stack, IReadOnlyList<int> weekly, long total, int fans)
        {
            int arrow = CareerRecords.Arrow(weekly);
            stack.Figures(
                (arrow < 0 ? Glyph.Down : arrow > 0 ? Glyph.Up : Glyph.Sound, weekly.Count == 0 ? "None" : CareerText.Number(weekly[weekly.Count - 1]), "Listens this week", CareerRecords.TrendColor(weekly)),
                (Glyph.Record, CareerRecords.AllTold(total), "All told", CareerTheme.Bright),
                (Glyph.NewFans, fans > 0 ? "+" + CareerText.Number(fans) : "None", "Fans won", CareerTheme.FansColor));
        }

        private static string Capital(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);

        private void ShowProject(CareerStack stack, AlbumProject p)
        {
            CareerAlbums.Card(_detail, stack, p, null, CareerAlbums.Kind(p.Format) + " in the works", CareerAlbums.Size(p));
            stack.Quote(CareerAlbums.Sound(p));
            ShowSongs(stack, p.Tracks);
        }

        private void ShowAlbum(CareerStack stack, Release r)
        {
            bool isOut = r.Date <= CareerApp.State.Today;
            CareerAlbums.Card(_detail, stack, null, r, CareerAlbums.Kind(r.Kind) + (isOut ? " · out " : " · comes out ") + CareerText.DateAndYear(r.Date), CareerAlbums.Size(r.Tracks.Count, CareerAlbums.Minutes(r)));
            stack.Quote(CareerAlbums.Sound(CareerAlbums.ProjectOf(r)));
            if (!isOut)
            {
                ShowSongs(stack, r.Tracks);
                return;
            }

            if (r.Album.WeeklyListens.Count > 0)
            {
                const float height = 120f;
                CareerChart.Small(_detail, r.Album.WeeklyListens, CareerTheme.PanelPadding, stack.Y, CareerTheme.DetailTextWidth, height, SmallChartWeeks);
                stack.Space(height + 10f).Small("Listens to the record, the last " + SmallChartWeeks + " weeks").Space(6f);
            }

            Listens(stack, r.Album.WeeklyListens, r.Album.TotalListens, r.Album.FansWon);
        }

        private static void ShowSongs(CareerStack stack, IReadOnlyList<int> tracks)
        {
            const int most = 10;
            for (int i = 0; i < tracks.Count && i < most; i++)
            {
                var song = CareerRecords.Song(CareerRecords.Recording(tracks[i]));
                stack.Fact(CareerAlbums.Numbered(i + 1, song.Title), CareerApp.Length(song.LengthSeconds)).Space(-9f);
            }

            if (tracks.Count > most) stack.Space(9f).Small("and " + (tracks.Count - most) + " more");
        }

        private static void ShowStart(CareerStack stack)
        {
            stack.Title("Start an EP or album");
            stack.Body("It gets a name, and songs as the band records them, for as long as it takes. Gigs and singles carry on in the meantime.");
            stack.Space(10f);
            stack.Fact("An EP", CareerAlbums.Guide(ReleaseKind.EP));
            stack.Fact("An album", CareerAlbums.Guide(ReleaseKind.Album));
            stack.Fact("Recorded, and not on either", CareerApp.Count(CareerAlbums.SpareRecordings(), "song"));
        }

        /// <summary>The latest covers, side by side, EPs and albums first.</summary>
        private void ShowShelf(CareerStack stack)
        {
            const int across = 3;
            const float gap = 18f, size = (CareerTheme.DetailTextWidth - (across - 1) * gap) / across;
            var latest = DiscographyScreen.Out().Reverse().OrderByDescending(CareerAlbums.IsAlbum).Take(across * 2).ToList();
            stack.Title("The band's records");
            var counts = new[] { (ReleaseKind.Album, "album"), (ReleaseKind.EP, "EP"), (ReleaseKind.Single, "single") }
                .Select(k => (n: DiscographyScreen.Out().Count(r => r.Kind == k.Item1), one: k.Item2)).Where(k => k.n > 0);
            stack.Body(CareerText.List(counts.Select(k => CareerApp.Count(k.n, k.one)).ToList())).Space(8f);
            for (int i = 0; i < latest.Count; i++)
                CareerAlbums.Cover(_detail, CareerTheme.PanelPadding + i % across * (size + gap), stack.Y + i / across * (size + gap), size, latest[i]);
        }

        private static void ShowEras(CareerStack stack)
        {
            stack.Title("The band's eras");
            foreach (var era in Enumerable.Reverse(CareerApp.State.Identity.Eras))
                stack.Fact(ErasScreen.Named(era), "from " + CareerText.DateAndYear(era.Start));
            stack.Space(10f).Body(CareerApp.Career.ReputationWords(CareerApp.State)).Body(CareerApp.Career.IdentityWords(CareerApp.State));
        }

        /// <summary>" · getting around · 50", and nothing for a song nobody knows.</summary>
        private static string Known(Recording r)
        {
            string popularity = CareerRecords.Popularity(r.SongKey);
            return popularity == "-" ? "" : " · " + popularity;
        }

        private static void ShowRecord(CareerStack stack)
        {
            var state = CareerApp.State;
            var tuning = CareerApp.World.Tuning;
            stack.Title("Record a single");
            string problem = WhyNot();
            if (problem != null) stack.Body(problem, CareerTheme.Amber).Space(6f);
            stack.Body("One song, or two with a B-side. It takes today and tomorrow, and the single can come out from the first Friday after " + tuning.Release.MinDaysToRelease + " days.");
            stack.Space(14f).Eyebrow("About this much a song", CareerTheme.Eyebrow).Space(4f);
            var prices = tuning.Money.StudioPricePerSong;
            stack.Figures(
                (Glyph.Keys, CareerApp.Money(prices[StudioMoney.Index(StudioLevel.Home)]), "At home", CareerTheme.Bright),
                (Glyph.Studio, CareerApp.Money(prices[StudioMoney.Index(StudioLevel.Basic)]), "Basic studio", CareerTheme.Bright),
                (Glyph.Award, CareerApp.Money(prices[StudioMoney.Index(StudioLevel.Professional)]), "Professional", CareerTheme.Bright));
            stack.Facts((Glyph.Money, CareerApp.Money(Money.Available(state)) + " to spend"));
            stack.Small("Some songs take more work to record than others, and cost more.");
        }
    }
}
