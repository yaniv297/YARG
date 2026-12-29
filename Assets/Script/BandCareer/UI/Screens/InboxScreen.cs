using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BandCareer.Sim;
using UnityEngine;
using YARG.Core.Input;

namespace BandCareer.Game.UI
{
    /// <summary>Every message the band has had, newest first. A message about a gig opens its report.</summary>
    public sealed class InboxScreen : CareerScreen
    {
        /// <summary>How long a message is on screen before it counts as read, so going past it doesn't.</summary>
        private const float ReadAfter = 0.3f;

        private string _selected;
        private CareerList _list;
        private RectTransform _detail;
        private float _shownAt;

        public override string Title => "Inbox";
        public override string Eyebrow
        {
            get
            {
                int unread = CareerApp.State.Inbox.Count(m => !m.Read);
                return unread == 0 ? CareerApp.State.BandName : CareerApp.State.BandName + " · " + unread + " new";
            }
        }

        /// <summary>Unread: bright with a NEW label. Read: dimmed, no label. A milestone is gold, an offer waiting says so.</summary>
        private static void Style(ListItem item, Message message)
        {
            bool milestone = CareerIcons.Of(message) == Glyph.Milestone || CareerIcons.Of(message) == Glyph.Award;
            item.TitleColor = milestone ? CareerTheme.Gold : message.Read ? CareerTheme.Muted : CareerTheme.Bright;
            item.RightColor = message.Read ? CareerTheme.Muted : CareerTheme.Text;
            bool waiting = OfferScreen.About(message) != null || RoadOfferScreen.About(message) != null;
            item.Tag = waiting ? "Answer" : message.Read ? null : "New";
            item.TagColor = item.Tag == null ? (Color?)null : CareerTheme.Amber;
            var gig = Gig(message);
            item.Chips = gig != null && gig.SoldOut && message.Kind == "gig" ? new List<(string, Color)> { ("Sold out", CareerTheme.FansColor) } : null;
        }

        private Message Selected => _list?.Selected?.Data as Message;

        protected override void Build(RectTransform body)
        {
            _list = new CareerList(Ui.Rect(body, "List").Column(0f, CareerTheme.ListWidth));
            _detail = Ui.DetailPanel(body);
            var items = new List<ListItem>();
            string month = null;
            // 12-29 (Yaniv: "I have three that are unread. I have no idea which ones they are"): unread messages first, in their
            // own section, wherever their date would have put them. Read here, they stay until the inbox is opened again.
            var all = CareerApp.State.Inbox.OrderByDescending(m => m.Date).ThenByDescending(m => m.Id).ToList();
            var unread = all.Where(m => !m.Read).ToList();
            if (unread.Count > 0) items.Add(ListItem.Heading("Unread · " + unread.Count));
            foreach (var message in unread.Concat(all.Where(m => m.Read)))
            {
                string next = !message.Read ? null : message.Date.Calendar.ToString("MMMM", CultureInfo.InvariantCulture) + ", Year " + message.Date.Year;
                if (next != null && next != month) items.Add(ListItem.Heading(next));
                if (next != null) month = next;
                var item = new ListItem
                {
                    Key = message.Id.ToString(CultureInfo.InvariantCulture), Title = message.Title, Data = message,
                    Right = message.Date.Calendar.ToString(message.Read ? "ddd d" : "d MMM", CultureInfo.InvariantCulture),
                    Icon = CareerIcons.Of(message),
                    Art = Cover(message),
                };
                Style(item, message);
                items.Add(item);
            }

            // An offer that's waiting on an answer is where the inbox opens.
            _selected ??= items.FirstOrDefault(i => OfferScreen.About(i.Data as Message) != null || RoadOfferScreen.About(i.Data as Message) != null)?.Key;
            _list.SetItems(items, _selected);
            _list.SelectionChanged += ShowDetail;
            _list.Confirmed += Open;
            ShowDetail();
        }

