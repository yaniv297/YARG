using System;
using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;
using TMPro;
using UnityEngine;
using YARG.Core.Input;
using YARG.Menu.Persistent;

namespace BandCareer.Game.UI
{
    /// <summary>
    /// Putting a gig's set together: the set on the left, the band's songs on the right. Left and Right change column;
    /// Green adds a song on the right and plays the set on the left.
    /// </summary>
    public sealed class SetlistScreen : CareerScreen
    {
        private const float TopHeight = 84f, BottomHeight = 92f;
        private const string LibraryKey = "+library", ArrangeKey = "+arrange";
        private const int Lately = 3;
        private const int RestedAfter = 4;

        private static readonly Arrangement<RepertoireEntry> _arrangement = RepertoireScreen.NewArrangement("Mastered and best known");

        private readonly int _bookingId;
        private readonly List<SlotPlan> _set;
        private bool _onSongs;
        private string _setKey, _songKey;
        private CareerList _setList, _songList;
        private RectTransform _bottom;
        private CareerMedia _media;

        /// <summary>The tour whose main set this is, when it's the tour set being put together rather than one night's.</summary>
        private readonly int? _tourId;
        /// <summary>The songs in the tour set that take turns (the tour set only).</summary>
        private readonly List<string> _turns;
        private bool TourMode => _turns != null;
        private Tour TheTour => CareerApp.State.Tours.FirstOrDefault(t => t.Id == _tourId);

        public override string Title => TourMode ? TheTour?.Name ?? "The tour" : CareerText.WhereName(Booking);
        public override CareerMood Mood => CareerTheme.Stage;
        public override string Eyebrow => TourMode ? "Tour set · every night starts from it" : "Setlist · " + CareerApp.LongDate(Booking.Date) + WhereAndWho();

        /// <summary>A reminder of the night while choosing: the kind of place, its size and who else is on.</summary>
        private string WhereAndWho()
        {
            var booking = Booking;
            string text = "";
            if (booking.VenueId != null)
            {
                var venue = CareerApp.World.City.Venue(booking.VenueId);
                text += " · " + CareerWho.Kind(venue) + " for " + venue.Capacity;
            }

            if (CareerApp.Career.GuestSetOf(CareerApp.State, booking) is BandCareer.Sim.GuestSet guest)
                text += " · with " + guest.Name + " (" + guest.Scene + (guest.Opens ? ", on first)" : ", on after you)");
            return text;
        }

        public SetlistScreen(Booking booking)
        {
            _bookingId = booking.Id;
            _set = CareerSets.For(booking);
            // A tour night starts from the tour set.
            if (_set.Count == 0 && TourNight(booking) is List<SlotPlan> night) _set.AddRange(night);
            _onSongs = _set.Count == 0;
            // A song saved as Play that could have been simulated was the player's choice.
            foreach (var slot in _set)
                if (slot.Mode == SlotMode.Play && CareerApp.State.Repertoire.TryGetValue(slot.SongKey, out var e) && CanSimulate(e)) _manualPlay.Add(slot.SongKey);
        }

        /// <summary>The tour's main set: its dates are listed against the first one still to come.</summary>
        public SetlistScreen(Tour tour)
        {
            _tourId = tour.Id;
            var dates = TourDates(tour.Id);
            _bookingId = (dates.FirstOrDefault(b => b.Date >= CareerApp.State.Today) ?? dates.First()).Id;
            _set = CareerPlans.TourSet(tour.Id);
            _turns = CareerPlans.TourTurns(tour.Id);
            _onSongs = _set.Count == 0;
            foreach (var slot in _set)
                if (slot.Mode == SlotMode.Play && CareerApp.State.Repertoire.TryGetValue(slot.SongKey, out var e) && CanSimulate(e)) _manualPlay.Add(slot.SongKey);
        }

