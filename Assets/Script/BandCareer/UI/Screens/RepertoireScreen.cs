using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BandCareer.Sim;
using UnityEngine;
using YARG.Core;
using YARG.Core.Input;
using YARG.Helpers;

namespace BandCareer.Game.UI
{
    /// <summary>The band's songs: what's mastered, what's being learned and what's new, each with its place in the career so far.</summary>
    public sealed class RepertoireScreen : CareerScreen
    {
        private const string ArrangeKey = "arrange";

        private static readonly Arrangement<RepertoireEntry> _arrangement = NewArrangement("Mastered, learning, then new");

        private string _selected;
        private CareerList _list;
        private RectTransform _detail;
        private CareerMedia _media;

        public override CareerTab Tab => CareerTab.Repertoire;
        public override string Eyebrow => "Repertoire";

        private RepertoireEntry Selected => _list?.Selected?.Data as RepertoireEntry;

        protected override void Build(RectTransform body)
        {
            _media = new CareerMedia();
            _list = new CareerList(Ui.Rect(body, "List").Column(0f, CareerTheme.ListWidth));
            _detail = Ui.DetailPanel(body);

            var career = CareerApp.Career;
            var tuning = career.World.Tuning;
            var state = CareerApp.State;
            var all = _arrangement.Apply(state.Repertoire.Values);
            _top = state.Repertoire.Keys.Select(k => career.PeopleWhoCare(state, k)).DefaultIfEmpty(0).Max();
            var items = new List<ListItem>();
            if (state.Repertoire.Count > 1) items.Add(_arrangement.Row(ArrangeKey));
            if (_arrangement.Order.Key != AsItIs)
            {
                var order = _arrangement.Order;
                Section(items, _arrangement.Filter.Name, order.Column, all.Select(e => Row(e, order.Shows(e))));
                all.Clear();
            }

            var mastered = all.Where(e => RepertoireRules.IsMastered(e, tuning)).Select(e => (entry: e, popularity: career.Popularity(state, e.Song.Key)))
                .OrderByDescending(x => x.popularity).ThenBy(x => x.entry.Song.Title).ToList();
            Section(items, "Mastered", "Popularity", mastered.Select(x => Row(x.entry, CareerRecords.Popularity(x.entry.Song.Key))), Glyph.Done);

            var learning = all.Where(e => !RepertoireRules.IsMastered(e, tuning) && (e.MasteryPoints > 0 || e.Debuted))
                .OrderByDescending(e => e.MasteryPoints).ThenBy(e => e.Song.Title);
            Section(items, "Learning", "Mastery", learning.Select(e => Learning(Row(e, e.MasteryPoints + " / " + tuning.Mastery.MasteredAt), e.MasteryPoints / (float) tuning.Mastery.MasteredAt)), Glyph.Again);

            var fresh = all.Where(e => e.MasteryPoints == 0 && !e.Debuted).OrderByDescending(e => e.AdoptedOn).ThenBy(e => e.Song.Title);
            Section(items, "New", null, fresh.Select(e => Row(e, null)), Glyph.New);

            // The list opens on a song, not on the row over them.
            _list.SetItems(items, _selected ?? items.FirstOrDefault(i => i.Data != null)?.Key);
            _list.SelectionChanged += ShowDetail;
            _list.Confirmed += Confirm;
            ShowDetail();
        }

        public override void Detach()
        {
            _media?.Dispose();
            _media = null;
            base.Detach();
        }

        private static ListItem Learning(ListItem row, float share)
        {
            row.Meter = share;
            row.MeterColor = CareerTheme.Cyan;
            return row;
        }

        private static void Section(List<ListItem> items, string title, string column, IEnumerable<ListItem> rows, Glyph? glyph = null)
        {
            var list = rows.ToList();
            if (list.Count == 0) return;
            var heading = ListItem.Heading(title + " · " + list.Count, column);
            heading.Icon = glyph;
            items.Add(heading);
            items.AddRange(list);
        }

        /// <summary>People who care about the band's best loved song, for the popularity bars.</summary>
        private double _top;

