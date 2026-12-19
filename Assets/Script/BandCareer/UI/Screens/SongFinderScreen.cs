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
    /// Songs thrown at the band a handful at a time (<see cref="SongFinder"/>), instead of the whole library. A row of steers
    /// along the top: Left and Right choose one, Blue pushes it (or click it). Up and Down go through the songs; Green takes one
    /// into the repertoire, Yellow says not for us, Orange plays it, Start deals a different lot.
    /// </summary>
    public sealed class SongFinderScreen : CareerScreen
    {
        private const float SteerHeight = 64f, SteerGap = 12f, Top = SteerHeight + 22f;
        private const string OurSound = "oursound";

        private static readonly Dictionary<string, string> SteerLabels = new Dictionary<string, string>
        {
            ["quieter"] = "FindQuieter", ["louder"] = "FindLouder", ["catchier"] = "FindCatchier", ["epic"] = "FindEpic",
            ["sadder"] = "FindSadder", ["happier"] = "FindHappier", ["dancey"] = "FindDancey", [OurSound] = "FindOurSound",
        };

        private readonly Action<LibrarySong> _picked;
        private readonly bool _oneSong;
        /// <summary>What's been offered since the game started, so another visit shows other songs.</summary>
        private static readonly HashSet<string> _offered = new HashSet<string>();
        private SongFinder _finder;
        private int _steer;
        private string _selected;
        private CareerList _list;
        private RectTransform _detail;
        private CareerMedia _media;

        public override string Title => "Songs for the band";

        public override string Eyebrow
        {
            get
            {
                var pressed = _finder?.Pressed.Where(kv => kv.Value > 0).Select(kv => SongFinder.Steers.First(s => s.Key == kv.Key).Label.ToLowerInvariant()).ToList();
                return pressed == null || pressed.Count == 0 ? "Find songs · Our sound" : "Find songs · " + Capital(string.Join(", ", pressed));
            }
        }

        /// <param name="picked">Adopts the song (and whatever else the caller wants).</param>
        /// <param name="oneSong">True closes the finder after the first song taken, before <paramref name="picked"/> runs.</param>
        public SongFinderScreen(Action<LibrarySong> picked, bool oneSong)
        {
            _picked = picked;
            _oneSong = oneSong;
        }

        /// <summary>
        /// Where the band adds a song: first a choice between being offered songs and the whole library. The library picker is
        /// the same as ever.
        /// </summary>
        public static CareerScreen AddSong(Action<LibrarySong> picked, bool oneSong) => new FindOrBrowseScreen(picked, oneSong);

        private List<string> Options()
        {
            var keys = SongFinder.Steers.Select(s => s.Key).ToList();
            if (_finder != null && _finder.IsSteered) keys.Add(OurSound);
            return keys;
        }

        protected override void Build(RectTransform body)
        {
            _media = new CareerMedia();
            var state = CareerApp.State;
            // Each visit shuffles the best songs its own way (a new number every time, the game restarted or not).
            if (_finder == null)
            {
                _finder = new SongFinder(CareerApp.World, state, SongFinder.Candidates(CareerApp.World, state.Repertoire.Keys), UnityEngine.Random.Range(1, int.MaxValue));
                _finder.ShownBefore(_offered);
            }

            _offered.UnionWith(_finder.Batch.Select(s => s.Key));

            BuildSteers(body);
            _list = new CareerList(Ui.Rect(body, "List").Column(0f, CareerTheme.ListWidth, Top));
            var panel = Ui.Panel(body, "Detail").Fill(CareerTheme.DetailX, Top);
            _detail = Ui.Rect(panel, "Content").Fill();

            var world = CareerApp.World;
            var items = new List<ListItem> { ListItem.Heading(_finder.IsSteered ? "Try these" : "Songs that sound like you") };
            foreach (var s in _finder.Batch)
            {
                var song = world.Songs.Song(s.Key);
                string key = s.Key;
                items.Add(new ListItem
                {
                    Key = key, Title = song?.Title ?? key, Sub = song?.Artist, Data = s,
                    Actions = new List<(string, Action)> { ("Hear", () => On(key, Hear)), ("Take", () => On(key, Take)), ("Not for us", () => On(key, Drop)) },
                });
            }

            _list.SetItems(items, _selected);
            _list.SelectionChanged += ShowDetail;
            _list.Confirmed += Take;
            ShowDetail();
        }

        /// <summary>The steers as a row of buttons: the chosen one lit, the pushed ones in colour with a mark a press.</summary>
        private void BuildSteers(RectTransform body)
        {
            var options = Options();
            _steer = Mathf.Clamp(_steer, 0, options.Count - 1);
            float x = 0f;
            for (int i = 0; i < options.Count; i++)
            {
                string key = options[i];
                int pressed = _finder.Pressed.TryGetValue(key, out var n) ? n : 0;
                string label = key == OurSound ? "Back to our sound" : SongFinder.Steers.First(s => s.Key == key).Label;
                bool chosen = i == _steer;
                var text = Ui.Text(body, "SteerLabel", label, CareerTheme.Tab, chosen ? CareerTheme.Bright : pressed > 0 ? CareerTheme.Cyan : CareerTheme.Text, TextAlignmentOptions.Center);
                float w = Ui.WidthOf(text) + 40f;
                var chip = chosen ? Ui.Highlight(body, "Steer", 10f) : Ui.Outline(body, "Steer", pressed > 0 ? CareerTheme.Cyan : CareerTheme.Line, 10f).rectTransform;
                chip.Place(x, 0f, w, SteerHeight);
                text.transform.SetParent(chip, false);
                text.rectTransform.Fill();
                int at = i;
                Ui.OnClick(chip, () =>
                {
                    _steer = at;
                    PushSteer();
                });
                x += w + SteerGap;
            }

            // A clickable "More songs" for the mouse: the same as the Start button.
            var more = Ui.Text(body, "SteerLabel", "More songs", CareerTheme.Tab, CareerTheme.Text, TextAlignmentOptions.Center);
            var moreChip = Ui.Outline(body, "Steer", CareerTheme.Line, 10f).rectTransform;
            moreChip.Place(x, 0f, Ui.WidthOf(more) + 40f, SteerHeight);
            more.transform.SetParent(moreChip, false);
            more.rectTransform.Fill();
            Ui.OnClick(moreChip, Different);
        }

        public override void Detach()
        {
            _media?.Dispose();
            _media = null;
            base.Detach();
        }

        private SongFinder.Suggestion Selected => _list?.Selected?.Data as SongFinder.Suggestion;

        public override IEnumerable<CareerButton> Buttons()
        {
            if (Selected != null)
            {
                yield return new CareerButton(MenuAction.Green, "TakeSong", Take);
                yield return new CareerButton(MenuAction.Yellow, "NotForUs", Drop);
                yield return new CareerButton(MenuAction.Orange, _media?.Playing != null ? "StopPreview" : "Preview", Hear);
            }

            var options = Options();
            yield return new CareerButton(MenuAction.Blue, SteerLabels[options[Mathf.Clamp(_steer, 0, options.Count - 1)]], PushSteer);
            yield return new CareerButton(MenuAction.Start, "SomethingDifferent", Different);
            yield return new CareerButton(MenuAction.Left, "Steer", () => ChooseSteer(-1));
            yield return new CareerButton(MenuAction.Right, "Steer", () => ChooseSteer(1));
        }

        public override void Move(int step, bool repeat) => _list.Move(step, repeat);
        public override void Tick() => _list?.Tick();

        private void ChooseSteer(int step)
        {
            int count = Options().Count;
            _steer = ((_steer + step) % count + count) % count;
            Redraw();
        }

        private void PushSteer()
        {
            var options = Options();
            string key = options[Mathf.Clamp(_steer, 0, options.Count - 1)];
            _media.Stop();
            if (key == OurSound)
            {
                _finder.BackToOurSound();
                _steer = 0;
            }
            else _finder.Push(key);
            _selected = null;
            Redraw();
        }

        private void Different()
        {
            _media.Stop();
            _finder.SomethingDifferent();
            _selected = null;
            Redraw();
        }

        /// <summary>Selects the row a mouse button belongs to, then does what it says.</summary>
        private void On(string key, Action act)
        {
            _list.Select(key);
            act();
        }

        private void Hear()
        {
            var s = Selected;
            if (s != null) _media.Toggle(CareerApp.Song(s.Key));
        }

        private void Take()
        {
            var s = Selected;
            var song = s == null ? null : CareerApp.World.Songs.Song(s.Key);
            if (song == null) return;
            _media.Stop();
            if (_oneSong)
            {
                Host.Back();
                _picked(song);
                return;
            }

            _picked(song);
            ToastManager.ToastInformation(song.Title + " is one of the band's songs now.");
            Replaced(s.Key, () => _finder.Take(s.Key));
        }

        private void Drop()
        {
            var s = Selected;
            if (s == null) return;
            _media.Stop();
            Replaced(s.Key, () => _finder.Drop(s.Key));
        }

        /// <summary>The song goes and the one that takes its place is selected.</summary>
        private void Replaced(string key, Action change)
        {
            int at = _finder.Batch.ToList().FindIndex(x => x.Key == key);
            change();
            var batch = _finder.Batch;
            _selected = batch.Count == 0 ? null : batch[Mathf.Clamp(at, 0, batch.Count - 1)].Key;
            Redraw();
        }

        private void ShowDetail()
        {
            _selected = _list.Selected?.Key ?? _selected;
            _media.Stop();
            Ui.Clear(_detail);
            var stack = new CareerStack(_detail, CareerTheme.PanelPadding, 36f, CareerTheme.DetailTextWidth);
            var s = Selected;
            var world = CareerApp.World;
            var song = s == null ? null : world.Songs.Song(s.Key);
            if (song == null)
            {
                stack.Title("That's the lot");
                stack.Body("Nothing else fits. Try another steer, or go back to your sound.");
                return;
            }

            SongCard.Draw(_detail, stack, _media, song, null);
            stack.Body(s.Reason, CareerTheme.Cyan);
            string character = SongCharacter.Describe(world, s.Key);
            if (character != null) stack.Body(character, CareerTheme.Muted);
            stack.Space(6f).Sound(SoundProfile.Of(world, new[] { s.Key }), true);
        }

        private static string Capital(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);
    }

    /// <summary>The first step of adding a song: be offered some, or look through the whole library.</summary>
    public sealed class FindOrBrowseScreen : CareerScreen
    {
        private const string Find = "find", Browse = "browse";

        private readonly Action<LibrarySong> _picked;
        private readonly bool _oneSong;
        private static string _selected = Find;
        private CareerList _list;

        public override string Title => "Add a song";

        public FindOrBrowseScreen(Action<LibrarySong> picked, bool oneSong)
        {
            _picked = picked;
            _oneSong = oneSong;
        }

        protected override void Build(RectTransform body)
        {
            _list = new CareerList(Ui.Rect(body, "List").Column(0f, CareerTheme.ListWidth));
            _list.SetItems(new List<ListItem>
            {
                new ListItem { Key = Find, Title = "Find me songs", Sub = "A few at a time, picked for the band" },
                new ListItem { Key = Browse, Title = "Browse the whole library", Sub = "Every song, to pick from yourself" },
            }, _selected);
            _list.SelectionChanged += () => _selected = _list.Selected?.Key;
            _list.Confirmed += Open;

            // What the band sounds like now, to steer by.
            var detail = Ui.DetailPanel(body);
            var stack = new CareerStack(detail, CareerTheme.PanelPadding, 36f, CareerTheme.DetailTextWidth);
            var keys = CareerApp.State.Repertoire.Keys.ToList();
            stack.Eyebrow("The band's sound");
            if (keys.Count == 0) stack.Body("No songs yet. Anything goes.");
            else stack.Sound(SoundProfile.Of(CareerApp.World, keys));
        }

        public override IEnumerable<CareerButton> Buttons()
        {
            yield return new CareerButton(MenuAction.Green, "Open", Open);
        }

        public override void Move(int step, bool repeat) => _list.Move(step, repeat);
        public override void Tick() => _list?.Tick();

        private void Open()
        {
            if (_list.Selected?.Key == Browse)
                Host.Replace(new SongPickerScreen("Add a song", CareerApp.State.Repertoire.Keys, "In the repertoire", _picked));
            else Host.Replace(new SongFinderScreen(_picked, _oneSong));
        }
    }
}
