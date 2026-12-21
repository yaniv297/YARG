using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BandCareer.Sim;
using TMPro;
using UnityEngine;
using YARG.Core.Input;

namespace BandCareer.Game.UI
{
    /// <summary>How a gig went: who came, what it made, and how each song went down.</summary>
    public sealed class GigReportScreen : CareerScreen
    {
        private const float TopHeight = 132f, WhyHeight = 138f;
        private bool _more;
        private string _selected;

        private readonly GigResult _gig;
        private readonly GigReportText _text;
        private readonly bool _justPlayed, _recovered;
        private readonly BigStory _story;
        private CareerList _list;
        private RectTransform _why;
        private float _whyWidth;

        public override string Title => _text.Headline;
        public override CareerMood Mood => CareerTheme.Stage;
        public override string Eyebrow => (CareerApp.State.Bookings.Any(b => b.Id == _gig.Record.BookingId && b.ReleaseShowFor.HasValue) ? "The release show · " : "Gig report · ") + CareerApp.LongDate(_gig.Record.Date) + ", Year " + _gig.Record.Date.Year + " · " + Venue.Name + ", " + Venue.Area;

        private VenueDef Venue => CareerApp.World.City.Venue(_gig.Record.VenueId);

        /// <param name="justPlayed">True straight after the gig; false for reading an old report again.</param>
        /// <param name="recovered">The game closed in the middle of it, and it was worked out when the band was opened.</param>
        public GigReportScreen(GigResult gig, bool justPlayed, bool recovered = false)
        {
            _gig = gig;
            _justPlayed = justPlayed;
            _recovered = recovered;
            _story = CareerBigNews.Of(gig);
            _text = Words.GigReport(CareerApp.World, CareerApp.State, gig);
        }

        protected override void Build(RectTransform body)
        {
            BuildFigures(body);

            // The reason for the selected song sits under the night's story, or under the songs when the story is a long one.
            float full = 1080f - CareerTheme.TitleHeaderHeight - CareerTheme.BodyTop - CareerTheme.HelpBarHeight;
            var panel = Ui.Panel(body, "Night");
            float bottom = 0f;
            _why = null;
            if (!_more)
            {
                panel.Place(CareerTheme.DetailX, TopHeight, CareerTheme.DetailWidth, full - TopHeight);
                BuildGlance(panel);
            }
            else
            {
                float story = BuildNight(panel);
                panel.Place(CareerTheme.DetailX, TopHeight, CareerTheme.DetailWidth, story);
                bool under = TopHeight + story + 16f + WhyHeight <= full;
                bottom = under ? 0f : WhyHeight + 14f;
                _whyWidth = under ? CareerTheme.DetailWidth : CareerTheme.ListWidth;
                _why = Ui.Panel(body, "Why").Place(under ? CareerTheme.DetailX : 0f, under ? TopHeight + story + 16f : full - WhyHeight, _whyWidth, WhyHeight);
            }

            _list = new CareerList(Ui.Rect(body, "Songs").Column(0f, CareerTheme.ListWidth, TopHeight, bottom));
            var items = new List<ListItem> { ListItem.Heading("The set", "How it went down") };
            for (int i = 0; i < _gig.Slots.Count; i++)
            {
                var slot = _gig.Slots[i];
                bool best = slot == Best;
                var (steps, color) = slot.Reaction == null ? (0, CareerTheme.Muted) : CareerStack.Reaction(slot.Reaction.Reaction);
                items.Add(new ListItem
                {
                    // In five steps, as the words say it: the number behind them stays hidden.
                    Meter = slot.Reaction == null ? (float?) null : steps / 5f, MeterSteps = steps, MeterColor = color,
                    Key = slot.SongKey, Title = slot.Position + ".  " + _text.Songs[i].Title, Sub = Performance(slot), Right = Sentence(_text.Songs[i].Words),
                    RightColor = slot.Reaction == null ? CareerTheme.Muted : CareerTheme.Text,
                    Tag = best ? "Best" : null, TagColor = CareerTheme.Green,
                    Chips = Chips(slot),
                    Art = () => CareerSongArt.Of(slot.SongKey),
                });
            }

            _list.SetItems(items, _selected);
            _list.SelectionChanged += ShowWhy;
            ShowWhy();

        }

        private float BuildNight(RectTransform panel)
        {
            var stack = new CareerStack(panel, CareerTheme.PanelPadding, 36f, CareerTheme.DetailTextWidth);
            if (_recovered) stack.Body("The game closed in the middle of this gig, so it ended there.", CareerTheme.Amber).Space(6f);
            if (_gig.FirstSellOut)
            {
                var first = Words.FirstSellOut(CareerApp.World, CareerApp.State, _gig);
                stack.Heading(first.Title, CareerTheme.Pink).Body(first.Body, CareerTheme.Title).Space(10f);
            }

            stack.Body(_text.Body, CareerTheme.Title).Space(14f);
            stack.Fact(_gig.DealKind == DealKinds.Door || _gig.DealKind == DealKinds.Promoter ? "Share of the tickets" : "Fee", CareerApp.Money(_gig.Fee));
            if (_gig.Merch != 0) stack.Fact("Merch", CareerApp.Money(_gig.Merch));
            if (_gig.Costs != 0) stack.Fact("Costs", CareerApp.Money(-_gig.Costs));
            stack.Fact(_gig.Earned < 0 ? "The night lost" : "The night made", CareerApp.Money(System.Math.Abs(_gig.Earned)), _gig.Earned < 0 ? CareerTheme.Amber : CareerTheme.Green);
            return stack.Y + 24f;
        }

