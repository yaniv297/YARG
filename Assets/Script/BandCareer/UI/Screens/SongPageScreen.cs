using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BandCareer.Sim;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using YARG.Core.Input;

namespace BandCareer.Game.UI
{
    /// <summary>The life of one recording: its listens week by week, what happened on the way, radio, promotion and gigs.</summary>
    public sealed class SongPageScreen : CareerScreen
    {
        private const float CardHeight = 176f, ChartHeight = 400f, Pad = 30f;
        private const int RecentWeeks = 26, LastGigs = 5;

        /// <summary>Something that happened to the song. The ones worth finding on the chart have a number.</summary>
        private sealed class Event
        {
            public int Week;
            public bool Marked;
            public int Number;
            public string Text;
            /// <summary>The gig it happened at, or null.</summary>
            public GigRecord Gig;
        }

        /// <summary>The recording shown, or null for a repertoire song that hasn't been recorded (then <see cref="_songKey"/>).</summary>
        private readonly int? _recordingId;
        private readonly string _songKey;
        private bool _recent;
        private CareerPage _page;
        private RectTransform _content;
        private CareerMedia _media;

        public override CareerTab Tab => Recording == null ? CareerTab.Repertoire : CareerTab.Records;
        public override string Eyebrow => Recording == null ? "Repertoire · Song page" : "Records · Song page";

        public SongPageScreen(int recordingId) => _recordingId = recordingId;
        private SongPageScreen(string songKey) => _songKey = songKey;

        /// <summary>Any repertoire song's page: its recording's page if it has one, otherwise the page of the song itself.</summary>
        public static SongPageScreen ForSong(string songKey) =>
            CareerRecords.RecordingOf(songKey) is Recording r ? new SongPageScreen(r.Id) : new SongPageScreen(songKey);

        /// <summary>The recording's id, or -1 for a song that hasn't been recorded.</summary>
        public int RecordingId => _recordingId ?? -1;
        public string SongKey => Recording?.SongKey ?? _songKey;

        private Recording Recording => _recordingId is int id ? CareerRecords.Recording(id) : CareerRecords.RecordingOf(_songKey);

        private RepertoireEntry Entry => SongKey != null && CareerApp.State.Repertoire.TryGetValue(SongKey, out var e) ? e : null;

        private static bool CanChangeDate(Recording r)
        {
            var single = CareerRecords.Single(r);
            return single != null && single.Date > CareerApp.State.Today && !CareerApp.Career.ReleaseLocked(CareerApp.State, single.Id);
        }

        protected override void Build(RectTransform body)
        {
            _media = new CareerMedia();
            _page = new CareerPage(body, _page);
            _content = _page.Content;

            var r = Recording;
            const float width = CareerPage.Width;
            if (r == null)
            {
                BuildUnrecorded(width);
                return;
            }

            bool isOut = CareerRecords.IsOut(r);
            BuildCard(r, width);
            float y = CardHeight + CareerTheme.Gap;
            var events = isOut ? Events(r) : new List<Event>();
            if (isOut) y = BuildChart(r, width, y, events);

            float half = (width - 2f * CareerTheme.Gap) / 2f;
            var left = new CareerStack(_content, 4f, y, half);
            var right = new CareerStack(_content, half + 2f * CareerTheme.Gap, y, half);
            if (r.ReleasedOn != null) BuildVideo(left, half, r);
            BuildEvents(left, half, events);
            BuildRadio(left, r);
            BuildPromotion(left, r);
            BuildMoney(left, r);
            BuildCharacter(right, r.SongKey);
            BuildLive(right, half + 2f * CareerTheme.Gap, half, r.SongKey);
            BuildInbox(right, r);

            _page.Finish(Mathf.Max(left.Y, right.Y));
        }

        public override void Detach()
        {
            _media?.Dispose();
            _media = null;
            base.Detach();
        }

        /// <summary>The song's video, or the offer to make one. The first link on the page.</summary>
        private void BuildVideo(CareerStack stack, float width, Recording r)
        {
            var video = BandCareer.Sim.Career.VideoOf(CareerApp.State, r.Id);
            stack.Eyebrow("Music video");
            float y = stack.Y;
            stack.Heading(video == null ? "Make one" : video.Views.ToString("N0", CultureInfo.InvariantCulture) + " views",
                video == null ? CareerTheme.Green : CareerTheme.Cyan);
            _page.AddLink(4f, y, width, stack.Y - y - 8f, "MusicVideo", () => Host.Go(new VideoScreen(r.Id)));
            stack.Space(18f);
        }

