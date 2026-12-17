using System;
using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;
using UnityEngine;
using YARG.Core.Input;
using YARG.Menu.Persistent;

namespace BandCareer.Game.UI
{
    /// <summary>
    /// The whole library as a list that works from a guitar: strum through it, jump by letter with Left and Right, hear a
    /// song, or type a search. YARG's own search dialog can only be browsed with a mouse or keyboard.
    /// </summary>
    public sealed class SongPickerScreen : CareerScreen
    {
        private static bool _byTitle;

        private readonly string _title;
        private readonly HashSet<string> _taken;
        private readonly string _takenLabel;
        private readonly Action<LibrarySong> _picked;
        private string _search = "";
        private static string _selected; // opens where the last pick was
        private CareerList _list;
        private RectTransform _detail;
        private CareerMedia _media;

        public override string Title => _title;
        public override string Eyebrow => _search.Length == 0 ? "Your library" : "Your library · \"" + _search + "\"";

        /// <param name="taken">Keys of songs that are already in; they're shown but can't be picked.</param>
        /// <param name="picked">Called with the song, after the picker has closed.</param>
        public SongPickerScreen(string title, IEnumerable<string> taken, string takenLabel, Action<LibrarySong> picked)
        {
            _title = title;
            _taken = new HashSet<string>(taken);
            _takenLabel = takenLabel;
            _picked = picked;
        }

        protected override void Build(RectTransform body)
        {
            _media = new CareerMedia();
            _list = new CareerList(Ui.Rect(body, "List").Column(0f, CareerTheme.ListWidth));
            _detail = Ui.DetailPanel(body);

            string wanted = SongKey.Normalize(_search);
            var songs = Offered()
                .Where(s => wanted.Length == 0 || SongKey.Normalize(s.Title).Contains(wanted) || SongKey.Normalize(s.Artist).Contains(wanted));
            songs = _byTitle
                ? songs.OrderBy(s => SortName(s.Title), StringComparer.OrdinalIgnoreCase).ThenBy(s => SortName(s.Artist), StringComparer.OrdinalIgnoreCase)
                : songs.OrderBy(s => SortName(s.Artist), StringComparer.OrdinalIgnoreCase).ThenBy(s => SortName(s.Title), StringComparer.OrdinalIgnoreCase);

            var items = new List<ListItem>();
            string letter = null;
            foreach (var song in songs)
            {
                string next = Letter(song);
                if (next != letter) items.Add(ListItem.Heading(next));
                letter = next;
                bool taken = _taken.Contains(song.Key);
                items.Add(new ListItem
                {
                    Key = song.Key, Title = song.Title, Sub = song.Artist, Data = song, Right = CareerApp.Length(song.LengthSeconds),
                    Tag = taken ? _takenLabel : null, TitleColor = taken ? CareerTheme.Muted : (Color?) null,
                });
            }

            _list.SetItems(items, _selected);
            _list.SelectionChanged += ShowDetail;
            _list.Confirmed += Pick;
            ShowDetail();
        }

        /// <summary>
        /// The library as the career offers it: only songs it knows the sound of (rated), and each of them once. Of two charts
        /// of a song the newer one is offered, unless the band already plays the other. A library with nothing rated is offered whole.
        /// </summary>
        private List<LibrarySong> Offered()
        {
            var library = CareerApp.World.Songs.Library;
            var rated = library.Where(s => !CareerApp.World.Songs.Profile(s).Untagged || _taken.Contains(s.Key)).ToList();
            return (rated.Count > 0 ? rated : library.ToList()).GroupBy(s => s.ArtistTitleKey)
                .Select(g => g.Count() == 1 ? g.First() : g.OrderByDescending(s => _taken.Contains(s.Key)).ThenByDescending(Newest).First()).ToList();
        }

        private static DateTime Newest(LibrarySong song) => CareerApp.Song(song.Key)?.GetLastWriteTime() ?? DateTime.MinValue;

        public override void Detach()
        {
            _media?.Dispose();
            _media = null;
            base.Detach();
        }

        /// <summary>"The Beatles" is filed under B.</summary>
        public static string SortName(string name)
        {
            name = (name ?? "").Trim();
            return name.StartsWith("The ", StringComparison.OrdinalIgnoreCase) && name.Length > 4 ? name.Substring(4) : name;
        }

        private static string Letter(LibrarySong song)
        {
            string name = SortName(_byTitle ? song.Title : song.Artist);
            return name.Length > 0 && char.IsLetter(name[0]) ? char.ToUpperInvariant(name[0]).ToString() : "#";
        }

        private LibrarySong Selected => _list?.Selected?.Data as LibrarySong;

        public override IEnumerable<CareerButton> Buttons()
        {
            if (Selected != null && !_taken.Contains(Selected.Key)) yield return new CareerButton(MenuAction.Green, "PickSong", Pick);
            yield return new CareerButton(MenuAction.Yellow, _search.Length == 0 ? "Search" : "ClearSearch", Search);
            yield return new CareerButton(MenuAction.Blue, _byTitle ? "ByArtist" : "ByTitle", Sort);
            if (Selected != null)
                yield return new CareerButton(MenuAction.Orange, _media?.Playing != null ? "StopPreview" : "Preview", () => _media.Toggle(CareerApp.Song(Selected.Key)));
            yield return new CareerButton(MenuAction.Left, "Letter", () => _list.JumpSection(-1));
            yield return new CareerButton(MenuAction.Right, "Letter", () => _list.JumpSection(1));
        }

        public override void Move(int step, bool repeat) => _list.Move(step, repeat);
        public override void Tick() => _list?.Tick();

        private void Pick()
        {
            var song = Selected;
            if (song == null || _taken.Contains(song.Key)) return;
            Host.Back();
            _picked(song);
        }

        private void Sort()
        {
            _byTitle = !_byTitle;
            Redraw();
        }

        private void Search()
        {
            if (_search.Length > 0)
            {
                _search = "";
                Redraw();
                return;
            }

            _media.Stop();
            DialogManager.Instance.ShowRenameDialog("Song or artist", text =>
            {
                _search = text.Trim();
                _selected = null;
                Redraw();
            });
        }

        private void ShowDetail()
        {
            _selected = _list.Selected?.Key;
            _media.Stop();
            Ui.Clear(_detail);
            var stack = new CareerStack(_detail, CareerTheme.PanelPadding, 36f, CareerTheme.DetailTextWidth);
            var song = Selected;
            if (song == null)
            {
                stack.Title(_search.Length == 0 ? "No songs" : "Nothing found");
                stack.Body(_search.Length == 0 ? "The song library is empty." : "No song or artist in the library matches \"" + _search + "\".");
                return;
            }

            SongCard.Draw(_detail, stack, _media, song, _taken.Contains(song.Key) ? _takenLabel : null, CareerTheme.Green);
            var entry = CareerApp.Song(song.Key);
            if (entry != null)
            {
                stack.Fact("Album", entry.Album.Original);
                stack.Fact("Year", entry.ParsedYear);
            }
        }
    }
}