        private GigSlotResult Best => _gig.Slots.Where(s => s.Reaction != null).OrderByDescending(s => s.Reaction.Reaction).FirstOrDefault();

        /// <summary>The night at a glance: how the crowd took it, two lines, the best song and who else was on.</summary>
        private void BuildGlance(RectTransform panel)
        {
            float pad = CareerTheme.PanelPadding, inner = CareerTheme.DetailTextWidth;
            var stack = new CareerStack(panel, pad, 36f, inner);
            var best = Best;
            if (_recovered) stack.Small("The game closed mid-gig, so it ended there.", CareerTheme.Amber);
            if (best != null)
            {
                var band = Words.ReactionBandOf(CareerApp.World.Tuning.Words, _gig.Reaction);
                var (word, color) = band == ReactionBand.Storm ? ("A storm", CareerTheme.Green)
                    : band == ReactionBand.Warm ? ("Warm", CareerTheme.Green)
                    : band == ReactionBand.Fine ? ("Decent", CareerTheme.Cyan)
                    : band == ReactionBand.Flat ? ("Flat", CareerTheme.Amber)
                    : ("Cold", CareerTheme.Red);
                stack.Steps("How it went", word, CareerStack.Reaction(band).Steps, color);
                stack.Bar("How full", CareerText.Number(_gig.Crowd.Attendance) + " of " + CareerText.Number(_gig.Record.Capacity), _gig.Record.Capacity <= 0 ? 0f : _gig.Crowd.Attendance / (float) _gig.Record.Capacity, CareerTheme.Cyan);
                if (_gig.CrowdFlow is FestivalCrowdFlow flow)
                {
                    stack.Fact("The crowd", CareerText.Number(flow.Counts[0]) + " as you came on, " + CareerText.Number(flow.Peak) + " at most, "
                        + CareerText.Number(flow.Counts[flow.Counts.Count - 1]) + " at the end");
                    var biggest = flow.Changes.OrderByDescending(c => System.Math.Abs(c.Delta)).FirstOrDefault();
                    if (biggest != null) stack.Small(biggest.Why, biggest.Delta > 0 ? CareerTheme.Green : CareerTheme.Amber);
                }

                stack.Body(_text.Short, CareerTheme.Title).Space(14f);
                stack.Eyebrow("Best song of the night", CareerTheme.Green).Title(_text.Songs[_gig.Slots.IndexOf(best)].Title);
            }
            else stack.Body(_text.Short, CareerTheme.Title);

            if (_gig.FirstSellOut) stack.Heading(Words.FirstSellOut(CareerApp.World, CareerApp.State, _gig).Title, CareerTheme.Pink);
            if (_gig.Guest is GuestSet guest)
            {
                var colour = CareerWho.Genre(guest.Scene);
                stack.Space(14f).Eyebrow(guest.Opens ? "On first" : "On after you").Heading(guest.Name, colour);
                stack.Chips(new[] { (guest.Scene + " band", colour), ("They " + guest.Words, CareerTheme.Muted), ("+" + guest.Won + " of theirs won over", guest.Won > 0 ? CareerTheme.Green : CareerTheme.Muted) });
            }

            stack.Chips(new[] { (Venue.Name + " · " + CareerWho.Kind(Venue), CareerTheme.Cyan) });
        }

        /// <summary>Why the selected song went down the way it did: who took to it, and what about it did it.</summary>
        private void ShowWhy()
        {
            _selected = _list.Selected?.Key;
            if (_why == null) return;
            Ui.Clear(_why);
            var slot = _gig.Slots.FirstOrDefault(s => s.SongKey == _list.Selected?.Key);
            string why = slot == null ? null : Words.WhySong(CareerApp.World, CareerApp.State, _gig, slot);
            _why.gameObject.SetActive(why != null);
            if (why == null) return;
            new CareerStack(_why, CareerTheme.PanelPadding, 16f, _whyWidth - 2f * CareerTheme.PanelPadding).Eyebrow(CareerApp.State.Repertoire.TryGetValue(slot.SongKey, out var e) ? e.Song.Title : "This one", CareerTheme.Pink).Body(why, CareerTheme.Title);
        }

