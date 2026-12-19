using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;
using UnityEngine;
using YARG.Core.Input;
using YARG.Menu.Persistent;

namespace BandCareer.Game.UI
{
    /// <summary>Where to celebrate a new record: the places that would have the release show, biggest first.</summary>
    public sealed class ReleaseShowScreen : CareerScreen
    {
        private sealed class Place
        {
            public VenueDef Venue;
            public List<GameDate> Dates;
            public int At;
            public BookingAnswer Answer;
        }

        private readonly int _releaseId;
        private List<Place> _places;
        private string _selected;
        private CareerList _list;
        private RectTransform _detail;

        public ReleaseShowScreen(int releaseId) => _releaseId = releaseId;

        public override string Title => "The release show";
        public override string Eyebrow => CareerAlbums.Release(_releaseId).Title;

        private Place Selected => _list?.Selected?.Data as Place;

        // Asking changes nothing: the answer's new state is only kept when it's booked for real.
        private BookingAnswer Ask(string venueId, GameDate date) =>
            CareerApp.Career.RequestBooking(CareerApp.State, venueId, date, false, null, _releaseId).Value;

        private void Find()
        {
            _places = new List<Place>();
            foreach (var venue in CareerApp.World.City.Venues.OrderByDescending(v => v.Capacity))
            {
                var dates = CareerApp.Career.BookingDates(CareerApp.State, venue.Id);
                if (dates.Count == 0) continue;
                var answer = Ask(venue.Id, dates[0]);
                if (answer.Accepted) _places.Add(new Place { Venue = venue, Dates = dates, Answer = answer });
            }
        }

        protected override void Build(RectTransform body)
        {
            if (_places == null) Find();
            _list = new CareerList(Ui.Rect(body, "List").Column(0f, CareerTheme.ListWidth));
            _detail = Ui.DetailPanel(body);
            var items = new List<ListItem> { ListItem.Heading(_places.Count > 0 ? "Places that would have it" : "Nowhere will take it just now", "Holds") };
            items.AddRange(_places.Select(p => new ListItem
            {
                Key = p.Venue.Id, Data = p, Title = p.Venue.Name, Sub = CareerWho.Kind(p.Venue) + " · " + CareerApp.LongDate(p.Dates[p.At]),
                Right = CareerText.Number(p.Venue.Capacity),
            }));
            _list.SetItems(items, _selected);
            _list.SelectionChanged += ShowDetail;
            _list.Confirmed += Book;
            ShowDetail();
        }

        private void ShowDetail()
        {
            _selected = _list.Selected?.Key;
            Ui.Clear(_detail);
            var stack = new CareerStack(_detail, CareerTheme.PanelPadding, 36f, CareerTheme.DetailTextWidth);
            if (!(Selected is Place place))
            {
                stack.Body("No place has a free night it would give you. Try again in a week or two.", CareerTheme.Title);
                return;
            }

            stack.Eyebrow("Release show").Title(place.Venue.Name).Heading(CareerApp.LongDate(place.Dates[place.At])).Space(16f);
            int crowd = Mathf.Min(place.Venue.Capacity, Mathf.RoundToInt((float) (place.Answer.Forecast.Attendance * Career.ReleaseShowTurnout)));
            stack.Bar("Expected", CareerText.Number(crowd) + " of " + CareerText.Number(place.Venue.Capacity), crowd / (float) place.Venue.Capacity, CareerTheme.Cyan);
            stack.Body("More people than an ordinary night, a longer set, the new songs count as known, and more new fans.", CareerTheme.Title);
            stack.Space(8f).Small("One release show for each record. Left and right change the date.");
        }

        public override IEnumerable<CareerButton> Buttons()
        {
            if (Selected == null) yield break;
            yield return new CareerButton(MenuAction.Green, "ReleaseShow", Book);
            yield return new CareerButton(MenuAction.Left, "Date", () => Change(-1));
            yield return new CareerButton(MenuAction.Right, "Date", () => Change(1));
        }

        private void Change(int step)
        {
            var place = Selected;
            for (int at = place.At + step; at >= 0 && at < place.Dates.Count; at += step)
            {
                var answer = Ask(place.Venue.Id, place.Dates[at]);
                if (!answer.Accepted) continue;
                place.At = at;
                place.Answer = answer;
                Redraw();
                return;
            }
        }

        private void Book()
        {
            if (!(Selected is Place place)) return;
            var date = place.Dates[place.At];
            var answer = CareerApp.Save.Run("book", s => CareerApp.Career.RequestBooking(s, place.Venue.Id, date, false, null, _releaseId)).Value;
            if (answer.Accepted) ToastManager.ToastSuccess("The release show is booked: " + place.Venue.Name + ", " + CareerApp.LongDate(date) + ".");
            Host.Back();
        }

        public override void Move(int step, bool repeat) => _list.Move(step, repeat);
        public override void Tick() => _list?.Tick();
    }
}
