using System;
using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;
using UnityEngine;
using YARG.Core.Input;

namespace BandCareer.Game.UI
{
    /// <summary>
    /// Planning a tour (the road, step two): the cities in order on the left, then the cities still to add, nearest to the last
    /// date first. The game finds each night's venue; the player can swap it, move the start date, and book the lot.
    /// </summary>
    public sealed class TourScreen : CareerScreen
    {
        private const string StopKey = "stop:", CityKey = "city:";

        private readonly List<string> _route = new List<string>();
        private readonly Dictionary<int, string> _venueAt = new Dictionary<int, string>();
        private GameDate _start;
        private bool _promoter;
        private TourPlan _plan;
        private string _booked, _problem;
        private CareerList _list;
        private RectTransform _detail;
        private string _selected;

        public override CareerTab Tab => CareerTab.Live;
        public override string Eyebrow => "Live · Plan a tour";

        public TourScreen()
        {
            var state = CareerApp.State;
            // A Thursday start by default: the weekend falls in the middle of the first run.
            _start = state.Today.AddDays(BandCareer.Sim.Career.TourLeadMin).OnOrAfter(DayOfWeek.Thursday);
        }

        private int? SelectedStop => _selected != null && _selected.StartsWith(StopKey) ? int.Parse(_selected.Substring(StopKey.Length)) : (int?) null;
        private CityDef SelectedCity => _list?.Selected?.Data as CityDef;

        protected override void Build(RectTransform body)
        {
            _list = new CareerList(Ui.Rect(body, "List").Column(0f, CareerTheme.ListWidth));
            _detail = Ui.DetailPanel(body);
            var world = CareerApp.World;
            _plan = _route.Count == 0 ? null : CareerApp.Career.PlanTour(CareerApp.State, _start, _route, _promoter, _venueAt);

            var items = new List<ListItem>();
            if (_plan != null)
            {
                items.Add(ListItem.Heading("Your tour · " + _plan.Stops.Count + (_plan.Stops.Count == 1 ? " date" : " dates"), "Expected crowd"));
                for (int i = 0; i < _plan.Stops.Count; i++)
                {
                    var stop = _plan.Stops[i];
                    items.Add(new ListItem
                    {
                        Key = StopKey + i, Data = stop, Title = stop.City.Name,
                        Sub = CareerApp.ShortDate(stop.Date) + (stop.DayOffBefore ? " · after a day off" : "") + " · " + (stop.Venue?.Name ?? "nowhere yet"),
                        Right = stop.Answer?.Estimate == null ? "" : CareerText.Crowd(stop.Answer.Estimate.ExpectedAttendance, stop.Venue.Capacity),
                        TitleColor = stop.Problem != null ? CareerTheme.Amber : (Color?) null,
                    });
                }
            }

            if (_route.Count < BandCareer.Sim.Career.TourMaxDates)
            {
                var from = _route.Count == 0 ? world.City : world.City.Elsewhere.First(c => c.Id == _route[_route.Count - 1]);
                items.Add(ListItem.Heading(_route.Count == 0 ? "Where to start" : "Where next", "From " + from.Name));
                foreach (var c in world.City.Elsewhere.Where(c => !_route.Contains(c.Id)).OrderBy(c => world.RoadKm(from, c)))
                    items.Add(new ListItem
                    {
                        Key = CityKey + c.Id, Data = c, Title = c.Name,
                        Sub = CareerText.Number((int) (world.RoadKm(from, c) / 10) * 10) + " km · " + c.Venues.Count + " venues",
                        Right = CareerText.Number((int) CareerApp.World.Scenes.Sum(x => BandCareer.Sim.Career.FansIn(CareerApp.State, c.Id, x.Id))) + " fans",
                    });
            }

            _list.SetItems(items, _selected);
            _list.SelectionChanged += ShowDetail;
            _list.Confirmed += AddOrRemove;
            ShowDetail();
        }

        public override IEnumerable<CareerButton> Buttons()
        {
            if (SelectedStop.HasValue) yield return new CareerButton(MenuAction.Green, "TakeOffTour", AddOrRemove);
            else if (SelectedCity != null) yield return new CareerButton(MenuAction.Green, "AddToTour", AddOrRemove);
            if (SelectedStop is int i && _plan != null && i < _plan.Stops.Count && _plan.Stops[i].Choices.Count > 1)
                yield return new CareerButton(MenuAction.Yellow, "OtherVenue", OtherVenue);
            if (_plan != null && _plan.Bookable) yield return new CareerButton(MenuAction.Blue, "BookTour", Book);
            if (_route.Count > 0) yield return new CareerButton(MenuAction.Orange, _promoter ? "OwnMoney" : "WithPromoter", () =>
            {
                _promoter = !_promoter;
                _problem = null;
                Redraw();
            });
            yield return new CareerButton(MenuAction.Left, "Earlier", () => MoveStart(-1));
            yield return new CareerButton(MenuAction.Right, "Later", () => MoveStart(1));
        }

        public override void Move(int step, bool repeat) => _list.Move(step, repeat);
        public override void Tick() => _list?.Tick();

