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
        private const string NoneKey = "none", ArrangeKey = "arrange";

        private static readonly Arrangement<RepertoireEntry> _arrangement = RepertoireScreen.NewArrangement("Ready and best known");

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
            var order = _arrangement.Order;
            bool own = order.Shows != null;
            var songs = _arrangement.Apply(Songs());
            if (Songs().Count > 1) items.Add(_arrangement.Row(ArrangeKey));
            var ready = songs.Where(e => RepertoireRules.IsMastered(e, tuning)).ToList();
            if (!own) ready = ready.OrderByDescending(e => career.Popularity(state, e.Song.Key)).ThenBy(e => e.Song.Title).ToList();
            if (ready.Count > 0) items.Add(ListItem.Heading("Ready to record · " + ready.Count, own ? order.Column : "Popularity"));
            items.AddRange(ready.Select(e => Row(e, own ? order.Shows(e) : CareerRecords.Popularity(e.Song.Key))));
            var learning = songs.Where(e => !RepertoireRules.IsMastered(e, tuning)).ToList();
            if (!own) learning = learning.OrderByDescending(e => e.MasteryPoints).ThenBy(e => e.Song.Title).ToList();
            if (learning.Count > 0) items.Add(ListItem.Heading("Still learning · " + learning.Count, own ? order.Column : "Mastery"));
            items.AddRange(learning.Select(e => Row(e, own ? order.Shows(e) : e.MasteryPoints + " / " + tuning.Mastery.MasteredAt)));

            // It opens on a song, with the sorting a step above.
            _list.SetItems(items, _selected ?? (_aSide != null ? NoneKey : items.FirstOrDefault(i => i.Data != null)?.Key));
            _list.SelectionChanged += ShowDetail;
            _list.Confirmed += Pick;
            ShowDetail();
        }

        /// <summary>The songs there are to choose from, before any filter.</summary>
        private List<RepertoireEntry> Songs() =>
            CareerApp.State.Repertoire.Values.Where(e => e.Song.Key != _aSide && CareerRecords.RecordingOf(e.Song.Key) == null).ToList();

        private bool OnArrange => _list?.Selected?.Key == ArrangeKey;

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
            if (_list?.Selected != null) yield return new CareerButton(MenuAction.Green, OnArrange ? "SortOrFilter" : Selected == null ? "NoBSide" : "PickSong", Pick);
            if (Selected != null)
                yield return new CareerButton(MenuAction.Orange, _media?.Playing != null ? "StopPreview" : "Preview", () => _media.Toggle(CareerApp.Song(Selected.Song.Key)));
        }

        public override void Move(int step, bool repeat) => _list.Move(step, repeat);
        public override void Tick() => _list?.Tick();

        private void Pick()
        {
            if (OnArrange)
            {
                // The list opens on its first song again, whatever is in it then.
                _selected = null;
                _arrangement.Choose(Host, Title, Songs(), "Songs");
                return;
            }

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
            if (OnArrange)
            {
                stack.Title("Sort or filter").Body("The songs the band hasn't recorded, in another order or only some of them.");
                stack.Fact("Sorted by", _arrangement.Order.Name).Fact("Showing", _arrangement.Filter.Name);
                return;
            }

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
