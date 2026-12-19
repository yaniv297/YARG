using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using YARG.Core.Input;
using YARG.Menu.Persistent;

namespace BandCareer.Game.UI
{
    /// <summary>Naming a record or an era: typed in, or picked from a page of ideas with nothing but a guitar.</summary>
    public sealed class NameScreen : CareerScreen
    {
        private const int PageSize = 9, LongestName = 48;
        private const string TypeKey = "type";

        private static readonly string[] Titles =
        {
            "Small Hours", "Nothing to Declare", "The Long Way Round", "Last Orders", "Songs for the Night Bus", "Local Heroes", "Good Evening, Camden",
            "Everything Louder", "Half Price Before Seven", "Second Home", "Borrowed Amps", "Out of Hours", "Weather Permitting", "No Refunds",
            "Loud in Places", "Mind the Gap", "The Deposit", "Other People's Parties", "Return to Sender", "Greatest Misses", "Somebody's Birthday",
            "Never Mind the Neighbours", "Four Chords and a Van", "Tea and Feedback", "Kitchen Sink", "Bad Parking", "Late Again", "The Support Band",
            "Dark Side of the Spoon", "Are We Experienced?", "Pretty in Places", "Rain Stopped Play", "Standing Only", "Blood on the Setlist",
            "Let It Feed Back", "Exile on High Street", "One Careful Owner", "The Queue Is the Best Bit", "Please Don't Clap Yet", "Batteries Not Included",
            "North of the River", "Cash Only", "Rumours, Mostly", "A Night at the Laundrette", "Sunday Service", "Unattended Luggage", "Plan B",
            "Highway to Hull", "Tuning Up", "The Other Side of the Tracks", "Ask for a Lift", "Best Before", "Third Time Unlucky", "Sound Check",
            "OK Commuter", "What's the Story?", "Everybody's Cousin", "Wish You Were Louder", "The Last Train Was Full", "Songs in the Key of Car Park",
        };

        private readonly string _title, _eyebrow, _prompt;
        private readonly List<string> _ideas;
        private readonly Action<string> _picked;
        private int _page;
        /// <summary>For an idea out of the lyrics, the song it's sung in.</summary>
        private readonly Dictionary<string, string> _from = new();
        private string _selected;
        private CareerList _list;

        public override string Title => _title;
        public override string Eyebrow => _eyebrow;

        private NameScreen(string title, string eyebrow, string prompt, IEnumerable<string> ideas, Action<string> picked)
        {
            _title = title;
            _eyebrow = eyebrow;
            _prompt = prompt;
            _ideas = ideas.ToList();
            _picked = picked;
        }

        /// <param name="picked">Called with the name, after this screen has closed.</param>
        public static NameScreen ForRecord(string eyebrow, Action<string> picked, IEnumerable<string> songKeys = null)
        {
            var state = CareerApp.State;
            var taken = new HashSet<string>(state.Projects.Where(p => p.HasName()).Select(p => p.Title), StringComparer.OrdinalIgnoreCase);
            // The same band sees them in the same order, and another band in another.
            var random = new System.Random((int) (state.Seed % int.MaxValue));
            var ideas = Titles.OrderBy(_ => random.Next()).ToList().Prepend(state.BandName).Where(t => !taken.Contains(t));
            var sung = CareerLyricNames.From(songKeys ?? Enumerable.Empty<string>(), random.Next()).Where(x => !taken.Contains(x.Name)).ToList();
            var screen = new NameScreen("What's it called?", eyebrow, "What's the record called?",
                sung.Select(x => x.Name).Concat(ideas), picked);
            foreach (var x in sung) screen._from[x.Name] = "From " + x.Song;
            return screen;
        }

        public static NameScreen ForEra(IEnumerable<string> records, Action<string> picked)
        {
            var ideas = records.Select(r => "the " + r + " years").Concat(new[]
            {
                "the early days", "the van years", "the loud years", "the quiet years", "the difficult years", "the good old days", "the funny bit",
                "the haircut years", "the years before anybody knew", "the long nights", "the keyboard years", "the wilderness years", "the serious years",
                "the bit everybody remembers", "the bit nobody talks about", "the second wind", "the big coat years", "the happy years",
            }).Distinct();
            return new NameScreen("Name these years", "The band's eras", "What should these years be called?", ideas, picked);
        }

        protected override void Build(RectTransform body)
        {
            _list = new CareerList(Ui.Rect(body, "List").Column(0f, CareerTheme.ListWidth));
            var items = new List<ListItem> { new ListItem { Key = TypeKey, Title = "Type it in", TitleColor = CareerTheme.Green }, ListItem.Heading("Or one of these") };
            items.AddRange(Enumerable.Range(0, Math.Min(PageSize, _ideas.Count)).Select(i => _ideas[(_page * PageSize + i) % _ideas.Count])
                .Select(name => new ListItem { Key = "idea:" + name, Title = char.ToUpperInvariant(name[0]) + name.Substring(1), Data = name, Sub = _from.TryGetValue(name, out var song) ? song : null }));
            _list.SetItems(items, _selected ?? items[items.Count > 2 ? 2 : 0].Key);
            _list.SelectionChanged += () => _selected = _list.Selected?.Key;
            _list.Confirmed += Confirm;
        }

        public override IEnumerable<CareerButton> Buttons()
        {
            yield return new CareerButton(MenuAction.Green, _list?.Selected?.Key == TypeKey ? "TypeName" : "PickName", Confirm);
            if (_ideas.Count > PageSize) yield return new CareerButton(MenuAction.Blue, "MoreNames", More);
        }

        public override void Move(int step, bool repeat) => _list.Move(step, repeat);
        public override void Tick() => _list?.Tick();

        private void More()
        {
            _page++;
            _selected = null;
            Redraw();
        }

        private void Confirm()
        {
            if (_list.Selected?.Data is string name) Take(name);
            else DialogManager.Instance.ShowRenameDialog(_prompt, Take);
        }

        private void Take(string name)
        {
            name = (name ?? "").Trim();
            if (name.Length == 0) return;
            if (name.Length > LongestName) name = name.Substring(0, LongestName).Trim();
            Host.Back();
            _picked(name);
        }
    }
}
