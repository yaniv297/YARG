using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;
using UnityEngine;
using YARG.Core.Input;

namespace BandCareer.Game.UI
{
    /// <summary>Every set the band has played, and how often each song has been in one.</summary>
    public sealed class SetHistoryScreen : CareerScreen
    {
        private sealed class Count
        {
            public string Key, Title;
            public int Plays, Openers, Closers;
            public GameDate Last;
        }

        private const string Overall = "overall";
        private string _selected;
        private CareerList _list;
        private RectTransform _detail;
        private List<Count> _songs;

        public override string Title => "Setlist history";
        public override string Eyebrow => CareerApp.Count(CareerApp.State.Gigs.Count, "gig");

        private static string Name(string key) => CareerApp.State.Repertoire.TryGetValue(key, out var e) ? e.Song.Title : key;

        private static List<Count> Songs()
        {
            var all = new Dictionary<string, Count>();
            foreach (var gig in CareerApp.State.Gigs)
                for (int i = 0; i < gig.SongKeys.Count; i++)
                {
                    string key = gig.SongKeys[i];
                    if (!all.TryGetValue(key, out var c)) all[key] = c = new Count { Key = key, Title = Name(key) };
                    c.Plays++;
                    if (i == 0) c.Openers++;
                    if (i == gig.SongKeys.Count - 1) c.Closers++;
                    c.Last = gig.Date;
                }

            return all.Values.OrderByDescending(c => c.Plays).ThenBy(c => c.Title).ToList();
        }

        private static string Venue(GigRecord gig) => CareerApp.World.City.Venue(gig.VenueId)?.Name ?? "A gig";

        protected override void Build(RectTransform body)
        {
            _songs = Songs();
            _list = new CareerList(Ui.Rect(body, "List").Column(0f, CareerTheme.ListWidth));
            _detail = Ui.DetailPanel(body);
            var items = new List<ListItem> { new ListItem { Key = Overall, Data = Overall, Title = "The whole picture" } };
            items.Add(ListItem.Heading("Songs · " + _songs.Count, "Played"));
            items.AddRange(_songs.Select(c => new ListItem { Key = "song:" + c.Key, Data = c, Title = c.Title, Right = CareerText.Times(c.Plays) }));
            items.Add(ListItem.Heading("Sets", "Songs"));
            items.AddRange(Enumerable.Reverse(CareerApp.State.Gigs).Select(g => new ListItem
            {
                Key = "gig:" + g.Id, Data = g, Title = Venue(g), Sub = CareerText.DateAndYear(g.Date), Right = CareerText.Number(g.SongKeys.Count),
            }));
            _list.SetItems(items, _selected);
            _list.SelectionChanged += ShowDetail;
            _list.Confirmed += Open;
            ShowDetail();
        }

        private void ShowDetail()
        {
            _selected = _list.Selected?.Key;
            Ui.Clear(_detail);
            var stack = new CareerStack(_detail, CareerTheme.PanelPadding, 30f, CareerTheme.DetailTextWidth);
            var data = _list.Selected?.Data;
            if (data is Count c)
            {
                float most = Mathf.Max(1, _songs.Max(s => s.Plays));
                stack.Title(c.Title);
                stack.Bar("Played", CareerText.Times(c.Plays), c.Plays / most, CareerTheme.Cyan);
                stack.Bar("Opened the set", CareerText.Times(c.Openers), c.Openers / (float) c.Plays, CareerTheme.Green);
                stack.Bar("Closed the set", CareerText.Times(c.Closers), c.Closers / (float) c.Plays, CareerTheme.Pink);
                stack.Fact("Last played", CareerText.DateAndYear(c.Last));
            }
            else if (data is GigRecord gig)
            {
                stack.Eyebrow(CareerText.DateAndYear(gig.Date)).Title(Venue(gig));
                for (int i = 0; i < gig.SongKeys.Count && i < 18; i++) stack.Body((i + 1) + ".  " + Name(gig.SongKeys[i]), CareerTheme.Title);
            }
            else Picture(stack);
        }

        private void Picture(CareerStack stack)
        {
            if (_songs.Count == 0)
            {
                stack.Title("No gigs yet");
                return;
            }

            void Most(string label, System.Func<Count, int> by)
            {
                var top = _songs.OrderByDescending(by).First();
                if (by(top) > 0) stack.Fact(label, top.Title + ", " + CareerText.Times(by(top)));
            }

            stack.Title("The whole picture");
            Most("Most played", s => s.Plays);
            Most("Usual opener", s => s.Openers);
            Most("Usual closer", s => s.Closers);
            stack.Space(20f).Eyebrow("Where the songs played come from", CareerTheme.Pink);
            var records = CareerApp.State.Releases.Where(CareerAlbums.IsAlbum)
                .Select(r => (r.Title, Keys: new HashSet<string>(r.Tracks.Select(t => CareerRecords.Recording(t)?.SongKey)))).ToList();
            var projects = CareerApp.State.Releases.Where(r => r.Kind == ReleaseKind.Single)
                .Select(r => CareerRecords.Recording(r.ASide)?.SongKey);
            var singles = new HashSet<string>(projects);
            int total = _songs.Sum(s => s.Plays);
            var counted = new HashSet<string>();
            void Share(string label, System.Func<Count, bool> on)
            {
                var mine = _songs.Where(s => !counted.Contains(s.Key) && on(s)).ToList();
                foreach (var s in mine) counted.Add(s.Key);
                int plays = mine.Sum(s => s.Plays);
                if (plays > 0) stack.Bar(label, Mathf.RoundToInt(100f * plays / total) + "%", plays / (float) total, CareerTheme.Cyan);
            }

            foreach (var record in records.Take(5)) Share(record.Title, s => record.Keys.Contains(s.Key));
            Share("Singles", s => singles.Contains(s.Key));
            Share("Everything else", s => true);
        }

        private void Open()
        {
            if (_list.Selected?.Data is GigRecord gig) LiveScreen.OpenReport(Host, gig);
        }

        public override IEnumerable<CareerButton> Buttons()
        {
            if (_list?.Selected?.Data is GigRecord) yield return new CareerButton(MenuAction.Green, "GigReport", Open);
        }

        public override void Move(int step, bool repeat) => _list.Move(step, repeat);
        public override void Tick() => _list?.Tick();
    }
}
