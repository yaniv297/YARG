using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BandCareer.Sim;
using TMPro;
using UnityEngine;
using YARG.Core.Input;

namespace BandCareer.Game.UI
{
    /// <summary>Where the band stands: what's next, what went well lately, the sections at a glance, money and the latest messages.</summary>
    public sealed class HomeScreen : CareerScreen
    {
        private enum Stop
        {
            Next,
            Latest,
            Repertoire,
            Live,
            Records,
            Fans,
            Money,
            Inbox,
        }

        private const float CardHeight = 240f, TileHeight = 144f, Pad = 30f, LatestWidth = 664f;
        private const int InboxRows = 6, MoneyRows = 4;

        private Stop _stop = Stop.Next;
        private List<Upcoming> _diary;
        private Highlight _latest;
        private CareerMedia _media;
        /// <summary>Moving about draws the screen again. The picture stays, so it doesn't blink.</summary>
        private bool _moving;

        public override CareerTab Tab => CareerTab.Home;
        public override string Eyebrow => "Home";

        private Upcoming Next => _diary.Count > 0 ? _diary[0] : null;

        protected override void Build(RectTransform body)
        {
            float width = CareerTheme.Width - 2f * CareerTheme.Margin;
            _media ??= new CareerMedia();
            _diary = CareerNext.Diary();
            _latest = CareerNext.Latest();
            if (_latest == null && _stop == Stop.Latest) _stop = Stop.Next;
            float latest = _latest == null ? 0f : LatestWidth;
            BuildNext(body, width - (latest > 0f ? latest + CareerTheme.Gap : 0f));
            if (_latest != null) BuildLatest(body, width - latest, latest);

            float y = CardHeight + CareerTheme.Gap, tile = (width - 3f * CareerTheme.Gap) / 4f;
            BuildTiles(body, y, tile);

            y += TileHeight + CareerTheme.Gap;
            float half = (width - CareerTheme.Gap) / 2f;
            BuildChart(Card(body, "Chart", Stop.Money).Column(0f, half, y), half, _stop == Stop.Money);
            BuildInbox(Card(body, "Inbox", Stop.Inbox).Column(half + CareerTheme.Gap, half, y), half, _stop == Stop.Inbox);
        }

        private RectTransform Card(RectTransform body, string name, Stop? stop)
        {
            var card = stop == _stop ? Ui.Highlight(body, name, CareerTheme.PanelRadius) : Ui.Panel(body, name);
            if (stop != null)
            {
                Ui.OnClick(card, () =>
                {
                    if (_stop == stop.Value) Open();
                    _stop = stop.Value;
                    Redraw();
                });
            }

            return card;
        }

