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
    /// In the studio: where each song is recorded, whose take it uses, and how the takes are going. A single is paid for on
    /// the next screen, with its release date; songs for an EP or album are paid for here.
    /// </summary>
    public sealed class StudioScreen : CareerScreen
    {
        private const string AllKey = "all";

        private readonly StudioSession _session;
        private string _selected;
        private CareerList _list;
        private RectTransform _detail;
        /// <summary>What the session would come to as it stands. Worked out on a copy and thrown away.</summary>
        private StudioResult _ahead;
        /// <summary>The band as it would be with today's takes counted as rehearsal.</summary>
        private CareerState _after;

        public override string Title => "In the studio";
        public override CareerMood Mood => CareerTheme.InStudio;
        public override string Eyebrow => _session.ProjectId == null ? "Record a single · today and tomorrow"
            : CareerAlbums.Project(_session.ProjectId.Value).DisplayName() + " · " + CareerAlbums.FromToday(CareerAlbums.StudioDays(_session.Songs.Count));

        public StudioScreen(StudioSession session)
        {
            _session = session;
            // The band's usual take is settled before anybody plays, so playing can't change it.
            var state = CareerApp.State;
            if (session.Songs.Any(k => !state.UsualTakes.ContainsKey(k) && IsMastered(state, k)))
                CareerApp.Save.Run("usual takes", s => CareerApp.Career.DrawUsualTakes(s, session.Songs));
            // A mastered song is ready as the band always plays it; playing it again is a choice.
            session.Usual.UnionWith(session.Songs.Where(HasUsual));
        }

        /// <summary>The song that's selected, or null on the row for all of them.</summary>
        private string Selected => _list?.Selected?.Data as string;
        private bool OnAll => _list?.Selected?.Key == AllKey;
        private static bool IsMastered(CareerState state, string key) => RepertoireRules.IsMastered(state.Repertoire[key], CareerApp.World.Tuning);
        private static bool HasUsual(string key) => CareerApp.State.UsualTakes.ContainsKey(key);
        private int Cost => CareerApp.Career.SessionCost(CareerApp.State, _session.Songs, _session.Levels);
        private bool Affordable => Cost <= Money.Available(CareerApp.State);
        private bool HasTakes => _session.Takes.Count > 0;

        /// <summary>Songs that still need somebody to play them.</summary>
        private List<string> ToPlay() => _session.Songs.Where(k => !_session.Usual.Contains(k) && BestTake(k) == null || StillLearning(k)).ToList();

        private bool StillLearning(string key) => !IsMastered(_after, key);

        private RawSlotResult BestTake(string key) => _session.Takes
            .Where(t => t.SongKey == key && PerformanceRules.Classify(t) == SlotOutcome.Performed)
            .OrderByDescending(t => t.BestHumanFullCombo).ThenByDescending(t => t.BestHumanPercent).FirstOrDefault();

        protected override void Build(RectTransform body)
        {
            _after = HasTakes ? CareerApp.Career.RecordRehearsal(CareerApp.State, _session.Takes).State : CareerApp.State;
            _ahead = Affordable ? _session.Record(CareerApp.State).Value : null;

            _list = new CareerList(Ui.Rect(body, "List").Column(0f, CareerTheme.ListWidth));
            _detail = Ui.DetailPanel(body);
            var items = new List<ListItem>();
            if (_session.ProjectId != null)
            {
                items.Add(ListItem.Heading("Songs · " + _session.Songs.Count, "Price"));
                if (_session.Songs.Count > 1)
                {
                    var levels = _session.Levels.Values.Distinct().ToList();
                    items.Add(new ListItem
                    {
                        Key = AllKey, Title = "All of them", TitleColor = CareerTheme.Green, Right = CareerApp.Money(Cost),
                        Tag = levels.Count == 1 ? CareerRecords.Studio(levels[0]) : "Different studios", TagColor = CareerTheme.Cyan,
                    });
                }
            }

            foreach (string key in _session.Songs)
            {
                if (_session.ProjectId == null) items.Add(ListItem.Heading(key == _session.ASide ? "A-side" : "B-side"));
                items.Add(new ListItem
                {
                    Key = key, Data = key, Title = CareerApp.State.Repertoire[key].Song.Title, Sub = Standing(key),
                    Right = CareerApp.Money(CareerApp.Career.RecordingCost(CareerApp.State, key, _session.Levels[key])),
                    Tag = CareerRecords.Studio(_session.Levels[key]), TagColor = CareerTheme.Cyan,
                });
            }

            _list.SetItems(items, _selected);
            _list.SelectionChanged += ShowDetail;
            _list.Confirmed += Next;
            ShowDetail();
        }

        /// <summary>Where a song has got to, in one line.</summary>
        private string Standing(string key)
        {
            var take = BestTake(key);
            if (StillLearning(key))
            {
                return "Mastery " + _after.Repertoire[key].MasteryPoints + " of " + CareerApp.World.Tuning.Mastery.MasteredAt + ", so it isn't ready to record";
            }

            if (_session.Usual.Contains(key) && CareerApp.State.UsualTakes.TryGetValue(key, out var usual)) return CareerRecords.Take(usual.Percent, usual.FullCombo, true);
            return take == null ? "Nobody's played it yet" : CareerRecords.Take(take.BestHumanPercent, take.BestHumanFullCombo, false);
        }

        // ---- Buttons ----

        public override IEnumerable<CareerButton> Buttons()
        {
            if (ToPlay().Count > 0) yield return new CareerButton(MenuAction.Green, "PlayTakes", Next);
            else if (Affordable) yield return new CareerButton(MenuAction.Green, _session.ProjectId == null ? "ChooseDate" : "PayAndRecord", Next);
            if (OnAll)
            {
                if (_session.Songs.Any(HasUsual)) yield return new CareerButton(MenuAction.Blue, AllUsual ? "PlayThemYourself" : "UsualTakes", SwapAll);
                yield return new CareerButton(MenuAction.Left, "Studio", () => ChangeStudios(-1));
                yield return new CareerButton(MenuAction.Right, "Studio", () => ChangeStudios(1));
            }

            if (Selected == null) yield break;
            if (ToPlay().Count == 0 || HasTakes) yield return new CareerButton(MenuAction.Yellow, "AnotherTake", () => Play(Selected));
            if (HasUsual(Selected)) yield return new CareerButton(MenuAction.Blue, _session.Usual.Contains(Selected) ? "PlayItYourself" : "UsualTake", SwapTake);
            yield return new CareerButton(MenuAction.Left, "Studio", () => ChangeStudio(-1));
            yield return new CareerButton(MenuAction.Right, "Studio", () => ChangeStudio(1));
        }

        public override void Move(int step, bool repeat) => _list.Move(step, repeat);
        public override void Tick() => _list?.Tick();

        public override void Back()
        {
            if (HasTakes) Host.Go(new LeaveStudioScreen(_session));
            else Host.Back();
        }

        private void Next()
        {
            var play = ToPlay();
            if (play.Count > 0) CareerStudio.Play(_session, play);
            else if (!Affordable) return;
            else if (_session.ProjectId == null) Host.Go(ReleaseDateScreen.ForSession(_session));
            else
            {
                int songs = CareerStudio.Finish(_session, null).Recordings.Count;
                ToastManager.ToastSuccess(songs == 1 ? CareerApp.State.Repertoire[_session.ASide].Song.Title + " is recorded." : songs + " songs are recorded.");
                Host.Back();
            }
        }

        private bool AllUsual => _session.Songs.Where(HasUsual).All(_session.Usual.Contains);

        private void SwapAll()
        {
            if (AllUsual) _session.Usual.Clear();
            else _session.Usual.UnionWith(_session.Songs.Where(HasUsual));
            Redraw();
        }

        private void ChangeStudios(int step)
        {
            var next = Step(_session.Levels[_session.ASide], step);
            foreach (string key in _session.Songs) _session.Levels[key] = next;
            Redraw();
        }

        private static StudioLevel Step(StudioLevel level, int step)
        {
            var levels = CareerRecords.Studios;
            return levels[(Array.IndexOf(levels, level) + step + levels.Length) % levels.Length];
        }

        private void Play(string key)
        {
            if (CareerStudio.Play(_session, new[] { key })) _session.Usual.Remove(key);
        }

        private void SwapTake()
        {
            if (!_session.Usual.Remove(Selected)) _session.Usual.Add(Selected);
            Redraw();
        }

        private void ChangeStudio(int step)
        {
            _session.Levels[Selected] = Step(_session.Levels[Selected], step);
            Redraw();
        }

        // ---- Detail ----

        private void ShowDetail()
        {
            _selected = _list.Selected?.Key;
            Ui.Clear(_detail);
            var stack = new CareerStack(_detail, CareerTheme.PanelPadding, 36f, CareerTheme.DetailTextWidth);
            string key = Selected;
            if (OnAll) ShowAll(stack);
            if (key == null) return;
            var state = CareerApp.State;
            stack.Eyebrow(CareerRecords.Studio(_session.Levels[key])).Title(state.Repertoire[key].Song.Title);

            var takes = _session.Takes.Where(t => t.SongKey == key).ToList();
            var used = _ahead?.TakeOptions.FirstOrDefault(o => o.SongKey == key);
            if (used != null && (used.UsedUsual || takes.Count > 0) && !ToPlay().Contains(key))
            {
                var take = used.UsedUsual ? used.Usual : used.Played;
                stack.Quote(CareerRecords.TakeWords(take.Percent, take.FullCombo));
            }

            // The one that goes on the record is the green one.
            bool usual = _session.Usual.Contains(key);
            if (HasUsual(key)) stack.Fact("The band's usual take", CareerText.Percent(state.UsualTakes[key].Percent), usual ? CareerTheme.Green : (Color?) null);
            for (int i = 0; i < takes.Count; i++) stack.Fact("Take " + (i + 1), Describe(takes[i]), !usual && takes[i] == BestTake(key) ? CareerTheme.Green : (Color?) null);
            if (takes.Count == 0 && !usual) stack.Body(HasUsual(key)
                ? "The best take played today is the one on the record, or the band's usual one."
                : "It's still being learned. Every take counts as rehearsal.");

            stack.Space(16f).Eyebrow("What it costs");
            foreach (var level in CareerRecords.Studios)
                stack.Fact(CareerRecords.Studio(level), CareerApp.Money(CareerApp.Career.RecordingCost(state, key, level)),
                    level == _session.Levels[key] ? CareerTheme.Cyan : (Color?) null);
            stack.Small(AboutStudio(_session.Levels[key]));

            stack.Space(16f);
            if (_session.Songs.Count > 1) stack.Fact(_session.Songs.Count == 2 ? "Both songs" : "All " + _session.Songs.Count + " songs", CareerApp.Money(Cost));
            ShowMoney(stack);
        }

        private void ShowMoney(CareerStack stack)
        {
            stack.Fact("Money available", CareerApp.Money(Money.Available(CareerApp.State)), Affordable ? (Color?) null : CareerTheme.Amber);
            stack.Small(!Affordable ? "That's more than the band has." : _session.ProjectId == null ? "Nothing's paid until the single is recorded." : "Nothing's paid until they're recorded.",
                Affordable ? (Color?) null : CareerTheme.Amber);
        }

        private void ShowAll(CareerStack stack)
        {
            stack.Eyebrow(CareerAlbums.Project(_session.ProjectId.Value).DisplayName()).Title(_session.Songs.Count + " songs");
            int usual = _session.Songs.Count(_session.Usual.Contains), own = _session.Songs.Count(k => !_session.Usual.Contains(k) && BestTake(k) != null);
            stack.Body("They go on the end of the record in this order, about a day each.");
            stack.Space(8f);
            stack.Fact("In the studio", CareerAlbums.FromToday(CareerAlbums.StudioDays(_session.Songs.Count)));
            stack.Fact("The band's usual take", CareerApp.Count(usual, "song"));
            stack.Fact("Your own take", CareerApp.Count(own, "song"));
            if (ToPlay().Count > 0) stack.Fact("Still to play", CareerApp.Count(ToPlay().Count, "song"), CareerTheme.Amber);
            stack.Space(16f).Eyebrow("What it costs");
            foreach (var level in CareerRecords.Studios)
            {
                int here = _session.Songs.Count(k => _session.Levels[k] == level);
                if (here > 0)
                    stack.Fact(CareerRecords.Studio(level) + ", " + CareerApp.Count(here, "song"),
                        CareerApp.Money(_session.Songs.Where(k => _session.Levels[k] == level).Sum(k => CareerApp.Career.RecordingCost(CareerApp.State, k, level))));
            }

            stack.Fact("Altogether", CareerApp.Money(Cost), CareerTheme.Bright);
            ShowMoney(stack);
        }

        private static string AboutStudio(StudioLevel level) =>
            level == StudioLevel.Home ? "Cheap and close. Plenty for a simple song, and a stretch for a complicated one."
            : level == StudioLevel.Professional ? "Good gear and people who know how to use it. A complicated song gets the most out of it."
            : "Does the job for most songs.";

        private static string Describe(RawSlotResult take)
        {
            switch (PerformanceRules.Classify(take))
            {
                case SlotOutcome.Performed: return CareerText.Percent(take.BestHumanPercent) + (take.BestHumanFullCombo ? ", a full combo" : "");
                case SlotOutcome.Rough: return "Fell apart";
                case SlotOutcome.Slowed: return CareerText.Percent(take.BestHumanPercent) + ", slowed down, so it doesn't count";
                default: return "Doesn't count";
            }
        }
    }
}
