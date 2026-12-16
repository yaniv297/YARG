using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BandCareer.Sim;
using UnityEngine;
using YARG.Core.Input;

namespace BandCareer.Game.UI
{
    /// <summary>The sets the band has played, latest first, to use one of them again.</summary>
    public sealed class EarlierSetScreen : CareerScreen
    {
        private readonly double _seconds;
        private readonly Action<List<SlotPlan>> _picked;
        private string _selected;
        private CareerList _list;
        private RectTransform _detail;

        public override string Title => "Sets from earlier gigs";
        public override string Eyebrow => "Live · Setlist";

        /// <param name="seconds">How long the set can be; whatever doesn't fit is left off its end.</param>
        /// <param name="picked">Called with the set, after this has closed.</param>
        public EarlierSetScreen(double seconds, Action<List<SlotPlan>> picked)
        {
            _seconds = seconds;
            _picked = picked;
        }

        private GigRecord Gig => _list?.Selected?.Data as GigRecord;

        protected override void Build(RectTransform body)
        {
            _list = new CareerList(Ui.Rect(body, "List").Column(0f, CareerTheme.ListWidth));
            _detail = Ui.DetailPanel(body);
            var items = CareerSets.Earlier().Select(g => new ListItem
            {
                Key = g.Id.ToString(CultureInfo.InvariantCulture), Data = g, Title = CareerApp.World.City.Venue(g.VenueId)?.Name ?? "A gig",
                Sub = CareerText.DateAndYear(g.Date), Right = CareerApp.Count(g.SongKeys.Count, "song"),
            }).ToList();
            _list.SetItems(items, _selected);
            _list.SelectionChanged += ShowDetail;
            _list.Confirmed += Pick;
            ShowDetail();
        }

        public override IEnumerable<CareerButton> Buttons()
        {
            if (Gig != null) yield return new CareerButton(MenuAction.Green, "UseThisSet", Pick);
        }

        public override void Move(int step, bool repeat) => _list.Move(step, repeat);
        public override void Tick() => _list?.Tick();

        private void Pick()
        {
            if (Gig == null) return;
            var set = CareerSets.From(Gig, _seconds);
            Host.Back();
            _picked(set);
        }

        private void ShowDetail()
        {
            _selected = _list.Selected?.Key;
            Ui.Clear(_detail);
            var gig = Gig;
            if (gig == null) return;
            var stack = new CareerStack(_detail, CareerTheme.PanelPadding, 36f, CareerTheme.DetailTextWidth);
            var set = CareerSets.From(gig, _seconds);
            stack.Eyebrow(CareerText.DateAndYear(gig.Date) + " · " + CareerText.Number(gig.Attendance) + " of " + CareerText.Number(gig.Capacity));
            stack.Title(_list.Selected.Title);
            stack.Body(CareerApp.Count(set.Count, "song") + ", " + CareerApp.Length(CareerSets.Seconds(set))).Space(6f);
            const int most = 13;
            for (int i = 0; i < set.Count && i < most; i++)
            {
                var song = CareerApp.State.Repertoire[set[i].SongKey].Song;
                stack.Fact(CareerAlbums.Numbered(i + 1, song.Title), CareerApp.Length(song.LengthSeconds)).Space(-9f);
            }

            if (set.Count > most) stack.Space(9f).Small("and " + (set.Count - most) + " more");
            int lost = gig.SongKeys.Count - set.Count;
            if (lost > 0) stack.Space(16f).Small(CareerApp.Count(lost, "song") + (lost == 1 ? " doesn't fit in the time there is." : " don't fit in the time there is."));
        }
    }
}
