using System;
using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;
using UnityEngine;
using YARG.Core.Input;
using YARG.Menu.Persistent;

namespace BandCareer.Game.UI
{
    /// <summary>
    /// The Fridays a single can come out on, with everything that's about to be agreed beside them. It ends a studio session
    /// (the only place it's paid for), gives a date to something recorded earlier, or moves a single that already has one.
    /// </summary>
    public sealed class ReleaseDateScreen : CareerScreen
    {
        private const int Weeks = 12, RecentReleaseWeeks = 8;
        private const string LaterKey = "later", CancelKey = "cancel";

        private StudioSession _session;
        private int _aSide;
        /// <summary>The B-side of something recorded earlier: one of the other recordings without a date, or null.</summary>
        private int? _bSide;
        private Release _moving;
        private string _selected;
        private CareerList _list;
        private RectTransform _detail;

        public override string Title => _moving != null ? "Change the date" : "Pick a release date";
        public override string Eyebrow => "Records · " + SongTitle(_session != null ? _session.ASide : CareerRecords.Recording(_aSide).SongKey);

        public static ReleaseDateScreen ForSession(StudioSession session) => new ReleaseDateScreen { _session = session };
        public static ReleaseDateScreen ForRecording(int recordingId) => new ReleaseDateScreen { _aSide = recordingId, _askBSide = true };
        /// <summary>A new single of something already recorded: the B-side is asked for before the date.</summary>
        private bool _askBSide;
        public static ReleaseDateScreen ToMove(Release release) =>
            new ReleaseDateScreen { _aSide = release.ASide, _bSide = release.BSide, _moving = release, _selected = release.Date.Day.ToString() };

        private static string SongTitle(string key) => CareerApp.State.Repertoire[key].Song.Title;

        private GameDate? Selected => _list?.Selected?.Data as GameDate?;

        private static List<int> OtherRecordings(int aSide) =>
            CareerApp.State.Recordings.Where(r => r.ReleasedOn == null && r.Id != aSide).Select(r => r.Id).ToList();

        protected override void Build(RectTransform body)
        {
            _list = new CareerList(Ui.Rect(body, "List").Column(0f, CareerTheme.ListWidth));
            _detail = Ui.DetailPanel(body);
            var career = CareerApp.Career;
            var state = CareerApp.State;

            if (_askBSide)
            {
                AskBSide();
                return;
            }

            // A session that isn't recorded yet is recorded on a copy to ask the rules for its dates.
            IReadOnlyList<GameDate> days;
            if (_session != null)
            {
                var recorded = _session.Record(state);
                var ids = recorded.Value.Recordings.Select(r => r.Id).ToList();
                days = career.ReleaseDays(recorded.State, ids[0], ids.Count > 1 ? ids[1] : (int?) null, Weeks);
            }
            else days = career.ReleaseDays(state, _aSide, _bSide, Weeks);

            var items = new List<ListItem> { ListItem.Heading("Fridays") };
            items.AddRange(days.Select(d => new ListItem
            {
                Key = d.Day.ToString(), Title = CareerApp.LongDate(d), Right = Note(d, _moving?.Id), Data = (GameDate?) d,
                Tag = _moving != null && _moving.Date == d ? "Now" : null, TagColor = CareerTheme.Amber,
            }));
            if (_session != null)
            {
                items.Add(ListItem.Heading("Or"));
                items.Add(new ListItem { Key = LaterKey, Title = "Record it, and decide later" });
            }
            else if (_moving != null)
            {
                items.Add(ListItem.Heading("Or"));
                items.Add(new ListItem { Key = CancelKey, Title = "Take it off the calendar" });
            }

            _list.SetItems(items, _selected);
            _list.SelectionChanged += ShowDetail;
            _list.Confirmed += Confirm;
            ShowDetail();
        }

        private void AskBSide()
        {
            var sides = OtherRecordings(_aSide)
                .Select(id => new ListItem { Key = id.ToString(), Title = CareerRecords.Song(CareerRecords.Recording(id)).Title, Data = (int?) id }).ToList();
            sides.Add(new ListItem { Key = "none", Title = "No B-side", Sub = "It comes out on its own" });
            _list.SetItems(sides, sides[0].Key);
            _list.Confirmed += Confirm;
            var stack = new CareerStack(_detail, CareerTheme.PanelPadding, 36f, CareerTheme.DetailTextWidth);
            stack.Eyebrow("New single").Title(CareerRecords.Song(CareerRecords.Recording(_aSide)).Title).Space(4f);
            stack.Body(sides.Count > 1 ? "What goes on the B-side?" : "Nothing else is recorded and waiting. Record another song first if you want a B-side.");
        }

        /// <summary>One thing worth knowing about the week: a gig, or the band's last record still being new.</summary>
        public static string Note(GameDate date, int? movingId)
        {
            var state = CareerApp.State;
            var monday = date.AddDays(-4);
            var gig = state.Bookings.Where(b => b.Status == BookingStatus.Booked && b.Date >= monday && b.Date <= monday.AddDays(6)).OrderBy(b => b.Date).FirstOrDefault();
            if (gig != null) return "Gig that week: " + CareerText.WhereName(gig);
            var before = state.Releases.Where(r => r.Id != movingId && r.Date <= date && date.DaysSince(r.Date) < 7 * RecentReleaseWeeks).OrderByDescending(r => r.Date).FirstOrDefault();
            if (before == null) return null;
            int weeks = date.DaysSince(before.Date) / 7;
            return weeks == 0 ? "Same day as " + before.Title : CareerApp.Count(weeks, "week") + " after " + before.Title;
        }