        private static List<Booking> TourDates(int tourId) =>
            CareerApp.State.Bookings.Where(b => b.TourId == tourId && b.Status == BookingStatus.Booked).OrderBy(b => b.Date.Day).ToList();

        private static double Length(string key) => CareerApp.State.Repertoire.TryGetValue(key, out var e) ? e.Song.LengthSeconds : 0;

        /// <summary>Tonight's set from the tour set, or null when the date isn't on a tour or the tour has no set yet.</summary>
        private static List<SlotPlan> TourNight(Booking booking)
        {
            if (booking.TourId == null) return null;
            var set = CareerPlans.TourSet(booking.TourId.Value);
            if (set.Count == 0) return null;
            return TourSets.Night(set, CareerPlans.TourTurns(booking.TourId.Value), TourSets.NightOf(CareerApp.State, booking), Length, CareerText.SetMinutes(booking) * 60.0);
        }

        private Booking Booking => CareerApp.State.Bookings.First(b => b.Id == _bookingId);
        private bool IsTonight => !TourMode && Booking.Date == CareerApp.State.Today;
        /// <summary>A night's slot; for the tour set, the longest night of the tour (shorter nights are cut to fit).</summary>
        private double SlotSeconds => TourMode ? TourDates(_tourId.Value).Select(b => CareerText.SetMinutes(b) * 60.0).DefaultIfEmpty(CareerText.SetMinutes(Booking) * 60.0).Max() : CareerText.SetMinutes(Booking) * 60.0;
        /// <summary>How long the set runs: for the tour set, its longest night.</summary>
        private double SetSeconds => TourMode ? TourSets.LongestNight(_set, _turns, Length) : CareerSets.Seconds(_set);
        private int Played => _set.Count(s => s.Mode == SlotMode.Play);

        /// <summary>Songs the player switched to Play by hand. Every other song that may be simulated is simulated.</summary>
        private readonly HashSet<string> _manualPlay = new HashSet<string>();

        /// <summary>
        /// Simulate as much as the rules allow, by default: a song is played for real only if it can't be simulated yet, or the
        /// player chose to play it. If that leaves fewer real songs than a set needs, the earliest ones in the set are played.
        /// </summary>
        private void Normalize()
        {
            foreach (var slot in _set)
            {
                bool canSim = CareerApp.State.Repertoire.TryGetValue(slot.SongKey, out var e) && CanSimulate(e);
                slot.Mode = canSim && !_manualPlay.Contains(slot.SongKey) ? SlotMode.Sim : SlotMode.Play;
            }

            int need = MustPlay - Played;
            foreach (var slot in _set)
            {
                if (need <= 0) break;
                if (slot.Mode != SlotMode.Sim) continue;
                slot.Mode = SlotMode.Play;
                need--;
            }
        }
        private int MustPlay => CareerSets.MustPlay(_set.Select(s => s.SongKey), Booking.ReleaseShowFor.HasValue);

        /// <summary>One short line on whole-gig simulation: that it's open, or the first thing still missing. Null for an empty set.</summary>
        private (string text, Color color)? FullSimulationLine()
        {
            if (_set.Count == 0) return null;
            if (Booking.ReleaseShowFor.HasValue) return ("A release show: at least " + System.Math.Min(Career.ReleaseShowPlayed, _set.Count) + " songs are played for real", CareerTheme.Pink);
            var c = FullSimulation.Check(CareerApp.World.Tuning, CareerApp.State, _set.Select(s => s.SongKey));
            if (c.Available) return ("You can simulate this whole gig", CareerTheme.Green);
            if (!c.GigsOk) return ("Whole gigs can be simulated after " + c.GigsNeeded + " gigs (" + c.Gigs + " so far)", CareerTheme.Muted);
            if (!c.SetOk)
            {
                var not = _set.Select(s => Entry(s.SongKey)).Where(e => e != null && !CanSimulate(e)).Select(e => e.Song.Title).ToList();
                return ("Whole gig: " + not.FirstOrDefault() + (not.Count > 1 ? " and " + (not.Count - 1) + " more need" : " needs") + " mastering and a live play", CareerTheme.Muted);
            }
            if (!c.SeasonedOk) return ("Whole gig: " + Mathf.RoundToInt((float) (c.Seasoned * 100)) + "% of the set played twice, " + Mathf.RoundToInt((float) (c.SeasonedNeeded * 100)) + "% needed", CareerTheme.Muted);
            return ("Simulated " + c.InARow + " gigs in a row: play at least one song tonight", CareerTheme.Amber);
        }