        /// <summary>What a message is about, as bars: the push that ran, the song or record, and who's talking.</summary>
        private static void Figures(CareerStack stack, Message message)
        {
            var state = CareerApp.State;
            var record = Record(message);
            var weeks = record?.WeeklyListens ?? Album(message)?.Album?.WeeklyListens;
            bool report = message.Id <= -3000000 && message.Id > -4000000;
            var push = report ? state.Promotions.FirstOrDefault(p => p.Id == -3000000 - message.Id) : null;
            if (push != null && weeks != null)
            {
                // The same weeks the news counted, however long ago that was.
                int length = push.Weeks > 0 ? push.Weeks : 2, since = (message.Date.DaysSince(push.Start) + 6) / 7;
                int first = weeks.Count - (state.Today.DaysSince(message.Date) / 7) - since;
                if (first >= 0)
                {
                    int during = weeks.Skip(first).Take(length).Sum();
                    int before = weeks.Skip(System.Math.Max(0, first - length)).Take(System.Math.Min(length, first)).Sum();
                    float most = Mathf.Max(1, during, before);
                    stack.Space(12f).Bar("Listens before", CareerText.Number(before), before / most, CareerTheme.Muted);
                    stack.Bar("Listens during the push", CareerText.Number(during), during / most, CareerTheme.Green);
                    stack.Fact("Spent", CareerApp.Money(push.Cost));
                }
            }
            else if (record != null && record.WeeklyListens.Count > 1)
            {
                int now = record.WeeklyListens[record.WeeklyListens.Count - 1], was = record.WeeklyListens[record.WeeklyListens.Count - 2];
                int stations = record.ReleasedOn == null ? 0 : CareerRecords.Airplay(record).Count(a => a.OnAir);
                stack.Space(12f).Figures(
                    (now >= was ? Glyph.Up : Glyph.Down, CareerText.Number(now), "Listens this week", now >= was ? CareerTheme.Green : CareerTheme.Amber),
                    (Glyph.Date, CareerText.Number(was), "The week before", CareerTheme.Muted),
                    (Glyph.Radio, stations > 0 ? CareerText.Number(stations) : null, stations == 1 ? "Station on it" : "Stations on it", CareerTheme.RadioColor));
            }

            if (record != null && record.ReleasedOn != null) CareerRecords.Level(stack, record.SongKey);

            var person = message.PersonId == null ? null : state.Cast.FirstOrDefault(c => c.Id == message.PersonId.Value);
            if (person == null) return;
            stack.Space(12f).Eyebrow(person.Name, CareerTheme.Pink);
            if (person.Size > 0) stack.Bar("How big they are", CareerApp.Count(person.Size, "step") + " of 5", person.Size / 5f, CareerTheme.Amber);
            var paper = person.LinkedKind == "publication" ? CareerApp.World.Publications.FirstOrDefault(p => p.Id == person.LinkedId) : null;
            if (paper != null)
            {
                float read = paper.Reach.Count == 0 ? 0f : (float) paper.Reach.Values.Max();
                stack.Fact("Writes for", paper.Name).Bar("How widely it's read", Mathf.RoundToInt(read * 100f) + "%", read, CareerTheme.Amber);
            }
        }

        private static string BestSong(GigRecord gig)
        {
            var row = CareerApp.Save.Gigs().LastOrDefault(g => g.GigRecordId == gig.Id);
            var best = row == null ? null : CareerApp.Save.LoadGigResult(row.Id)?.Slots.Where(s => s.Reaction != null).OrderByDescending(s => s.Reaction.Reaction).FirstOrDefault();
            return best != null && CareerApp.State.Repertoire.TryGetValue(best.SongKey, out var entry) ? entry.Song.Title : null;
        }

        /// <summary>The cover of the record a message is about, or null.</summary>
        private static System.Func<Texture> Cover(Message message)
        {
            if (Album(message) is Release album) return () => CareerAlbums.CoverPicture(album);
            var record = Record(message);
            return record == null ? null : () => CareerSongArt.Of(record.SongKey);
        }

        private static GigRecord Gig(Message message) =>
            message?.GigId == null ? null : CareerApp.State.Gigs.FirstOrDefault(g => g.Id == message.GigId);

        private static Tour Tour(Message message) =>
            message?.TourId == null ? null : CareerApp.State.Tours.FirstOrDefault(t => t.Id == message.TourId);

        private static Recording Record(Message message) =>
            message?.RecordingId == null ? null : CareerRecords.Recording(message.RecordingId.Value);

        private static Release Album(Message message) =>
            message?.ReleaseId == null ? null : CareerApp.State.Releases.FirstOrDefault(r => r.Id == message.ReleaseId && CareerAlbums.IsAlbum(r) && r.Date <= CareerApp.State.Today);

        private static VenueDef Venue(Message message) => message?.VenueId == null ? null : CareerApp.World.City.Venue(message.VenueId);

        public override IEnumerable<CareerButton> Buttons()
        {
            if (OfferScreen.About(Selected) != null || RoadOfferScreen.About(Selected) != null) yield return new CareerButton(MenuAction.Green, "AnswerOffer", Open);
            else if (Gig(Selected) != null) yield return new CareerButton(MenuAction.Green, "GigReport", Open);
            else if (Tour(Selected) != null) yield return new CareerButton(MenuAction.Green, "TourSummary", Open);
            else if (Album(Selected) != null) yield return new CareerButton(MenuAction.Green, "AlbumPage", Open);
            else if (Record(Selected) != null) yield return new CareerButton(MenuAction.Green, "SongPage", Open);
            else if (Venue(Selected) != null) yield return new CareerButton(MenuAction.Green, "SeeVenue", Open);
            if (CareerApp.State.Inbox.Any(m => !m.Read)) yield return new CareerButton(MenuAction.Yellow, "MarkAllRead", ReadAll);
            yield return new CareerButton(MenuAction.Left, "Month", () => _list.JumpSection(-1));
            yield return new CareerButton(MenuAction.Right, "Month", () => _list.JumpSection(1));
        }

