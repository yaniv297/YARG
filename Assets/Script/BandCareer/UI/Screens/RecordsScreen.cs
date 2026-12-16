using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BandCareer.Sim;
using UnityEngine;
using YARG.Core.Input;
using YARG.Menu.Persistent;

namespace BandCareer.Game.UI
{
    /// <summary>The band's records: what's recorded and still to come, and everything that's out.</summary>
    public sealed class RecordsScreen : CareerScreen
    {
        private const string RecordKey = "record";
        private const int SmallChartWeeks = 12;

        private string _selected;
        private CareerList _list;
        private RectTransform _detail;
        private CareerMedia _media;

        public override CareerTab Tab => CareerTab.Records;
        public override string Eyebrow => "Records";

        private Recording Selected => _list?.Selected?.Data as Recording;

        public void Select(int recordingId) => _selected = Key(recordingId);

        private static string Key(int recordingId) => recordingId.ToString(CultureInfo.InvariantCulture);

        protected override void Build(RectTransform body)
        {
            _media = new CareerMedia();
            _list = new CareerList(Ui.Rect(body, "List").Column(0f, CareerTheme.ListWidth));
            _detail = Ui.DetailPanel(body);
            var state = CareerApp.State;

            var items = new List<ListItem>
            {
                new ListItem { Key = RecordKey, Title = "+ Record a single", TitleColor = CareerTheme.Green, Right = "from " + CareerApp.Money(Cheapest()) + " a song" },
            };

            var coming = new List<ListItem>();
            foreach (var release in state.Releases.Where(r => r.Kind == ReleaseKind.Single && r.Date > state.Today).OrderBy(r => r.Date).ThenBy(r => r.Id))
                AddSingle(coming, release, r => (CareerRecords.InDays(release.Date), "Out " + release.Date.Calendar.ToString("ddd d MMM", CultureInfo.InvariantCulture), CareerTheme.Amber));
            foreach (var r in state.Recordings.Where(r => r.ReleasedOn == null).OrderByDescending(r => r.RecordedOn).ThenBy(r => r.Id))
                coming.Add(Row(r, "Recorded " + CareerApp.ShortDate(r.RecordedOn), null, "No date yet", CareerTheme.Muted));
            if (coming.Count > 0) items.Add(ListItem.Heading("Still to come"));
            items.AddRange(coming);

            items.Add(ListItem.Heading("Out now", "Listens"));
            int before = items.Count;
            foreach (var release in state.Releases.Where(r => r.Kind == ReleaseKind.Single && r.Date <= state.Today).OrderByDescending(r => r.Date).ThenByDescending(r => r.Id))
            {
                AddSingle(items, release, r =>
                {
                    var status = CareerRecords.Status(r);
                    return (CareerRecords.Weekly(r), status?.text, status?.color ?? CareerTheme.Muted);
                });
            }

            if (items.Count == before) items[before - 1] = ListItem.Heading("Nothing out yet");

            _list.SetItems(items, _selected);
            _list.SelectionChanged += ShowDetail;
            _list.Confirmed += Open;
            ShowDetail();
        }

        public override void Detach()
        {
            _media?.Dispose();
            _media = null;
            base.Detach();
        }

        private delegate (string right, string tag, Color color) Columns(Recording r);

        private static void AddSingle(List<ListItem> items, Release release, Columns columns)
        {
            var a = CareerRecords.Recording(release.ASide);
            var b = release.BSide == null ? null : CareerRecords.Recording(release.BSide.Value);
            var (right, tag, color) = columns(a);
            string date = "Single, " + release.Date.Calendar.ToString("d MMMM", CultureInfo.InvariantCulture) + ", Year " + release.Date.Year;
            items.Add(Row(a, CareerRecords.IsOut(a) ? date + " · " + CareerRecords.Popularity(a.SongKey) : date, right, tag, color));
            if (b == null) return;
            (right, tag, color) = columns(b);
            items.Add(Row(b, "B-side of " + CareerRecords.Song(a).Title + (CareerRecords.IsOut(b) ? " · " + CareerRecords.Popularity(b.SongKey) : ""), right, tag, color, true));
        }

        private static ListItem Row(Recording r, string sub, string right, string tag, Color color, bool inset = false) => new ListItem
        {
            Key = Key(r.Id), Data = r, Title = CareerRecords.Song(r).Title, Sub = sub, Right = right, Tag = tag, TagColor = color,
            RightColor = CareerRecords.IsOut(r) ? CareerRecords.TrendColor(r) : (Color?) null, Indent = inset ? 34f : 0f,
        };

        // ---- Buttons ----

        public override IEnumerable<CareerButton> Buttons()
        {
            if (Selected == null)
            {
                yield return new CareerButton(MenuAction.Green, "RecordSingle", Record);
                yield break;
            }

            if (Selected.ReleasedOn == null) yield return new CareerButton(MenuAction.Green, "ChooseDate", Open);
            else yield return new CareerButton(MenuAction.Green, "SongPage", Open);
            yield return new CareerButton(MenuAction.Yellow, "RecordSingle", Record);
            if (Selected.ReleasedOn != null) yield return new CareerButton(MenuAction.Blue, "Promote", () => Host.Go(new PromoteScreen(Selected.Id)));
            yield return new CareerButton(MenuAction.Orange, _media?.Playing != null ? "StopPreview" : "Preview", () => _media.Toggle(CareerApp.Song(Selected.SongKey)));
        }