        private CareerList Active => _onSongs ? _songList : _setList;

        private static RepertoireEntry Entry(string key) => key != null && CareerApp.State.Repertoire.TryGetValue(key, out var entry) ? entry : null;
        private static bool CanSimulate(RepertoireEntry entry) => RepertoireRules.IsEligible(entry, CareerApp.World.Tuning);

        // ---- Drawing ----

        protected override void Build(RectTransform body)
        {
            _media = new CareerMedia();
            BuildTimes(body);
            _setList = new CareerList(Ui.Rect(body, "Set").Column(0f, CareerTheme.ListWidth, TopHeight, BottomHeight));
            _songList = new CareerList(Ui.Rect(body, "Songs").Column(CareerTheme.DetailX, CareerTheme.DetailWidth, TopHeight, BottomHeight));
            _bottom = Ui.Rect(body, "Bottom");
            _bottom.anchorMin = Vector2.zero;
            _bottom.anchorMax = new Vector2(1f, 0f);
            _bottom.pivot = new Vector2(0f, 0f);
            _bottom.offsetMin = Vector2.zero;
            _bottom.offsetMax = new Vector2(0f, BottomHeight);

            _setList.SetItems(SetItems(), _setKey);
            var songs = SongItems();
            _songList.SetItems(songs, _songKey ?? songs.FirstOrDefault(i => i.Data != null)?.Key);
            if (_setList.Selected == null) _onSongs = true;
            _setList.SetFocused(!_onSongs);
            _songList.SetFocused(_onSongs);

            _setList.SelectionChanged += () => Clicked(false);
            _songList.SelectionChanged += () => Clicked(true);
            _songList.Confirmed += Confirm;
            ShowSong();
        }

        public override void Detach()
        {
            _media?.Dispose();
            _media = null;
            base.Detach();
        }

        private void BuildTimes(RectTransform body)
        {
            double seconds = SetSeconds, slot = SlotSeconds;
            double played = CareerSets.Seconds(_set.Where(s => s.Mode == SlotMode.Play));
            float width = CareerTheme.Width - 2f * CareerTheme.Margin;
            string text = TourMode ? "A night " + CareerApp.Length(seconds) + " of up to " + CareerApp.Length(slot)
                : "Set " + CareerApp.Length(seconds) + " of " + CareerApp.Length(slot) + " · you play " + CareerApp.Length(played);
            Ui.Text(body, "Times", text, CareerTheme.Heading, CareerTheme.Title).rectTransform.Place(24f, 0f, width * 0.5f, 42f);
            bool brief = _set.Count > 0 && CareerText.IsShort(seconds, CareerApp.Career.ExpectedMinutes(CareerApp.State, Booking) * 60.0);
            string problem = Problem() ?? (brief ? "A bit short for " + Math.Round(slot / 60.0) + " minutes: you can still play it, but they'll notice." : null);
            // V4 set order: otherwise at most one short line about the order, in words.
            string hint = problem == null ? Words.SetOrderHint(CareerApp.World, CareerApp.State, Booking, _set.Select(s => s.SongKey).ToList()) : null;
            var freedom = problem == null && hint == null ? FullSimulationLine() : null;
            if (problem != null || hint != null || freedom != null)
                Ui.Text(body, "Problem", problem ?? hint ?? freedom.Value.text, CareerTheme.Body, problem != null ? CareerTheme.Amber : hint != null ? CareerTheme.Muted : freedom.Value.color, TextAlignmentOptions.TopRight).rectTransform.Place(width * 0.5f, 4f, width * 0.5f - 24f, 38f);
            Ui.Box(body, "Bar", CareerTheme.PanelEdge, 5f).rectTransform.Place(0f, 50f, width, 16f);
            // A piece for each song, as long as the song, so the set's shape shows: played ones in cyan, simulated in amber.
            float at = 0f, most = width * Mathf.Clamp01((float) (seconds / Math.Max(1.0, Math.Max(slot, seconds))));
            var pieces = TourMode ? TourSets.Places(_set, _turns).Select(p => p[0]).ToList() : _set;
            double total = pieces.Sum(sl => Length(sl.SongKey));
            foreach (var slotPlan in pieces)
            {
                float w = total <= 0 ? 0f : (float) (Length(slotPlan.SongKey) / total) * most;
                if (w < 2f) continue;
                var color = slotPlan.Mode == SlotMode.Play ? CareerTheme.Cyan : CareerTheme.Amber;
                Ui.Box(body, "Piece", color, 4f).rectTransform.Place(at, 50f, Mathf.Max(4f, w - 3f), 16f);
                at += w;
            }
        }

