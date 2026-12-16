using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;
using UnityEngine;
using YARG.Core.Input;

namespace BandCareer.Game.UI
{
    /// <summary>Choosing the A-side of a single, then its B-side, from the songs the band hasn't recorded.</summary>
    public sealed class RecordPickScreen : CareerScreen
    {
        private const string NoneKey = "none";

        /// <summary>The A-side already picked; null while it's being picked.</summary>
        private readonly string _aSide;
        private string _selected;
        private CareerList _list;
        private RectTransform _detail;
        private CareerMedia _media;

        public override string Title => _aSide == null ? "Pick the A-side" : "Pick the B-side";
        public override string Eyebrow => _aSide == null ? "Record a single" : "Record a single · " + CareerApp.State.Repertoire[_aSide].Song.Title;

        public RecordPickScreen(string aSide) => _aSide = aSide;

        private RepertoireEntry Selected => _list?.Selected?.Data as RepertoireEntry;

        protected override void Build(RectTransform body)
        {
            _media = new CareerMedia();
            _list = new CareerList(Ui.Rect(body, "List").Column(0f, CareerTheme.ListWidth));
            _detail = Ui.DetailPanel(body);
            var career = CareerApp.Career;
            var state = CareerApp.State;
            var tuning = career.World.Tuning;

            var items = new List<ListItem>();
            if (_aSide != null) items.Add(new ListItem { Key = NoneKey, Title = "No B-side" });
            var songs = state.Repertoire.Values.Where(e => e.Song.Key != _aSide && CareerRecords.RecordingOf(e.Song.Key) == null).ToList();
            var ready = songs.Where(e => RepertoireRules.IsMastered(e, tuning)).OrderByDescending(e => career.Popularity(state, e.Song.Key)).ThenBy(e => e.Song.Title).ToList();
            if (ready.Count > 0) items.Add(ListItem.Heading("Ready to record · " + ready.Count, "Popularity"));
            items.AddRange(ready.Select(e => Row(e, CareerRecords.Popularity(e.Song.Key))));
            var learning = songs.Where(e => !RepertoireRules.IsMastered(e, tuning)).OrderByDescending(e => e.MasteryPoints).ThenBy(e => e.Song.Title).ToList();
            if (learning.Count > 0) items.Add(ListItem.Heading("Still learning · " + learning.Count, "Mastery"));
            items.AddRange(learning.Select(e => Row(e, e.MasteryPoints + " / " + tuning.Mastery.MasteredAt)));

            _list.SetItems(items, _selected);
            _list.SelectionChanged += ShowDetail;
            _list.Confirmed += Pick;
            ShowDetail();
        }

        private static ListItem Row(RepertoireEntry entry, string right) => new ListItem
        {
            Key = entry.Song.Key, Title = entry.Song.Title, Sub = entry.Song.Artist, Data = entry, Right = right,
            Tag = entry.Debuted ? null : "Not played live", TagColor = CareerTheme.Amber,
        };

        public override void Detach()
        {
            _media?.Dispose();
            _media = null;
            base.Detach();
        }

        public override IEnumerable<CareerButton> Buttons()
        {
            if (_list?.Selected != null) yield return new CareerButton(MenuAction.Green, Selected == null ? "NoBSide" : "PickSong", Pick);
            if (Selected != null)
                yield return new CareerButton(MenuAction.Orange, _media?.Playing != null ? "StopPreview" : "Preview", () => _media.Toggle(CareerApp.Song(Selected.Song.Key)));
        }

        public override void Move(int step, bool repeat) => _list.Move(step, repeat);
        public override void Tick() => _list?.Tick();

        private void Pick()
        {
            string key = Selected?.Song.Key;
            if (_aSide == null) Host.Go(new RecordPickScreen(key));
            else Host.Go(new StudioScreen(new StudioSession(_aSide, key)));
        }

        private void ShowDetail()
        {
            _selected = _list.Selected?.Key;
            _media.Stop();
            Ui.Clear(_detail);
            var stack = new CareerStack(_detail, CareerTheme.PanelPadding, 36f, CareerTheme.DetailTextWidth);
            var entry = Selected;
            var state = CareerApp.State;
            if (entry == null)
            {
                stack.Title("No B-side").Body(state.Repertoire[_aSide].Song.Title + " comes out on its own.");
                return;
            }

            var world = CareerApp.World;
            string key = entry.Song.Key;
            bool mastered = RepertoireRules.IsMastered(entry, world.Tuning);
            SongCard.Draw(_detail, stack, _media, entry.Song, mastered ? "Mastered" : "Learning", mastered ? CareerTheme.Green : CareerTheme.Amber);
            stack.Quote(Words.SongDescription(world, state, key));
            if (!mastered)
            {
                stack.Meter(entry.MasteryPoints / (float) world.Tuning.Mastery.MasteredAt, CareerTheme.Cyan, "Mastery " + entry.MasteryPoints + " of " + world.Tuning.Mastery.MasteredAt);
                stack.Body("Takes in the studio count as rehearsal. It's recorded once it's mastered.");
            }

            stack.Space(8f);
            state.Reputation.TryGetValue(key, out var reputation);
            int live = reputation == null ? 0 : reputation.TimesPlayedLive + reputation.TimesSimulated;
            stack.Fact("Played live", live == 0 ? "Not yet" : CareerText.Times(live));
            stack.Fact("Among the fans", Words.StandingWords(CareerApp.Career.Standing(state, key)));
            if (entry.BestPercent > 0) stack.Fact("Best performance", CareerText.Percent(entry.BestPercent) + (entry.FcCount > 0 ? " · full combo" : ""));
            foreach (var level in CareerRecords.Studios)
                stack.Fact(CareerRecords.Studio(level), CareerApp.Money(CareerApp.Career.RecordingCost(state, key, level)));
        }
    }
}
