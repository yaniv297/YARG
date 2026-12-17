using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;
using TMPro;
using UnityEngine;
using YARG.Core.Input;

namespace BandCareer.Game.UI
{
    /// <summary>Who likes the band, roughly how many of them there are, how much they care, and why. Never exact counts.</summary>
    public sealed class AudienceScreen : CareerScreen
    {
        private const float BarTop = 108f, BarHeight = 78f, PanelTop = 300f, Pad = 34f;
        private const int MostRecords = 7;

        public override CareerTab Tab => CareerTab.Home;
        public override string Eyebrow => "Home · The fans";

        protected override void Build(RectTransform body)
        {
            const float width = CareerTheme.Width - 2f * CareerTheme.Margin, half = (width - CareerTheme.Gap) / 2f;
            var audience = CareerApp.Career.Audience(CareerApp.State);
            Ui.Text(body, "Fans", audience.Headline, new TextStyle("Barlow-Bold", 78f), CareerTheme.Bright).rectTransform.Place(4f, -10f, width, 100f);
            BuildBar(body, width, audience);
            BuildReasons(Ui.Panel(body, "Why").Column(0f, half, PanelTop), half, audience);
            BuildRecords(Ui.Panel(body, "Records").Column(half + CareerTheme.Gap, half, PanelTop), half);
        }

        private static void BuildBar(RectTransform body, float width, AudienceView audience)
        {
            var parts = new[]
            {
                (tenths: audience.CasualTenths, name: "Casual following", about: "They know a song or two", color: CareerTheme.Line),
                (tenths: audience.RegularTenths, name: "Regular listeners", about: "They come back for more", color: CareerTheme.Pink),
                (tenths: audience.DevotedTenths, name: "Devoted", about: "They know every word", color: CareerTheme.Amber),
            }.Where(p => p.tenths > 0).ToList();
            if (parts.Count == 0)
            {
                Ui.Box(body, "Empty", CareerTheme.PanelEdge, 12f).rectTransform.Place(0f, BarTop, width, BarHeight);
                Ui.Text(body, "Nobody", "Every band starts with nobody.", CareerTheme.Body, CareerTheme.Muted).rectTransform.Place(4f, BarTop + BarHeight + 14f, width, 36f);
                return;
            }

            // A thin part still needs its name under it, so every part has a least width.
            const float gap = 8f, least = 300f;
            float free = width - gap * (parts.Count - 1);
            var widths = parts.Select(p => Mathf.Max(least, free * p.tenths / 10f)).ToList();
            float over = widths.Sum() - free;
            int widest = widths.IndexOf(widths.Max());
            widths[widest] -= over;

            float x = 0f;
            for (int i = 0; i < parts.Count; i++)
            {
                var (_, name, about, color) = parts[i];
                Ui.Box(body, name, color, 12f).rectTransform.Place(x, BarTop, widths[i], BarHeight);
                Ui.Text(body, name, name, CareerTheme.Heading, color == CareerTheme.Line ? CareerTheme.Title : color).rectTransform.Place(x + 4f, BarTop + BarHeight + 10f, widths[i], 42f);
                Ui.Text(body, "About", about, CareerTheme.Small, CareerTheme.Muted).rectTransform.Place(x + 4f, BarTop + BarHeight + 50f, widths[i], 34f);
                x += widths[i] + gap;
            }
        }

        private static void BuildReasons(RectTransform panel, float width, AudienceView audience)
        {
            var stack = new CareerStack(panel, Pad, 28f, width - 2f * Pad).Eyebrow("What they're like", CareerTheme.Pink).Space(4f);
            if (audience.Lines.Count == 0) stack.Body("Too few of them to say.");
            foreach (string line in audience.Lines) stack.Heading(line, CareerTheme.Title).Space(10f);
            foreach (var a in CareerAnnouncements.Open) stack.Space(2f).Small(CareerAnnouncements.Name(a) + ", announced " + CareerText.DateAndYear(a.Date), CareerTheme.Cyan);
        }

        private static void BuildRecords(RectTransform panel, float width)
        {
            var stack = new CareerStack(panel, Pad, 28f, width - 2f * Pad).Eyebrow("The records that won them", CareerTheme.Pink).Space(4f);
            var state = CareerApp.State;
            var won = state.Recordings.Where(CareerRecords.IsOut).Select(r => (name: CareerRecords.Song(r).Title, fans: r.FansWon))
                .Concat(state.Releases.Where(r => CareerAlbums.IsAlbum(r) && r.Date <= state.Today).Select(r => (name: r.Title + ", the " + (r.Kind == ReleaseKind.EP ? "EP" : "album"), fans: r.Album.FansWon)))
                .Where(x => x.fans > 0).OrderByDescending(x => x.fans).Take(MostRecords).ToList();
            foreach (var (name, fans) in won) stack.Fact(name, CareerApp.Count(fans, "fan"));
            if (won.Count == 0) stack.Body((state.Recordings.Any(CareerRecords.IsOut) ? "None yet." : "Nothing's out yet.") + (state.Gigs.Count > 0 ? " The ones there are came from gigs." : ""));
        }

        public override IEnumerable<CareerButton> Buttons()
        {
            yield return new CareerButton(MenuAction.Yellow, "Announce", () => Host.Go(new AnnounceScreen()));
            if (CareerApp.State.Recordings.Any(CareerRecords.IsOut)) yield return new CareerButton(MenuAction.Orange, "SpotifyPage", () => Host.Go(new SpotifyScreen()));
            if (CareerApp.State.Identity.Eras.Count > 0) yield return new CareerButton(MenuAction.Blue, "Eras", () => Host.Go(new ErasScreen()));
        }
    }
}