        private List<ListItem> SetItems()
        {
            var items = new List<ListItem> { ListItem.Heading((TourMode ? "The tour set" : "The set") + (_set.Count > 0 ? " · " + _set.Count : "")) };
            var places = TourMode ? TourSets.Places(_set, _turns) : _set.Select(s => new List<SlotPlan> { s }).ToList();
            for (int p = 0; p < places.Count; p++)
            foreach (var slot in places[p])
            {
                var entry = Entry(slot.SongKey);
                string key = entry.Song.Key;
                bool play = slot.Mode == SlotMode.Play;
                bool turns = places[p].Count > 1;
                var actions = new List<(string, System.Action)> { ("Up", () => On(key, MoveUp)), ("Down", () => On(key, MoveDown)), ("Remove", () => On(key, Remove)) };
                if (TourMode) actions.Insert(0, ("Turns", () => On(key, ToggleTurns)));
                items.Add(new ListItem
                {
                    Key = entry.Song.Key, Title = p + 1 + ".  " + entry.Song.Title, Sub = entry.Song.Artist + " · " + CareerApp.Length(entry.Song.LengthSeconds),
                    Right = play ? "Play" : "Simulate", RightColor = play ? CareerTheme.Cyan : CareerTheme.Amber,
                    Tag = turns ? "Takes turns, one of " + places[p].Count : TourMode && _turns.Contains(key) ? "Takes turns" : entry.Debuted ? Rested(entry) : "Live debut",
                    TagColor = turns || TourMode && _turns.Contains(key) ? CareerTheme.Cyan : entry.Debuted ? CareerTheme.Amber : CareerTheme.LiveColor, Data = entry,
                    RightClicked = () => On(key, ToggleMode),
                    Actions = actions,
                    Art = () => CareerSongArt.Of(key),
                });
            }

            return items;
        }

