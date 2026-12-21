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

        private const float CardHeight = 216f, TileHeight = 168f, Pad = 30f, LatestWidth = 664f;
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
            BuildMoney(Card(body, "Money", Stop.Money).Column(0f, half, y), half, _stop == Stop.Money);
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
            // The room the gig will be in, as the gig will show it.
            float left = Pad + 6f;
            string room = Next?.Gig != null ? BandCareer.Game.CareerVenues.Preview(Next.Gig) : _offer != null ? BandCareer.Game.CareerVenues.Preview(_offer.Venue) : null;
            const float pictureHeight = CardHeight - 2f * 22f;
            if (CareerPictures.Draw(card, room, 22f, 22f, pictureHeight * 16f / 9f, pictureHeight) != null) left = 22f + pictureHeight * 16f / 9f + 30f;
            float inner = width - left - Pad - 6f;
            var glyph = _offer != null ? Glyph.Deal : Next?.Gig != null ? Glyph.Gig : Next != null ? Glyph.Date : (Glyph?) null;
            if (glyph != null)
            {
                CareerIcons.Draw(card, glyph.Value, left, 31f, 30f, on ? CareerTheme.OnSelected : (Color?) null);
                Ui.Text(card, "Eyebrow", eyebrow, CareerTheme.EyebrowStyle, soft).rectTransform.Place(left + 42f, 32f, inner - 42f, 30f);
            }
            else Ui.Text(card, "Eyebrow", eyebrow, CareerTheme.EyebrowStyle, soft).rectTransform.Place(left, 32f, inner, 30f);
            Ui.Text(card, "Title", title, CareerTheme.PanelTitle, CareerTheme.Bright).rectTransform.Place(left, 60f, inner, 64f);
            var said = Ui.Text(card, "Line", line, CareerTheme.Body, soft);
            // Beside the picture a long line gets slightly smaller letters rather than losing its end.
            while (Ui.WidthOf(said) > inner && said.fontSize > 22f) said.fontSize -= 1f;
            said.rectTransform.Place(left, 128f, inner, 36f);
            if (more != null) Ui.Text(card, "More", more, CareerTheme.Small, soft).rectTransform.Place(left, 164f, inner, 34f);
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

        /// <summary>The last thing worth remembering, with its picture when it's about a record.</summary>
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

            float inner = width - left - Pad;
            Ui.Text(card, "Eyebrow", CareerText.DateAndYear(_latest.Date), CareerTheme.EyebrowStyle, on ? CareerTheme.OnSelected : CareerTheme.Pink).rectTransform.Place(left, 32f, inner, 30f);
            var title = Ui.Text(card, "Title", _latest.Title, new TextStyle("Barlow-Bold", 36f), CareerTheme.Bright, TextAlignmentOptions.TopLeft, true);
            float height = Mathf.Min(Ui.HeightOf(title, inner), 88f) + 2f;
            title.rectTransform.Place(left, 66f, inner, height);
            if (_latest.Line != null)
                Ui.Text(card, "Line", _latest.Line, CareerTheme.Small, soft, TextAlignmentOptions.TopLeft, true).rectTransform.Place(left, 72f + height, inner, CardHeight - 72f - height - 12f);
        }

        private void BuildTiles(RectTransform body, float y, float width)
        {
            var career = CareerApp.Career;
            var state = CareerApp.State;

            int mastered = state.Repertoire.Values.Count(e => RepertoireRules.IsMastered(e, career.World.Tuning));
            int unplayed = state.Repertoire.Values.Count(e => !e.Debuted);
            Tile(body, 0, y, width, Stop.Repertoire, Glyph.Song, "Repertoire",
                CareerApp.Count(state.Repertoire.Count, "song") + (mastered > 0 ? " · " + mastered + " mastered" : ""),
                unplayed == 0 ? "All of them have been played live" : unplayed == 1 ? "1 hasn't been played live" : unplayed + " haven't been played live");

            int booked = state.Bookings.Count(b => b.Status == BookingStatus.Booked);
            Tile(body, 1, y, width, Stop.Live, Glyph.Gig, "Live", booked == 0 ? "No gigs booked" : CareerApp.Count(booked, "gig") + " booked",
                state.Gigs.Count == 0 ? "None played yet" : CareerText.Number(state.Gigs.Count) + " played");

            var biggest = state.Recordings.Where(CareerRecords.IsOut).OrderByDescending(r => r.LastListens).FirstOrDefault();
            var coming = state.Releases.Where(r => r.Date > state.Today).OrderBy(r => r.Date).FirstOrDefault();
            string records = biggest != null ? CareerRecords.Song(biggest).Title : coming != null ? coming.Title : state.Recordings.Count > 0 ? "Recorded, no date yet" : "No records yet";
            string listens = biggest == null ? null : (biggest.WeeklyListens.Count == 0 ? "Just out" : CareerText.Number(biggest.LastListens) + " listens this week");
            string next = coming == null ? null : (biggest == null ? "Comes out " : coming.Title + " is out ") + CareerApp.ShortDate(coming.Date);
            var tile = Tile(body, 2, y, width, Stop.Records, Glyph.Record, "Records", records, string.Join("\n", new[] { listens, next }.Where(s => s != null)));
            if (biggest != null && biggest.WeeklyListens.Count > 1) Spark(tile, width, biggest.WeeklyListens, _stop == Stop.Records);

            var audience = career.Audience(state);
            Tile(body, 3, y, width, Stop.Fans, Glyph.Fans, "The fans", CareerFans.Count(CareerFans.Total(state)),
                CareerFans.Kinds(state) is var kinds && kinds.Count > 0 ? "Mostly " + kinds[0].name.ToLowerInvariant() : audience.Lines.FirstOrDefault());
        }

        /// <summary>An eyebrow with its icon in front.</summary>
        private static void IconEyebrow(RectTransform card, Glyph glyph, string text, float x, float y, float width, bool on)
        {
            CareerIcons.Draw(card, glyph, x, y - 1f, 30f, on ? CareerTheme.OnSelected : (Color?) null);
            Ui.Text(card, "Eyebrow", text, CareerTheme.EyebrowStyle, on ? CareerTheme.OnSelected : CareerTheme.Pink).rectTransform.Place(x + 42f, y, width - 42f, 30f);
        }

        /// <summary>The last weeks of listens in the tile's top right corner, the latest in the bright colour.</summary>
        private static void Spark(RectTransform card, float width, IReadOnlyList<int> weekly, bool on)
        {
            const int bars = 8;
            const float w = 9f, gap = 4f, height = 30f;
            int from = Math.Max(0, weekly.Count - bars);
            float most = Math.Max(1, weekly.Skip(from).Max()), x = width - Pad - (weekly.Count - from) * (w + gap) + gap;
            for (int i = from; i < weekly.Count; i++, x += w + gap)
            {
                float h = Mathf.Max(3f, height * weekly[i] / most);
                var color = i == weekly.Count - 1 ? (on ? CareerTheme.Bright : CareerTheme.Now) : on ? CareerTheme.OnSelected : CareerTheme.Muted;
                if (i != weekly.Count - 1) color.a = 0.55f;
                Ui.Box(card, "Bar", color, 2f).rectTransform.Place(x, 22f + height - h, w, h);
            }
        }

        private RectTransform Tile(RectTransform body, int column, float y, float width, Stop? stop, Glyph glyph, string eyebrow, string title, string sub)
        {
            bool on = stop == _stop;
            var card = Card(body, eyebrow, stop);
            card.Place(column * (width + CareerTheme.Gap), y, width, TileHeight);
            float inner = width - 2f * Pad;
            IconEyebrow(card, glyph, eyebrow, Pad, 22f, inner, on);
            var heading = Ui.Text(card, "Title", title, CareerTheme.Heading, on ? CareerTheme.Bright : CareerTheme.Title, TextAlignmentOptions.TopLeft, true);
            bool twoLines = Ui.WidthOf(heading) > inner;
            heading.rectTransform.Place(Pad, 52f, inner, twoLines ? 84f : 42f);
            if (twoLines) return card;
            if (string.IsNullOrEmpty(sub)) return card;
            var small = Ui.Text(card, "Sub", sub, CareerTheme.Small, on ? CareerTheme.OnSelected : CareerTheme.Text, TextAlignmentOptions.TopLeft, true);
            // Whatever doesn't fit goes a sentence at a time.
            const float room = 62f;
            for (int end = sub.LastIndexOf(". ", System.StringComparison.Ordinal); end > 0 && Ui.HeightOf(small, inner) > room; end = sub.LastIndexOf(". ", end - 1, System.StringComparison.Ordinal))
                small.text = sub.Substring(0, end + 1);
            // One long sentence gets slightly smaller letters instead.
            while (Ui.HeightOf(small, inner) > room && small.fontSize > 19f) small.fontSize -= 1f;
            small.rectTransform.Place(Pad, 94f, inner, room);
            return card;
        }

        /// <summary>This month: what came in, what went out, and how that leaves it.</summary>
        private static void BuildMoney(RectTransform panel, float width, bool on)
        {
            var state = CareerApp.State;
            var soft = on ? CareerTheme.OnSelected : CareerTheme.Text;
            var bright = on ? CareerTheme.Bright : CareerTheme.Title;
            float inner = width - 2f * Pad, y = 22f;
            var month = CareerMoney.ThisMonth();
            IconEyebrow(panel, Glyph.Money, "Money · " + state.Today.Calendar.ToString("MMMM", CultureInfo.InvariantCulture) + " so far", Pad, y, inner, on);
            y += 42f;
            if (month == null)
            {
                Ui.Text(panel, "Empty", "Nothing in or out yet this month.", CareerTheme.Small, on ? CareerTheme.OnSelected : CareerTheme.Muted).rectTransform.Place(Pad, y, inner, 34f);
                return;
            }

            const float between = 60f;
            float half = (inner - between) / 2f;
            Side(panel, Pad, y, half, "In", month.In, soft, on ? CareerTheme.Bright : CareerTheme.Green, bright);
            Side(panel, Pad + half + between, y, half, "Out", month.Out, soft, bright, bright);
            Ui.Text(panel, "Net", CareerMoney.UpOrDown(CareerMoney.Made(month)) + " this month" + (CareerMoney.Savings(month) > 0 ? ", not counting the savings" : ""), CareerTheme.Body, bright).rectTransform.Place(Pad, y + 218f, inner, 38f);
        }

        private static void Side(RectTransform panel, float x, float y, float width, string title, List<KeyValuePair<string, int>> kinds, Color soft, Color total, Color bright)
        {
            void Line(string name, string amount, TextStyle style, Color left, Color right)
            {
                Ui.Text(panel, "Name", name, style, left).rectTransform.Place(x, y, width - 120f, 40f);
                Ui.Text(panel, "Amount", amount, style, right, TextAlignmentOptions.TopRight).rectTransform.Place(x + width - 160f, y, 160f, 40f);
            }

            Line(title, CareerApp.Money(kinds.Sum(k => k.Value)), CareerTheme.Heading, bright, total);
            y += 46f;
            bool all = kinds.Count <= MoneyRows;
            foreach (var k in all ? kinds : kinds.Take(MoneyRows - 1))
            {
                Line(CareerMoney.Kind(k.Key), CareerApp.Money(k.Value), CareerTheme.Small, soft, soft);
                y += 40f;
            }

            if (!all) Line("The rest", CareerApp.Money(kinds.Skip(MoneyRows - 1).Sum(k => k.Value)), CareerTheme.Small, soft, soft);
        }

        private static void BuildInbox(RectTransform panel, float width, bool on)
        {
            var state = CareerApp.State;
            float inner = width - 2f * Pad, y = 22f;
            int unread = state.Inbox.Count(m => !m.Read);
            IconEyebrow(panel, Glyph.Message, "Inbox" + (OfferScreen.Waiting.Count + RoadOfferScreen.Waiting.Count is int w && w > 0 ? " · " + w + " to answer" : unread > 0 ? " · " + CareerText.Number(unread) + " new" : ""), Pad, y, inner, on);
            y += 42f;
            if (state.Inbox.Count == 0)
            {
                Ui.Text(panel, "Empty", "Nobody's written yet.", CareerTheme.Small, CareerTheme.Muted).rectTransform.Place(Pad, y, inner, 34f);
                return;
            }

            foreach (var message in state.Inbox.OrderByDescending(m => m.Date).ThenByDescending(m => m.Id).Take(InboxRows))
            {
                // Unread ones stand out in the same amber as the count on the Home tab.
                Row(panel, y, inner, message.Date, message.Title, on ? CareerTheme.Bright : message.Read ? CareerTheme.Text : CareerTheme.Amber,
                    message.Read ? null : "New", CareerTheme.Amber, on ? CareerTheme.OnSelected : message.Read ? CareerTheme.Muted : CareerTheme.Amber,
                    CareerIcons.Of(message), on);
                y += 42f;
            }
        }

        private static void Row(RectTransform panel, float y, float width, GameDate date, string text, Color color, string right, Color rightColor, Color? dateColor = null,
            Glyph? glyph = null, bool on = false)
        {
            float dateWidth = 100f, rightWidth = 150f;
            Ui.Text(panel, "Date", date.Calendar.ToString("d MMM", CultureInfo.InvariantCulture), CareerTheme.Small, dateColor ?? CareerTheme.Muted)
                .rectTransform.Place(Pad, y, dateWidth, 34f);
            if (glyph != null)
            {
                CareerIcons.Draw(panel, glyph.Value, Pad + dateWidth, y + 1f, 30f, on ? CareerTheme.OnSelected : (Color?) null);
                dateWidth += 42f;
            }

            Ui.Text(panel, "Text", text, CareerTheme.Small, color)
                .rectTransform.Place(Pad + dateWidth, y, width - dateWidth - (right == null ? 0f : rightWidth), 34f);
            if (right != null)
                Ui.Text(panel, "Right", right, CareerTheme.Small, rightColor, TextAlignmentOptions.TopRight)
                    .rectTransform.Place(Pad + width - rightWidth, y, rightWidth, 34f);
        }

        public override IEnumerable<CareerButton> Buttons()
        {
            string label = _stop == Stop.Next ? Next?.ButtonLabel ?? (_offer != null ? "TakeGig" : "FindGig") : _stop == Stop.Latest ? _latest.ButtonLabel : "Open";
            yield return new CareerButton(MenuAction.Green, label, Open);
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
            else if (_stop == Stop.Money) Host.GoTab(CareerTab.Management);
            else Host.GoTab(_stop == Stop.Repertoire ? CareerTab.Repertoire : _stop == Stop.Records ? CareerTab.Records : CareerTab.Live);
        }

        /// <summary>The next gig is what Home should be pointing at when time has just stopped for it.</summary>
        public void ShowNextGig() => _stop = Stop.Next;
    }
}