        // ---- Buttons ----

        public override IEnumerable<CareerButton> Buttons()
        {
            if (_list?.Selected == null) yield break;
            if (_askBSide)
            {
                yield return new CareerButton(MenuAction.Green, _list.Selected.Data == null ? "NoBSide" : "PickSong", Confirm);
                yield break;
            }

            string label = _session != null ? "PayAndRecord" : _moving == null ? "SetDate" : _list.Selected.Key == CancelKey ? "TakeOff" : "MoveDate";
            if (_moving == null || Selected != _moving.Date) yield return new CareerButton(MenuAction.Green, label, Confirm);
            if (_session == null && _moving == null && OtherRecordings(_aSide).Count > 0) yield return new CareerButton(MenuAction.Blue, "ChangeBSide", NextBSide);
        }

        public override void Move(int step, bool repeat) => _list.Move(step, repeat);
        public override void Tick() => _list?.Tick();

        private void NextBSide()
        {
            var others = OtherRecordings(_aSide);
            int at = _bSide == null ? -1 : others.IndexOf(_bSide.Value);
            _bSide = at + 1 < others.Count ? others[at + 1] : (int?) null;
            Redraw();
        }

        private void Confirm()
        {
            if (_list.Selected == null) return;
            if (_askBSide)
            {
                _bSide = _list.Selected.Data as int?;
                _askBSide = false;
                Redraw();
                return;
            }

            var date = Selected;
            var had = CareerApp.State.Releases.Select(r => r.Id).ToHashSet();
            int show = _aSide;
            string song;
            if (_session != null)
            {
                var result = CareerStudio.Finish(_session, date);
                show = result.Recordings[0].Id;
                song = SongTitle(_session.ASide);
                ToastManager.ToastSuccess(song + " is recorded." + (date == null ? "" : " It comes out " + CareerApp.LongDate(date.Value) + "."));
            }
            else if (_moving == null)
            {
                CareerApp.Save.Run("schedule", s => CareerApp.Career.ScheduleSingle(s, _aSide, _bSide, date.Value));
                ToastManager.ToastSuccess(SongTitle(CareerRecords.Recording(_aSide).SongKey) + " comes out " + CareerApp.LongDate(date.Value) + ".");
            }
            else if (date == null)
            {
                CareerApp.Save.Run("cancel release", s => CareerApp.Career.CancelRelease(s, _moving.Id));
                ToastManager.ToastInformation(_moving.Title + " has no release date now.");
            }
            else
            {
                if (date.Value == _moving.Date) return;
                CareerApp.Save.Run("move release", s => CareerApp.Career.MoveRelease(s, _moving.Id, date.Value));
                ToastManager.ToastInformation(_moving.Title + " comes out " + CareerApp.LongDate(date.Value) + " now.");
            }

            Host.ShowRecords(show);
            // A new single: its cover is the next thing to choose.
            if (CareerApp.State.Releases.FirstOrDefault(r => r.Kind == ReleaseKind.Single && !had.Contains(r.Id)) is Release single)
                Host.Go(CoverScreen.ForSingle(single.Id));
        }

        // ---- Detail ----

        private void ShowDetail()
        {
            _selected = _list.Selected?.Key;
            Ui.Clear(_detail);
            var stack = new CareerStack(_detail, CareerTheme.PanelPadding, 36f, CareerTheme.DetailTextWidth);
            var state = CareerApp.State;
            var date = Selected;
            string title = _session != null ? SongTitle(_session.ASide) : CareerRecords.Song(CareerRecords.Recording(_aSide)).Title;
            stack.Eyebrow(date == null ? "No release date" : "Out " + CareerApp.LongDate(date.Value) + ", Year " + date.Value.Year).Title(title).Space(4f);

            if (_session != null)
            {
                var result = _session.Record(state).Value;
                for (int i = 0; i < result.Recordings.Count; i++)
                {
                    var r = result.Recordings[i];
                    stack.Heading((i == 0 ? "A-side: " : "B-side: ") + SongTitle(r.SongKey));
                    stack.Body(CareerRecords.Take(r) + ". " + CareerRecords.TakeWords(r.TakePercent, r.TakeFullCombo));
                    if (!state.Repertoire[r.SongKey].Debuted) stack.Body("Nobody's heard it live yet.");
                    stack.Fact(CareerRecords.Studio(_session.Levels[r.SongKey]), CareerApp.Money(CareerApp.Career.RecordingCost(state, r.SongKey, _session.Levels[r.SongKey])));
                    stack.Space(10f);
                }

                int free = Money.Available(state);
                stack.Space(6f).Fact("In the studio", "today and tomorrow");
                stack.Fact("To pay now", CareerApp.Money(result.Cost), CareerTheme.Bright);
                stack.Fact("Left to spend", CareerApp.Money(free - result.Cost));
                return;
            }

            stack.Fact("B-side", _bSide == null ? "None" : CareerRecords.Song(CareerRecords.Recording(_bSide.Value)).Title);
            if (_moving != null) stack.Fact("Was coming out", CareerApp.LongDate(_moving.Date));
            var promotions = new[] { (int?) _aSide, _bSide }.Where(id => id != null).SelectMany(id => CareerRecords.Promotions(CareerRecords.Recording(id.Value))).ToList();
            if (promotions.Count > 0)
                stack.Body(date == null ? "The promotion that's paid for waits until it has a date again." : "The promotion that's paid for starts when it comes out.");
            if (_moving != null)
                stack.Small("The date can change until " + CareerApp.World.Tuning.Release.ChangeLockDays + " days before it comes out.");
        }
    }
}