        private List<ListItem> SongItems()
        {
            var tuning = CareerApp.World.Tuning;
            var state = CareerApp.State;
            double left = SlotSeconds - SetSeconds;
            var order = _arrangement.Order;
            bool plain = order.Key == RepertoireScreen.AsItIs;
            var songs = _arrangement.Apply(state.Repertoire.Values.Where(e => _set.All(s => s.SongKey != e.Song.Key)));
            if (plain) songs = songs.OrderByDescending(e => RepertoireRules.IsMastered(e, tuning)).ThenByDescending(e => CareerApp.Career.Popularity(state, e.Song.Key))
                .ThenByDescending(e => e.MasteryPoints).ThenBy(e => e.Song.Title).ToList();
            string name = _arrangement.Filter.Key == "all" ? "The band's songs" : _arrangement.Filter.Name;
            var items = new List<ListItem> { ListItem.Heading(name + (songs.Count > 0 ? " · " + songs.Count : ""), order.Column) };
            // Nothing to sort once every song is in the set, unless a filter is what's hiding them.
            if (songs.Count > 1 || !_arrangement.IsPlain) items.Add(_arrangement.Row(ArrangeKey));
            var gigs = LastGigs();
            items.AddRange(songs.Select(e =>
            {
                var (tag, color) = Context(e, gigs);
                return new ListItem
                {
                    Key = e.Song.Key, Title = e.Song.Title, Sub = e.Song.Artist + " · " + CareerApp.Length(e.Song.LengthSeconds), Data = e,
                    // Mastered is a gold star; a song still being learned shows how far it has come.
                    Right = !plain ? order.Shows(e) : RepertoireRules.IsMastered(e, tuning) ? null : "Learning",
                    Meter = plain && !RepertoireRules.IsMastered(e, tuning) ? Mathf.Clamp01(e.MasteryPoints / (float) tuning.Mastery.MasteredAt) : (float?) null, MeterColor = CareerTheme.Cyan,
                    Badges = plain && RepertoireRules.IsMastered(e, tuning) ? new List<Glyph> { Glyph.Star } : null,
                    Tag = tag, TagColor = color,
                    TitleColor = e.Song.LengthSeconds > left ? CareerTheme.Muted : (Color?) null,
                    Art = () => CareerSongArt.Of(e.Song.Key),
                };
            }));
            items.Add(new ListItem { Key = LibraryKey, Title = "+ A new song from your library", TitleColor = CareerTheme.Green });
            return items;
        }

        /// <summary>The band's last few gigs, latest first.</summary>
        private static List<GigRecord> LastGigs() => Enumerable.Reverse(CareerApp.State.Gigs).Take(Lately).ToList();

        /// <summary>"Not in 5 shows", for a song that has been left out of the last few, or null.</summary>
        private static string Rested(RepertoireEntry e)
        {
            var gigs = CareerApp.State.Gigs;
            int since = 0;
            while (since < gigs.Count && !CareerRecords.WasPlayed(gigs[gigs.Count - 1 - since], e.Song.Key)) since++;
            // Never in a gig at all is another matter: that one says so itself.
            return since >= RestedAfter && since < gigs.Count ? "Not in " + since + " shows" : null;
        }

        /// <summary>The one thing worth knowing about a song when it might go in the set. Never how well it would go.</summary>
        private static (string text, Color color) Context(RepertoireEntry e, List<GigRecord> gigs)
        {
            if (!e.Debuted) return ("Not played live", CareerTheme.LiveColor);
            if (Rested(e) is string rested) return (rested, CareerTheme.Amber);
            var standing = CareerApp.Career.Standing(CareerApp.State, e.Song.Key);
            if (standing == SongStanding.BelovedClassic) return ("Classic", CareerTheme.Gold);
            if (standing == SongStanding.FanFavourite || standing == SongStanding.EmergingFavourite) return ("Fan favourite", CareerTheme.FansColor);
            if (gigs.Count == Lately && gigs.All(g => CareerRecords.WasPlayed(g, e.Song.Key))) return ("Played a lot lately", CareerTheme.Muted);
            return (null, CareerTheme.Muted);
        }

        /// <summary>"Played live 7 times, the last on 6 July, Year 3. It was in the set here last time."</summary>
        private string PlayedBefore(RepertoireEntry e)
        {
            var gigs = CareerApp.State.Gigs;
            var played = gigs.Where(g => CareerRecords.WasPlayed(g, e.Song.Key)).ToList();
            if (played.Count == 0) return null;
            string text = "Played live " + CareerText.Times(played.Count).ToLowerInvariant() + ", " + (played.Count == 1 ? "on " : "the last on ") + CareerText.DateAndYear(played[played.Count - 1].Date) + ".";
            var here = Booking.VenueId == null ? null : gigs.LastOrDefault(g => g.VenueId == Booking.VenueId);
            if (here == null) return text;
            return text + (played.Contains(here) ? " It was in the set here last time." : played.Any(g => g.VenueId == here.VenueId) ? " It's been played here before." : " Never played here.");
        }

