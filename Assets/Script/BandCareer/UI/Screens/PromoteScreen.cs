using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;
using UnityEngine;
using YARG.Core.Input;
using YARG.Menu.Persistent;

namespace BandCareer.Game.UI
{
    /// <summary>Spending money so more people hear a song: which way, how much, and what it could reach.</summary>
    public sealed class PromoteScreen : CareerScreen
    {
        private static readonly int[] Budgets = { 25, 50, 100, 150, 250, 400, 600, 1000, 1500, 2500, 5000, 10000, 25000, 50000 };
        private static readonly PromotionKind[] Kinds =
            { PromotionKind.Local, PromotionKind.Press, PromotionKind.Radio, PromotionKind.National, PromotionKind.Video };
        private const int FirstBudget = 2, PastShown = 5;

        private readonly int _recordingId;
        private readonly Dictionary<PromotionKind, int> _budget = new Dictionary<PromotionKind, int>();
        private string _selected;
        private CareerList _list;
        private RectTransform _detail;

        public override string Title => "Promote " + CareerRecords.Song(Recording).Title;
        public override string Eyebrow => "Records";

        public PromoteScreen(int recordingId) => _recordingId = recordingId;

        private Recording Recording => CareerRecords.Recording(_recordingId);
        private PromotionKind? Selected => _list?.Selected?.Data as PromotionKind?;
        private static int Free => Money.Available(CareerApp.State);

        private int Cost(PromotionKind kind) =>
            kind == PromotionKind.Video ? Career.PromotionCost(CareerApp.World.Tuning.Release, kind)
            : Budgets[_budget.TryGetValue(kind, out int at) ? at : FirstBudget];

        /// <summary>Why this one can't be bought now, or null.</summary>
        private string Problem(PromotionKind kind)
        {
            if (kind == PromotionKind.Radio)
            {
                var ends = CareerRecords.Promotions(Recording).Where(p => p.Kind == PromotionKind.Radio || p.Kind == PromotionKind.RadioPitch)
                    .Select(p => p.Start.AddDays(7 * CareerRecords.WeeksOf(p.Kind))).Where(end => end > CareerApp.State.Today).OrderByDescending(end => end).ToList();
                if (ends.Count > 0) return "Somebody's already taking it round the stations, until " + CareerApp.ShortDate(ends[0]) + ".";
                if (CareerApp.World.Scenes.All(s => CareerRecords.Airplay(Recording).Any(a => a.SceneId == s.Id))) return "Every station has already had it on.";
            }

            return Cost(kind) > Free ? "The band has " + CareerApp.Money(Free) + " to spend." : null;
        }

        protected override void Build(RectTransform body)
        {
            _list = new CareerList(Ui.Rect(body, "List").Column(0f, CareerTheme.ListWidth));
            _detail = Ui.DetailPanel(body);
            var items = new List<ListItem> { ListItem.Heading("Ways to get it heard", "Price") };
            foreach (var kind in Kinds)
            {
                bool possible = Problem(kind) == null;
                items.Add(new ListItem
                {
                    Key = kind.ToString(), Data = (PromotionKind?) kind, Title = CareerRecords.Channel(kind), Sub = Reach(kind), Right = CareerApp.Money(Cost(kind)),
                    RightColor = possible ? CareerTheme.Bright : CareerTheme.Muted, TitleColor = possible ? (Color?) null : CareerTheme.Muted,
                });
            }

            _list.SetItems(items, _selected);
            _list.SelectionChanged += ShowDetail;
            _list.Confirmed += Pay;
            ShowDetail();
        }

        /// <summary>Who it reaches, in one line.</summary>
        private string Reach(PromotionKind kind)
        {
            if (kind == PromotionKind.Radio) return "Every station gets asked";
            if (kind == PromotionKind.Video) return "Slow at first, and it keeps going";
            string people = CareerText.Roughly(CareerApp.Career.ChannelForecast(CareerApp.State, kind, Cost(kind)));
            return char.ToUpperInvariant(people[0]) + people.Substring(1) + (people.StartsWith("a ") ? " of people" : " people") + " in its first week";
        }