        private ListItem Row(RepertoireEntry entry, string right)
        {
            var record = CareerRecords.RecordingOf(entry.Song.Key);
            string songKey = entry.Song.Key;
            return new ListItem
            {
                // A row action, not a button: Red is Back, and a stray press must never drop a song.
                Actions = RowActions(songKey),
                Key = entry.Song.Key, Title = entry.Song.Title, Sub = entry.Song.Artist, Data = entry, Right = right,
                Art = () => CareerSongArt.Of(songKey),
                Tag = record != null ? RecordTag(record) + (BandCareer.Sim.Career.VideoOf(CareerApp.State, record.Id) != null ? " · Video" : "") : entry.Debuted ? null : "Not played live",
                TagColor = record != null && CareerRecords.IsOut(record) ? CareerTheme.Cyan : CareerTheme.Amber,
                // 12-29: the song's size against the band's biggest, under the popularity it's about (it was progress to the
                // next level, so a song just short of "Caught on" outshone one three times its size).
                Meter = right != null && right == CareerRecords.Popularity(songKey) && _top > 0 ? (float) (CareerApp.Career.PeopleWhoCare(CareerApp.State, songKey) / _top) : (float?) null,
                MeterColor = CareerTheme.Cyan,
            };
        }

        private static string RecordTag(Recording r) =>
            r.ReleasedOn == null ? "Recorded" : !CareerRecords.IsOut(r) ? "Out " + r.ReleasedOn.Value.Calendar.ToString("d MMM", CultureInfo.InvariantCulture)
            : CareerRecords.IsBSide(r) ? "B-side" : CareerRecords.Single(r) != null ? "Single" : CareerAlbums.RecordsWith(r).Any(x => x.Kind == ReleaseKind.Album) ? "Album" : "EP";

        public override IEnumerable<CareerButton> Buttons()
        {
            // Pressing a song opens its page; rehearsing is a separate, deliberate button.
            if (Selected != null)
                yield return new CareerButton(MenuAction.Green, "SongPage", OpenPage);
            else if (_list?.Selected?.Key == ArrangeKey) yield return new CareerButton(MenuAction.Green, "SortOrFilter", Arrange);
            yield return new CareerButton(MenuAction.Yellow, "AddMaterial", Add);
            if (Selected != null) yield return new CareerButton(MenuAction.Blue, "Rehearse", Rehearse);
            if (Selected != null)
                yield return new CareerButton(MenuAction.Orange, _media?.Playing != null ? "StopPreview" : "Preview", () => _media.Toggle(CareerApp.Song(Selected.Song.Key)));
        }

        public override Breakdown Numbers() => Selected == null ? null : DesignerScreen.Song(Selected.Song.Key);

        public override void Move(int step, bool repeat) => _list.Move(step, repeat);
        public override void Tick() => _list?.Tick();
        public override void Back() => Host.GoTab(CareerTab.Home);

        /// <summary>Every song has a page: its recording's if it has been recorded, otherwise the song's own.</summary>
        private void OpenPage()
        {
            if (Selected == null) return;
            _media.Stop();
            Host.Go(SongPageScreen.ForSong(Selected.Song.Key));
        }

        private void Confirm()
        {
            if (Selected != null) OpenPage();
            else if (_list.Selected?.Key == ArrangeKey) Arrange();
        }

        private void Arrange()
        {
            _selected = null;
            _arrangement.Choose(Host, "Repertoire", CareerApp.State.Repertoire.Values, "Songs");
        }

        private List<(string, System.Action)> RowActions(string songKey)
        {
            var actions = new List<(string, System.Action)>();
            if (BandCareer.Sim.Career.Untouched(CareerApp.State, songKey)) actions.Add(("Let it go", () => LetGo(songKey)));
            return actions;
        }

        /// <summary>Puts a song the band never touched back in the library, as if it had never been added.</summary>
        private void LetGo(string key)
        {
            _media.Stop();
            var items = _list.Items;
            int at = items.ToList().FindIndex(i => i.Key == key);
            var next = items.Skip(at + 1).Concat(items.Take(at).Reverse()).FirstOrDefault(i => i.Data != null);
            _selected = next?.Key;
            CareerApp.Save.Run("drop", st => CareerApp.Career.Drop(st, key));
            Redraw();
        }

        private void Rehearse()
        {
            if (Selected == null) return;
            _media.Stop();
            CareerRehearsal.Start(Selected.Song.Key);
        }

