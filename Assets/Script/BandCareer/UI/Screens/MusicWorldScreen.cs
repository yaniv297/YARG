using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BandCareer.Sim;
using UnityEngine;
using YARG.Core.Input;

namespace BandCareer.Game.UI
{
    /// <summary>The music world beyond the band: the national chart and the week's news.</summary>
    public sealed class MusicWorldScreen : CareerScreen
    {
        private const int NewsShown = 12;
        private bool _news;
        private string _selected;
        private CareerList _list;
        private RectTransform _detail;

        public override string Title => _news ? "Music news" : "National chart";
        public override CareerTab Tab => CareerTab.World;
        public override string Eyebrow => "World · The music world";

        protected override void Build(RectTransform body)
        {
            _list = new CareerList(Ui.Rect(body, "List").Column(0f, CareerTheme.ListWidth));
            _detail = Ui.DetailPanel(body);
            var items = new List<ListItem>();
            var state = CareerApp.State;
            if (_news)
            {
                var news = state.MusicWorld?.News ?? new List<WorldNews>();
                items.Add(ListItem.Heading(news.Count == 0 ? "No news yet. It comes on Mondays." : "Latest first"));
                foreach (var n in Enumerable.Reverse(news).Take(NewsShown * 4))
                    items.Add(new ListItem { Key = "n" + n.Id, Data = n.ArtistKey, Title = CareerWorldNews.Say(n), Sub = CareerApp.ShortDate(n.Day) });
            }
            else
            {
                var chart = CareerApp.Career.NationalChart(state);
                items.Add(ListItem.Heading(chart.Count == 0 ? "No chart yet. It comes on Mondays." : "This week", chart.Count == 0 ? null : "Listens"));
                int most = chart.Count == 0 ? 1 : Mathf.Max(1, chart[0].Listens);
                foreach (var e in chart)
                {
                    bool ours = e.RecordingId.HasValue;
                    items.Add(new ListItem
                    {
                        Key = e.Place.ToString(CultureInfo.InvariantCulture), Data = e.ArtistKey, Title = e.Place + ". " + e.Title, Sub = e.ArtistName,
                        TitleColor = ours ? CareerTheme.Green : (Color?) null, Right = e.Listens.ToString("N0", CultureInfo.InvariantCulture),
                        Meter = e.Listens / (float) most, MeterColor = ours ? CareerTheme.Green : CareerTheme.Cyan,
                        Tag = e.LastPlace == null ? "New" : e.LastPlace > e.Place ? "Up " + (e.LastPlace - e.Place) : e.LastPlace < e.Place ? "Down " + (e.Place - e.LastPlace) : null,
                    });
                }
            }

            _list.SetItems(items, _selected);
            _list.SelectionChanged += ShowDetail;
            ShowDetail();
        }

        private void ShowDetail()
        {
            _selected = _list.Selected?.Key;
            Ui.Clear(_detail);
            var stack = new CareerStack(_detail, CareerTheme.PanelPadding, 36f, CareerTheme.DetailTextWidth);
            var artist = CareerApp.World.RealArtist(_list.Selected?.Data as string);
            // The headline in full: the list row cuts long ones short.
            if (_news && _list.Selected != null && !string.IsNullOrEmpty(_list.Selected.Title) && _list.Selected.Key != null)
                stack.Body(_list.Selected.Title).Space(12f);
            if (artist == null)
            {
                stack.Body(_news ? "What the rest of the music world is up to." : "The most played songs in the country this week.");
                return;
            }

            var w = CareerApp.State.MusicWorld;
            var me = w.Artists.TryGetValue(artist.Key, out var a) ? a : null;
            var scene = CareerApp.World.Scenes.FirstOrDefault(x => x.Id == artist.Scene);
            stack.Title(artist.Name).Chips(new[] { (scene?.Name ?? artist.Scene, CareerWho.Genre(artist.Scene)) });
            if (me != null)
            {
                stack.Fact("Now", me.SplitUp ? "Split up" : !me.Active ? "On a break" : me.Heat > 0.75 ? "Huge" : me.Heat > 0.5 ? "Big" : me.Heat > 0.25 ? "Doing well" : "Ticking along");
                stack.Bar("How much people care", "", (float) me.Heat, CareerTheme.Pink);
            }

            var singles = w.Releases.Where(r => r.ArtistKey == artist.Key && r.Out <= CareerApp.State.Today).OrderByDescending(r => r.Out.Day).Take(6).ToList();
            if (singles.Count == 0) return;
            stack.Space(8f).Eyebrow("Latest singles");
            foreach (var r in singles) stack.Fact(r.Title, CareerApp.ShortDate(r.Out));
        }

        public override IEnumerable<CareerButton> Buttons()
        {
            yield return new CareerButton(MenuAction.Yellow, _news ? "NationalChart" : "MusicNews", () =>
            {
                _news = !_news;
                _selected = null;
                Redraw();
            });
        }

        public override void Move(int step, bool repeat) => _list.Move(step, repeat);
        public override void Tick() => _list?.Tick();
    }
}