        private void MoveStart(int days)
        {
            var starts = CareerApp.Career.TourStarts(CareerApp.State);
            var next = _start.AddDays(days);
            if (next < starts[0] || next > starts[starts.Count - 1]) return;
            _start = next;
            _problem = null;
            Redraw();
        }

        private void AddOrRemove()
        {
            _booked = null;
            _problem = null;
            if (SelectedStop is int i && i < _route.Count)
            {
                _route.RemoveAt(i);
                // the venue picks after it move up one place
                var moved = _venueAt.Where(kv => kv.Key > i).ToList();
                _venueAt.Remove(i);
                foreach (var kv in moved)
                {
                    _venueAt.Remove(kv.Key);
                    _venueAt[kv.Key - 1] = kv.Value;
                }

                _selected = _route.Count == 0 ? null : StopKey + Math.Min(i, _route.Count - 1);
            }
            else if (SelectedCity is CityDef c && _route.Count < BandCareer.Sim.Career.TourMaxDates)
            {
                _route.Add(c.Id);
                _selected = StopKey + (_route.Count - 1);
            }
            else return;

            Redraw();
        }

        private void OtherVenue()
        {
            if (!(SelectedStop is int i) || _plan == null || i >= _plan.Stops.Count) return;
            var stop = _plan.Stops[i];
            var all = stop.Choices.OrderBy(v => v.Capacity).ToList();
            int at = all.IndexOf(stop.Venue);
            _venueAt[i] = all[(at + 1) % all.Count].Id;
            Redraw();
        }

        private void Book()
        {
            if (_plan == null || !_plan.Bookable) return;
            var route = _route.ToList();
            var result = CareerApp.Save.Run("tour", s => CareerApp.Career.BookTour(s, _start, route, _promoter, _venueAt)).Value;
            if (!result.Booked)
            {
                _problem = result.Problem;
                Redraw();
                return;
            }

            _booked = result.Tour.Name + " is booked. " + result.Plan.Stops.Count + " dates, " + CareerApp.ShortDate(result.Tour.First) + " to "
                      + CareerApp.ShortDate(result.Tour.Last) + ". Each night plays like any gig when its day comes.";
            _route.Clear();
            _venueAt.Clear();
            _selected = null;
            Redraw();
        }

        private void ShowDetail()
        {
            _selected = _list.Selected?.Key;
            Ui.Clear(_detail);
            var stack = new CareerStack(_detail, CareerTheme.PanelPadding, 36f, CareerTheme.DetailTextWidth);
            if (_booked != null) stack.Heading("Booked", CareerTheme.Green).Body(_booked).Space(12f);
            if (_problem != null) stack.Heading("Not booked", CareerTheme.Amber).Body(_problem).Space(12f);

            Route(stack);
            if (_plan == null)
            {
                stack.Title("Plan a tour");
                stack.Fact("Starts", CareerApp.LongDate(_start));
                stack.Icon(Glyph.Route, "Pick the cities in order. The game finds a venue in each.");
                stack.Icon(Glyph.Date, "Four nights at most, then a day off, and a day off after a long drive.");
                stack.Icon(Glyph.Money, "Travel and beds are paid, and each date's costs set aside when you book.");
                stack.Small("While you're away you can't play at home or go into the studio.");
                return;
            }

            stack.Title(_plan.Stops.Count + (_plan.Stops.Count == 1 ? " date" : " dates") + ", " + _plan.DaysAway + " days away");
            stack.Fact("Dates", CareerApp.ShortDate(_plan.Start) + " to " + CareerApp.ShortDate(_plan.Last));
            stack.Fact("Travel and beds", CareerApp.Money(_plan.Travel + _plan.Papers));
            stack.Fact("If it goes as expected", CareerText.Profit(_plan.Expected), _plan.Expected > 0 ? CareerTheme.Green : (Color?) null);
            bool tight = _plan.MaxLoss > _plan.Available;
            stack.Fact("Costs set aside", CareerApp.Money(_plan.MaxLoss) + (tight ? " of " + CareerApp.Money(_plan.Available) : ""), tight ? CareerTheme.Amber : (Color?) null);
            if (_promoter) stack.Small("With promoters where they'll back you.");
            if (_plan.Stops.Count < BandCareer.Sim.Career.TourMinDates) stack.Body("A tour needs at least two dates.", CareerTheme.Amber);
            if (_plan.Problem != null) stack.Body(_plan.Problem, CareerTheme.Amber);

            if (SelectedStop is int i && i < _plan.Stops.Count)
            {
                var stop = _plan.Stops[i];
                stack.Space(16f).Heading(stop.City.Name + " · " + CareerApp.ShortDate(stop.Date));
                if (stop.Problem != null)
                {
                    stack.Body(stop.Problem, CareerTheme.Amber);
                    if (stop.PapersRule?.Note != null) stack.Small(stop.PapersRule.Note);
                    return;
                }

                stack.Fact("Venue", stop.Venue.Name + (stop.Choices.Count > 1 ? " (" + (stop.Choices.Count - 1) + " more would have you)" : ""));
                var world = CareerApp.World;
                bool last = i == _plan.Stops.Count - 1;
                if (world.FlyBetween(i == 0 ? world.City : _plan.Stops[i - 1].City, stop.City))
                    stack.Fact("Getting there", "A flight" + (last && world.AirLand(stop.City) ? ", and the flight home after" : last ? ", then home" : ""));
                else
                    stack.Fact("The drive", CareerText.Number((int) (stop.DriveKm / 10) * 10) + " km"
                                            + (last ? world.AirLand(stop.City) ? ", then the flight home" : ", then home" : ""));
                if (stop.PapersRule != null) stack.Fact("Papers", CareerApp.Papers(stop.PapersRule));
                if (CareerApp.Exchange(stop.City.Country, stop.Date) is string money) stack.Fact("Their money", money);
                var estimate = stop.Answer.Estimate;
                stack.Fact("Expected crowd", CareerText.CrowdOf(estimate.ExpectedAttendance, stop.Venue.Capacity));
                stack.Fact("If it goes as expected", CareerText.Profit(estimate.Expected), estimate.Expected > 0 ? CareerTheme.Green : (Color?) null);
                if (stop.PapersRule?.Note != null) stack.Small(stop.PapersRule.Note);
            }
            else if (SelectedCity is CityDef c)
            {
                stack.Space(16f).Heading("Add " + c.Name);
                stack.Small("It would be the " + Ordinal(_route.Count + 1) + " date.");
            }
        }

