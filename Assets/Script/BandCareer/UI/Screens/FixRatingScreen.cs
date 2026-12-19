using System.Collections.Generic;
using BandCareer.Sim;
using UnityEngine;
using YARG.Core.Input;

namespace BandCareer.Game.UI
{
    /// <summary>How a song sounds, as the player hears it: each trait a bar with less and more on its row.</summary>
    public sealed class FixRatingScreen : CareerScreen
    {
        private static readonly (string Id, string Name)[] Traits =
        {
            ("energy", "Energy"), ("heaviness", "Heavy"), ("melancholy", "Sad"), ("euphoria", "Joyful"), ("catchiness", "Catchy"),
            ("sing_along", "Sing-along"), ("danceability", "Danceable"), ("rawness", "Raw"), ("melodicism", "Melodic"),
            ("epicness", "Epic"), ("romantic", "Romantic"),
        };

        private readonly string _songKey;
        private CareerList _list;
        private string _selected;

        public FixRatingScreen(string songKey) => _songKey = songKey;

        public override CareerTab Tab => CareerTab.Repertoire;
        public override string Title => CareerApp.State.Repertoire.TryGetValue(_songKey, out var e) ? e.Song.Title : "This song";
        public override string Eyebrow => "Fix rating · 0 to 10";

        private SongProfile Profile => CareerApp.World.Songs.Profile(CareerApp.State.Repertoire[_songKey].Song);

        protected override void Build(RectTransform body)
        {
            _list = new CareerList(Ui.Rect(body, "List").Column(0f, CareerTheme.ListWidth));
            var profile = Profile;
            var items = new List<ListItem>();
            foreach (var (id, name) in Traits)
            {
                string trait = id;
                int v = Mathf.RoundToInt((float) profile[id]);
                items.Add(new ListItem
                {
                    Key = id, Title = name, Right = new string('|', v) + new string('.', 10 - v) + "  " + v,
                    Actions = new List<(string, System.Action)> { ("Less", () => Change(trait, -1)), ("More", () => Change(trait, 1)) },
                });
            }

            _list.SetItems(items, _selected);
            _list.SelectionChanged += () => _selected = _list.Selected?.Key;
        }

        private void Change(string trait, int step)
        {
            _selected = trait;
            var songs = CareerApp.World.Songs;
            var fix = songs.Fixes.TryGetValue(_songKey, out var old) ? new Dictionary<string, double>(old) : new Dictionary<string, double>();
            fix[trait] = Mathf.Clamp(Mathf.RoundToInt((float) Profile[trait]) + step, 0, 10);
            CareerRatingFixes.Set(_songKey, fix);
            Redraw();
        }

        private void Step(int step)
        {
            if (_list?.Selected != null) Change(_list.Selected.Key, step);
        }

        public override IEnumerable<CareerButton> Buttons()
        {
            yield return new CareerButton(MenuAction.Green, "RatingMore", () => Step(1));
            yield return new CareerButton(MenuAction.Yellow, "RatingLess", () => Step(-1));
            if (CareerApp.World.Songs.Fixes.ContainsKey(_songKey))
                yield return new CareerButton(MenuAction.Orange, "RatingReset", () => { CareerRatingFixes.Set(_songKey, null); Redraw(); });
        }

        public override void Move(int step, bool repeat) => _list.Move(step, repeat);
        public override void Tick() => _list?.Tick();
    }
}
