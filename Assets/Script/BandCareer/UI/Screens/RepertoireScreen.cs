using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BandCareer.Sim;
using UnityEngine;
using YARG.Core.Input;

namespace BandCareer.Game.UI
{
    /// <summary>The band's songs: what's mastered, what's being learned and what's new, each with its place in the career so far.</summary>
    public sealed class RepertoireScreen : CareerScreen
    {
        private string _selected;
        private CareerList _list;
        private RectTransform _detail;
        private CareerMedia _media;

        public override CareerTab Tab => CareerTab.Repertoire;
        public override string Eyebrow => "Repertoire";

        private RepertoireEntry Selected => _list?.Selected?.Data as RepertoireEntry;

        protected override void Build(RectTransform body)
        {
            _media = new CareerMedia();
            _list = new CareerList(Ui.Rect(body, "List").Column(0f, CareerTheme.ListWidth));
            _detail = Ui.DetailPanel(body);

            var career = CareerApp.Career;
            var tuning = career.World.Tuning;
            var state = CareerApp.State;
            var all = state.Repertoire.Values.ToList();
            var items = new List<ListItem>();

            var mastered = all.Where(e => RepertoireRules.IsMastered(e, tuning)).Select(e => (entry: e, popularity: career.Popularity(state, e.Song.Key)))
                .OrderByDescending(x => x.popularity).ThenBy(x => x.entry.Song.Title).ToList();
            Section(items, "Mastered", "Popularity", mastered.Select(x => Row(x.entry, CareerRecords.Popularity(x.entry.Song.Key))));

            var learning = all.Where(e => !RepertoireRules.IsMastered(e, tuning) && (e.MasteryPoints > 0 || e.Debuted))
                .OrderByDescending(e => e.MasteryPoints).ThenBy(e => e.Song.Title);
            Section(items, "Learning", "Mastery", learning.Select(e => Row(e, e.MasteryPoints + " / " + tuning.Mastery.MasteredAt)));

            var fresh = all.Where(e => e.MasteryPoints == 0 && !e.Debuted).OrderByDescending(e => e.AdoptedOn).ThenBy(e => e.Song.Title);
            Section(items, "New", null, fresh.Select(e => Row(e, null)));

            _list.SetItems(items, _selected);
            _list.SelectionChanged += ShowDetail;
            _list.Confirmed += Rehearse;
            ShowDetail();
        }

        public override void Detach()
        {
            _media?.Dispose();
            _media = null;
            base.Detach();
        }

        private static void Section(List<ListItem> items, string title, string column, IEnumerable<ListItem> rows)
        {
            var list = rows.ToList();
            if (list.Count == 0) return;
            items.Add(ListItem.Heading(title + " · " + list.Count, column));
            items.AddRange(list);
        }

        private static ListItem Row(RepertoireEntry entry, string right)
        {
            var record = CareerRecords.RecordingOf(entry.Song.Key);
            return new ListItem
            {
                Key = entry.Song.Key, Title = entry.Song.Title, Sub = entry.Song.Artist, Data = entry, Right = right,
                Tag = record != null ? RecordTag(record) : entry.Debuted ? null : "Not played live",
                TagColor = record != null && CareerRecords.IsOut(record) ? CareerTheme.Cyan : CareerTheme.Amber,
            };
        }

        private static string RecordTag(Recording r) =>
            r.ReleasedOn == null ? "Recorded" : !CareerRecords.IsOut(r) ? "Out " + r.ReleasedOn.Value.Calendar.ToString("d MMM", CultureInfo.InvariantCulture)
            : CareerRecords.IsBSide(r) ? "B-side" : CareerRecords.Single(r) != null ? "Single" : CareerAlbums.RecordsWith(r).Any(x => x.Kind == ReleaseKind.Album) ? "Album" : "EP";

        public override IEnumerable<CareerButton> Buttons()
        {
            if (Selected != null) yield return new CareerButton(MenuAction.Green, "Rehearse", Rehearse);
            yield return new CareerButton(MenuAction.Yellow, "AddMaterial", Add);
            if (Selected != null && CareerRecords.RecordingOf(Selected.Song.Key) is Recording record)
                yield return new CareerButton(MenuAction.Blue, "RecordPage", () => Host.Go(new SongPageScreen(record.Id)));
            if (Selected != null)
                yield return new CareerButton(MenuAction.Orange, _media?.Playing != null ? "StopPreview" : "Preview", () => _media.Toggle(CareerApp.Song(Selected.Song.Key)));
        }

