using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BandCareer.Sim;
using TMPro;
using UnityEngine;
using YARG.Core;
using YARG.Core.Input;
using YARG.Helpers;

namespace BandCareer.Game.UI
{
    /// <summary>
    /// The whole library as a list that works from a guitar: strum through it, jump by section with Left and Right, hear a
    /// song, or type in the search box over it. Blue goes through the orders (artist, artists folded into one row each, title, year, length and
    /// what suits the band's crowd); Start narrows it down (what the songs are like, genre, decade, length, leaving out the
    /// band's own).
    /// </summary>
    public sealed class SongPickerScreen : CareerScreen
    {
        private enum Order
        {
            Artist,
            Artists,
            Title,
            Year,
            Length,
            Crowd,
        }

        private static readonly string[] OrderLabels = { "SortArtist", "SortArtists", "SortTitle", "SortYear", "SortLength", "SortCrowd" };

        private const string ArtistPrefix = "artist:";

        private static Order _order;
        private static SongFilter _filter = SongFilter.Everything;
        private static bool _hideRepertoire;
        private static string _selected; // opens where the last pick was

        private readonly string _title;
        private readonly HashSet<string> _taken;
        private readonly string _takenLabel;
        private readonly Action<LibrarySong> _picked;
        private string _search = "";
        private string _artist; // the artist folded open, in the artists order
        private List<LibrarySong> _offered;
        private List<LibrarySong> _shown;
        private Dictionary<string, double> _crowd;
        private const float SearchHeight = 64f, SearchGap = 16f;

        private CareerList _list;
        private TMP_InputField _box;
        private RectTransform _detail;
        private CareerMedia _media;

        public override string Title => _title;

        public override string Eyebrow
        {
            get
            {
                string eyebrow = "Your library";
                if (_artist != null) eyebrow += " · " + _artist;
                if (_filter != SongFilter.Everything) eyebrow += " · " + _filter.Name;
                if (_hideRepertoire && CareerApp.State != null) eyebrow += " · New to the band";
                return eyebrow;
            }
        }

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
            var search = Ui.Rect(body, "Search");
            search.Place(0f, 0f, CareerTheme.ListWidth - 16f, SearchHeight);
            _box = Ui.SearchBox(search, "Search for a song or artist", _search, Typed);
            _list = new CareerList(Ui.Rect(body, "List").Column(0f, CareerTheme.ListWidth, SearchHeight + SearchGap));
            _detail = Ui.DetailPanel(body);
            _offered = Offered();
            _crowd = SongPicks.CrowdWeights(CareerApp.World, CareerApp.State);

            Fill();
            _list.SelectionChanged += ShowDetail;
            _list.Confirmed += Pick;
            ShowDetail();
        }

        private void Fill()
        {
            var songs = _shown = Shown();
            var items = _order == Order.Artists && _artist == null ? ArtistRows(songs) : SongRows(songs);
            _list.SetItems(items, _selected);
        }

        /// <summary>Only the list and the panel are made again, so the box keeps the keyboard.</summary>
        private void Typed(string text)
        {
            _search = text.Trim();
            _selected = null;
            _artist = null;
            Fill();
            ShowDetail();
        }

        /// <summary>The songs after the search and the filters, in no order yet.</summary>
        private List<LibrarySong> Shown()
        {
            string wanted = SongKey.Normalize(_search);
            var state = CareerApp.State;
            return _offered
                .Where(s => wanted.Length == 0 || SongKey.Normalize(s.Title).Contains(wanted) || SongKey.Normalize(s.Artist).Contains(wanted))
                .Where(s => !_hideRepertoire || state == null || !state.Repertoire.ContainsKey(s.Key))
                .Where(_filter.Includes)
                .Where(s => _artist == null || SameArtist(s.Artist, _artist))
                .ToList();
        }

        private static bool SameArtist(string a, string b) => string.Equals(SortName(a), SortName(b), StringComparison.OrdinalIgnoreCase);

        private List<ListItem> ArtistRows(List<LibrarySong> songs)
        {
            var items = new List<ListItem>();
            string letter = null;
            var artists = songs.GroupBy(s => SortName(s.Artist), StringComparer.OrdinalIgnoreCase).OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase);
            foreach (var artist in artists)
            {
                string next = LetterOf(artist.Key);
                if (next != letter) items.Add(ListItem.Heading(next));
                letter = next;
                string name = artist.First().Artist;
                int count = artist.Count();
                bool allTaken = artist.All(s => _taken.Contains(s.Key));
                items.Add(new ListItem
                {
                    Key = ArtistPrefix + name, Title = name, Sub = CareerApp.Count(count, "song"), Data = name,
                    TitleColor = allTaken ? CareerTheme.Muted : (Color?) null,
                });
            }