        private void ShowSong()
        {
            _setKey = _setList.Selected?.Key ?? _setKey;
            _songKey = _songList.Selected?.Key ?? _songKey;
            Ui.Clear(_bottom);
            var entry = Active.Selected?.Data as RepertoireEntry;
            if (TourMode && entry == null)
                Ui.Text(_bottom, "Tour", "Every night of the tour starts from this set, and you can still change any night. Songs next to each other that take turns share one place: each night plays the next of them. A shorter night loses songs from the end, but keeps the last.",
                    CareerTheme.Small, CareerTheme.Text).rectTransform.Place(24f, 14f, CareerTheme.Width - 2f * CareerTheme.Margin - 48f, 70f);
            if (CareerWho.Hint(Booking) is string hint)
                Ui.Text(_bottom, "Guest", hint, CareerTheme.Small, CareerTheme.Pink, TMPro.TextAlignmentOptions.TopRight)
                    .rectTransform.Place(CareerTheme.Width - 2f * CareerTheme.Margin - 924f, 54f, 900f, 34f);
            if (entry == null) return;
            Ui.Text(_bottom, "Song", entry.Song.Title + ": " + Words.SongDescription(CareerApp.World, CareerApp.State, entry.Song.Key), CareerTheme.Quote, CareerTheme.Title)
                .rectTransform.Place(24f, 14f, CareerTheme.Width - 2f * CareerTheme.Margin - 48f, 40f);
            if (PlayedBefore(entry) is string before)
                Ui.Text(_bottom, "Before", before, CareerTheme.Small, CareerTheme.Text).rectTransform.Place(24f, 54f, CareerTheme.Width - 2f * CareerTheme.Margin - (CareerWho.Hint(Booking) == null ? 48f : 960f), 34f);
        }

        // ---- Rules of a set ----

        /// <summary>Why the set can't be played yet, or null.</summary>
        private string Problem()
        {
            if (_set.Count == 0) return "Nothing in the set yet";
            int needed = MustPlay;
            if (Played >= needed) return null;
            return needed == 1 ? "One song has to be played for real" : needed == 2 ? "Two songs have to be played for real" : needed + " songs have to be played for real";
        }

        // ---- Buttons ----

