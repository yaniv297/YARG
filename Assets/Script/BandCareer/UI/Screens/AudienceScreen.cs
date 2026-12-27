using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;
using TMPro;
using UnityEngine;
using YARG.Core.Input;

namespace BandCareer.Game.UI
{
    /// <summary>Who likes the band, roughly how many of them there are, which kind of music they come from, and what brought them.</summary>
    public sealed class AudienceScreen : CareerScreen
    {
        private const float BarTop = 108f, BarHeight = 78f, PanelTop = 300f, Pad = 34f;
        private const int MostRecords = 7;

        public override CareerTab Tab => CareerTab.Fans;
        public override string Eyebrow => "The fans";

        protected override void Build(RectTransform body)
        {
            const float width = CareerTheme.Width - 2f * CareerTheme.Margin, half = (width - CareerTheme.Gap) / 2f;
            var audience = CareerApp.Career.Audience(CareerApp.State);
            Ui.Text(body, "Fans", CareerFans.Count(CareerFans.Total(CareerApp.State)), new TextStyle("Barlow-Bold", 78f), CareerTheme.Bright).rectTransform.Place(4f, -10f, width, 100f);
            BuildBar(body, width, audience);
            BuildHistory(body, 620f, 0f, width - 620f, 92f);
            BuildReasons(Ui.Panel(body, "Why").Column(0f, half, PanelTop), half, audience);
            BuildRecords(Ui.Panel(body, "Records").Column(half + CareerTheme.Gap, half, PanelTop), half, audience);
        }

        /// <summary>
        /// The fans the band has won at gigs, added up gig by gig over its whole career, with its records marked along the bottom.
        /// Only what's dated: the save has no fan count week by week, so it's the gigs' share of the story, and says so.
        /// </summary>
        private static void BuildHistory(RectTransform body, float x, float y, float width, float height)
        {
            var state = CareerApp.State;
            var gigs = state.Gigs.Where(g => g.NewFans > 0 || g.Attendance > 0).OrderBy(g => g.Date).ToList();
            if (gigs.Count < 2) return;
            var first = gigs[0].Date;
            int days = Mathf.Max(1, state.Today.DaysSince(first));
            int total = gigs.Sum(g => g.NewFans);
            if (total <= 0) return;
            const float caption = 26f, marks = 24f;
            float top = y + caption, plot = height - caption - marks;
            Vector2 At(GameDate date, int won) => new Vector2(x + width * Mathf.Clamp01(date.DaysSince(first) / (float) days), top + plot - plot * won / (float) total);

            Ui.Text(body, "Caption", "Fans won at gigs, since " + CareerText.DateAndYear(first), CareerTheme.Small, CareerTheme.Muted, TextAlignmentOptions.TopRight)
                .rectTransform.Place(x, y - 6f, width, 30f);
            Ui.Box(body, "Base", CareerTheme.PanelEdge).rectTransform.Place(x, top + plot, width, 2f);
            // Records out under the line, in their colour; albums first, and none on top of another.
            float lastMark = float.MinValue;
            var released = state.Releases.Where(r => r.Date <= state.Today && r.Date.DaysSince(first) >= 0).OrderBy(r => r.Date).ToList();
            // A long career has too many singles to mark: then only the albums, so the marks still mean something.
            if (released.Count > 8) released = released.Where(CareerAlbums.IsAlbum).ToList();
            foreach (var r in released)
            {
                var at = At(r.Date, 0);
                if (at.x - lastMark < Mathf.Max(26f, width / 8f)) continue;
                CareerIcons.Draw(body, CareerAlbums.IsAlbum(r) ? Glyph.Album : Glyph.Record, at.x - 10f, at.y + 4f, 20f);
                lastMark = at.x;
            }

            int won = 0;
            var last = At(first, 0);
            foreach (var g in gigs)
            {
                won += g.NewFans;
                var next = At(g.Date, won);
                CareerMap.Line(body, last, new Vector2(next.x, last.y), CareerTheme.FansColor, 3f);
                CareerMap.Line(body, new Vector2(next.x, last.y - 1.5f), new Vector2(next.x, next.y - 1.5f), CareerTheme.FansColor, 3f);
                last = next;
            }

            var now = At(state.Today, won);
            CareerMap.Line(body, last, now, CareerTheme.FansColor, 3f);
            CareerMap.Dot(body, now, 12f, CareerTheme.Now, 10f);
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
                Ui.Text(body, "Nobody", "Every band starts by playing to its mates.", CareerTheme.Body, CareerTheme.Muted).rectTransform.Place(4f, BarTop + BarHeight + 14f, width, 36f);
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
            var stack = new CareerStack(panel, Pad, 28f, width - 2f * Pad).Eyebrow("What kind of fans", CareerTheme.Pink).Space(4f);
            var kinds = CareerFans.Kinds(CareerApp.State);
            int friends = CareerFans.Friends(CareerApp.State), most = System.Math.Max(friends, kinds.Count > 0 ? kinds[0].fans : 0);
            if (friends > 0) stack.Fact("Friends and family", CareerText.Number(friends)).Meter(friends / (float) most, CareerTheme.Pink);
            if (kinds.Count == 0) stack.Body("You're playing to your mates so far. New fans come from gigs.");
            foreach (var (name, fans) in kinds) stack.Fact(name, CareerText.Number(fans)).Meter(fans / (float) most, CareerTheme.Line);
            foreach (var a in CareerAnnouncements.Open) stack.Space(2f).Small(CareerAnnouncements.Name(a) + ", announced " + CareerText.DateAndYear(a.Date), CareerTheme.Cyan);
        }