            return items;
        }

        private List<ListItem> SongRows(List<LibrarySong> songs)
        {
            IEnumerable<LibrarySong> ordered;
            Func<LibrarySong, string> heading;
            var byArtist = songs.OrderBy(s => SortName(s.Artist), StringComparer.OrdinalIgnoreCase).ThenBy(s => SortName(s.Title), StringComparer.OrdinalIgnoreCase);
            switch (_artist != null ? Order.Title : _order)
            {
                case Order.Title:
                    ordered = songs.OrderBy(s => SortName(s.Title), StringComparer.OrdinalIgnoreCase).ThenBy(s => SortName(s.Artist), StringComparer.OrdinalIgnoreCase);
                    heading = s => LetterOf(s.Title);
                    break;
                case Order.Year:
                    ordered = byArtist.OrderBy(s => YearOf(s) ?? int.MaxValue);
                    heading = s => SongPicks.Decade(YearOf(s)) ?? "No year given";
                    break;
                case Order.Length:
                    ordered = byArtist.OrderBy(s => s.LengthSeconds);
                    heading = s => SongPicks.Length(s.LengthSeconds);
                    break;
                case Order.Crowd:
                    var fit = songs.ToDictionary(s => s.Key, s => SongPicks.CrowdFit(CareerApp.World, _crowd, s));
                    ordered = byArtist.OrderByDescending(s => fit[s.Key]);
                    heading = s => Capital(SongPicks.FitWords(fit[s.Key]));
                    break;
                default:
                    ordered = byArtist;
                    heading = s => LetterOf(s.Artist);
                    break;
            }

            var items = new List<ListItem>();
            if (_artist != null) items.Add(ListItem.Heading(_artist, CareerApp.Count(songs.Count, "song")));
            string section = null;
            foreach (var song in ordered)
            {
                if (_artist == null)
                {
                    string next = heading(song);
                    if (next != section) items.Add(ListItem.Heading(next));
                    section = next;
                }

                bool taken = _taken.Contains(song.Key);
                items.Add(new ListItem
                {
                    Key = song.Key, Title = song.Title, Sub = _artist == null ? song.Artist : null, Data = song,
                    Right = _order == Order.Year && _artist == null ? YearOf(song)?.ToString(CultureInfo.InvariantCulture) ?? "" : CareerApp.Length(song.LengthSeconds),
                    Tag = taken ? _takenLabel : null, TitleColor = taken ? CareerTheme.Muted : (Color?) null,
                });
            }

            return items;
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

        /// <summary>The year the song came out, from its chart, or null.</summary>
        public static int? YearOf(LibrarySong song)
        {
            string year = CareerApp.Song(song.Key)?.ParsedYear;
            if (string.IsNullOrEmpty(year) || year.Length < 4) return null;
            return int.TryParse(year.Substring(0, 4), NumberStyles.None, CultureInfo.InvariantCulture, out int y) && y > 0 ? y : (int?) null;
        }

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

        private static string LetterOf(string name)
        {
            name = SortName(name);
            return name.Length > 0 && char.IsLetter(name[0]) ? char.ToUpperInvariant(name[0]).ToString() : "#";
        }

        private static string Capital(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);

        private LibrarySong Selected => _list?.Selected?.Data as LibrarySong;
        private string SelectedArtist => _list?.Selected?.Data as string;

        public override IEnumerable<CareerButton> Buttons()
        {
            if (SelectedArtist != null) yield return new CareerButton(MenuAction.Green, "Open", Pick);
            else if (Selected != null && !_taken.Contains(Selected.Key)) yield return new CareerButton(MenuAction.Green, "PickSong", Pick);
            yield return new CareerButton(MenuAction.Yellow, _search.Length == 0 ? "Search" : "ClearSearch", Search);
            if (_artist == null) yield return new CareerButton(MenuAction.Blue, OrderLabels[(int) _order], Sort);
            if (Selected != null)
                yield return new CareerButton(MenuAction.Orange, _media?.Playing != null ? "StopPreview" : "Preview", () => _media.Toggle(CareerApp.Song(Selected.Key)));
            yield return new CareerButton(MenuAction.Start, _filter == SongFilter.Everything && !_hideRepertoire ? "Filter" : "FilterOn", Filter);
            if (_artist == null)
            {
                string jump = _order == Order.Year || _order == Order.Length || _order == Order.Crowd ? "Section" : "Letter";
                yield return new CareerButton(MenuAction.Left, jump, () => _list.JumpSection(-1));
                yield return new CareerButton(MenuAction.Right, jump, () => _list.JumpSection(1));
            }
        }

        public override void Move(int step, bool repeat) => _list.Move(step, repeat);
        public override void Tick() => _list?.Tick();

        /// <summary>Red folds an open artist back up before it leaves.</summary>
        public override void Back()
        {
            if (_artist == null)
            {
                Host.Back();
                return;
            }

            _selected = ArtistPrefix + _artist;
            _artist = null;
            _media.Stop();
            Redraw();
        }

        private void Pick()
        {
            if (SelectedArtist is string artist)
            {
                _artist = artist;
                _selected = null;
                _media.Stop();
                Redraw();
                return;
            }

            var song = Selected;
            if (song == null || _taken.Contains(song.Key)) return;
            Host.Back();
            _picked(song);
        }

        private void Sort()
        {
            _order = (Order) (((int) _order + 1) % OrderLabels.Length);
            // An artist row and a song row share no key, so going in or out of the folded order keeps the place by artist.
            if (_order == Order.Artists && Selected != null) _selected = ArtistPrefix + Selected.Artist;
            else if (_order == Order.Title && SelectedArtist != null) _selected = null;
            Redraw();
        }

        private void Filter()
        {
            _media.Stop();
            Host.Go(new SongFilterScreen(_offered, _filter.Key, _hideRepertoire, filter =>
            {
                _filter = filter;
                _artist = null;
            }, hide => _hideRepertoire = hide));
        }

        private void Search()
        {
            if (_search.Length > 0)
            {
                _box.text = ""; // which narrows the list again, to nothing
                return;
            }

            _media.Stop();
            _box.ActivateInputField();
        }

        private void ShowDetail()
        {
            _selected = _list.Selected?.Key;
            _media.Stop();
            Ui.Clear(_detail);
            var stack = new CareerStack(_detail, CareerTheme.PanelPadding, 36f, CareerTheme.DetailTextWidth);
            if (SelectedArtist is string artist)
            {
                var theirs = _shown.Where(s => SameArtist(s.Artist, artist)).OrderBy(s => SortName(s.Title), StringComparer.OrdinalIgnoreCase).ToList();
                stack.Title(artist);
                stack.Body(CareerApp.Count(theirs.Count, "song") + " in the library. Green opens them up.");
                foreach (var s in theirs.Take(12)) stack.Small(s.Title);
                if (theirs.Count > 12) stack.Small("And more besides.");
                return;
            }

            var song = Selected;
            if (song == null)
            {
                bool narrowed = _search.Length > 0 || _filter != SongFilter.Everything || _hideRepertoire;
                stack.Title(narrowed ? "Nothing found" : "No songs");
                stack.Body(!narrowed ? "The song library is empty."
                    : _search.Length > 0 ? "No song or artist in the library matches \"" + _search + "\"."
                    : "Nothing in the library fits that. Start picks something else.");
                return;
            }

            SongCard.Draw(_detail, stack, _media, song, _taken.Contains(song.Key) ? _takenLabel : null, CareerTheme.Green);
            var world = CareerApp.World;
            string character = SongCharacter.Describe(world, song.Key);
            if (character != null) stack.Body(character);

            bool fans = CareerApp.State?.Fans.Values.Any(f => f.Casual + f.Established + f.Devoted > 0) == true;
            stack.Fact(fans ? "Your crowd" : "Round here", Capital(SongPicks.FitWords(SongPicks.CrowdFit(world, _crowd, song))));
            stack.Fact("Genre", SongFilterScreen.GenreOf(song));
            var entry = CareerApp.Song(song.Key);
            if (entry != null)
            {
                stack.Fact("Album", entry.Album.Original);
                stack.Fact("Year", entry.ParsedYear);
                var band = entry[Instrument.Band];
                if (band.IsActive()) stack.Fact("Band difficulty", IntensityLabels.GetLabelByIndex(band.Intensity));
            }
        }
    }
}