        /// <summary>The first thing in the diary, and a word about the one after it.</summary>
        private void BuildNext(RectTransform body, float width)
        {
            bool on = _stop == Stop.Next;
            var card = Card(body, "Next", Stop.Next);
            card.Place(0f, 0f, width, CardHeight);
            var soft = on ? CareerTheme.OnSelected : CareerTheme.Text;
            var gigs = CareerApp.State.Gigs;
            string eyebrow = Next?.Eyebrow ?? "Next up", title = Next?.Title ?? "Nothing booked";
            _offer = Next == null && gigs.Count == 0 ? FirstOffer() : null;
            if (_offer != null)
            {
                eyebrow = "An offer";
                title = _offer.Venue.Name + " needs a band";
            }

            string line = _offer != null ? "Somebody's dropped out on " + CareerApp.LongDate(_offer.FirstDate.Value) + ". " + CareerText.Bill(CareerApp.Career.BillingOf(CareerApp.State, _offer.FirstDate.Value)) + ", two or three songs."
                : Next != null ? Next.Line : gigs.Count == 0 ? "The band hasn't played a gig yet." : "The last gig was " + CareerApp.LongDate(gigs[gigs.Count - 1].Date) + ".";
            double songs = CareerApp.State.Repertoire.Values.Sum(e => e.Song.LengthSeconds);
            string more = _offer != null ? CareerText.Room(_offer.Venue) + " · " + CareerText.Audience(_offer.Venue)
                : Next == null && gigs.Count == 0 && CareerText.IsShort(songs, CareerText.FirstSetMinutes * 60.0)
                ? "All its songs together last " + CareerApp.Count((int) Math.Round(songs / 60.0), "minute") + ". A first gig is " + CareerText.FirstSetMinutes + "."
                : RecordStep() is string record ? record
                : Next == null && NextStep() is string step ? step
                : _diary.Count < 2 ? Next?.More : _diary[1].Date != Next.Date ? "After that, " + Within(_diary[1].Short) + "."
                : _diary[1].Date == CareerApp.State.Today ? _diary[1].Short + "." : _diary[1].Title + _diary[1].Verb + " the same day.";
            // The room the gig will be in, across the whole card, darkened on the left where the words are.
            string room = Next?.Gig != null ? BandCareer.Game.CareerVenues.Preview(Next.Gig) : _offer != null ? BandCareer.Game.CareerVenues.Preview(_offer.Venue) : null;
            var picture = CareerPictures.Draw(card, room, 3f, 3f, width - 6f, CardHeight - 6f, 0f, CareerTheme.PanelRadius - 2f);
            if (picture != null)
            {
                Shade(picture.transform.parent);
                if (on) Ui.Outline(card, "Edge", CareerTheme.SelectedEdge, CareerTheme.PanelRadius, 3).rectTransform.Fill();
                soft = CareerTheme.Text;
            }

            float left = Pad + 10f, inner = width - left - Pad - 10f;
            var glyph = _offer != null ? Glyph.Deal : Next?.Gig != null ? Glyph.Gig : Next != null ? Glyph.Date : (Glyph?) null;
            // Without a picture, the kind of thing it is, big and faint on the right.
            if (picture == null && glyph != null)
            {
                var faint = on ? CareerTheme.OnSelected : CareerIcons.ColorOf(glyph.Value) ?? CareerTheme.Text;
                faint.a = 0.16f;
                CareerIcons.Draw(card, glyph.Value, width - Pad - 190f, 25f, 190f, faint);
                inner -= 150f;
            }

            var eyebrowColor = picture != null || !on ? CareerTheme.Eyebrow : CareerTheme.OnSelected;
            if (glyph != null)
            {
                CareerIcons.Draw(card, glyph.Value, left, 26f, 30f, picture == null && on ? CareerTheme.OnSelected : (Color?) null);
                Ui.Text(card, "Eyebrow", eyebrow, CareerTheme.EyebrowStyle, eyebrowColor).rectTransform.Place(left + 42f, 28f, inner - 42f, 30f);
            }
            else Ui.Text(card, "Eyebrow", eyebrow, CareerTheme.EyebrowStyle, eyebrowColor).rectTransform.Place(left, 28f, inner, 30f);

            var big = Ui.Text(card, "Title", title, new TextStyle("Barlow-Bold", 66f), CareerTheme.Bright);
            while (Ui.WidthOf(big) > inner && big.fontSize > 40f) big.fontSize -= 2f;
            big.rectTransform.Place(left, 56f, inner, 90f);

            var venue = Next?.Gig != null ? CareerApp.World.City.Venue(Next.Gig.VenueId) : _offer?.Venue;
            if (venue != null)
            {
                // A gig: where it is, then the room, the set and the money as three facts with their icons.
                Ui.Text(card, "Where", venue.Area, CareerTheme.Body, soft).rectTransform.Place(left, 138f, inner, 36f);
                float x = left;
                void Fact(Glyph g, string text)
                {
                    if (string.IsNullOrEmpty(text)) return;
                    CareerIcons.Draw(card, g, x, 182f, 28f);
                    var t = Ui.Text(card, "Fact", text, CareerTheme.Body, CareerTheme.Bright);
                    float w = Ui.WidthOf(t) + 4f;
                    t.rectTransform.Place(x + 38f, 180f, w, 36f);
                    x += 38f + w + 46f;
                }

                Fact(Glyph.Fans, "holds " + CareerText.Number(venue.Capacity));
                if (Next?.Gig != null) Fact(Glyph.Time, CareerText.SetMinutes(Next.Gig) + " min");
                Fact(Glyph.Money, ShortDeal(Next?.Gig?.Deal));
            }
            else
            {
                var said = Ui.Text(card, "Line", line, CareerTheme.Body, soft);
                while (Ui.WidthOf(said) > inner && said.fontSize > 22f) said.fontSize -= 1f;
                said.rectTransform.Place(left, 140f, inner, 36f);
                if (more != null) Ui.Text(card, "More", more, CareerTheme.Small, soft).rectTransform.Place(left, 180f, inner, 34f);
            }
        }

        /// <summary>"£80 + 15%": the deal in a few characters, for the row of facts.</summary>
        private static string ShortDeal(VenueDeal deal)
        {
            if (deal == null) return null;
            string share = Math.Round(deal.Share * 100).ToString(CultureInfo.InvariantCulture) + "%";
            return deal.Kind switch
            {
                DealKinds.Guarantee => deal.Share > 0 ? CareerApp.Money(deal.Fee) + " + " + share : CareerApp.Money(deal.Fee),
                DealKinds.Door => share + " of the door",
                DealKinds.Promoter => share + " of tickets",
                _ => CareerApp.Money(deal.Fee),
            };
        }

        private static Texture2D _shade;