        /// <summary>
        /// The tour on its map: home, then each date in order joined by the road, numbered; the city picked in the list ringed,
        /// and a city that could be added next shown where it is, joined faintly to the last date.
        /// </summary>
        private void Route(CareerStack stack)
        {
            var world = CareerApp.World;
            var stops = _plan?.Stops.Select(x => x.City).ToList() ?? new List<CityDef>();
            var candidate = SelectedCity;
            var shown = new List<CityDef>(stops) { world.City };
            if (candidate != null) shown.Add(candidate);
            var area = CareerMap.For(stops.Count > 0 ? stops.Concat(candidate == null ? Enumerable.Empty<CityDef>() : new[] { candidate }) : shown);
            const float height = 300f;
            var box = stack.Box(height);
            float width = CareerTheme.DetailTextWidth;
            area = CareerMap.Around(area, shown, width, height);
            Ui.Box(box, "Sea", new Color(0f, 0f, 0f, 0.18f), 10f).rectTransform.Fill();
            box.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();
            var project = CareerMap.Draw(box, area, width, height, 26f);
            bool On(CityDef c) => area.Has(c);
            // Where the fans are, faintly, so the route can go to them.
            var fans = world.AllCities.Where(On).Select(c => (city: c, fans: MapScreen.Fans(c))).Where(x => x.fans >= 1).ToList();
            double most = fans.Count == 0 ? 1 : fans.Max(x => x.fans);
            foreach (var (city, n) in fans.OrderBy(x => x.fans))
            {
                float share = (float) Math.Sqrt(n / most);
                var heat = CareerTheme.FansColor;
                heat.a = 0.15f + 0.4f * share;
                CareerMap.Heat(box, CareerMap.At(project, city), 30f + 120f * share, heat);
            }

            var home = world.City;
            Vector2? last = On(home) ? CareerMap.At(project, home) : (Vector2?) null;
            var road = CareerTheme.LiveColor;
            foreach (var c in stops)
            {
                if (!On(c)) continue;
                var at = CareerMap.At(project, c);
                if (last != null) CareerMap.Line(box, last.Value, at, road, 4f);
                last = at;
            }

            if (candidate != null && On(candidate) && last != null)
            {
                var faint = CareerTheme.Pink;
                faint.a = 0.5f;
                CareerMap.Line(box, last.Value, CareerMap.At(project, candidate), faint, 3f);
            }

            if (On(home)) CareerMap.Dot(box, CareerMap.At(project, home), 16f, CareerTheme.Cyan, 18f);
            int picked = SelectedStop ?? -1;
            for (int i = 0; i < stops.Count; i++)
            {
                if (!On(stops[i])) continue;
                var stop = _plan.Stops[i];
                CareerMap.Stop(box, CareerMap.At(project, stops[i]), i + 1, stop.Problem != null ? CareerTheme.Amber : road, 30f, i == picked);
            }

            if (candidate != null && On(candidate))
            {
                var at = CareerMap.At(project, candidate);
                CareerMap.Dot(box, at, 16f, CareerTheme.Pink, 16f);
                // On the side away from the route, so it doesn't sit on the numbered stops.
                bool away = last != null && last.Value.x > at.x;
                CareerMap.Label(box, at, 14f, candidate.Name, CareerTheme.Pink, width, away);
            }
        }

        private static string Ordinal(int n)
        {
            string[] words = { "", "first", "second", "third", "fourth", "fifth", "sixth", "seventh", "eighth", "ninth", "tenth", "eleventh", "twelfth", "thirteenth", "fourteenth" };
            return n < words.Length ? words[n] : "next";
        }
    }
}
