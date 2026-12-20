using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BandCareer.Sim;
using UnityEngine;
using YARG.Core.Input;
using YARG.Menu.Persistent;

namespace BandCareer.Game.UI
{
    /// <summary>The festivals: when each is next, how big, who goes, applying to the small ones, and the band's history there.</summary>
    public sealed class FestivalsScreen : CareerScreen
    {
        private CareerList _list;
        private RectTransform _detail;
        private string _selected;

        public override CareerTab Tab => CareerTab.Live;
        public override string Eyebrow => "Live · Festivals";

        private FestivalDef Selected => _list?.Selected?.Data as FestivalDef;

        protected override void Build(RectTransform body)
        {
            _list = new CareerList(Ui.Rect(body, "List").Column(0f, CareerTheme.ListWidth));
            _detail = Ui.DetailPanel(body);
            var career = CareerApp.Career;
            var state = CareerApp.State;
            var items = new List<ListItem>();
            string month = null;
            foreach (var (f, e) in CareerApp.World.Festivals.Select(f => (f, e: career.NextEdition(state, f.Id))).Where(x => x.e != null)
                         .OrderBy(x => x.e.First.Day).ThenBy(x => x.f.Name))
            {
                string m = e.First.Calendar.ToString("MMMM yyyy", CultureInfo.InvariantCulture);
                if (m != month) items.Add(ListItem.Heading(m, "You"));
                month = m;
                items.Add(new ListItem
                {
                    Key = f.Id, Data = f, Title = f.Name,
                    Sub = Dates(e) + " · " + Place(f) + " · " + CareerText.Number(f.DailyAttendance) + " a day",
                    Right = Status(f, e),
                    TitleColor = state.Bookings.Any(b => b.Festival == f.Id && b.Status == BookingStatus.Booked) ? CareerTheme.Green : (Color?) null,
                });
            }

            _list.SetItems(items, _selected);
            _list.SelectionChanged += ShowDetail;
            _list.Confirmed += Lineup;
            ShowDetail();
        }

        /// <summary>The town it's in, and the country when it's abroad.</summary>
        private static string Place(FestivalDef f)
        {
            string place = f.Place ?? f.Region;
            var world = CareerApp.World;
            return f.Site != null && world.Abroad(f.Site) ? place + ", " + BandCareer.Sim.World.CountryName(f.Country) : place;
        }

        private static string Dates(FestivalEdition e) =>
            e.Days == 1 ? CareerApp.ShortDate(e.First) : CareerApp.ShortDate(e.First) + " to " + e.Last.Calendar.ToString("ddd d", CultureInfo.InvariantCulture);

        private static string Status(FestivalDef f, FestivalEdition e)
        {
            var state = CareerApp.State;
            if (state.Bookings.Any(b => b.Festival == f.Id && b.Status == BookingStatus.Booked)) return "Playing";
            if (CareerApp.Career.FestivalOffer(state, f.Id) != null) return "Asked you";
            var app = CareerApp.Career.ApplicationFor(state, f.Id, e.Year);
            if (app?.Status == ApplicationStatus.Pending) return "Applied";
            if (app?.Status == ApplicationStatus.Declined) return "Not this year";
            if (CareerApp.Career.CantApply(state, f.Id) == null) return "Apply";
            int played = state.FestivalHistory.Count(h => h.FestivalId == f.Id);
            return played > 0 ? "Played " + played + (played == 1 ? " time" : " times") : "";
        }