        public override void Move(int step, bool repeat) => _list.Move(step, repeat);
        public override void Tick() => _list?.Tick();
        public override void Back() => Host.GoTab(CareerTab.Home);

        private void Open()
        {
            if (Selected == null) Record();
            else if (Selected.ReleasedOn == null) Host.Go(ReleaseDateScreen.ForRecording(Selected.Id));
            else Host.Go(new SongPageScreen(Selected.Id));
        }

        private void Record()
        {
            string problem = WhyNot();
            if (problem != null)
            {
                _selected = RecordKey;
                Redraw();
                ToastManager.ToastWarning(problem);
                return;
            }

            Host.Go(new RecordPickScreen(null));
        }

        // ---- What recording takes ----

        private static IEnumerable<string> Unrecorded() =>
            CareerApp.State.Repertoire.Keys.Where(k => CareerRecords.RecordingOf(k) == null);

        private static int Cheapest() =>
            Unrecorded().Select(k => CareerApp.Career.RecordingCost(CareerApp.State, k, StudioLevel.Home)).DefaultIfEmpty(CareerApp.World.Tuning.Money.StudioPricePerSong[0]).Min();

        /// <summary>Why the band can't record today, or null.</summary>
        private static string WhyNot()
        {
            var state = CareerApp.State;
            if (!Unrecorded().Any()) return "Every song the band has is already recorded.";
            var days = Studio.Check(state, CareerApp.World.Tuning.Release.StudioDays);
            if (!days.Free) return Studio.Refusal(state, days, "single");
            int free = Money.Available(state), cost = Cheapest();
            return free < cost ? "Recording starts at " + CareerApp.Money(cost) + " a song, and the band has " + CareerApp.Money(free) + " to spend." : null;
        }

        // ---- Detail ----

        private void ShowDetail()
        {
            _selected = _list.Selected?.Key;
            _media.Stop();
            Ui.Clear(_detail);
            var stack = new CareerStack(_detail, CareerTheme.PanelPadding, 36f, CareerTheme.DetailTextWidth);
            var r = Selected;
            if (r == null)
            {
                ShowRecord(stack);
                return;
            }

            var single = CareerRecords.Single(r);
            bool isOut = CareerRecords.IsOut(r);
            string when = r.ReleasedOn == null ? "No release date" : (isOut ? "Out " : "Comes out ") + CareerApp.ShortDate(r.ReleasedOn.Value) + (isOut ? ", Year " + r.ReleasedOn.Value.Year : "");
            SongCard.Draw(_detail, stack, _media, CareerRecords.Song(r), when, isOut ? CareerTheme.Green : CareerTheme.Amber);

            if (isOut)
            {
                if (r.WeeklyListens.Count > 0)
                {
                    const float height = 150f;
                    CareerChart.Small(_detail, r, CareerTheme.PanelPadding, stack.Y, CareerTheme.DetailTextWidth, height, SmallChartWeeks);
                    stack.Space(height + 10f).Small("Listens, the last " + SmallChartWeeks + " weeks").Space(6f);
                }

                stack.Fact("This week", CareerRecords.ThisWeek(r), CareerRecords.TrendColor(r));
                stack.Fact("All told", CareerRecords.AllTold(r));
                stack.Fact("Fans won", CareerRecords.FansWon(r));
                stack.Fact("Popularity", CareerRecords.Popularity(r.SongKey));
                stack.Fact("Among the fans", Words.StandingWords(CareerApp.Career.Standing(CareerApp.State, r.SongKey)));
            }
            else
            {
                if (single != null) stack.Fact(CareerRecords.IsBSide(r) ? "A-side" : "B-side", CareerRecords.OtherSide(r) is Recording other ? CareerRecords.Song(other).Title : "None");
                stack.Fact("Recorded", CareerText.DateAndYear(r.RecordedOn));
                stack.Fact("Where", CareerRecords.Studio(r.Studio));
                stack.Fact("The take", CareerRecords.Take(r));
                if (!CareerApp.State.Repertoire[r.SongKey].Debuted) stack.Fact("Played live", "Not yet");
                if (single == null) stack.Fact("Could come out", CareerApp.ShortDate(CareerApp.Career.EarliestRelease(CareerApp.State, r.Id)));
            }

            var now = CareerRecords.GoingOn(r).ToList();
            if (now.Count == 0) return;
            stack.Space(12f).Eyebrow(isOut ? "Going on now" : "Booked for it");
            foreach (string line in now) stack.Body(line);
        }

        private static void ShowRecord(CareerStack stack)
        {
            var state = CareerApp.State;
            var tuning = CareerApp.World.Tuning;
            stack.Title("Record a single");
            string problem = WhyNot();
            if (problem != null) stack.Body(problem, CareerTheme.Amber).Space(6f);
            stack.Body("One song, or two with a B-side. It takes today and tomorrow, and the single can come out from the first Friday after " + tuning.Release.MinDaysToRelease + " days.");
            stack.Space(10f);
            var prices = tuning.Money.StudioPricePerSong;
            stack.Fact("At home", "about " + CareerApp.Money(prices[StudioMoney.Index(StudioLevel.Home)]) + " a song");
            stack.Fact("Basic studio", "about " + CareerApp.Money(prices[StudioMoney.Index(StudioLevel.Basic)]) + " a song");
            stack.Fact("Professional studio", "about " + CareerApp.Money(prices[StudioMoney.Index(StudioLevel.Professional)]) + " a song");
            stack.Fact("Money available", CareerApp.Money(Money.Available(state)));
            stack.Small("Some songs take more work to record than others, and cost more.");
        }
    }
}
