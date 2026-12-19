using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;
using UnityEngine;
using YARG.Core.Input;

namespace BandCareer.Game.UI
{
    /// <summary>Picking the encore: any song the band plays that wasn't in tonight's set.</summary>
    public sealed class EncoreScreen : CareerScreen
    {
        private CareerList _list;

        public override string Title => "Encore";
        public override string Eyebrow => "Gig night";
        public override CareerMood Mood => CareerTheme.Stage;

        private RepertoireEntry Selected => _list?.Selected?.Data as RepertoireEntry;

        protected override void Build(RectTransform body)
        {
            _list = new CareerList(Ui.Rect(body, "List").Column(0f, CareerTheme.ListWidth));
            var night = CareerGig.Night;
            var items = new List<ListItem> { ListItem.Heading("One more song") };
            if (night != null)
            {
                items.AddRange(night.Before.Repertoire.Values
                    .Where(e => night.Songs.All(s => s.SongKey != e.Song.Key) && CareerApp.Song(e.Song.Key) != null)
                    .OrderBy(e => e.Song.Title)
                    .Select(e => new ListItem
                    {
                        Key = e.Song.Key, Data = e, Title = e.Song.Title, Sub = e.Song.Artist,
                        Tag = RepertoireRules.IsEligible(e, CareerApp.World.Tuning) ? "Can simulate" : null,
                    }));
            }

            _list.SetItems(items);
        }

        public override IEnumerable<CareerButton> Buttons()
        {
            if (!(Selected is RepertoireEntry entry)) yield break;
            yield return new CareerButton(MenuAction.Green, "PlayYourSong", () => Pick(SlotMode.Play));
            if (RepertoireRules.IsEligible(entry, CareerApp.World.Tuning))
                yield return new CareerButton(MenuAction.Yellow, "SimulateEncore", () => Pick(SlotMode.Sim));
        }

        public override void Move(int step, bool repeat) => _list.Move(step, repeat);
        public override void Tick() => _list?.Tick();

        private void Pick(SlotMode mode)
        {
            var entry = Selected;
            if (entry == null) return;
            Host.Back();
            CareerGig.Encore(entry.Song.Key, mode);
        }
    }
}