        private void ShowDetail()
        {
            _selected = _list.Selected?.Key;
            Ui.Clear(_detail);
            if (!(Selected is FestivalDef f)) return;
            var career = CareerApp.Career;
            var state = CareerApp.State;
            var world = CareerApp.World;
            var e = career.NextEdition(state, f.Id);
            var stack = new CareerStack(_detail, CareerTheme.PanelPadding, 36f, CareerTheme.DetailTextWidth);
            stack.Eyebrow(f.Region ?? "").Title(f.Name);
            if (!string.IsNullOrEmpty(f.Identity)) stack.Body(f.Identity, CareerTheme.Bright).Space(4f);
            stack.Fact("Next", e == null ? "Not running" : Dates(e) + ", " + e.First.Calendar.Year);
            double km = world.RoadKm(f.Site);
            stack.Fact("Where", Place(f) + (km < 30 ? "" : ", " + CareerText.Number((int) (km / 10) * 10) + " km away"));
            var papers = e == null || f.Stages.Count == 0 ? null : world.Papers(f.Stages[0].Venue, e.First);
            if (papers != null) stack.Fact("Papers", CareerApp.Papers(papers));
            stack.Fact("Size", CareerText.Number(f.DailyAttendance) + " a day, " + f.Stages.Count + (f.Stages.Count == 1 ? " stage" : " stages"));
            if (f.Vibes.Count > 0) stack.Chips(f.Vibes.Select(v => (v.Replace('_', ' '), CareerTheme.Cyan)));

            double fit = career.FitToFestival(state, f);
            stack.Fact("Your crowd here", fit >= 0.7 ? "Right up their street" : fit >= 0.45 ? "Some of them would like you" : "Not really their thing");
            var booked = state.Bookings.FirstOrDefault(b => b.Festival == f.Id && b.Status == BookingStatus.Booked);
            if (booked != null)
                stack.Space(8f).Heading("You're on", CareerTheme.Green).Body(world.City.Find(booked.VenueId).Name.Split(',')[0] + ", " + CareerApp.LongDate(booked.Date) + ".");
            else
            {
                string why = career.CantApply(state, f.Id);
                var app = e == null ? null : career.ApplicationFor(state, f.Id, e.Year);
                if (app?.Status == ApplicationStatus.Declined && app.Reason != null) stack.Space(8f).Heading("Not this year", CareerTheme.Amber).Body(app.Reason);
                else if (why == null) stack.Space(8f).Body("Applications are open. They answer in a fortnight.", CareerTheme.Green);
                else stack.Space(8f).Small(why);
            }

            var history = state.FestivalHistory.Where(h => h.FestivalId == f.Id).OrderBy(h => h.Date.Day).ToList();
            if (history.Count > 0)
            {
                stack.Space(8f).Eyebrow("Your sets here");
                foreach (var h in history)
                    stack.Fact(h.Year.ToString(CultureInfo.InvariantCulture), (f.Stage(h.StageId)?.Name ?? "") + ", " + CareerText.Crowd(h.Attendance, h.Capacity));
            }

            if (papers?.Note != null) stack.Space(6f).Small(papers.Note);

            stack.Space(8f).Eyebrow("Who goes");
            double most = f.SceneMix.Values.DefaultIfEmpty(1).Max();
            foreach (var kv in f.SceneMix.OrderByDescending(k => k.Value))
            {
                var scene = world.Scenes.FirstOrDefault(x => x.Id == kv.Key);
                if (scene != null && kv.Value > 0) stack.Bar(scene.Name, "", (float) (kv.Value / most), CareerWho.Genre(kv.Key));
            }
        }

        public override IEnumerable<CareerButton> Buttons()
        {
            if (!(Selected is FestivalDef f)) yield break;
            yield return new CareerButton(MenuAction.Green, "Lineup", Lineup);
            if (CareerApp.Career.FestivalOffer(CareerApp.State, f.Id) is RoadOffer asked) yield return new CareerButton(MenuAction.Yellow, "AnswerOffer", () => Host.Go(new RoadOfferScreen(asked.Id)));
            else if (CareerApp.Career.CantApply(CareerApp.State, f.Id) == null) yield return new CareerButton(MenuAction.Yellow, "ApplyFestival", Apply);
        }

        private void Lineup()
        {
            if (Selected is FestivalDef f && CareerApp.Career.NextEdition(CareerApp.State, f.Id) is FestivalEdition e) Host.Go(new PosterScreen(f.Id, e.Year));
        }

        private void Apply()
        {
            if (!(Selected is FestivalDef f) || CareerApp.Career.CantApply(CareerApp.State, f.Id) != null) return;
            CareerApp.Save.Run("festival", s => CareerApp.Career.ApplyToFestival(s, f.Id));
            ToastManager.ToastInformation("Applied. They'll let you know.");
            Redraw();
        }

        public override void Move(int step, bool repeat) => _list.Move(step, repeat);
        public override void Tick() => _list?.Tick();
    }
}
