using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;
using UnityEngine;
using YARG.Core.Input;

namespace BandCareer.Game.UI
{
    /// <summary>The other bands around: who they are, and what the band can ask them.</summary>
    public sealed class LocalBandsScreen : CareerScreen
    {
        private string _selected, _answer, _answerKey;
        private CareerList _list;
        private RectTransform _detail;

        public override CareerTab Tab => CareerTab.Live;
        public override string Title => "Local bands";
        public override string Eyebrow => "Live · The scene";

        private CastMember Selected => _list?.Selected?.Data as CastMember;

        protected override void Build(RectTransform body)
        {
            _list = new CareerList(Ui.Rect(body, "List").Column(0f, CareerTheme.ListWidth));
            _detail = Ui.DetailPanel(body);
            var bands = CareerApp.Career.LocalBands(CareerApp.State);
            var items = new List<ListItem> { ListItem.Heading(bands.Count == 0 ? "Nobody you know yet" : "Bands around town") };
            items.AddRange(bands.Select(b => new ListItem { Key = b.Id.ToString(), Data = b, Title = b.Name, Sub = SizeWords(b), Tag = Genre(b), TagColor = CareerWho.Genre(b.Scene) }));
            _list.SetItems(items, _selected);
            _list.SelectionChanged += ShowDetail;
            ShowDetail();
        }

        private static string Room(CastMember band)
        {
            var v = CareerApp.World.City.Venues.FirstOrDefault(x => x.Id == band.LinkedId);
            return v == null ? "smaller rooms" : "rooms like " + v.Name;
        }

        private static string Genre(CastMember band) =>
            string.IsNullOrEmpty(band.Scene) ? null : char.ToUpperInvariant(band.Scene[0]) + band.Scene.Substring(1);

        private static string SizeWords(CastMember band)
        {
            int gap = band.Size - CareerApp.Career.BandSize(CareerApp.State);
            return gap > 1 ? "Much bigger than you" : gap == 1 ? "A bit bigger than you" : gap == 0 ? "About your size" : "Smaller than you, they play " + Room(band);
        }

        public override IEnumerable<CareerButton> Buttons()
        {
            if (!(Selected is CastMember band)) yield break;
            var asks = CareerApp.Career.AsksFor(CareerApp.State, band);
            if (asks.Contains(BandAsk.Support)) yield return new CareerButton(MenuAction.Green, "AskSupport", () => Ask(BandAsk.Support));
            if (asks.Contains(BandAsk.CoHeadline)) yield return new CareerButton(MenuAction.Yellow, "AskCoHeadline", () => Ask(BandAsk.CoHeadline));
            if (asks.Contains(BandAsk.Invite) && CareerApp.Career.GigWithoutGuest(CareerApp.State) != null)
                yield return new CareerButton(MenuAction.Blue, "AskToOpen", () => Ask(BandAsk.Invite));
        }

        public override void Move(int step, bool repeat) => _list.Move(step, repeat);
        public override void Tick() => _list?.Tick();

        private void Ask(BandAsk ask)
        {
            var band = Selected;
            if (band == null) return;
            _answerKey = band.Id.ToString();
            _answer = CareerApp.Save.Run("ask-band", s => CareerApp.Career.AskBand(s, band.Id, ask)).Value.Words;
            Redraw();
        }

        private void ShowDetail()
        {
            _selected = _list.Selected?.Key;
            Ui.Clear(_detail);
            var stack = new CareerStack(_detail, CareerTheme.PanelPadding, 36f, CareerTheme.DetailTextWidth);
            if (!(Selected is CastMember band))
            {
                stack.Body("Play a few gigs and you'll start to know who else is around.");
                return;
            }

            stack.Eyebrow(SizeWords(band)).Title(band.Name).Chips(new[] { (CareerWho.Role(band), CareerWho.Genre(band.Scene)) });
            if (_answer != null && _answerKey == _selected) stack.Quote(_answer).Space(8f);
            var about = CareerApp.World.Cast.Locals.FirstOrDefault(l => l.Key == band.Key)?.About;
            if (!string.IsNullOrEmpty(about)) stack.Body(about);
            var theirs = CareerBandSongs.Of(band.Key);
            stack.Fact("Sounds", theirs?.sound ?? CareerApp.World.Scenes.FirstOrDefault(x => x.Id == band.Scene)?.Name, CareerWho.Genre(band.Scene));
            if (theirs != null) stack.Fact("Their songs", string.Join("\n", theirs.songs));
            var venue = CareerApp.World.City.Venues.FirstOrDefault(v => v.Id == band.LinkedId);
            if (venue != null) stack.Fact("Usually at", venue.Name, CareerTheme.Cyan);
            stack.Fact("With you", band.Warmth > 0.25 ? "Good mates" : band.Warmth > 0.05 ? "Friendly" : band.Warmth < -0.15 ? "A bit frosty" : "Nodding terms");
            if (CareerApp.Career.AsksFor(CareerApp.State, band).Contains(BandAsk.Invite))
                stack.Small(CareerApp.Career.GigWithoutGuest(CareerApp.State) is Booking gig
                    ? "They could open for you on " + CareerApp.LongDate(gig.Date) + "."
                    : "Book a gig and you could ask them to open it.");
        }
    }
}