        public override Breakdown Numbers() => Selected == null ? null : DesignerScreen.Song(Selected.Song.Key);

        public override void Move(int step, bool repeat) => _list.Move(step, repeat);
        public override void Tick() => _list?.Tick();
        public override void Back() => Host.GoTab(CareerTab.Home);

        private void Rehearse()
        {
            if (Selected == null) return;
            _media.Stop();
            CareerRehearsal.Start(Selected.Song.Key);
        }

        private void Add()
        {
            Host.Go(new SongPickerScreen("Add a song", CareerApp.State.Repertoire.Keys, "In the repertoire", song =>
            {
                CareerApp.Save.Run("adopt", s => CareerApp.Career.Adopt(s, song));
                _selected = song.Key;
            }));
        }

        private void ShowDetail()
        {
            _selected = _list.Selected?.Key;
            _media.Stop();
            Ui.Clear(_detail);
            var stack = new CareerStack(_detail, CareerTheme.PanelPadding, 36f, CareerTheme.DetailTextWidth);
            var entry = Selected;
            if (entry == null)
            {
                stack.Title("No songs yet");
                return;
            }

            var career = CareerApp.Career;
            var world = career.World;
            var state = CareerApp.State;
            string key = entry.Song.Key;
            bool mastered = RepertoireRules.IsMastered(entry, world.Tuning);
            SongCard.Draw(_detail, stack, _media, entry.Song, mastered ? "Mastered" : entry.MasteryPoints > 0 || entry.Debuted ? "Learning" : "New",
                mastered ? CareerTheme.Green : CareerTheme.Amber);

            var take = CareerRehearsal.Last;
            if (take != null && take.SongKey == key) stack.Body(TakeWords(take), CareerTheme.Cyan).Space(8f);

            stack.Quote(Words.SongDescription(world, state, key));
            if (!mastered) stack.Meter(entry.MasteryPoints / (float) world.Tuning.Mastery.MasteredAt, CareerTheme.Cyan, "Mastery " + entry.MasteryPoints + " of " + world.Tuning.Mastery.MasteredAt);
            stack.Space(10f);

            state.Reputation.TryGetValue(key, out var reputation);
            int live = reputation == null ? 0 : reputation.TimesPlayedLive + reputation.TimesSimulated;
            var record = CareerRecords.RecordingOf(key);
            bool isOut = record != null && CareerRecords.IsOut(record);
            if (record != null)
                stack.Fact("Record", record.ReleasedOn == null ? "Recorded, no date yet" : (isOut ? "Out " : "Comes out ") + CareerText.DateAndYear(record.ReleasedOn.Value));
            if (isOut) stack.Fact("This week", CareerRecords.ThisWeek(record), CareerRecords.TrendColor(record));
            if (live > 0 || isOut)
            {
                stack.Fact("Popularity", CareerRecords.Popularity(key));
                stack.Fact("Among the fans", Words.StandingWords(career.Standing(state, key)));
            }

            stack.Fact("Played live", live == 0 ? "Not yet" : CareerText.Times(live));
            if (entry.DebutOn != null) stack.Fact("First played", CareerText.DateAndYear(entry.DebutOn.Value));
            var last = state.Gigs.LastOrDefault(g => CareerRecords.WasPlayed(g, key));
            if (last != null) stack.Fact("Last played", CareerText.DateAndYear(last.Date) + ", " + (world.City.Venue(last.VenueId)?.Name ?? "elsewhere"));
            if (entry.BestPercent > 0) stack.Fact("Best performance", CareerText.Percent(entry.BestPercent) + (entry.FcCount > 0 ? " · full combo" : ""));
            if (reputation?.TimesSungBack > 0) stack.Fact("Sung back", CareerText.Times(reputation.TimesSungBack));
        }

        /// <summary>The rehearsal that has just finished, in one line.</summary>
        private static string TakeWords(CareerRehearsal.Take take)
        {
            string played = take.FullCombo ? "full combo" : CareerText.Percent(take.Percent);
            switch (take.Line.Outcome)
            {
                case SlotOutcome.Performed:
                    return "Just rehearsed: " + played + ", +" + take.Line.PointsGained + " mastery." + (take.Line.Mastered ? " It's mastered." : "");
                case SlotOutcome.Rough: return "Just rehearsed: it fell apart on the way. No mastery this time.";
                case SlotOutcome.Slowed: return "Just rehearsed: " + played + ", slowed down. Mastery only counts at full speed.";
                default: return "Just rehearsed, with nobody but bots playing. It doesn't count.";
            }
        }
    }
}