        private void Add()
        {
            Host.Go(SongFinderScreen.AddSong(song =>
            {
                CareerApp.Save.Run("adopt", s => CareerApp.Career.Adopt(s, song));
                _selected = song.Key;
            }, false));
        }

        private void ShowDetail()
        {
            _selected = _list.Selected?.Key;
            _media.Stop();
            Ui.Clear(_detail);
            var stack = new CareerStack(_detail, CareerTheme.PanelPadding, 36f, CareerTheme.DetailTextWidth);
            var entry = Selected;
            if (entry == null)
            {
                if (_selected == ArrangeKey) ShowAll(stack);
                else stack.Title("No songs yet");
                return;
            }

            var career = CareerApp.Career;
            var world = career.World;
            var state = CareerApp.State;
            string key = entry.Song.Key;
            bool mastered = RepertoireRules.IsMastered(entry, world.Tuning);
            SongCard.Draw(_detail, stack, _media, entry.Song, mastered ? "Mastered" : entry.MasteryPoints > 0 || entry.Debuted ? "Learning" : "New",
                mastered ? CareerTheme.Green : CareerTheme.Amber);

            var take = CareerRehearsal.Last;
            if (take != null && take.SongKey == key) stack.Body(TakeWords(take), CareerTheme.Cyan).Space(8f);

            string character = SongCharacter.Describe(world, key);
            if (character != null) stack.Body(character, CareerTheme.Muted).Space(4f);
            stack.Quote(Words.SongDescription(world, state, key));
            if (!mastered) stack.Meter(entry.MasteryPoints / (float) world.Tuning.Mastery.MasteredAt, CareerTheme.Cyan, "Mastery " + entry.MasteryPoints + " of " + world.Tuning.Mastery.MasteredAt);
            stack.Space(6f);

            state.Reputation.TryGetValue(key, out var reputation);
            int live = reputation == null ? 0 : reputation.TimesPlayedLive + reputation.TimesSimulated;
            var record = CareerRecords.RecordingOf(key);
            bool isOut = record != null && CareerRecords.IsOut(record);
            int sungBack = reputation?.TimesSungBack ?? 0;
            stack.Figures(
                (Glyph.Gig, live == 0 ? "Not yet" : CareerText.Number(live), live == 0 ? "Played live" : live == 1 ? "Time live" : "Times live", CareerTheme.Bright),
                (Glyph.WordOfMouth, sungBack > 0 ? CareerText.Number(sungBack) : null, sungBack == 1 ? "Time sung back" : "Times sung back", CareerTheme.FansColor),
                (Glyph.Star, entry.BestPercent > 0 ? (entry.FcCount > 0 ? "Full combo" : CareerText.Percent(entry.BestPercent)) : null, "Best performance", CareerTheme.Gold));
            if (live > 0 || isOut) CareerRecords.Level(stack, key);

            var last = state.Gigs.LastOrDefault(g => CareerRecords.WasPlayed(g, key));
            string since = entry.DebutOn == null ? null : "Since " + CareerText.DateAndYear(entry.DebutOn.Value)
                + (last == null ? "" : ", last at " + (world.City.Venue(last.VenueId)?.Name ?? "a gig elsewhere") + " on " + last.Date.Calendar.ToString("d MMMM", System.Globalization.CultureInfo.InvariantCulture));
            stack.Facts(
                (Glyph.Heart, live > 0 || isOut ? Capital(Words.StandingWords(career.Standing(state, key))) : null),
                (Glyph.Record, record == null ? null : record.ReleasedOn == null ? "Recorded, no date yet" : (isOut ? "Out " : "Comes out ") + CareerText.DateAndYear(record.ReleasedOn.Value)
                    + (isOut && record.WeeklyListens.Count > 0 ? " · " + CareerRecords.WeeklyBare(record.WeeklyListens) : "")),
                (Glyph.Date, since));
        }

        private static string Capital(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);