        /// <summary>Dark on the left, nearly clear on the right, over a picture, so words read on it.</summary>
        private static void Shade(Transform parent)
        {
            if (_shade == null)
            {
                _shade = new Texture2D(64, 1, TextureFormat.RGBA32, false) { name = "HomeShade", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
                for (int i = 0; i < 64; i++)
                    _shade.SetPixel(i, 0, new Color(0.03f, 0.08f, 0.18f, Mathf.Lerp(0.93f, 0.25f, Mathf.SmoothStep(0f, 1f, i / 63f))));
                _shade.Apply(false, true);
            }

            var shade = Ui.Rect(parent, "Shade").gameObject.AddComponent<UnityEngine.UI.RawImage>();
            shade.raycastTarget = false;
            shade.texture = _shade;
            shade.rectTransform.Fill();
        }

        /// <summary>An icon on a round patch of its own colour, as the visual system has it.</summary>
        private static void Badge(RectTransform parent, Glyph glyph, float x, float y, float size, bool on = false)
        {
            var color = on ? CareerTheme.OnSelected : CareerIcons.ColorOf(glyph) ?? CareerTheme.Text;
            var patch = color;
            patch.a = 0.16f;
            Ui.Box(parent, "Badge", patch, size / 2f).rectTransform.Place(x, y, size, size);
            CareerIcons.Draw(parent, glyph, x + size * 0.2f, y + size * 0.2f, size * 0.6f, color);
        }

        /// <summary>A short word in a pill: outlined, or filled for the one that matters most.</summary>
        private static float Chip(RectTransform parent, string text, Color color, float x, float y, bool filled = false)
        {
            var label = Ui.Text(parent, "Chip", text, new TextStyle("Barlow-Bold", 17f, 3f, true), filled ? CareerTheme.Background : color, TextAlignmentOptions.Center);
            float w = Ui.WidthOf(label) + 22f;
            if (filled) Ui.Box(parent, "ChipBox", color, 6f).rectTransform.Place(x, y, w, 28f);
            else Ui.Outline(parent, "ChipBox", color, 6f).rectTransform.Place(x, y, w, 28f);
            label.transform.SetAsLastSibling();
            label.rectTransform.Place(x, y + 1f, w, 28f);
            return w + 10f;
        }

        private VenueOutlook _offer;

        /// <summary>
        /// A new band isn't left looking at an empty diary: a small venue that would have it, and whose crowd is the likeliest to
        /// enjoy its songs, asks first. It's an ordinary booking once it's taken, and Live has every other venue as usual.
        /// </summary>
        private static VenueOutlook FirstOffer()
        {
            var songs = CareerApp.State.Repertoire.Values.Select(e => CareerApp.World.Songs.Profile(e.Song)).ToList();
            if (songs.Count == 0) return null;
            return CareerVenues.All.Where(v => v.Accepts && v.FirstDate != null)
                .OrderByDescending(v => v.Venue.Scenes.Sum(s => s.Value * songs.Average(p => Fit.Of(p, CareerApp.World.Scene(s.Key))))).ThenBy(v => v.Venue.Id).FirstOrDefault();
        }

        private void TakeOffer()
        {
            var answer = CareerApp.Save.Run("book", s => CareerApp.Career.RequestBooking(s, _offer.Venue.Id, _offer.FirstDate.Value)).Value;
            if (!answer.Accepted) Host.GoTab(CareerTab.Live);
            else Redraw();
        }

        /// <summary>A record in the works that's big enough to finish, and the one thing to do about it.</summary>
        private static string RecordStep()
        {
            var p = CareerApp.State.Projects.FirstOrDefault(x => x.Status == ProjectStatus.InDevelopment && x.Tracks.Count > 0 && CareerAlbums.WhyNotFinished(x) == null);
            if (p == null) return null;
            string size = CareerApp.Count(p.Tracks.Count, "song");
            return p.HasName() ? p.Title + " has " + size + ": enough to finish. Pick its date." : "Your record has " + size + ": enough to finish. Name it and pick a date.";
        }

        /// <summary>With nothing in the diary: where the band has got to, so it's clear what's open to it now. Null once it's past the first steps.</summary>
        private static string NextStep()
        {
            var state = CareerApp.State;
            if (state.Gigs.Count > 0 && state.Today.DaysSince(state.Gigs[state.Gigs.Count - 1].Date) is int since && since >= 21)
                return since / 7 + " weeks since your last gig. Fans mostly come from gigs: book one.";
            int sitting = state.Recordings.Count(r => r.FirstReleaseId == null);
            if (sitting > 0 && state.Gigs.Count > 0)
                return sitting == 1 ? "A recorded song isn't out yet. Its page can put it out." : sitting + " recorded songs aren't out yet. Their pages can put one out.";
            var ready = state.Repertoire.Values.FirstOrDefault(e => RepertoireRules.IsMastered(e, CareerApp.World.Tuning) && state.Recordings.All(r => r.SongKey != e.Song.Key));
            if (state.Gigs.Count > 0 && state.Recordings.Count == 0)
                return ready != null ? ready.Song.Title + " is mastered, so it can be recorded." : "No song is mastered yet. A mastered song can be recorded.";
            var quiet = state.Recordings.Where(CareerRecords.IsOut).OrderByDescending(r => r.ReleasedOn).FirstOrDefault();
            return state.Recordings.Count < 3 && quiet != null && quiet.LastListens < 100 && !CareerRecords.Promotions(quiet).Any()
                ? CareerRecords.Song(quiet).Title + " is out, and nobody's promoting it." : null;
        }

        /// <summary>"The studio's booked..." starts small in the middle of a sentence. Names keep their capitals.</summary>
        private static string Within(string text) => text.StartsWith("The studio") ? "t" + text.Substring(1) : text;

        /// <summary>The last thing worth remembering, with its picture when it's about a record, or a big gold mark when it isn't.</summary>
        private void BuildLatest(RectTransform body, float x, float width)
        {
            bool on = _stop == Stop.Latest;
            var card = Card(body, "Latest", Stop.Latest);
            card.Place(x, 0f, width, CardHeight);
            var soft = on ? CareerTheme.OnSelected : CareerTheme.Text;
            float left = Pad;
            if (_latest.Album != null || _latest.Song != null)
            {
                const float size = CardHeight - 2f * Pad;
                if (_latest.Album != null) CareerBackdrop.Glow(CareerAlbums.Cover(card, Pad, Pad, size, _latest.Album));
                else
                {
                    var art = Ui.Rect(card, "Art").gameObject.AddComponent<UnityEngine.UI.RawImage>();
                    art.raycastTarget = false;
                    art.rectTransform.Place(Pad, Pad, size, size);
                    _media.ShowArt(CareerApp.Song(_latest.Song.SongKey), art);
                }

                left += size + 26f;
            }
            else
            {
                var gold = on ? CareerTheme.OnSelected : CareerTheme.Gold;
                CareerIcons.Draw(card, Glyph.Milestone, Pad + 10f, (CardHeight - 100f) / 2f, 100f, gold);
                left += 120f + 30f;
            }

            float inner = width - left - Pad;
            Ui.Text(card, "Eyebrow", CareerText.DateAndYear(_latest.Date), CareerTheme.EyebrowStyle, on ? CareerTheme.OnSelected : CareerTheme.Gold).rectTransform.Place(left, 34f, inner, 30f);
            var title = Ui.Text(card, "Title", _latest.Title, new TextStyle("Barlow-Bold", 40f), CareerTheme.Bright, TextAlignmentOptions.TopLeft, true);
            float height = Mathf.Min(Ui.HeightOf(title, inner), 100f) + 2f;
            title.rectTransform.Place(left, 68f, inner, height);
            if (_latest.Line != null)
                Ui.Text(card, "Line", _latest.Line, CareerTheme.Body, soft, TextAlignmentOptions.TopLeft, true).rectTransform.Place(left, 80f + height, inner, CardHeight - 80f - height - 12f);
        }

        private void BuildTiles(RectTransform body, float y, float width)
        {
            var career = CareerApp.Career;
            var state = CareerApp.State;

            // Repertoire: the songs, how many are mastered, and a step for each song lit when it is.
            int songs = state.Repertoire.Count;
            int mastered = state.Repertoire.Values.Count(e => RepertoireRules.IsMastered(e, career.World.Tuning));
            var tile = Tile(body, 0, y, width, Stop.Repertoire, Glyph.Song, "Repertoire", CareerApp.Count(songs, "song"), mastered > 0 ? mastered + " mastered" : null, null);
            if (songs > 0) Steps(tile, width, songs, mastered, _stop == Stop.Repertoire);

            // Live: what's booked, and when the next one is.
            var booked = state.Bookings.Where(b => b.Status == BookingStatus.Booked && b.Date >= state.Today).OrderBy(b => b.Date).ToList();
            string when = booked.Count == 0 ? null : booked[0].Date == state.Today ? "tonight" : "next " + booked[0].Date.Calendar.ToString("ddd", CultureInfo.InvariantCulture);
            Tile(body, 1, y, width, Stop.Live, Glyph.Gig, "Live", booked.Count == 0 ? "Nothing booked" : booked.Count + " booked", null,
                string.Join(" · ", new[] { state.Gigs.Count == 0 ? "none played yet" : CareerText.Number(state.Gigs.Count) + " played", when }.Where(t => t != null)));

            // Records: the biggest song now, its week and which way it's going, and the weeks as bars.
            var biggest = state.Recordings.Where(CareerRecords.IsOut).OrderByDescending(r => r.LastListens).FirstOrDefault();
            var coming = state.Releases.Where(r => r.Date > state.Today).OrderBy(r => r.Date).FirstOrDefault();
            string records = biggest != null ? CareerRecords.Song(biggest).Title : coming != null ? coming.Title : state.Recordings.Count > 0 ? "Recorded, no date yet" : "No records yet";
            bool spark = biggest != null && biggest.WeeklyListens.Count > 1;
            tile = Tile(body, 2, y, width, Stop.Records, Glyph.Record, "Records", records, null,
                biggest == null ? coming == null ? null : "Out " + CareerApp.ShortDate(coming.Date) : biggest.WeeklyListens.Count == 0 ? "Just out" : null, spark ? 120f : 0f);
            if (biggest != null && biggest.WeeklyListens.Count > 0)
            {
                var weeks = biggest.WeeklyListens;
                int change = weeks.Count > 1 ? weeks[weeks.Count - 1] - weeks[weeks.Count - 2] : 0;
                bool on = _stop == Stop.Records;
                var color = on ? CareerTheme.Bright : change >= 0 ? CareerTheme.Green : CareerTheme.Red;
                if (change != 0) CareerIcons.Draw(tile, change > 0 ? Glyph.Up : Glyph.Down, Pad - 6f, 94f, 34f, color);
                Ui.Text(tile, "Week", CareerText.Number(biggest.LastListens) + " a week", CareerTheme.Body, color).rectTransform.Place(Pad + (change != 0 ? 26f : 0f), 96f, width - 2f * Pad - 120f, 36f);
            }

            if (spark) Spark(tile, width, biggest.WeeklyListens, _stop == Stop.Records);

            // The fans: how many, what the last gig brought, and the share that's more than casual as a ring.
            int total = (int) CareerFans.Total(state);
            var last = state.Gigs.LastOrDefault();
            bool recent = last != null && last.NewFans > 0 && state.Today.DaysSince(last.Date) <= 14;
            tile = Tile(body, 3, y, width, Stop.Fans, Glyph.Fans, "The fans", CareerText.Number(total), null,
                recent ? null : CareerFans.Kinds(state) is var kinds && kinds.Count > 0 ? "Mostly " + kinds[0].name.ToLowerInvariant() : null, 90f);
            if (recent)
                Ui.Text(tile, "Won", "+" + CareerText.Number(last.NewFans) + " since " + last.Date.Calendar.ToString("dddd", CultureInfo.InvariantCulture), CareerTheme.Body,
                    _stop == Stop.Fans ? CareerTheme.Bright : CareerTheme.Green).rectTransform.Place(Pad, 96f, width - 2f * Pad - 90f, 36f);
            var audience = career.Audience(state);
            int keen = audience.RegularTenths + audience.DevotedTenths;
            if (total > 0) Ring(tile, width - Pad - 76f, (TileHeight - 76f) / 2f + 6f, 76f, keen / 10f, _stop == Stop.Fans);
        }

        /// <summary>A step for each song, lit green when it's mastered: up to twenty, then each step is a share.</summary>
        private static void Steps(RectTransform card, float width, int count, int lit, bool on)
        {
            int steps = Mathf.Min(count, 20);
            float inner = width - 2f * Pad, gap = 5f, w = (inner - gap * (steps - 1)) / steps;
            int on_ = Mathf.RoundToInt(steps * lit / (float) count);
            for (int i = 0; i < steps; i++)
            {
                var color = i < on_ ? on ? CareerTheme.Bright : CareerTheme.Green : CareerTheme.PanelEdge;
                Ui.Box(card, "Step", color, 5f).rectTransform.Place(Pad + i * (w + gap), 104f, w, 12f);
            }
        }

        private static Sprite _ring;

        /// <summary>A ring filled round to a share, the rest of it dim.</summary>
        private static void Ring(RectTransform card, float x, float y, float size, float share, bool on)
        {
            if (_ring == null)
            {
                const int n = 128;
                var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "HomeRing", hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
                for (int py = 0; py < n; py++)
                for (int px = 0; px < n; px++)
                {
                    float d = Vector2.Distance(new Vector2(px + 0.5f, py + 0.5f), new Vector2(n / 2f, n / 2f));
                    float a = Mathf.Clamp01(n / 2f - d) * Mathf.Clamp01(d - (n / 2f - 14f));
                    tex.SetPixel(px, py, new Color(1f, 1f, 1f, a));
                }

                tex.Apply(false, true);
                _ring = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
            }

            UnityEngine.UI.Image Part(Color color, float fill)
            {
                var image = Ui.Rect(card, "Ring").gameObject.AddComponent<UnityEngine.UI.Image>();
                image.raycastTarget = false;
                image.sprite = _ring;
                image.color = color;
                image.type = UnityEngine.UI.Image.Type.Filled;
                image.fillMethod = UnityEngine.UI.Image.FillMethod.Radial360;
                image.fillOrigin = (int) UnityEngine.UI.Image.Origin360.Top;
                image.fillClockwise = true;
                image.fillAmount = fill;
                image.rectTransform.Place(x, y, size, size);
                return image;
            }

            Part(CareerTheme.PanelEdge, 1f);
            Part(on ? CareerTheme.Bright : CareerTheme.FansColor, Mathf.Clamp01(share));
        }

        /// <summary>The last weeks of listens on the tile's right, pink, the latest in the bright colour.</summary>
        private static void Spark(RectTransform card, float width, IReadOnlyList<int> weekly, bool on)
        {
            const int bars = 10;
            const float w = 8f, gap = 3f, height = 70f;
            int from = Math.Max(0, weekly.Count - bars);
            float most = Math.Max(1, weekly.Skip(from).Max()), x = width - Pad - (weekly.Count - from) * (w + gap) + gap;
            float bottom = TileHeight - 26f;
            for (int i = from; i < weekly.Count; i++, x += w + gap)
            {
                float h = Mathf.Max(4f, height * weekly[i] / most);
                var color = i == weekly.Count - 1 ? (on ? CareerTheme.Bright : CareerTheme.Now) : on ? CareerTheme.OnSelected : CareerTheme.RecordsColor;
                Ui.Box(card, "Bar", color, 2f).rectTransform.Place(x, bottom - h, w, h);
            }
        }

        /// <summary>A tile: icon and eyebrow, a big line, and room on its right for a small chart.</summary>
        private RectTransform Tile(RectTransform body, int column, float y, float width, Stop? stop, Glyph glyph, string eyebrow, string title, string aside, string sub, float chart = 0f)
        {
            bool on = stop == _stop;
            var card = Card(body, eyebrow, stop);
            card.Place(column * (width + CareerTheme.Gap), y, width, TileHeight);
            float inner = width - 2f * Pad - chart;
            IconEyebrow(card, glyph, eyebrow, Pad, 20f, width - 2f * Pad, on);
            var heading = Ui.Text(card, "Title", title, new TextStyle("Barlow-Bold", 38f), on ? CareerTheme.Bright : CareerTheme.Title);
            while (Ui.WidthOf(heading) > inner && heading.fontSize > 26f) heading.fontSize -= 1f;
            heading.rectTransform.Place(Pad, 50f, inner, 48f);
            if (aside != null)
                Ui.Text(card, "Aside", aside, CareerTheme.Body, on ? CareerTheme.OnSelected : CareerTheme.Muted, TextAlignmentOptions.TopRight)
                    .rectTransform.Place(Pad + inner - 200f, 58f, 200f, 36f);
            if (!string.IsNullOrEmpty(sub))
            {
                var small = Ui.Text(card, "Sub", sub, CareerTheme.Body, on ? CareerTheme.OnSelected : CareerTheme.Text);
                while (Ui.WidthOf(small) > inner && small.fontSize > 20f) small.fontSize -= 1f;
                small.rectTransform.Place(Pad, 96f, inner, 36f);
            }

            return card;
        }

        /// <summary>An eyebrow with its icon in front, in its own colour.</summary>
        private static void IconEyebrow(RectTransform card, Glyph glyph, string text, float x, float y, float width, bool on)
        {
            CareerIcons.Draw(card, glyph, x, y - 2f, 30f, on ? CareerTheme.OnSelected : (Color?) null);
            Ui.Text(card, "Eyebrow", text, CareerTheme.EyebrowStyle, on ? CareerTheme.OnSelected : CareerTheme.Eyebrow).rectTransform.Place(x + 42f, y, width - 42f, 30f);
        }

        private enum Chart
        {
            Money,
            Fans,
            Listens,
        }

        /// <summary>Which chart the panel shows; Yellow goes round them, and it stays as it was left.</summary>
        private static Chart _chart = Chart.Money;

        /// <summary>The chart panel: its three names along the top, the one showing lit, then that chart.</summary>
        private static void BuildChart(RectTransform panel, float width, bool on)
        {
            float x = width - Pad;
            foreach (var c in new[] { Chart.Listens, Chart.Fans, Chart.Money })
            {
                bool shown = c == _chart;
                var label = Ui.Text(panel, "Switch", c.ToString(), CareerTheme.EyebrowStyle, shown ? on ? CareerTheme.Bright : CareerTheme.Title : on ? CareerTheme.OnSelected : CareerTheme.Muted, TextAlignmentOptions.TopRight);
                float w = Ui.WidthOf(label) + 4f;
                x -= w;
                label.rectTransform.Place(x, 22f, w, 30f);
                if (shown) Ui.Box(panel, "Under", on ? CareerTheme.Bright : CareerTheme.Now, 2f).rectTransform.Place(x, 54f, w - 12f, 3f);
                x -= 26f;
            }

            if (_chart == Chart.Money) BuildMoney(panel, width, on);
            else if (_chart == Chart.Fans) BuildFans(panel, width, on);
            else BuildListens(panel, width, on);
        }

        /// <summary>The fans the band has, big, then what gigs won it month by month.</summary>
        private static void BuildFans(RectTransform panel, float width, bool on)
        {
            var state = CareerApp.State;
            float inner = width - 2f * Pad, y = 22f;
            IconEyebrow(panel, Glyph.Fans, "Fans", Pad, y, inner, on);
            y += 46f;
            Big(panel, CareerText.Number((int) CareerFans.Total(state)), "fans", y, on ? CareerTheme.Bright : CareerTheme.FansColor, on);
            var months = new List<(string label, int value)>();
            var first = new DateTime(state.Today.Calendar.Year, state.Today.Calendar.Month, 1);
            for (int i = 6; i >= 0; i--)
            {
                var m = first.AddMonths(-i);
                months.Add((m.ToString("MMM", CultureInfo.InvariantCulture), state.Gigs.Where(g => g.Date.Calendar.Year == m.Year && g.Date.Calendar.Month == m.Month).Sum(g => g.NewFans)));
            }

            Bars(panel, Pad, y + 110f, inner, 170f, months, on ? CareerTheme.OnSelected : CareerTheme.FansColor, on);
            Caption(panel, "won at gigs, month by month", y + 110f + 170f + 40f, inner);
        }

        /// <summary>This week's listens across every song out, big, then the last twelve weeks.</summary>
        private static void BuildListens(RectTransform panel, float width, bool on)
        {
            var state = CareerApp.State;
            float inner = width - 2f * Pad, y = 22f;
            IconEyebrow(panel, Glyph.Record, "Listens", Pad, y, inner, on);
            y += 46f;
            var out_ = state.Recordings.Where(CareerRecords.IsOut).ToList();
            const int weeks = 12;
            var totals = new List<(string label, int value)>();
            for (int back = weeks - 1; back >= 0; back--)
            {
                int sum = out_.Sum(r => r.WeeklyListens.Count > back ? r.WeeklyListens[r.WeeklyListens.Count - 1 - back] : 0);
                totals.Add((back == 0 ? "now" : back % 4 == 0 ? back + "w" : "", sum));
            }

            int now = totals[totals.Count - 1].value, before = totals[totals.Count - 2].value;
            float used = Big(panel, CareerText.Number(now), "a week", y, on ? CareerTheme.Bright : CareerTheme.Title, on);
            if (now != before)
            {
                var color = on ? CareerTheme.Bright : now > before ? CareerTheme.Green : CareerTheme.Red;
                CareerIcons.Draw(panel, now > before ? Glyph.Up : Glyph.Down, Pad + used, y + 22f, 40f, color);
            }

            Bars(panel, Pad, y + 110f, inner, 170f, totals, on ? CareerTheme.OnSelected : CareerTheme.RecordsColor, on);
            Caption(panel, "every song out, week by week", y + 110f + 170f + 40f, inner);
        }

        /// <summary>A big number and its few words beside it; returns where the words end.</summary>
        private static float Big(RectTransform panel, string number, string words, float y, Color color, bool on)
        {
            var big = Ui.Text(panel, "Big", number, new TextStyle("Barlow-Bold", 72f), color);
            float w = Ui.WidthOf(big) + 4f;
            big.rectTransform.Place(Pad, y - 10f, w, 100f);
            var said = Ui.Text(panel, "Words", words, CareerTheme.Heading, on ? CareerTheme.OnSelected : CareerTheme.Muted);
            float ww = Ui.WidthOf(said) + 4f;
            said.rectTransform.Place(Pad + w + 24f, y + 22f, ww, 40f);
            return w + 24f + ww + 12f;
        }

        private static void Caption(RectTransform panel, string text, float y, float width)
        {
            if (y + 34f < panel.rect.height) Ui.Text(panel, "Caption", text, CareerTheme.Small, CareerTheme.Muted).rectTransform.Place(Pad, y, width, 34f);
        }

        /// <summary>Bars over time, the latest one in the bright colour, a label under any that has one.</summary>
        private static void Bars(RectTransform panel, float x, float y, float width, float height, List<(string label, int value)> values, Color color, bool on)
        {
            float most = Mathf.Max(1f, values.Max(v => v.value));
            float slot = width / values.Count, bar = Mathf.Min(44f, slot * 0.62f);
            for (int i = 0; i < values.Count; i++)
            {
                bool last = i == values.Count - 1;
                float h = values[i].value <= 0 ? 0f : Mathf.Max(4f, height * values[i].value / most);
                var c = last ? on ? CareerTheme.Bright : CareerTheme.Now : color;
                if (h > 0f) Ui.Box(panel, "Bar", c, 3f).rectTransform.Place(x + i * slot + (slot - bar) / 2f, y + height - h, bar, h);
                if (!string.IsNullOrEmpty(values[i].label))
                    Ui.Text(panel, "Label", values[i].label, CareerTheme.Day, last ? CareerTheme.Now : CareerTheme.Muted, TextAlignmentOptions.Top).rectTransform.Place(x + i * slot - 10f, y + height + 6f, slot + 20f, 26f);
            }

            Ui.Box(panel, "Base", CareerTheme.PanelEdge).rectTransform.Place(x, y + height, width, 2f);
        }

        /// <summary>This month: what it's made, big, then the months before it as bars, in beside out.</summary>
        private static void BuildMoney(RectTransform panel, float width, bool on)
        {
            var state = CareerApp.State;
            float inner = width - 2f * Pad, y = 22f;
            var month = CareerMoney.ThisMonth();
            IconEyebrow(panel, Glyph.Money, "Money", Pad, y, inner, on);
            y += 46f;
            if (month == null)
            {
                Ui.Text(panel, "Empty", "Nothing in or out yet this month.", CareerTheme.Body, on ? CareerTheme.OnSelected : CareerTheme.Muted).rectTransform.Place(Pad, y, inner, 36f);
                return;
            }

            int made = CareerMoney.Made(month);
            var big = Ui.Text(panel, "Made", CareerMoney.Signed(made), new TextStyle("Barlow-Bold", 72f), on ? CareerTheme.Bright : made >= 0 ? CareerTheme.Green : CareerTheme.Red);
            float bigWidth = Ui.WidthOf(big) + 4f;
            big.rectTransform.Place(Pad, y - 10f, bigWidth, 100f);
            Ui.Text(panel, "Month", "this month", CareerTheme.Heading, on ? CareerTheme.OnSelected : CareerTheme.Muted).rectTransform.Place(Pad + bigWidth + 24f, y + 22f, 260f, 40f);

            var months = CareerApp.Career.MoneyHistory(state).ToList();
            var shown = months.Skip(Math.Max(0, months.Count - 7)).ToList();
            float chartTop = y + 104f;
            float used = CareerMoney.Months(panel, Pad, chartTop, inner, shown, shown.LastOrDefault(), 170f);
            float legend = chartTop + used + 12f;
            if (legend + 34f < panel.rect.height)
            {
                Ui.Box(panel, "InKey", CareerTheme.Green, 3f).rectTransform.Place(Pad, legend + 9f, 16f, 16f);
                Ui.Text(panel, "In", "In", CareerTheme.Small, CareerTheme.Muted).rectTransform.Place(Pad + 24f, legend, 60f, 34f);
                Ui.Box(panel, "OutKey", CareerTheme.Red, 3f).rectTransform.Place(Pad + 80f, legend + 9f, 16f, 16f);
                Ui.Text(panel, "Out", "Out", CareerTheme.Small, CareerTheme.Muted).rectTransform.Place(Pad + 104f, legend, 80f, 34f);
                var top = month.In.Where(k => k.Key != LedgerKinds.Start).OrderByDescending(k => k.Value).Take(2).Select(k => CareerMoney.Kind(k.Key).ToLowerInvariant()).ToList();
                if (top.Count > 0)
                    Ui.Text(panel, "Carry", "per month · " + string.Join(" and ", top) + " carry it", CareerTheme.Small, CareerTheme.Muted).rectTransform.Place(Pad + 190f, legend, inner - 190f, 34f);
            }
        }

        private static void BuildInbox(RectTransform panel, float width, bool on)
        {
            var state = CareerApp.State;
            float inner = width - 2f * Pad, y = 22f;
            int unread = state.Inbox.Count(m => !m.Read);
            IconEyebrow(panel, Glyph.Message, "Inbox" + (OfferScreen.Waiting.Count + RoadOfferScreen.Waiting.Count is int w && w > 0 ? " · " + w + " to answer" : unread > 0 ? " · " + CareerText.Number(unread) + " new" : ""), Pad, y, inner, on);
            y += 50f;
            if (state.Inbox.Count == 0)
            {
                Ui.Text(panel, "Empty", "Nobody's written yet.", CareerTheme.Body, CareerTheme.Muted).rectTransform.Place(Pad, y, inner, 36f);
                return;
            }

            float height = panel.rect.height > 100f ? panel.rect.height : 460f;
            foreach (var message in state.Inbox.OrderByDescending(m => m.Date).ThenByDescending(m => m.Id))
            {
                var chips = Chips(message);
                float row = chips.Count > 0 ? 80f : 56f;
                if (y + row > height - 12f) break;
                Badge(panel, CareerIcons.Of(message), Pad, y + (row - 52f) / 2f - 4f, 48f, on);
                float x = Pad + 66f;
                Ui.Text(panel, "Date", message.Date.Calendar.ToString("d MMM", CultureInfo.InvariantCulture), CareerTheme.Small, on ? CareerTheme.OnSelected : CareerTheme.Muted, TextAlignmentOptions.TopRight)
                    .rectTransform.Place(Pad + inner - 110f, y + 2f, 110f, 34f);
                var title = Ui.Text(panel, "Text", message.Title, CareerTheme.Body, on ? CareerTheme.Bright : message.Read ? CareerTheme.Title : CareerTheme.Amber);
                float room = inner - 66f - 120f;
                while (Ui.WidthOf(title) > room && title.fontSize > 21f) title.fontSize -= 1f;
                title.rectTransform.Place(x, y, room, 36f);
                foreach (var (text, color, filled) in chips) x += Chip(panel, text, on ? CareerTheme.OnSelected : color, x, y + 38f, filled && !on);
                y += row;
            }
        }

        /// <summary>The few words a message earns as pills: a sell-out, the fans a gig won, being new.</summary>
        private static List<(string, Color, bool)> Chips(Message message)
        {
            var chips = new List<(string, Color, bool)>();
            if (!message.Read) chips.Add(("New", CareerTheme.Amber, true));
            var gig = message.GigId == null ? null : CareerApp.State.Gigs.FirstOrDefault(g => g.Id == message.GigId);
            if (gig != null)
            {
                if (gig.SoldOut) chips.Add(("Sold out", CareerTheme.Pink, true));
                if (gig.NewFans > 0) chips.Add(("+" + CareerText.Number(gig.NewFans) + " fans", CareerTheme.FansColor, false));
            }
            else if (message.Kind == "radio") chips.Add(("On the radio", CareerTheme.RadioColor, false));
            else if (message.Kind == "milestone") chips.Add(("Milestone", CareerTheme.Gold, false));
            return chips;
        }

        public override IEnumerable<CareerButton> Buttons()
        {
            string label = _stop == Stop.Next ? Next?.ButtonLabel ?? (_offer != null ? "TakeGig" : "FindGig") : _stop == Stop.Latest ? _latest.ButtonLabel : "Open";
            yield return new CareerButton(MenuAction.Green, label, Open);
            yield return new CareerButton(MenuAction.Yellow, "SwitchChart", () =>
            {
                _chart = (Chart) (((int) _chart + 1) % 3);
                _moving = true;
                Redraw();
            });
        }

        public override void Detach()
        {
            if (!_moving)
            {
                _media?.Dispose();
                _media = null;
            }

            _moving = false;
            base.Detach();
        }

        public override void Move(int step, bool repeat)
        {
            // The inbox is last, and there's nothing to open in an empty one.
            int count = CareerApp.State.Inbox.Count > 0 ? (int) Stop.Inbox + 1 : (int) Stop.Inbox, next = (int) _stop;
            do
            {
                next += step;
                if (next < 0 || next >= count)
                {
                    if (repeat) return;
                    next = (next + count) % count;
                }
            }
            while (next == (int) Stop.Latest && _latest == null);

            _stop = (Stop) next;
            _moving = true;
            Redraw();
        }

        private void Open()
        {
            if (_stop == Stop.Next && Next != null) Next.Open(Host);
            else if (_stop == Stop.Next && _offer != null) TakeOffer();
            else if (_stop == Stop.Latest && _latest != null) _latest.Open(Host);
            else if (_stop == Stop.Inbox) Host.Go(new InboxScreen());
            else if (_stop == Stop.Fans) Host.GoTab(CareerTab.Fans);
            else if (_stop == Stop.Money) Host.GoTab(_chart == Chart.Fans ? CareerTab.Fans : _chart == Chart.Listens ? CareerTab.Records : CareerTab.Management);
            else Host.GoTab(_stop == Stop.Repertoire ? CareerTab.Repertoire : _stop == Stop.Records ? CareerTab.Records : CareerTab.Live);
        }

        /// <summary>The next gig is what Home should be pointing at when time has just stopped for it.</summary>
        public void ShowNextGig() => _stop = Stop.Next;
    }
}