        private void BuildFigures(RectTransform body)
        {
            // The room it was played in, darkened, behind the night's figures.
            float wide = CareerTheme.Width - 2f * CareerTheme.Margin;
            var hero = CareerPictures.Draw(body, BandCareer.Game.CareerVenues.Preview(Venue), 0f, -6f, wide, TopHeight - 12f, 0f, CareerTheme.PanelRadius);
            if (hero != null)
            {
                var shade = CareerTheme.Background;
                shade.a = 0.68f;
                Ui.Box(hero.transform.parent, "Shade", shade).rectTransform.Fill();
            }

            float x = 24f;
            void Figure(string label, string value, Color color)
            {
                Ui.Text(body, "Label", label, CareerTheme.EyebrowStyle, CareerTheme.Eyebrow).rectTransform.Place(x, 4f, 400f, 28f);
                var text = Ui.Text(body, "Value", value, new TextStyle("Barlow-Bold", 80f), color);
                float width = Ui.WidthOf(text) + 8f;
                text.rectTransform.Place(x, 22f, width, 96f);
                x += Mathf.Max(width, 190f) + 60f;
            }

            Figure("Attendance", CareerText.Number(_gig.Crowd.Attendance) + " / " + CareerText.Number(_gig.Record.Capacity), CareerTheme.Title);
            Figure("Money", (_gig.Earned > 0 ? "+" : "") + CareerApp.Money(_gig.Earned), _gig.Earned < 0 ? CareerTheme.Amber : CareerTheme.Green);
            int fans = _gig.Fans.Sum(f => f.NewCasual);
            Figure("New fans", fans > 0 ? "+" + CareerText.Number(fans) : "None", CareerTheme.Title);

            if (!_gig.Crowd.SoldOut) return;
            float right = CareerTheme.Width - 2f * CareerTheme.Margin;
            // A stamp, set slightly askew.
            var badge = Ui.Outline(body, "SoldOut", CareerTheme.Pink, 8f, 3).rectTransform;
            badge.Place(right - 250f, 8f, 230f, 54f);
            badge.localRotation = Quaternion.Euler(0f, 0f, 6f);
            Ui.Text(badge, "Text", "Sold out", new TextStyle("Barlow-Bold", 30f, 10f, true), CareerTheme.Pink, TextAlignmentOptions.Center).rectTransform.Fill();
            if (_gig.Crowd.TurnedAway > 0)
                Ui.Text(body, "TurnedAway", CareerText.Number(_gig.Crowd.TurnedAway) + " turned away at the door", CareerTheme.Small, CareerTheme.Text, TextAlignmentOptions.TopRight)
                    .rectTransform.Place(right - 520f, 74f, 500f, 34f);
        }

        private string Performance(GigSlotResult slot)
        {
            string text;
            switch (slot.Performance.Outcome)
            {
                case SlotOutcome.Performed:
                    text = slot.Performance.FullCombo ? "Full combo" : CareerText.Percent(slot.Performance.Percent);
                    break;
                case SlotOutcome.Rough: text = "Fell apart on the way"; break;
                case SlotOutcome.Slowed: text = "Slowed down"; break;
                case SlotOutcome.Simulated: return CareerApp.State.Repertoire.TryGetValue(slot.SongKey, out var sim) ? sim.Song.Artist : "Simulated";
                case SlotOutcome.Skipped: return "Skipped";
                default: return "Not played";
            }

            // A mastered song stays mastered, so more points mean nothing. Only tonight can the points before the gig be told.
            if (_justPlayed && slot.MasteryGained > 0 && CareerApp.State.Repertoire.TryGetValue(slot.SongKey, out var entry))
            {
                int full = CareerApp.World.Tuning.Mastery.MasteredAt;
                if (entry.MasteryPoints - slot.MasteryGained < full)
                    text += entry.MasteryPoints >= full ? " · now mastered" : " · +" + slot.MasteryGained + " mastery";
            }

            return text;
        }

        /// <summary>The labels beside a song: it was simulated, or played live for the first time.</summary>
        private static List<(string, Color)> Chips(GigSlotResult slot)
        {
            var chips = new List<(string, Color)>();
            if (slot.Debuted) chips.Add(("Live debut", CareerTheme.LiveColor));
            if (slot.Performance.Outcome == SlotOutcome.Simulated) chips.Add(("Simulated", CareerTheme.Muted));
            return chips.Count == 0 ? null : chips;
        }

        private static string Sentence(string words) => string.IsNullOrEmpty(words) ? "" : char.ToUpper(words[0], CultureInfo.InvariantCulture) + words.Substring(1);

        public override IEnumerable<CareerButton> Buttons()
        {
            yield return new CareerButton(MenuAction.Green, "Done", Back);
            if (_justPlayed) yield return new CareerButton(MenuAction.Yellow, "BookNext", () => Host.ShowVenue(_gig.Record.VenueId));
            yield return new CareerButton(MenuAction.Orange, _more ? "Less" : "More", () => { _more = !_more; Redraw(); });
            if (_story != null) yield return new CareerButton(MenuAction.Blue, "SeeHighlight", () => Host.Go(new BigNewsScreen(_story)));
        }

        public override Breakdown Numbers() => _gig.Breakdown;

        public override void Move(int step, bool repeat) => _list.Move(step, repeat);
        public override void Tick() => _list?.Tick();
    }
}