        /// <summary>The band's songs in numbers.</summary>
        private static void ShowAll(CareerStack stack)
        {
            var songs = CareerApp.State.Repertoire.Values;
            var tuning = CareerApp.World.Tuning;
            void Fact(string label, int n) => stack.Fact(label, CareerText.Number(n));

            stack.Title("The band's songs");
            stack.Body(CareerApp.Count(songs.Count, "song") + ", " + CareerApp.Count((int) Math.Round(songs.Sum(e => e.Song.LengthSeconds) / 60.0), "minute") + " of music").Space(10f);
            Fact("Mastered", songs.Count(e => RepertoireRules.IsMastered(e, tuning)));
            Fact("Played live", songs.Count(e => TimesLive(e) > 0));
            Fact("Recorded", songs.Count(e => CareerRecords.RecordingOf(e.Song.Key) != null));
            Fact("Out on a record", songs.Count(IsOut));
            if (songs.Count > 0) stack.Space(14f).Eyebrow("How the band sounds").Sound(SoundProfile.Of(CareerApp.World, songs.Select(e => e.Song.Key)));
            if (!_arrangement.IsPlain)
                stack.Space(10f).Eyebrow("Showing now").Body(_arrangement.Filter.Name + (_arrangement.Order.Key == AsItIs ? "" : ", " + Lower(_arrangement.Order.Name)), CareerTheme.Cyan);
        }

        private static string Lower(string text) => char.ToLowerInvariant(text[0]) + text.Substring(1);

        // ---- Sorting and filtering ----

        internal const string AsItIs = "stage";

        private static int TimesLive(RepertoireEntry e) =>
            CareerApp.State.Reputation.TryGetValue(e.Song.Key, out var r) ? r.TimesPlayedLive + r.TimesSimulated : 0;

        private static bool IsOut(RepertoireEntry e) => CareerRecords.RecordingOf(e.Song.Key) is Recording r && CareerRecords.IsOut(r);

        /// <summary>YARG's own rating of the song for a whole band, 0 to 6, or -1 when nobody rated it.</summary>
        private static int Difficulty(RepertoireEntry e)
        {
            var song = CareerApp.Song(e.Song.Key);
            if (song == null) return -1;
            var band = song[Instrument.Band];
            return band.IsActive() ? band.Intensity : -1;
        }

        /// <summary>Sorting and filtering for a list of the band's songs, with the name of the order that list starts in.</summary>
        internal static Arrangement<RepertoireEntry> NewArrangement(string asItIs) => new Arrangement<RepertoireEntry>(() => Orders(asItIs), Filters);

        private static List<ListOrder<RepertoireEntry>> Orders(string asItIs)
        {
            // The day each song was last played. Worked out once, however many songs there are.
            var last = new Dictionary<string, GameDate>();
            var state = CareerApp.State;
            foreach (var gig in state.Gigs)
                foreach (string key in gig.SongKeys)
                    if (CareerRecords.WasPlayed(gig, key)) last[key] = gig.Date;
            int LastDay(RepertoireEntry e) => last.TryGetValue(e.Song.Key, out var day) ? day.Day : int.MinValue;
            string LastPlayed(RepertoireEntry e) => last.TryGetValue(e.Song.Key, out var day) ? day.Calendar.ToString("d MMM", CultureInfo.InvariantCulture) + ", Year " + day.Year : "Never";
            string Title(RepertoireEntry e) => e.Song.Title;
            double Popularity(RepertoireEntry e) => CareerApp.Career.Popularity(state, e.Song.Key);

            ListOrder<RepertoireEntry> Order(string key, string name, string column, Func<RepertoireEntry, string> shows, Func<IEnumerable<RepertoireEntry>, IOrderedEnumerable<RepertoireEntry>> sort) =>
                new ListOrder<RepertoireEntry>(key, name, column, shows, all => sort(all).ThenBy(Title, StringComparer.OrdinalIgnoreCase));

            int masteredAt = CareerApp.World.Tuning.Mastery.MasteredAt;
            return new List<ListOrder<RepertoireEntry>>
            {
                new ListOrder<RepertoireEntry>(AsItIs, asItIs, null, null, all => all),
                Order("popular", "Most popular", "Popularity", e => CareerRecords.Popularity(e.Song.Key), all => all.OrderByDescending(Popularity)),
                Order("mastery", "Best mastered", "Mastery", e => Math.Min(e.MasteryPoints, masteredAt) + " / " + masteredAt, all => all.OrderByDescending(e => Math.Min(e.MasteryPoints, masteredAt))),
                Order("recent", "Played most recently", "Last played", LastPlayed, all => all.OrderByDescending(LastDay)),
                Order("rested", "Not played for longest", "Last played", LastPlayed, all => all.OrderBy(LastDay)),
                Order("live", "Most played live", "Played live", e => TimesLive(e) == 0 ? "Not yet" : CareerText.Times(TimesLive(e)), all => all.OrderByDescending(TimesLive)),
                Order("short", "Shortest", "Length", e => CareerApp.Length(e.Song.LengthSeconds), all => all.OrderBy(e => e.Song.LengthSeconds)),
                Order("long", "Longest", "Length", e => CareerApp.Length(e.Song.LengthSeconds), all => all.OrderByDescending(e => e.Song.LengthSeconds)),
                Order("hard", "Hardest", "Difficulty", e => IntensityLabels.GetLabelByIndex(Difficulty(e)) ?? "Not rated", all => all.OrderByDescending(Difficulty)),
                Order("title", "Title", "Length", e => CareerApp.Length(e.Song.LengthSeconds), all => all.OrderBy(e => SongPickerScreen.SortName(e.Song.Title), StringComparer.OrdinalIgnoreCase)),
                Order("artist", "Artist", "Length", e => CareerApp.Length(e.Song.LengthSeconds), all => all.OrderBy(e => SongPickerScreen.SortName(e.Song.Artist), StringComparer.OrdinalIgnoreCase)),
                Order("new", "Newest to the band", "Since", e => e.AdoptedOn.Calendar.ToString("d MMM", CultureInfo.InvariantCulture) + ", Year " + e.AdoptedOn.Year, all => all.OrderByDescending(e => e.AdoptedOn.Day)),
            };
        }