        public override IEnumerable<CareerButton> Buttons()
        {
            var song = Active?.Selected?.Data as RepertoireEntry;
            if (_onSongs)
            {
                // A song that no longer fits can't be added, so with a playable set tonight green plays it instead of refusing.
                if (IsTonight && Problem() == null && song != null && CareerSets.Seconds(_set) + song.Song.LengthSeconds > SlotSeconds)
                    yield return new CareerButton(MenuAction.Green, "PlaySet", Play);
                else if (Active?.Selected != null) yield return new CareerButton(MenuAction.Green, Active.Selected.Key == ArrangeKey ? "SortOrFilter" : Active.Selected.Key == LibraryKey ? "AddSong" : "AddToSet", Confirm);
                if (!TourMode && TourNight(Booking) is List<SlotPlan> night) yield return new CareerButton(MenuAction.Yellow, "UseTourSet", () => Use(night, true));
                else if (CareerApp.State.Gigs.Count > 0) yield return new CareerButton(MenuAction.Yellow, "LastSet", () => Use(CareerSets.FromLastGig(SlotSeconds)));
                if (!TourMode && Booking.TourId is int tourId && CareerApp.State.Tours.FirstOrDefault(t => t.Id == tourId) is Tour tour)
                    yield return new CareerButton(MenuAction.Blue, "EditTourSet", () => Host.Go(new SetlistScreen(tour)));
                else if (CareerSets.Earlier().Skip(1).Any()) yield return new CareerButton(MenuAction.Blue, "EarlierSet", () => Host.Go(new EarlierSetScreen(SlotSeconds, Use)));
                if (song != null) yield return new CareerButton(MenuAction.Orange, _media?.Playing != null ? "StopPreview" : "Preview", () => _media.Toggle(CareerApp.Song(song.Song.Key)));
            }
            else
            {
                if (IsTonight && Problem() == null) yield return new CareerButton(MenuAction.Green, "PlaySet", Play);
                if (TourMode && _setKey != null) yield return new CareerButton(MenuAction.Green, _turns.Contains(_setKey) ? "FixedPlace" : "TakesTurns", ToggleTurns);
                yield return new CareerButton(MenuAction.Yellow, "RemoveFromSet", Remove);
                if (song != null && CanSimulate(song)) yield return new CareerButton(MenuAction.Blue, "PlayOrSimulate", ToggleMode);
                if (_set.Count > 1) yield return new CareerButton(MenuAction.Orange, "MoveUp", MoveUp);
            }

            if (_set.Count > 0)
                yield return new CareerButton(MenuAction.Start, "SetSound", () => Host.Go(new SoundScreen(Title, "Live · Setlist", "This set", _set.Select(s => s.SongKey))));
            yield return new CareerButton(MenuAction.Left, "Column", () => Focus(false));
            yield return new CareerButton(MenuAction.Right, "Column", () => Focus(true));
        }

        public override void Move(int step, bool repeat) => Active.Move(step, repeat);

        public override void Tick()
        {
            _setList?.Tick();
            _songList?.Tick();
        }

        private void Clicked(bool songs)
        {
            _media.Stop();
            if (songs != _onSongs) Focus(songs);
            else ShowSong();
        }

        private void Focus(bool songs)
        {
            if (!songs && _set.Count == 0) return;
            _onSongs = songs;
            _media.Stop();
            _setList.SetFocused(!songs);
            _songList.SetFocused(songs);
            ShowSong();
        }

        private void Confirm()
        {
            if (_songList.Selected?.Key != ArrangeKey)
            {
                Add();
                return;
            }

            // The list opens on its first song again, whatever is in it then.
            _songKey = null;
            _arrangement.Choose(Host, "Live · Setlist", CareerApp.State.Repertoire.Values.Where(e => _set.All(s => s.SongKey != e.Song.Key)).ToList(), "Songs");
        }

        private void Add()
        {
            if (_songList.Selected?.Key == LibraryKey)
            {
                Host.Go(SongFinderScreen.AddSong(song =>
                {
                    CareerApp.Save.Run("adopt", s => CareerApp.Career.Adopt(s, song));
                    Append(song.Key);
                }, true));
                return;
            }

            // The next song in the list takes its place, so a whole set goes in with one button.
            string next = _songList.Items.SkipWhile(i => i.Key != _songKey).Skip(1).FirstOrDefault()?.Key;
            if (Append(_songKey) && next != null) _songKey = next;
        }

        private bool Append(string key)
        {
            var entry = Entry(key);
            if (entry == null) return false;
            double seconds = SetSeconds + entry.Song.LengthSeconds;
            if (seconds > SlotSeconds)
            {
                ToastManager.ToastInformation("That would make " + CareerApp.Length(seconds) + ", and the set is " + Math.Round(SlotSeconds / 60.0) + " minutes.");
                return false;
            }

            if (CareerApp.Song(key) == null)
            {
                ToastManager.ToastWarning("That song isn't in the library any more.");
                return false;
            }

            _set.Add(new SlotPlan { SongKey = key, Mode = SlotMode.Play });
            _setKey = key;
            Normalize();
            Redraw();
            return true;
        }

