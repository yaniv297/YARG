using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;
using UnityEngine;
using YARG.Core.Input;

namespace BandCareer.Game.UI
{
    /// <summary>The other cities the band can play: how far, what getting there costs, and who it knows there.</summary>
    public sealed class CitiesScreen : CareerScreen
    {
        private CareerList _list;
        private RectTransform _detail;
        private string _selected;

        public override CareerTab Tab => CareerTab.Live;
        public override string Eyebrow => "Live · Other cities";

        private CityDef Selected => _list?.Selected?.Data as CityDef;

        protected override void Build(RectTransform body)
        {
            _list = new CareerList(Ui.Rect(body, "List").Column(0f, CareerTheme.ListWidth));
            _detail = Ui.DetailPanel(body);
            var world = CareerApp.World;
            var items = new List<ListItem> { ListItem.Heading("Other cities", "Your fans there") };
            foreach (var c in world.City.Elsewhere.OrderBy(world.RoadKm))
                items.Add(new ListItem
                {
                    Key = c.Id, Data = c, Title = c.Name, Sub = Km(c) + " · about " + CareerApp.Money(world.TravelCost(c.Venues.FirstOrDefault(), CareerApp.State.Today)) + " to get there and back",
                    Right = CareerText.Number((int) FansThere(c)),
                });
            _list.SetItems(items, _selected);
            _list.SelectionChanged += ShowDetail;
            _list.Confirmed += Open;
            ShowDetail();
        }

        private static double FansThere(CityDef c) => CareerApp.World.Scenes.Sum(x => BandCareer.Sim.Career.FansIn(CareerApp.State, c.Id, x.Id));

        /// <summary>"350 km" by road, or "a flight, 5,570 km" to America, Israel or Iceland (the straight line).</summary>
        private static string Km(CityDef c)
        {
            var world = CareerApp.World;
            if (world.AirLand(c)) return "a flight, " + CareerText.Number((int) (world.RoadKm(c) / 1.25 / 10) * 10) + " km";
            return CareerText.Number((int) (world.RoadKm(c) / 10) * 10) + " km";
        }

        private void ShowDetail()
        {
            _selected = _list.Selected?.Key;
            Ui.Clear(_detail);
            if (!(Selected is CityDef c)) return;
            var stack = new CareerStack(_detail, CareerTheme.PanelPadding, 36f, CareerTheme.DetailTextWidth);
            stack.Title(c.Name);
            stack.Fact(CareerApp.World.AirLand(c) ? "Getting there" : "By road", Km(c)).Fact("Venues", CareerText.Number(c.Venues.Count));
            var world = CareerApp.World;
            var today = CareerApp.State.Today;
            if (BandCareer.Sim.Career.LiveStandingWords(BandCareer.Sim.Career.LiveStanding(CareerApp.State, c.Id)) is string live)
                stack.Fact("Live", live, CareerTheme.Green);
            if (world.Abroad(c))
            {
                stack.Fact("Country", BandCareer.Sim.World.CountryName(c.Country ?? "GB"));
                var papers = c.Venues.Count == 0 ? null : world.Papers(c.Venues[0], today);
                stack.Fact("Papers", CareerApp.Papers(papers) ?? "None needed");
                string money = CareerApp.Exchange(c.Country, today);
                if (money != null) stack.Fact("Their money", money);
                if (papers?.Note != null) stack.Small(papers.Note);
            }

            int most = c.SceneAudience.Values.DefaultIfEmpty(1).Max();
            stack.Space(8f).Eyebrow("Who goes to gigs here");
            foreach (var kv in c.SceneAudience.OrderByDescending(k => k.Value))
            {
                var scene = CareerApp.World.Scenes.FirstOrDefault(x => x.Id == kv.Key);
                if (scene != null) stack.Bar(scene.Name, "", kv.Value / (float) most, CareerWho.Genre(kv.Key));
            }

            stack.Space(8f).Small("Your fans mostly live in " + CareerApp.World.City.Name + ". A few keen ones travel; the rest of the crowd is "
                                  + "the venue's regulars and anyone who has heard the records. Fans you win here live here.");
        }

        public override IEnumerable<CareerButton> Buttons()
        {
            if (Selected != null) yield return new CareerButton(MenuAction.Green, "Open", Open);
            yield return new CareerButton(MenuAction.Yellow, "PlanTour", () => Host.Go(new TourScreen()));
            yield return new CareerButton(MenuAction.Blue, "FanMap", () => Host.Go(new MapScreen()));
        }

        private void Open()
        {
            if (Selected is CityDef c) Host.Go(new LiveScreen(c.Id));
        }

        public override void Move(int step, bool repeat) => _list.Move(step, repeat);
        public override void Tick() => _list?.Tick();
    }
}