        private static List<ListFilter<RepertoireEntry>> Filters()
        {
            var state = CareerApp.State;
            var tuning = CareerApp.World.Tuning;
            const string songs = "Show", records = "On a record", eras = "Era";
            var filters = new List<ListFilter<RepertoireEntry>>
            {
                new ListFilter<RepertoireEntry>(songs, "all", "All the band's songs", e => true),
                new ListFilter<RepertoireEntry>(songs, "mastered", "Mastered", e => RepertoireRules.IsMastered(e, tuning)),
                new ListFilter<RepertoireEntry>(songs, "learning", "Not mastered yet", e => !RepertoireRules.IsMastered(e, tuning)),
                new ListFilter<RepertoireEntry>(songs, "unplayed", "Never played live", e => TimesLive(e) == 0),
                new ListFilter<RepertoireEntry>(songs, "unrecorded", "Not recorded", e => CareerRecords.RecordingOf(e.Song.Key) == null),
                new ListFilter<RepertoireEntry>(songs, "waiting", "Recorded, not out yet", e => CareerRecords.RecordingOf(e.Song.Key) != null && !IsOut(e)),
                new ListFilter<RepertoireEntry>(songs, "out", "Out on a record", IsOut),
            };
            foreach (var r in DiscographyScreen.Out().Where(CareerAlbums.IsAlbum).Reverse())
            {
                var keys = new HashSet<string>(r.Tracks.Select(CareerRecords.Recording).Where(t => t != null).Select(t => t.SongKey));
                filters.Add(new ListFilter<RepertoireEntry>(records, "record" + r.Id, r.Title, e => keys.Contains(e.Song.Key)));
            }

            foreach (var era in Enumerable.Reverse(state.Identity.Eras))
            {
                var keys = new HashSet<string>(CareerAlbums.SongsOf(era));
                filters.Add(new ListFilter<RepertoireEntry>(eras, "era" + era.Id, ErasScreen.Named(era), e => keys.Contains(e.Song.Key)));
            }

            return filters;
        }

        /// <summary>The rehearsal that has just finished, in one line.</summary>
        private static string TakeWords(CareerRehearsal.Take take)
        {
            string played = take.FullCombo ? "full combo" : CareerText.Percent(take.Percent);
            switch (take.Line.Outcome)
            {
                case SlotOutcome.Performed:
                    return "Just rehearsed: " + played + ", +" + take.Line.PointsGained + " mastery." + (take.Line.Mastered ? " It's mastered." : "");
                case SlotOutcome.Rough: return "Just rehearsed: it fell apart on the way. No mastery this time.";
                case SlotOutcome.Slowed: return "Just rehearsed: " + played + ", slowed down. Mastery only counts at full speed.";
                default: return "Just rehearsed, with nobody but bots playing. It doesn't count.";
            }
        }
    }
}