        // ---- The top ----

        private void BuildCard(Recording r, float width)
        {
            var card = Ui.Panel(_content, "Card").Place(0f, 0f, width, CardHeight);
            const float art = CardHeight - 48f, x = 24f + art + 28f, factsWidth = 620f;
            Ui.Box(card, "ArtFrame", CareerTheme.PanelEdge, 8f).rectTransform.Place(24f, 24f, art, art);
            var image = Ui.Rect(card, "Art").gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            image.rectTransform.Place(24f, 24f, art, art);
            _media.ShowArt(CareerApp.Song(r.SongKey), image);

            bool isOut = CareerRecords.IsOut(r);
            float textWidth = width - x - factsWidth - 60f;
            var other = CareerRecords.OtherSide(r);
            var record = CareerAlbums.RecordsWith(r).FirstOrDefault();
            string kind = CareerRecords.Single(r) == null ? record == null ? "Recording" : "Track " + (record.Tracks.IndexOf(r.Id) + 1) + " of " + record.Title
                : CareerRecords.IsBSide(r) ? "B-side of " + CareerRecords.Song(other).Title : "Single" + (record == null ? "" : ", and track " + (record.Tracks.IndexOf(r.Id) + 1) + " of " + record.Title);
            string when = r.ReleasedOn == null ? "no date yet" : (isOut ? "out " : "comes out ") + CareerApp.ShortDate(r.ReleasedOn.Value) + ", Year " + r.ReleasedOn.Value.Year;
            Ui.Text(card, "Kind", kind + " · " + when, CareerTheme.EyebrowStyle, CareerTheme.Muted).rectTransform.Place(x, 22f, textWidth, 30f);
            Ui.Text(card, "Title", CareerRecords.Song(r).Title, CareerTheme.PanelTitle, CareerTheme.Bright).rectTransform.Place(x, 46f, textWidth, 72f);
            string fans = Words.StandingWords(CareerApp.Career.Standing(CareerApp.State, r.SongKey));
            string popularity = CareerRecords.Popularity(r.SongKey);
            popularity = popularity == "-" ? "Nobody knows it yet" : popularity + " people care";
            Ui.Text(card, "Popularity", popularity + (fans == null ? "" : ". Among the fans: " + fans), CareerTheme.Body, CareerTheme.Pink)
                .rectTransform.Place(x, 116f, textWidth, 36f);

            var facts = new CareerStack(card, width - factsWidth - 30f, 22f, factsWidth);
            if (isOut)
            {
                facts.Fact("This week", CareerRecords.ThisWeek(r), CareerRecords.TrendColor(r));
                facts.Fact("All told", CareerRecords.AllTold(r));
                facts.Fact("Fans won", CareerRecords.FansWon(r));
                return;
            }

            if (r.ReleasedOn != null) facts.Fact("Comes out", CareerRecords.InDays(r.ReleasedOn.Value));
            facts.Fact("Recorded", CareerApp.ShortDate(r.RecordedOn) + ", " + CareerRecords.Studio(r.Studio).ToLowerInvariant());
            facts.Fact("The take", CareerRecords.Take(r));
        }

        private float BuildChart(Recording r, float width, float y, List<Event> events)
        {
            var panel = Ui.Panel(_content, "Chart");
            if (r.WeeklyListens.Count == 0)
            {
                panel.Place(0f, y, width, 110f);
                Ui.Text(panel, "Empty", "The first week's listens are counted on Monday.", CareerTheme.Body, CareerTheme.Text).rectTransform.Place(Pad, 36f, width - 2f * Pad, 40f);
                return y + 110f + CareerTheme.Gap;
            }

            panel.Place(0f, y, width, ChartHeight);
            Ui.Text(panel, "Name", "Weekly listens", CareerTheme.EyebrowStyle, CareerTheme.Muted).rectTransform.Place(Pad, 18f, 500f, 30f);
            string range = _recent ? "The last " + RecentWeeks + " weeks" : "Its whole life";
            Ui.Text(panel, "Range", range, CareerTheme.EyebrowStyle, CareerTheme.Muted, TextAlignmentOptions.TopRight).rectTransform.Place(width - 700f - Pad, 18f, 700f, 30f);
            var area = Ui.Rect(panel, "Area").Place(Pad, 46f, width - 2f * Pad, ChartHeight - 56f);
            CareerChart.Full(area, r, width - 2f * Pad, ChartHeight - 56f, _recent ? RecentWeeks : 0, events.Where(e => e.Marked).Select(e => (e.Week, e.Number)).ToList());
            return y + ChartHeight + CareerTheme.Gap;
        }

