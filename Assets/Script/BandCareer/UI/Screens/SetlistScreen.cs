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
        private const float TopHeight = 84f, BottomHeight = 64f;
        private const string LibraryKey = "+library";

        private readonly int _bookingId;
        private readonly List<SlotPlan> _set;
        private bool _onSongs;
        private string _setKey, _songKey;
        private CareerList _setList, _songList;
        private RectTransform _bottom;
        private CareerMedia _media;

        public override string Title => CareerText.WhereName(Booking);
        public override string Eyebrow => "Live · Setlist · " + CareerApp.LongDate(Booking.Date);

        public SetlistScreen(Booking booking)
        {
            _bookingId = booking.Id;
            _set = CareerSets.For(booking);
            _onSongs = _set.Count == 0;
        }

        private Booking Booking => CareerApp.State.Bookings.First(b => b.Id == _bookingId);
        private bool IsTonight => Booking.Date == CareerApp.State.Today;
        private double SlotSeconds => CareerText.SetMinutes(Booking) * 60.0;
        private int Played => _set.Count(s => s.Mode == SlotMode.Play);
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
            _songList.SetItems(SongItems(), _songKey);
            if (_setList.Selected == null) _onSongs = true;
            _setList.SetFocused(!_onSongs);
            _songList.SetFocused(_onSongs);

            _setList.SelectionChanged += () => Clicked(false);
            _songList.SelectionChanged += () => Clicked(true);
            _songList.Confirmed += Add;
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
            double seconds = CareerSets.Seconds(_set), slot = SlotSeconds;
            double played = CareerSets.Seconds(_set.Where(s => s.Mode == SlotMode.Play));
            float width = CareerTheme.Width - 2f * CareerTheme.Margin;
            string text = "Set " + CareerApp.Length(seconds) + " of " + CareerApp.Length(slot) + " · you play " + CareerApp.Length(played);
            Ui.Text(body, "Times", text, CareerTheme.Heading, CareerTheme.Title).rectTransform.Place(24f, 0f, width * 0.5f, 42f);
            string problem = Problem();
            if (problem != null)
                Ui.Text(body, "Problem", problem, CareerTheme.Body, CareerTheme.Amber, TextAlignmentOptions.TopRight).rectTransform.Place(width * 0.5f, 4f, width * 0.5f - 24f, 38f);
            Ui.Box(body, "Bar", CareerTheme.PanelEdge, 5f).rectTransform.Place(0f, 52f, width, 12f);
            float fill = Mathf.Clamp01((float) (seconds / slot)) * width;
            if (fill > 0f) Ui.Box(body, "BarFill", CareerTheme.Pink, 5f).rectTransform.Place(0f, 52f, Mathf.Max(12f, fill), 12f);
        }

        private List<ListItem> SetItems()
        {
            var items = new List<ListItem> { ListItem.Heading("The set" + (_set.Count > 0 ? " · " + _set.Count : "")) };
            for (int i = 0; i < _set.Count; i++)
            {
                var entry = Entry(_set[i].SongKey);
                bool play = _set[i].Mode == SlotMode.Play;
                items.Add(new ListItem
                {
                    Key = entry.Song.Key, Title = i + 1 + ".  " + entry.Song.Title, Sub = entry.Song.Artist + " · " + CareerApp.Length(entry.Song.LengthSeconds),
                    Right = play ? "Play" : "Simulate", RightColor = play ? CareerTheme.Cyan : CareerTheme.Amber,
                    Tag = entry.Debuted ? null : "Live debut", TagColor = CareerTheme.Pink, Data = entry,
                });
            }

            return items;
        }

        private List<ListItem> SongItems()
        {
            var tuning = CareerApp.World.Tuning;
            var state = CareerApp.State;
            double left = SlotSeconds - CareerSets.Seconds(_set);
            var songs = state.Repertoire.Values.Where(e => _set.All(s => s.SongKey != e.Song.Key))
                .OrderByDescending(e => RepertoireRules.IsMastered(e, tuning)).ThenByDescending(e => CareerApp.Career.Popularity(state, e.Song.Key))
                .ThenByDescending(e => e.MasteryPoints).ThenBy(e => e.Song.Title).ToList();
            var items = new List<ListItem> { ListItem.Heading("The band's songs" + (songs.Count > 0 ? " · " + songs.Count : "")) };
            items.AddRange(songs.Select(e => new ListItem
            {
                Key = e.Song.Key, Title = e.Song.Title, Sub = e.Song.Artist + " · " + CareerApp.Length(e.Song.LengthSeconds), Data = e,
                Right = RepertoireRules.IsMastered(e, tuning) ? "Mastered" : e.MasteryPoints + " / " + tuning.Mastery.MasteredAt,
                Tag = e.Debuted ? null : "Not played live", TagColor = CareerTheme.Amber,
                TitleColor = e.Song.LengthSeconds > left ? CareerTheme.Muted : (Color?) null,
            }));
            items.Add(new ListItem { Key = LibraryKey, Title = "+ A new song from your library", TitleColor = CareerTheme.Green });
            return items;
        }

        private void ShowSong()
        {
            _setKey = _setList.Selected?.Key ?? _setKey;
            _songKey = _songList.Selected?.Key ?? _songKey;
            Ui.Clear(_bottom);
            var entry = Active.Selected?.Data as RepertoireEntry;
            if (entry == null) return;
            Ui.Text(_bottom, "Song", entry.Song.Title + ": " + Words.SongDescription(CareerApp.World, CareerApp.State, entry.Song.Key), CareerTheme.Quote, CareerTheme.Title)
                .rectTransform.Place(24f, 18f, CareerTheme.Width - 2f * CareerTheme.Margin - 48f, 40f);
        }

        // ---- Rules of a set ----

        /// <summary>Why the set can't be played yet, or null.</summary>
        private string Problem()
        {
            if (_set.Count == 0) return "Nothing in the set yet";
            int needed = CareerSets.MustPlay(_set.Count);
            if (Played >= needed) return null;
            return needed == 1 ? "One song has to be played for real" : needed == 2 ? "Two songs have to be played for real" : needed + " songs have to be played for real";
        }

        // ---- Buttons ----

        public override IEnumerable<CareerButton> Buttons()
        {
            var song = Active?.Selected?.Data as RepertoireEntry;
            if (_onSongs)
            {
                if (Active?.Selected != null) yield return new CareerButton(MenuAction.Green, "AddToSet", Add);
                if (CareerApp.State.Gigs.Count > 0) yield return new CareerButton(MenuAction.Yellow, "LastSet", UseLastSet);
                if (song != null) yield return new CareerButton(MenuAction.Orange, _media?.Playing != null ? "StopPreview" : "Preview", () => _media.Toggle(CareerApp.Song(song.Song.Key)));
            }
            else
            {
                if (IsTonight && Problem() == null) yield return new CareerButton(MenuAction.Green, "PlaySet", Play);
                yield return new CareerButton(MenuAction.Yellow, "RemoveFromSet", Remove);
                if (song != null && CanSimulate(song)) yield return new CareerButton(MenuAction.Blue, "PlayOrSimulate", ToggleMode);
                if (_set.Count > 1) yield return new CareerButton(MenuAction.Orange, "MoveUp", MoveUp);
            }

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

        private void Add()
        {
            if (_songList.Selected?.Key == LibraryKey)
            {
                Host.Go(new SongPickerScreen("Add a song", CareerApp.State.Repertoire.Keys, "In the repertoire", song =>
                {
                    CareerApp.Save.Run("adopt", s => CareerApp.Career.Adopt(s, song));
                    Append(song.Key);
                }));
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
            double seconds = CareerSets.Seconds(_set) + entry.Song.LengthSeconds;
            if (seconds > SlotSeconds)
            {
                ToastManager.ToastInformation("That would make " + CareerApp.Length(seconds) + ", and the set is " + CareerText.SetMinutes(Booking) + " minutes.");
                return false;
            }

            if (CareerApp.Song(key) == null)
            {
                ToastManager.ToastWarning("That song isn't in the library any more.");
                return false;
            }

            _set.Add(new SlotPlan { SongKey = key, Mode = SlotMode.Play });
            _setKey = key;
            Redraw();
            return true;
        }

        private void UseLastSet()
        {
            var last = CareerSets.FromLastGig(SlotSeconds);
            if (last == null || last.Count == 0) return;
            _set.Clear();
            _set.AddRange(last);
            _setKey = _set[0].SongKey;
            _onSongs = false;
            Redraw();
        }

        private void Remove()
        {
            int at = _set.FindIndex(s => s.SongKey == _setKey);
            if (at < 0) return;
            _songKey = _setKey;
            _set.RemoveAt(at);
            _setKey = _set.Count == 0 ? null : _set[Mathf.Min(at, _set.Count - 1)].SongKey;
            Redraw();
        }

        private void ToggleMode()
        {
            var slot = _set.FirstOrDefault(s => s.SongKey == _setKey);
            if (slot == null) return;
            if (slot.Mode == SlotMode.Play && Played - 1 < CareerSets.MustPlay(_set.Count))
            {
                int needed = CareerSets.MustPlay(_set.Count);
                ToastManager.ToastInformation(needed == 1 ? "At least one song has to be played for real." : "At least " + needed + " songs have to be played for real.");
                return;
            }

            slot.Mode = slot.Mode == SlotMode.Play ? SlotMode.Sim : SlotMode.Play;
            Redraw();
        }

        /// <summary>One place earlier; the first song goes round to the end.</summary>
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
