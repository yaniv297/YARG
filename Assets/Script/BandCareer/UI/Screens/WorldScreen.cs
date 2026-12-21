using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;
using UnityEngine;
using YARG.Core.Input;

namespace BandCareer.Game.UI
{
    /// <summary>
    /// The world beyond the band (Yaniv 12-21: "where is the world?"): the charts and the music news, the other bands and the
    /// real acts, where the band's fans are, the cities and the festivals. Each opens the screen it always had.
    /// </summary>
    public sealed class WorldScreen : CareerScreen
    {
        private const string LocalChart = "localChart", National = "national", Map = "map", Bands = "bands", Acts = "acts", Cities = "cities", Festivals = "festivals";

        private static string _selected;
        private CareerList _list;
        private RectTransform _detail;

        public override CareerTab Tab => CareerTab.World;
        public override string Eyebrow => "The world";

        protected override void Build(RectTransform body)
        {
            var state = CareerApp.State;
            _list = new CareerList(Ui.Rect(body, "List").Column(0f, CareerTheme.ListWidth));
            _detail = Ui.DetailPanel(body);
            var mine = CareerApp.Career.LocalChart(state).FirstOrDefault(e => e.RecordingId.HasValue);
            var items = new List<ListItem>
            {
                ListItem.Heading("The charts"),
                new ListItem { Key = LocalChart, Title = "Local chart", Sub = "Top of the town", Right = mine == null ? null : "You're number " + mine.Place },
                new ListItem { Key = National, Title = "National chart and music news", Sub = "The rest of the music world" },
                ListItem.Heading("Who's out there"),
                new ListItem { Key = Bands, Title = "Other local bands", Sub = "Share a bill, open for them, ask them along" },
                new ListItem { Key = Acts, Title = "Real acts", Sub = "Ask one to take you on tour" },
                ListItem.Heading("Places"),
                new ListItem { Key = Map, Title = "Where your fans are", Sub = "Britain and Ireland, Europe, America" },
                new ListItem { Key = Cities, Title = "Cities", Sub = "How far, what it costs, who you know there" },
                new ListItem { Key = Festivals, Title = "Festivals", Sub = "When each is on, how big, applying" },
            };

            _list.SetItems(items, _selected);
            _list.SelectionChanged += ShowDetail;
            _list.Confirmed += Open;
            ShowDetail();
        }

        public override IEnumerable<CareerButton> Buttons()
        {
            if (_list?.Selected?.Key != null) yield return new CareerButton(MenuAction.Green, "Open", Open);
        }

        public override void Move(int step, bool repeat) => _list.Move(step, repeat);
        public override void Tick() => _list?.Tick();
        public override void Back() => Host.GoTab(CareerTab.Home);

        private void Open()
        {
            switch (_list.Selected?.Key)
            {
                case LocalChart: Host.Go(new ChartScreen()); break;
                case National: Host.Go(new MusicWorldScreen()); break;
                case Map: Host.Go(new MapScreen()); break;
                case Bands: Host.Go(new LocalBandsScreen()); break;
                case Acts: Host.Go(new ActsScreen()); break;
                case Cities: Host.Go(new CitiesScreen()); break;
                case Festivals: Host.Go(new FestivalsScreen()); break;
            }
        }

        private void ShowDetail()
        {
            _selected = _list.Selected?.Key;
            Ui.Clear(_detail);
            var stack = new CareerStack(_detail, CareerTheme.PanelPadding, 36f, CareerTheme.DetailTextWidth);
            switch (_selected)
            {
                case LocalChart: stack.Eyebrow("The charts").Title("Local chart").Body("This week's most played songs by the city's own bands, yours against theirs."); break;
                case National: stack.Eyebrow("The charts").Title("National chart").Body("The most played songs in the country, and what the rest of the music world is up to."); break;
                case Bands: stack.Eyebrow("Who's out there").Title("Other local bands").Body("The bands you share the city with. Some are bigger than you, some smaller."); break;
                case Acts: stack.Eyebrow("Who's out there").Title("Real acts").Body("Acts in your kind of music. One might take you on its next tour."); break;
                case Map: stack.Eyebrow("Places").Title("Where your fans are").Body("Every city where people know you: from your gigs, and from your records."); break;
                case Cities: stack.Eyebrow("Places").Title("Cities").Body("The other cities you could play, and what getting there takes."); break;
                case Festivals: stack.Eyebrow("Places").Title("Festivals").Body("When each one is on, how big it is, and your history there."); break;
            }
        }
    }
}