        // ---- Along the way ----

        private static List<Event> Events(Recording r)
        {
            var events = new List<Event>();
            void Add(int week, bool marked, string text, GigRecord at = null) => events.Add(new Event { Week = week, Marked = marked, Text = text, Gig = at });
            foreach (var m in r.Moments)
            {
                var gig = m.GigId == null ? null : CareerApp.State.Gigs.FirstOrDefault(g => g.Id == m.GigId);
                string venue = gig == null ? null : CareerApp.World.City.Venue(gig.VenueId)?.Name;
                string at = venue == null ? "" : ": " + venue;
                switch (m.Kind)
                {
                    case RecordingMomentKind.Spark:
                        Add(m.Week, true, "Word got round the " + CareerRecords.Scene(m.SceneId) + " scene");
                        break;
                    case RecordingMomentKind.RadioAdded:
                        bool asked = CareerRecords.Airplay(r).FirstOrDefault(a => a.SceneId == m.SceneId)?.Pitched ?? true;
                        Add(m.Week, false, "On the " + CareerRecords.Scene(m.SceneId) + " station" + (asked ? "" : ", and nobody asked them to"));
                        break;
                    case RecordingMomentKind.RadioDropped:
                        Add(m.Week, false, "Off the " + CareerRecords.Scene(m.SceneId) + " station");
                        break;
                    case RecordingMomentKind.FirstLivePlay:
                        Add(m.Week, true, "First played live since it came out" + at, gig);
                        break;
                    case RecordingMomentKind.SungBack:
                        Add(m.Week, true, "The first crowd to sing it back" + at, gig);
                        break;
                    case RecordingMomentKind.CatchingOn: // T176
                        Add(m.Week, true, "Catching on in more than one place at once");
                        break;
                    case RecordingMomentKind.NewPeak when m.Week != r.PeakWeek:
                        Add(m.Week, false, "Its best week up to then");
                        break;
                }
            }

            // A song that's still climbing has its best week every week, so the peak only counts once it's past.
            if (r.PeakWeek > 0 && r.PeakWeek < r.WeeklyListens.Count) Add(r.PeakWeek, true, "Its best week: " + CareerText.Number(r.PeakListens) + " listens");

            events = events.OrderBy(e => e.Week).ToList();
            int number = 0;
            foreach (var e in events.Where(e => e.Marked)) e.Number = ++number;
            return events;
        }

        private void BuildEvents(CareerStack stack, float width, List<Event> events)
        {
            if (events.Count == 0) return;
            const float x = 4f, numbers = 40f, weeks = 120f;
            stack.Eyebrow("Along the way", CareerTheme.Pink);
            foreach (var e in events)
            {
                if (e.Marked) Ui.Text(_content, "Number", e.Number.ToString(), new TextStyle("Barlow-Bold", 25f), CareerTheme.Amber).rectTransform.Place(x, stack.Y + 1f, numbers, 34f);
                Ui.Text(_content, "Week", "Week " + e.Week, CareerTheme.Body, CareerTheme.Muted).rectTransform.Place(x + numbers, stack.Y, weeks, 36f);
                var line = Ui.Text(_content, "Event", e.Text, CareerTheme.Body, CareerTheme.Text, TextAlignmentOptions.TopLeft, true);
                float textWidth = width - numbers - weeks, height = Ui.HeightOf(line, textWidth) + 2f;
                line.rectTransform.Place(x + numbers + weeks, stack.Y, textWidth, height);
                if (e.Gig is GigRecord gig) _page.AddLink(x, stack.Y, width, height, "GigReport", () => LiveScreen.OpenReport(Host, gig));
                stack.Space(height + 9f);
            }

            stack.Space(18f);
        }