        private void Use(List<SlotPlan> set) => Use(set, false);

        /// <summary>Puts a whole set in. keepModes: songs it plays for real stay that way (a set the player made, like the tour's).</summary>
        private void Use(List<SlotPlan> set, bool keepModes)
        {
            if (set == null || set.Count == 0) return;
            _set.Clear();
            _set.AddRange(set);
            _setKey = _set[0].SongKey;
            _manualPlay.Clear();
            _turns?.Clear();
            // Songs the set plays for real that could be simulated were chosen that way.
            if (keepModes)
                foreach (var slot in _set)
                    if (slot.Mode == SlotMode.Play && CareerApp.State.Repertoire.TryGetValue(slot.SongKey, out var e) && CanSimulate(e)) _manualPlay.Add(slot.SongKey);
            Normalize();
            _onSongs = false;
            Redraw();
        }

        private void Remove()
        {
            int at = _set.FindIndex(s => s.SongKey == _setKey);
            if (at < 0) return;
            _songKey = _setKey;
            string gone = _set[at].SongKey;
            _set.RemoveAt(at);
            _turns?.Remove(gone);
            _setKey = _set.Count == 0 ? null : _set[Mathf.Min(at, _set.Count - 1)].SongKey;
            // A song picked from the library today and taken straight back out was a change of mind: let it go again.
            if (BandCareer.Sim.Career.Untouched(CareerApp.State, gone) && CareerApp.State.Repertoire[gone].AdoptedOn == CareerApp.State.Today)
            {
                CareerApp.Save.Run("drop", st => CareerApp.Career.Drop(st, gone));
                if (_songKey == gone) _songKey = null;
            }
            Normalize();
            Redraw();
        }

        private void ToggleMode()
        {
            var slot = _set.FirstOrDefault(s => s.SongKey == _setKey);
            if (slot == null) return;
            if (slot.Mode == SlotMode.Play && Played - 1 < MustPlay)
            {
                int needed = MustPlay;
                ToastManager.ToastInformation(needed == 1 ? "At least one song has to be played for real." : "At least " + needed + " songs have to be played for real.");
                return;
            }

            slot.Mode = slot.Mode == SlotMode.Play ? SlotMode.Sim : SlotMode.Play;
            if (slot.Mode == SlotMode.Play) _manualPlay.Add(slot.SongKey);
            else _manualPlay.Remove(slot.SongKey);
            Normalize();
            Redraw();
        }

        /// <summary>Tour set: the song takes turns with its neighbours that do, or goes back to a place of its own.</summary>
        private void ToggleTurns()
        {
            if (!TourMode || _setKey == null) return;
            if (!_turns.Remove(_setKey)) _turns.Add(_setKey);
            Redraw();
        }

        /// <summary>A mouse button on a row: act on that row's song, whichever is selected.</summary>
        private void On(string key, System.Action act)
        {
            _setKey = key;
            act();
        }

        private void MoveDown()
        {
            int at = _set.FindIndex(s => s.SongKey == _setKey);
            if (at < 0) return;
            var slot = _set[at];
            _set.RemoveAt(at);
            _set.Insert(at == _set.Count ? 0 : at + 1, slot);
            Redraw();
        }

        private void MoveUp()
        {
            int at = _set.FindIndex(s => s.SongKey == _setKey);
            if (at < 0) return;
            var slot = _set[at];
            _set.RemoveAt(at);
            _set.Insert(at == 0 ? _set.Count : at - 1, slot);
            Redraw();
        }

        private void Play()
        {
            if (!IsTonight || Problem() != null || CareerSets.Seconds(_set) > SlotSeconds) return;
            _media.Stop();
            CareerGig.Start(new GigPlan
            {
                BookingId = _bookingId, Slots = _set.Select(s => new SlotPlan { SongKey = s.SongKey, Mode = s.Mode }).ToList(),
            });
        }
    }
}