        private static void BuildRecords(RectTransform panel, float width, AudienceView audience)
        {
            var stack = new CareerStack(panel, Pad, 28f, width - 2f * Pad);
            if (audience.Lines.Count > 0)
            {
                stack.Eyebrow("What they're like", CareerTheme.Pink).Space(4f);
                foreach (string line in audience.Lines) stack.Body(line, CareerTheme.Title);
                stack.Space(14f);
            }

            stack.Eyebrow("Where they came from", CareerTheme.Pink).Space(4f);
            // Only as many lines as the panel has room for: half for the best gigs, then friends, then the records.
            const float row = 56f;
            int room = Mathf.Max(0, Mathf.FloorToInt((panel.rect.height - Pad - stack.Y) / row));
            int friends = CareerFans.Friends(CareerApp.State);
            if (friends > 0 && room > 0) room--;
            var gigs = CareerApp.State.Gigs.Where(g => g.NewFans > 0 && g.VenueId != null).OrderByDescending(g => g.NewFans).ThenByDescending(g => g.Date)
                .Take(Mathf.Min(4, Mathf.Max(1, (room + 1) / 2))).Take(room).ToList();
            foreach (var g in gigs)
            {
                var venue = CareerApp.World.City.Venue(g.VenueId);
                var picture = venue == null ? null : CareerPictures.Load(BandCareer.Game.CareerVenues.Preview(venue));
                stack.PictureRow(picture, true, venue?.Name + ", " + CareerApp.ShortDate(g.Date), "+" + CareerText.Number(g.NewFans), CareerTheme.FansColor);
            }

            if (friends > 0) stack.PictureRow(null, false, "Friends and family", "there from the start", CareerTheme.Muted, Glyph.Heart);
            var state = CareerApp.State;
            var won = state.Recordings.Where(CareerRecords.IsOut).Select(r => (name: CareerRecords.Song(r).Title, fans: r.FansWon, art: (System.Func<Texture>) (() => CareerSongArt.Of(r.SongKey))))
                .Concat(state.Releases.Where(r => CareerAlbums.IsAlbum(r) && r.Date <= state.Today)
                    .Select(r => (name: r.Title + ", the " + (r.Kind == ReleaseKind.EP ? "EP" : "album"), fans: r.Album.FansWon, art: (System.Func<Texture>) (() => CareerAlbums.CoverPicture(r)))))
                .Where(x => x.fans > 0).OrderByDescending(x => x.fans).Take(Mathf.Min(MostRecords, room - gigs.Count)).ToList();
            foreach (var (name, fans, art) in won) stack.PictureRow(art(), false, name, "+" + CareerText.Number(fans), CareerTheme.FansColor);
            if (won.Count == 0 && gigs.Count == 0 && state.Gigs.Count > 0) stack.Body("From the gigs, mostly.");
        }

        public override IEnumerable<CareerButton> Buttons()
        {
            yield return new CareerButton(MenuAction.Green, "WhatPeopleSay", () => Host.Go(new WordOnTheStreetScreen()));
            yield return new CareerButton(MenuAction.Yellow, "Announce", () => Host.Go(new AnnounceScreen()));
            if (CareerApp.State.Identity.Eras.Count > 0) yield return new CareerButton(MenuAction.Blue, "Eras", () => Host.Go(new ErasScreen()));
        }
    }
}