        // ---- The rest ----

        private static void BuildRadio(CareerStack stack, Recording r)
        {
            var airplay = CareerRecords.Airplay(r).OrderBy(a => a.AddedOn).ToList();
            if (airplay.Count == 0) return;
            stack.Eyebrow("Radio", CareerTheme.Pink);
            foreach (var air in airplay)
            {
                string how = air.OnAir ? "on now, week " + air.Weeks : CareerApp.Count(air.Weeks, "week") + ", until " + Short(air.DroppedOn.Value);
                stack.Fact(CareerApp.World.Scene(air.SceneId).Name + " station", how, air.OnAir ? CareerTheme.Green : (Color?) null);
            }

            stack.Space(18f);
        }

        private static void BuildPromotion(CareerStack stack, Recording r)
        {
            var promotions = CareerRecords.Promotions(r).OrderBy(p => p.Start).ToList();
            if (promotions.Count == 0) return;
            stack.Eyebrow("Promotion", CareerTheme.Pink);
            foreach (var p in promotions)
            {
                string when = r.ReleasedOn == null ? "waiting for a date" : p.Start > CareerApp.State.Today ? "from " + Short(p.Start)
                    : CareerRecords.IsRunning(p) ? "until " + Short(CareerRecords.EndsOn(p)) : Short(p.Start);
                stack.Fact(CareerRecords.Channel(p.Kind) + ", " + when, CareerApp.Money(p.Cost));
            }

            stack.Space(18f);
        }

        private static void BuildMoney(CareerStack stack, Recording r)
        {
            if (!(CareerRecords.Single(r) is Release single)) return;
            PaymentsScreen.Record(stack, single, CareerRecords.OtherSide(r) == null ? "Money" : "Money, both sides");
            stack.Space(18f);
        }

        /// <summary>What the song is like, from its hidden attributes: a line, then bars.</summary>
        private static void BuildCharacter(CareerStack stack, string songKey)
        {
            string character = SongCharacter.Describe(CareerApp.World, songKey);
            if (character == null) return;
            stack.Eyebrow("The song", CareerTheme.Pink);
            stack.Body(character).Space(6f);
            if (CareerApp.State.Repertoire.TryGetValue(songKey, out var played) && played.TimesPlayed + played.TimesSimulated >= 3 && LandsLive(songKey) is string lands) stack.Body(lands).Space(6f);
            stack.Sound(SoundProfile.Of(CareerApp.World, new[] { songKey }), true).Space(12f);
        }

        private void BuildLive(CareerStack stack, float x, float width, string songKey)
        {
            var state = CareerApp.State;
            stack.Eyebrow("Live", CareerTheme.Pink);
            state.Reputation.TryGetValue(songKey, out var reputation);
            int real = reputation?.TimesPlayedLive ?? 0, simulated = reputation?.TimesSimulated ?? 0;
            if (real + simulated == 0)
            {
                stack.Body("Nobody's heard it live yet.").Space(18f);
                return;
            }

            stack.Quote(Words.SongDescription(CareerApp.World, state, songKey));
            stack.Fact("Played live", CareerText.Times(real + simulated) + (simulated == 0 ? "" : ", " + simulated + " simulated"));
            if (reputation.PeakCrowd > 0) stack.Fact("Biggest crowd", CareerText.Number(reputation.PeakCrowd));
            if (reputation.TimesSungBack > 0) stack.Fact("Sung back", CareerText.Times(reputation.TimesSungBack));
            if (Entry?.DebutOn is GameDate debut) stack.Fact("First played", CareerText.DateAndYear(debut));
            foreach (var gig in state.Gigs.Where(g => CareerRecords.WasPlayed(g, songKey)).Reverse().Take(LastGigs))
            {
                float y = stack.Y;
                stack.Fact(CareerApp.World.City.Venue(gig.VenueId)?.Name ?? "A gig", Short(gig.Date));
                _page.AddLink(x, y, width, stack.Y - y - 9f, "GigReport", () => LiveScreen.OpenReport(Host, gig));
            }

            stack.Space(18f);
        }