        // ---- Buttons ----

        public override IEnumerable<CareerButton> Buttons()
        {
            if (Selected == null) yield break;
            if (Problem(Selected.Value) == null) yield return new CareerButton(MenuAction.Green, "PayPromotion", Pay);
            if (Selected == PromotionKind.Video) yield break;
            yield return new CareerButton(MenuAction.Left, "Budget", () => ChangeBudget(-1));
            yield return new CareerButton(MenuAction.Right, "Budget", () => ChangeBudget(1));
        }

        public override void Move(int step, bool repeat) => _list.Move(step, repeat);
        public override void Tick() => _list?.Tick();

        private void ChangeBudget(int step)
        {
            var kind = Selected.Value;
            int at = (_budget.TryGetValue(kind, out int now) ? now : FirstBudget) + step;
            // It stops at the first one the band can't afford.
            if (at < 0 || at >= Budgets.Length || step > 0 && Budgets[at - 1] > Free) return;
            _budget[kind] = at;
            Redraw();
        }

        private void Pay()
        {
            if (!(Selected is PromotionKind kind) || Problem(kind) != null) return;
            int cost = Cost(kind);
            var promotion = CareerApp.Save.Run("promote", s => kind == PromotionKind.Video
                ? CareerApp.Career.Promote(s, _recordingId, kind)
                : CareerApp.Career.Promote(s, _recordingId, kind, cost)).Value;
            ToastManager.ToastSuccess(CareerRecords.Channel(kind) + " for " + CareerRecords.Song(Recording).Title + ", starting "
                + (promotion.Start <= CareerApp.State.Today ? "today." : CareerApp.LongDate(promotion.Start) + "."));
            Host.Back();
        }

        // ---- Detail ----

        private void ShowDetail()
        {
            _selected = _list.Selected?.Key;
            Ui.Clear(_detail);
            if (!(Selected is PromotionKind kind)) return;
            var stack = new CareerStack(_detail, CareerTheme.PanelPadding, 36f, CareerTheme.DetailTextWidth);
            var r = Recording;
            stack.Eyebrow(CareerRecords.Song(r).Title).Title(CareerRecords.Channel(kind));
            stack.Quote(About(kind));
            if (Problem(kind) is string problem) stack.Body(problem, CareerTheme.Amber);
            stack.Space(8f);
            int cost = Cost(kind);
            stack.Fact("Price", CareerApp.Money(cost), CareerTheme.Bright);
            if (cost <= Free) stack.Fact("Left to spend", CareerApp.Money(Free - cost));
            var comesOut = CareerRecords.Single(r)?.Date ?? r.ReleasedOn.Value;
            stack.Fact("Starts", comesOut <= CareerApp.State.Today ? "today" : "when it comes out, " + CareerApp.ShortDate(comesOut));
            stack.Fact("Runs for", CareerRecords.WeeksOf(kind) + " weeks");
            stack.Space(8f).Small("It brings people to the song. Whether they like it is up to the song.");

            var past = CareerRecords.Promotions(r).OrderByDescending(p => p.Start).Take(PastShown).ToList();
            if (past.Count == 0) return;
            stack.Space(12f).Eyebrow("So far");
            foreach (var p in past) stack.Fact(CareerRecords.Channel(p.Kind) + ", " + CareerApp.ShortDate(p.Start), CareerApp.Money(p.Cost));
        }

        private static string About(PromotionKind kind)
        {
            switch (kind)
            {
                case PromotionKind.Local: return "Posters, flyers and the local listings. Mostly the band's own people and whoever walks past.";
                case PromotionKind.Press: return "The music papers and the blogs, read by people who already like this sort of thing.";
                case PromotionKind.Radio: return "Somebody takes it round the stations and talks it up. Each station makes up its own mind.";
                case PromotionKind.National: return "Newspapers, websites, a bit of telly. Everybody hears about it, including plenty who won't care.";
                default: return "Fewer people to begin with, but they keep finding it for months.";
            }
        }
    }
}