        public override void Move(int step, bool repeat) => _list.Move(step, repeat);

        public override void Tick()
        {
            _list?.Tick();
            if (Time.unscaledTime - _shownAt >= ReadAfter) Read();
        }

        private void Read()
        {
            var message = Selected;
            if (message == null || message.Read) return;
            CareerApp.Save.Run("read", s => CareerApp.Career.MarkRead(s, message.Id));
            TakeNewCopies();
        }

        private void ReadAll()
        {
            CareerApp.Save.Run("read all", s => CareerApp.Career.MarkAllRead(s));
            TakeNewCopies();
        }

        /// <summary>After a change the save has a new copy of every message, and the list has the old ones.</summary>
        private void TakeNewCopies()
        {
            var messages = CareerApp.State.Inbox.ToDictionary(m => m.Id);
            foreach (var item in _list.Items)
            {
                if (item.Data is not Message old) continue;
                var message = messages[old.Id];
                item.Data = message;
                Style(item, message);
            }

            _list.SetItems(_list.Items.ToList(), _selected);
        }

        private void Open()
        {
            Read();
            if (OfferScreen.About(Selected) is Offer offer) Host.Go(new OfferScreen(offer.Id));
            else if (RoadOfferScreen.About(Selected) is RoadOffer road) Host.Go(new RoadOfferScreen(road.Id));
            else if (Gig(Selected) is GigRecord gig) LiveScreen.OpenReport(Host, gig);
            else if (Tour(Selected) is Tour tour) Host.Go(new TourSummaryScreen(tour.Id));
            else if (Album(Selected) is Release album) Host.Go(new AlbumPageScreen(album.Id));
            else if (Record(Selected) is Recording record) Host.Go(new SongPageScreen(record.Id));
            else if (Venue(Selected) is VenueDef venue) Host.ShowVenue(venue.Id);
        }

        private void ShowDetail()
        {
            _selected = _list.Selected?.Key;
            _shownAt = Time.unscaledTime;
            Ui.Clear(_detail);
            var stack = new CareerStack(_detail, CareerTheme.PanelPadding, 36f, CareerTheme.DetailTextWidth);
            var message = Selected;
            if (message == null)
            {
                stack.Title("Nobody's written yet");
                return;
            }

            var night = message.Kind == "gig" ? Gig(message) : null;
            if (night != null)
            {
                if (CareerApp.World.City.Venue(night.VenueId) is VenueDef room) stack.Hero(BandCareer.Game.CareerVenues.Preview(room), 250f);
                if (night.SoldOut) stack.Stamp("Sold out", CareerTheme.FansColor);
            }
            else if (Venue(message) is VenueDef place) stack.Hero(BandCareer.Game.CareerVenues.Preview(place), 250f);
            stack.Over(CareerApp.LongDate(message.Date) + ", Year " + message.Date.Year, message.Title, CareerTheme.Pink).Space(6f);
            // The week's digest is several items: one to a line.
            if (message.Kind == "digest")
                foreach (var item in System.Text.RegularExpressions.Regex.Split(message.Body, "(?<=[.!?]) +(?=\\p{Lu})")) stack.Body("•  " + item, CareerTheme.Title);
            else if (message.Kind == "gig" && CareerApp.State.Gigs.FirstOrDefault(g => g.Id == message.GigId) is GigRecord gig)
            {
                // Bars say it. Reports written before they were cut down run to a paragraph, which the bars replace.
                // Older messages name the best song in the sentence; it has its own heading now.
                string body = System.Text.RegularExpressions.Regex.Replace(message.Body, @"(?<=\.) .+? (got the biggest cheer|came off best)\.", "");
                if (body.Length <= 220) stack.Body(body, CareerTheme.Title).Space(12f);
                LiveScreen.NightCard(stack, gig);
                if (BestSong(gig) is string song) stack.Facts((Glyph.Star, "Best song: " + song));
            }
            else stack.Body(message.Body, CareerTheme.Title);
            Figures(stack, message);
            stack.Space(8f).Names(message.Title + " " + message.Body);
            if (OfferScreen.About(message) is Offer offer)
                stack.Space(16f).Body((offer.GigDate is GameDate day ? "For " + CareerApp.LongDate(day) + ". " : "") + "Answer by " + CareerApp.LongDate(offer.Closes) + ".", CareerTheme.Amber);
            else if (RoadOfferScreen.About(message) is RoadOffer road)
                stack.Space(16f).Body("Answer by " + CareerApp.LongDate(road.Closes) + ".", CareerTheme.Amber);
        }
    }
}