        private static void BuildInbox(CareerStack stack, Recording r)
        {
            var messages = CareerApp.State.Inbox.Where(m => m.RecordingId == r.Id).OrderByDescending(m => m.Date).ThenByDescending(m => m.Id).ToList();
            if (messages.Count == 0) return;
            stack.Eyebrow("From the inbox", CareerTheme.Pink);
            foreach (var m in messages) stack.Small(Short(m.Date)).Heading(m.Title).Body(m.Body).Names(m.Title + " " + m.Body).Space(8f);
        }

        private static string Short(GameDate date)
        {
            string day = date.Calendar.ToString("d MMM", CultureInfo.InvariantCulture);
            return date.Year == CareerApp.State.Today.Year ? day : day + ", Year " + date.Year;
        }

        // ---- A song that hasn't been recorded ----

        private void BuildUnrecorded(float width)
        {
            string key = _songKey;
            var entry = Entry;
            var song = entry?.Song ?? CareerApp.World.Songs.Song(key);
            var tuning = CareerApp.World.Tuning;
            bool mastered = entry != null && RepertoireRules.IsMastered(entry, tuning);
            string stage = entry == null ? "Not in the repertoire" : mastered ? "Mastered" : entry.MasteryPoints > 0 || entry.Debuted ? "Learning" : "New";

            var card = Ui.Panel(_content, "Card").Place(0f, 0f, width, CardHeight);
            const float art = CardHeight - 48f, x = 24f + art + 28f, factsWidth = 620f;
            Ui.Box(card, "ArtFrame", CareerTheme.PanelEdge, 8f).rectTransform.Place(24f, 24f, art, art);
            var image = Ui.Rect(card, "Art").gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            image.rectTransform.Place(24f, 24f, art, art);
            _media.ShowArt(CareerApp.Song(key), image);

            float textWidth = width - x - factsWidth - 60f;
            Ui.Text(card, "Kind", stage + " · not recorded yet", CareerTheme.EyebrowStyle, CareerTheme.Muted).rectTransform.Place(x, 22f, textWidth, 30f);
            Ui.Text(card, "Title", song?.Title ?? "A song", CareerTheme.PanelTitle, CareerTheme.Bright).rectTransform.Place(x, 46f, textWidth, 72f);
            string fans = Words.StandingWords(CareerApp.Career.Standing(CareerApp.State, key));
            string popularity = CareerRecords.Popularity(key);
            popularity = popularity == "-" ? "Nobody knows it yet" : popularity + " people care";
            Ui.Text(card, "Popularity", popularity + (fans == null ? "" : ". Among the fans: " + fans), CareerTheme.Body, CareerTheme.Pink)
                .rectTransform.Place(x, 116f, textWidth, 36f);

            var facts = new CareerStack(card, width - factsWidth - 30f, 22f, factsWidth);
            if (song != null)
            {
                facts.Fact("Artist", song.Artist);
                facts.Fact("Length", CareerApp.Length(song.LengthSeconds));
            }

            if (entry != null) facts.Fact("Mastery", mastered ? "Mastered" : entry.MasteryPoints + " of " + tuning.Mastery.MasteredAt);

            float y = CardHeight + CareerTheme.Gap;
            float half = (width - 2f * CareerTheme.Gap) / 2f;
            var left = new CareerStack(_content, 4f, y, half);
            var right = new CareerStack(_content, half + 2f * CareerTheme.Gap, y, half);
            BuildCharacter(left, key);
            if (entry != null)
            {
                left.Eyebrow("Rehearsals", CareerTheme.Pink);
                if (!mastered) left.Meter(entry.MasteryPoints / (float) tuning.Mastery.MasteredAt, CareerTheme.Cyan, "Mastery " + entry.MasteryPoints + " of " + tuning.Mastery.MasteredAt);
                left.Fact("Best performance", entry.BestPercent > 0 ? CareerText.Percent(entry.BestPercent) + (entry.FcCount > 0 ? " · full combo" : "") : "Not yet");
                left.Space(18f);
            }

            BuildLive(right, half + 2f * CareerTheme.Gap, half, key);
            _page.Finish(Mathf.Max(left.Y, right.Y));
        }

        private void Rehearse()
        {
            _media?.Stop();
            CareerRehearsal.Start(_songKey);
        }

