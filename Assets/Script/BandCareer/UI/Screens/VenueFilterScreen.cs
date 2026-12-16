using System;
using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;
using UnityEngine;
using YARG.Core.Input;

namespace BandCareer.Game.UI
{
    /// <summary>Narrows the venue list down: by what they'd say, size, audience or area.</summary>
    public sealed class VenueFilterScreen : CareerScreen
    {
        private readonly string _current;
        private readonly Action<VenueFilter> _picked;
        private CareerList _list;

        public override string Title => "Which venues";
        public override string Eyebrow => "Live";

        public VenueFilterScreen(string current, Action<VenueFilter> picked)
        {
            _current = current;
            _picked = picked;
        }

        protected override void Build(RectTransform body)
        {
            _list = new CareerList(Ui.Rect(body, "List").Column(0f, CareerTheme.ListWidth));
            var venues = CareerVenues.All;
            var world = CareerApp.World;
            var state = CareerApp.State;
            var items = new List<ListItem>();

            void Add(VenueFilter filter)
            {
                int count = venues.Count(filter.Includes);
                if (count > 0 || filter.Key == _current) items.Add(new ListItem { Key = filter.Key, Title = filter.Name, Right = CareerText.Number(count), Data = filter });
            }

            items.Add(ListItem.Heading("The band", "Venues"));
            Add(VenueFilter.Everything);
            Add(new VenueFilter("yes", "Would book the band", v => v.Accepts));
            Add(new VenueFilter("money", "The band can cover the costs", v => v.Estimate != null && v.Estimate.Affordable));
            Add(new VenueFilter("never", "Never played", v => state.Gigs.All(g => g.VenueId != v.Venue.Id)));
            Add(new VenueFilter("been", "Played before", v => state.Gigs.Any(g => g.VenueId == v.Venue.Id)));

            items.Add(ListItem.Heading("Size"));
            foreach (var size in venues.GroupBy(v => v.Venue.Tier).OrderBy(g => g.Key))
            {
                int tier = size.Key;
                Add(new VenueFilter("size" + tier, "Holds " + CareerText.Number(size.Min(v => v.Venue.Capacity)) + " to " + CareerText.Number(size.Max(v => v.Venue.Capacity)), v => v.Venue.Tier == tier));
            }

            items.Add(ListItem.Heading("Audience"));
            foreach (string scene in venues.SelectMany(v => v.Venue.Scenes.Where(s => s.Value > 0).Select(s => s.Key)).Distinct().OrderBy(s => world.Scene(s).Name))
                Add(new VenueFilter("scene" + scene, world.Scene(scene).Name, v => v.Venue.Share(scene) > 0));

            items.Add(ListItem.Heading("Area"));
            foreach (string area in venues.Select(v => v.Venue.Area).Distinct().OrderBy(a => a))
                Add(new VenueFilter("area" + area, area, v => v.Venue.Area == area));

            _list.SetItems(items, _current);
            _list.Confirmed += Pick;
        }

        public override IEnumerable<CareerButton> Buttons()
        {
            yield return new CareerButton(MenuAction.Green, "ShowThese", Pick);
            yield return new CareerButton(MenuAction.Left, "Section", () => _list.JumpSection(-1));
            yield return new CareerButton(MenuAction.Right, "Section", () => _list.JumpSection(1));
        }

        public override void Move(int step, bool repeat) => _list.Move(step, repeat);
        public override void Tick() => _list?.Tick();

        private void Pick()
        {
            var filter = _list.Selected?.Data as VenueFilter;
            if (filter == null) return;
            Host.Back();
            _picked(filter);
        }
    }
}
