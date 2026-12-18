using System;
using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;
using UnityEngine;
using YARG.Core.Input;

namespace BandCareer.Game.UI
{
    /// <summary>One way of narrowing the song library down, in words.</summary>
    public sealed class SongFilter
    {
        public readonly string Key, Name;
        public readonly Func<LibrarySong, bool> Includes;

        public SongFilter(string key, string name, Func<LibrarySong, bool> includes)
        {
            Key = key;
            Name = name;
            Includes = includes;
        }

        public static readonly SongFilter Everything = new SongFilter("all", "Everything", s => true);
    }

    /// <summary>
    /// Narrows the song picker down: what the songs are like (from their hidden attributes, in words), genre, decade or length.
    /// The row at the top leaves out the songs the band already plays, whatever else is picked.
    /// </summary>
    public sealed class SongFilterScreen : CareerScreen
    {
        private const string HideKey = "hide";

        private readonly IReadOnlyList<LibrarySong> _songs;
        private readonly string _current;
        private readonly Action<SongFilter> _picked;
        private readonly Action<bool> _hideChanged;
        private bool _hide;
        private string _selected;
        private CareerList _list;

        public override string Title => "Which songs";
        public override string Eyebrow => "Your library";

        /// <param name="songs">The songs on offer, to count what each filter would show.</param>
        /// <param name="hide">Whether the band's own songs are being left out now.</param>
        public SongFilterScreen(IReadOnlyList<LibrarySong> songs, string current, bool hide, Action<SongFilter> picked, Action<bool> hideChanged)
        {
            _songs = songs;
            _current = current;
            _selected = current;
            _hide = hide;
            _picked = picked;
            _hideChanged = hideChanged;
        }

        protected override void Build(RectTransform body)
        {
            _list = new CareerList(Ui.Rect(body, "List").Column(0f, CareerTheme.ListWidth));
            var world = CareerApp.World;
            var state = CareerApp.State;
            var items = new List<ListItem>();
            var shown = _hide && state != null ? _songs.Where(s => !state.Repertoire.ContainsKey(s.Key)).ToList() : _songs.ToList();

            void Add(SongFilter filter)
            {
                int count = shown.Count(filter.Includes);
                if (count > 0 || filter.Key == _current) items.Add(new ListItem { Key = filter.Key, Title = filter.Name, Right = CareerText.Number(count), Data = filter });
            }

            if (state != null)
            {
                items.Add(ListItem.Heading("The band"));
                items.Add(new ListItem { Key = HideKey, Title = "Leave out the band's songs", Right = _hide ? "On" : "Off", RightColor = _hide ? CareerTheme.Green : (Color?) null });
            }

            items.Add(ListItem.Heading("All of them", "Songs"));
            Add(SongFilter.Everything);

            items.Add(ListItem.Heading("What they're like"));
            var standing = shown.ToDictionary(s => s.Key, s => SongCharacter.Standing(world, s.Key));
            foreach (var character in SongPicks.Characters)
            {
                var c = character;
                // Counted from the standings worked out above; the filter itself looks them up again when it's used.
                int count = shown.Count(s => c.Matches(standing[s.Key]));
                if (count > 0 || "is" + c.Key == _current)
                    items.Add(new ListItem { Key = "is" + c.Key, Title = c.Label, Right = CareerText.Number(count), Data = Character(c) });
            }

            items.Add(ListItem.Heading("Genre"));
            foreach (string genre in shown.Select(s => GenreOf(s)).Distinct().OrderBy(g => g, StringComparer.OrdinalIgnoreCase))
            {
                string g = genre;
                Add(new SongFilter("genre" + g, g, s => GenreOf(s) == g));
            }

            items.Add(ListItem.Heading("Decade"));
            foreach (int? decade in shown.Select(s => Decade(s)).Distinct().OrderBy(d => d ?? int.MaxValue))
            {
                int? d = decade;
                Add(new SongFilter("decade" + (d?.ToString() ?? "none"), SongPicks.Decade(d) ?? "No year given", s => Decade(s) == d));
            }

            items.Add(ListItem.Heading("Length"));
            foreach (double seconds in new[] { 0, SongPicks.ShortSeconds, SongPicks.LongSeconds })
            {
                string bucket = SongPicks.Length(seconds);
                Add(new SongFilter("length" + bucket, bucket, s => SongPicks.Length(s.LengthSeconds) == bucket));
            }

            _list.SetItems(items, _selected);
            _list.SelectionChanged += () => _selected = _list.Selected?.Key;
            _list.Confirmed += Pick;
        }

        /// <summary>The filter for one kind of song (see <see cref="SongPicks.Characters"/>).</summary>
        public static SongFilter Character(SongPicks.Character c) => new SongFilter("is" + c.Key, c.Label, s => SongPicks.Is(CareerApp.World, s.Key, c));

        public static string GenreOf(LibrarySong song) => string.IsNullOrEmpty(song.Genre) ? "No genre" : song.Genre;

        private static int? Decade(LibrarySong song) => SongPickerScreen.YearOf(song) is int year ? year / 10 * 10 : (int?) null;

        public override IEnumerable<CareerButton> Buttons()
        {
            if (_list?.Selected?.Key == HideKey) yield return new CareerButton(MenuAction.Green, "Toggle", Pick);
            else yield return new CareerButton(MenuAction.Green, "ShowThese", Pick);
            yield return new CareerButton(MenuAction.Left, "Section", () => _list.JumpSection(-1));
            yield return new CareerButton(MenuAction.Right, "Section", () => _list.JumpSection(1));
        }

        public override void Move(int step, bool repeat) => _list.Move(step, repeat);
        public override void Tick() => _list?.Tick();

        private void Pick()
        {
            if (_list.Selected?.Key == HideKey)
            {
                _hide = !_hide;
                _hideChanged(_hide);
                Redraw();
                return;
            }

            var filter = _list.Selected?.Data as SongFilter;
            if (filter == null) return;
            Host.Back();
            _picked(filter);
        }
    }
}