        // ---- Buttons and scrolling ----

        /// <summary>The song's hidden live pull, said in words once the band has played it enough to know.</summary>
        private static string LandsLive(string key)
        {
            double r = Resonance.LiveNow(CareerApp.State.Seed, key, CareerApp.State.Repertoire.TryGetValue(key, out var played) ? played.TimesPlayed + played.TimesSimulated : 0, CareerApp.World.Tuning.Reception);
            return r >= 0.08 ? "Live, this one goes down far better than its style suggests." : r >= 0.035 ? "Live, crowds like it a bit more than you'd expect."
                : r <= -0.08 ? "Live, it keeps falling flatter than it should." : r <= -0.035 ? "Live, it lands a bit softer than you'd expect." : null;
        }

        /// <summary>Takes back a song the band never touched, as if it had never been picked.</summary>
        private void LetItGo()
        {
            _media?.Stop();
            string key = _songKey;
            CareerApp.Save.Run("drop", st => CareerApp.Career.Drop(st, key));
            Host.Back();
        }

        public override IEnumerable<CareerButton> Buttons()
        {
            var r = Recording;
            if (r == null)
            {
                if (_page?.LinkLabel != null) yield return new CareerButton(MenuAction.Green, _page.LinkLabel, _page.OpenLink);
                else if (Entry != null) yield return new CareerButton(MenuAction.Green, "Rehearse", Rehearse);
                yield return new CareerButton(MenuAction.Orange, _media?.Playing != null ? "StopPreview" : "Preview", () => _media.Toggle(CareerApp.Song(_songKey)));
                if (Entry != null) yield return new CareerButton(MenuAction.Blue, "FixRating", () => Host.Go(new FixRatingScreen(SongKey)));
                if (BandCareer.Sim.Career.Untouched(CareerApp.State, _songKey)) yield return new CareerButton(MenuAction.Yellow, "LetItGo", LetItGo);
                yield break;
            }

            if (_page?.LinkLabel != null) yield return new CareerButton(MenuAction.Green, _page.LinkLabel, _page.OpenLink);
            else if (CareerRecords.OtherSide(r) is Recording other) yield return new CareerButton(MenuAction.Green, "OtherSide", () => Host.Replace(new SongPageScreen(other.Id)));
            else if (CareerAlbums.RecordsWith(r).FirstOrDefault() is Release record) yield return new CareerButton(MenuAction.Green, "AlbumPage", () => Host.Visit(new AlbumPageScreen(record.Id), s => s.ReleaseId == record.Id));
            if (r.ReleasedOn == null) yield return new CareerButton(MenuAction.Yellow, "ChooseDate", () => Host.Go(ReleaseDateScreen.ForRecording(r.Id)));
            else if (CanChangeDate(r)) yield return new CareerButton(MenuAction.Yellow, "ChangeDate", () => Host.Go(ReleaseDateScreen.ToMove(CareerRecords.Single(r))));
            else if (CareerRecords.Single(r) == null) yield return new CareerButton(MenuAction.Yellow, "AsSingle", () => Host.Go(ReleaseDateScreen.ForRecording(r.Id)));
            else if (r.WeeklyListens.Count > RecentWeeks) yield return new CareerButton(MenuAction.Yellow, _recent ? "WholeLife" : "LastWeeks", ChangeRange);
            // A single's cover is settled once it's out, unless nobody ever chose one.
            if (CareerRecords.Single(r) is Release own && (own.Date > CareerApp.State.Today || own.Artwork == null)) yield return new CareerButton(MenuAction.Start, "ChangeCover", () => Host.Go(CoverScreen.ForSingle(own.Id)));
            if (r.ReleasedOn != null) yield return new CareerButton(MenuAction.Blue, "Promote", () => Host.Go(new PromoteScreen(r.Id)));
            yield return new CareerButton(MenuAction.Orange, _media?.Playing != null ? "StopPreview" : "Preview", () => _media.Toggle(CareerApp.Song(r.SongKey)));
        }

        private void ChangeRange()
        {
            _recent = !_recent;
            Redraw();
        }

        public override void Move(int step, bool repeat) => _page.Move(step);
        public override void Tick() => _page?.Tick();
    }
}
