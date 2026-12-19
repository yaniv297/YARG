using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;
using UnityEngine;
using YARG.Core.Input;
using YARG.Menu.Persistent;

namespace BandCareer.Game.UI
{
    /// <summary>Spending money so more people hear a song, or a whole record: which way, how much, and what it could reach.</summary>
    public sealed class PromoteScreen : CareerScreen
    {
        private static readonly int[] Budgets = { 25, 50, 100, 150, 250, 400, 500, 600, 1000, 1500, 2500, 5000, 10000, 25000, 50000 };
        private static readonly PromotionKind[] Kinds =
            { PromotionKind.Local, PromotionKind.Press, PromotionKind.Radio, PromotionKind.National, PromotionKind.Video };
        /// <summary>The ways a whole record can be pushed. Stations play songs, and so do videos.</summary>
        private static readonly PromotionKind[] RecordKinds = { PromotionKind.Local, PromotionKind.Press, PromotionKind.National };
        private const int FirstBudget = 2, VideoBudget = 6, PastShown = 5;

        private readonly int _recordingId;
        /// <summary>The EP or album being promoted, or null for a song.</summary>
        private int? _releaseId;
        private readonly Dictionary<PromotionKind, int> _budget = new Dictionary<PromotionKind, int>();
        private int _length;
        private string _selected;
        private CareerList _list;
        private RectTransform _detail;

        public override string Title => "Promote " + Name;
        public override string Eyebrow => "Records";

        public PromoteScreen(int recordingId) => _recordingId = recordingId;
        public static PromoteScreen ForRecord(int releaseId) => new PromoteScreen(0) { _releaseId = releaseId };

        private Release Album => CareerAlbums.Release(_releaseId.Value);
        private string Name => _releaseId != null ? Album.Title : CareerRecords.Song(Recording).Title;
        private Recording Recording => CareerRecords.Recording(_recordingId);
        private PromotionKind? Selected => _list?.Selected?.Data as PromotionKind?;
        private static int Free => Money.Available(CareerApp.State);

        /// <summary>A week's worth: what the slider chooses.</summary>
        private int Weekly(PromotionKind kind) => Budgets[At(kind)];

        private static bool HasLength(PromotionKind kind) => Channels.Is(kind) && kind != PromotionKind.Radio;

        /// <summary>How long it runs. Radio and videos have their own length.</summary>
        private int Weeks(PromotionKind kind) => HasLength(kind) ? Channels.Lengths[_length] : CareerRecords.WeeksOf(kind);

        private int Cost(PromotionKind kind) => HasLength(kind) ? Mathf.RoundToInt((float) (Weekly(kind) * Channels.LengthPrice(Weeks(kind)))) : Weekly(kind);

        private int At(PromotionKind kind) => _budget.TryGetValue(kind, out int at) ? at : kind == PromotionKind.Video ? VideoBudget : FirstBudget;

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
            var items = new List<ListItem> { ListItem.Heading("Ways to get it heard", "Spend") };
            foreach (var kind in _releaseId != null ? RecordKinds : Kinds)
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
            if (kind == PromotionKind.Video) return "Slow at first, and it keeps going. More money, bigger video";
            string people = CareerText.Roughly(CareerApp.Career.ChannelForecast(CareerApp.State, kind, Weekly(kind)));
            return char.ToUpperInvariant(people[0]) + people.Substring(1) + (people.StartsWith("a ") ? " of people" : " people") + " in its first week";
        }

        // ---- Buttons ----

        public override IEnumerable<CareerButton> Buttons()
        {
            if (Selected == null) yield break;
            if (Problem(Selected.Value) == null) yield return new CareerButton(MenuAction.Green, "PayPromotion", Pay);
            yield return new CareerButton(MenuAction.Left, "Budget", () => ChangeBudget(-1));
            yield return new CareerButton(MenuAction.Right, "Budget", () => ChangeBudget(1));
            if (HasLength(Selected.Value)) yield return new CareerButton(MenuAction.Yellow, "PushLength", () => { _length = (_length + 1) % Channels.Lengths.Length; Redraw(); });
        }

        public override void Move(int step, bool repeat) => _list.Move(step, repeat);
        public override void Tick() => _list?.Tick();

        private void ChangeBudget(int step)
        {
            var kind = Selected.Value;
            int at = At(kind) + step;
            // It stops at the first one the band can't afford.
            if (at < 0 || at >= Budgets.Length || step > 0 && Cost(kind) > Free) return;
            _budget[kind] = at;
            Redraw();
        }

        private void Pay()
        {
            if (!(Selected is PromotionKind kind) || Problem(kind) != null) return;
            int cost = Cost(kind);
            int weeks = Weeks(kind);
            var promotion = CareerApp.Save.Run("promote", s => _releaseId != null ? CareerApp.Career.PromoteAlbum(s, _releaseId.Value, kind, cost, weeks)
                : CareerApp.Career.Promote(s, _recordingId, kind, cost, weeks)).Value;
            ToastManager.ToastSuccess(CareerRecords.Channel(kind) + " for " + Name + ", starting "
                + (promotion.Start <= CareerApp.State.Today ? "today" : CareerApp.LongDate(promotion.Start)) + ", until " + CareerApp.ShortDate(promotion.Start.AddDays(7 * weeks)) + ".");
            Host.Back();
        }

        // ---- Detail ----

        private void ShowDetail()
        {
            _selected = _list.Selected?.Key;
            Ui.Clear(_detail);
            if (!(Selected is PromotionKind kind)) return;
            var stack = new CareerStack(_detail, CareerTheme.PanelPadding, 36f, CareerTheme.DetailTextWidth);
            stack.Eyebrow(Name).Title(CareerRecords.Channel(kind));
            stack.Quote(About(kind));
            if (Problem(kind) is string problem) stack.Body(problem, CareerTheme.Amber);
            stack.Space(8f);
            int cost = Cost(kind);
            // The slider: left and right move it, and what the money buys is said under it.
            stack.Bar(HasLength(kind) ? "A week's push (left and right)" : "Spend (left and right)", CareerApp.Money(Weekly(kind)), (At(kind) + 1f) / Budgets.Length, CareerTheme.Cyan);
            if (HasLength(kind))
            {
                stack.Bar("How long", CareerApp.Count(Weeks(kind), "week"), (_length + 1f) / Channels.Lengths.Length, CareerTheme.Pink);
                stack.Fact("Costs", CareerApp.Money(cost));
            }
            stack.Body(kind == PromotionKind.Radio ? "More money, harder plugging."
                : kind == PromotionKind.Video ? "More money, a bigger video that more people find." : Reach(kind) + ".", CareerTheme.Title);
            if (cost <= Free) stack.Fact("Left to spend", CareerApp.Money(Free - cost));
            var comesOut = _releaseId != null ? Album.Date : CareerRecords.Single(Recording)?.Date ?? Recording.ReleasedOn.Value;
            stack.Fact("Starts", comesOut <= CareerApp.State.Today ? "today" : "when it comes out, " + CareerApp.ShortDate(comesOut));
            stack.Fact("Runs for", CareerApp.Count(Weeks(kind), "week"));
            stack.Space(8f).Small("It brings people to the " + (_releaseId != null ? "record. Whether they like it is up to the record." : "song. Whether they like it is up to the song."));

            var past = (_releaseId != null ? CareerAlbums.Promotions(Album) : CareerRecords.Promotions(Recording)).OrderByDescending(p => p.Start).Take(PastShown).ToList();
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
