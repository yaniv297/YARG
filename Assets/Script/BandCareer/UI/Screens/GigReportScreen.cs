using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BandCareer.Sim;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using YARG.Core.Input;

namespace BandCareer.Game.UI
{
    /// <summary>How a gig went: who came, what it made, and how each song went down.</summary>
    public sealed class GigReportScreen : CareerScreen
    {
        // The room's picture across the top with the night's figures on it, how it went, then the set as cards.
        private const float HeroHeight = 404f, Wide = CareerTheme.Width - 2f * CareerTheme.Margin;
        private const float SetTop = HeroHeight + 142f, MoreTop = HeroHeight + 24f, WhyHeight = 138f;
        private float _full = 1080f - CareerTheme.HelpBarHeight;
        private bool _more;
        private string _selected;
        private int _columns = 4;

        private readonly GigResult _gig;
        private readonly GigReportText _text;
        private readonly bool _justPlayed, _recovered;
        private readonly BigStory _story;
        private CareerList _list;
        private RectTransform _why;
        private float _whyWidth;
        private readonly List<(RawImage Image, string Key)> _waiting = new List<(RawImage, string)>();
        private int _artVersion;

        public override string Title => _text.Headline;
        public override CareerMood Mood => CareerTheme.Stage;
        public override bool OwnsTop => true;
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
            _selected = Best?.SongKey ?? gig.Slots.FirstOrDefault()?.SongKey;
        }

        protected override void Build(RectTransform body)
        {
            _list = null;
            _why = null;
            _waiting.Clear();
            _artVersion = CareerSongArt.Version;
            // The body is taller on a 16:10 screen.
            if (body.rect.height > 0f) _full = body.rect.height;
            BuildHero(body);
            if (_more) BuildMore(body);
            else
            {
                BuildHowItWent(body);
                BuildSet(body);
            }
        }

        // ---- The top: the room, the headline and the night's figures ----

        private void BuildHero(RectTransform body)
        {
            var picture = CareerPictures.Draw(body, BandCareer.Game.CareerVenues.Preview(Venue), -CareerTheme.Margin, 0f, CareerTheme.Width, HeroHeight, 0f, 0f);
            if (picture != null) Shade(picture.transform.parent);
            else Ui.Box(body, "Band", new Color(0f, 0f, 0f, 0.22f)).rectTransform.Place(-CareerTheme.Margin, 0f, CareerTheme.Width, HeroHeight);

            bool soldOut = _gig.Crowd.SoldOut;
            Ui.Text(body, "Eyebrow", Eyebrow, CareerTheme.EyebrowStyle, CareerTheme.Eyebrow).rectTransform.Place(0f, 30f, soldOut ? 1400f : Wide, 28f);
            float titleWidth = soldOut ? 1180f : 1500f;
            var title = Ui.Text(body, "Title", _text.Headline, new TextStyle("Barlow-Bold", 72f), CareerTheme.Bright, TextAlignmentOptions.TopLeft, true);
            title.lineSpacing = -10f;
            while (Ui.HeightOf(title, titleWidth) > 172f && title.fontSize > 44f) title.fontSize -= 2f;
            title.rectTransform.Place(0f, 62f, titleWidth, 176f);

            float x = 0f;
            void Figure(Glyph glyph, string value, string caption, Color color, float width)
            {
                CareerIcons.Draw(body, glyph, x, 274f, 46f);
                var text = Ui.Text(body, "Value", value, new TextStyle("Barlow-Bold", 66f), color);
                while (Ui.WidthOf(text) > width - 80f && text.fontSize > 36f) text.fontSize -= 2f;
                text.rectTransform.Place(x + 62f, 250f, width - 70f, 92f);
                Ui.Text(body, "Caption", caption, CareerTheme.EyebrowStyle, CareerTheme.Eyebrow).rectTransform.Place(x + 64f, 336f, width - 70f, 28f);
                x += width;
            }

            Figure(Glyph.Fans, CareerText.Number(_gig.Crowd.Attendance), "of " + CareerText.Number(_gig.Record.Capacity), CareerTheme.Bright, 400f);
            Figure(Glyph.Money, (_gig.Earned > 0 ? "+" : "") + CareerApp.Money(_gig.Earned), _gig.Earned < 0 ? "The night lost" : "The night made", _gig.Earned < 0 ? CareerTheme.Amber : CareerTheme.Green, 420f);
            int fans = _gig.Fans.Sum(f => f.NewCasual);
            Figure(Glyph.NewFans, fans > 0 ? "+" + CareerText.Number(fans) : "None", "New fans", CareerTheme.FansColor, 380f);
            var best = Best;
            if (best != null) Figure(Glyph.Star, _text.Songs[_gig.Slots.IndexOf(best)].Title, "Best song", CareerTheme.Gold, Wide - x);

            // How full it was, right across.
            Ui.Box(body, "FullBack", new Color(1f, 1f, 1f, 0.12f), 5f).rectTransform.Place(0f, 380f, Wide, 10f);
            float share = _gig.Record.Capacity <= 0 ? 0f : Mathf.Clamp01(_gig.Crowd.Attendance / (float) _gig.Record.Capacity);
            if (share > 0f) Ui.Box(body, "Full", CareerTheme.Cyan, 5f).rectTransform.Place(0f, 380f, Mathf.Max(10f, Wide * share), 10f);

            if (!soldOut) return;
            // A stamp, set slightly askew.
            var badge = Ui.Outline(body, "SoldOut", CareerTheme.FansColor, 10f, 4).rectTransform;
            badge.Place(Wide - 330f, 64f, 300f, 88f);
            badge.localRotation = Quaternion.Euler(0f, 0f, 6f);
            Ui.Text(badge, "Text", "Sold out", new TextStyle("Barlow-Bold", 50f, 4f, true), CareerTheme.FansColor, TextAlignmentOptions.Center).rectTransform.Fill();
            float y = 176f;
            if (_gig.FirstSellOut)
            {
                Ui.Text(body, "First", Words.FirstSellOut(CareerApp.World, CareerApp.State, _gig).Title, CareerTheme.Heading, CareerTheme.FansColor, TextAlignmentOptions.TopRight)
                    .rectTransform.Place(Wide - 600f, y, 600f, 40f);
                y += 40f;
            }

            if (_gig.Crowd.TurnedAway > 0)
                Ui.Text(body, "TurnedAway", CareerText.Number(_gig.Crowd.TurnedAway) + " turned away", CareerTheme.Body, CareerTheme.Title, TextAlignmentOptions.TopRight)
                    .rectTransform.Place(Wide - 600f, y, 600f, 36f);
        }

        private static Texture2D _shade;

        /// <summary>Dark on the left and at the bottom, where the words are, so they read on any picture.</summary>
        private static void Shade(Transform parent)
        {
            if (_shade == null)
            {
                const int size = 32;
                _shade = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "GigShade", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
                for (int i = 0; i < size; i++)
                for (int j = 0; j < size; j++)
                {
                    float u = i / (size - 1f), v = j / (size - 1f);
                    float left = Mathf.Lerp(0.86f, 0.32f, Mathf.SmoothStep(0f, 1f, u));
                    float bottom = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.6f, 0f, v)) * 0.94f;
                    float top = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.75f, 1f, v)) * 0.35f;
                    float a = 1f - (1f - left) * (1f - bottom) * (1f - top);
                    _shade.SetPixel(i, j, new Color(0.035f, 0.09f, 0.19f, a));
                }

                _shade.Apply(false, true);
            }

            var shade = Ui.Rect(parent, "Shade").gameObject.AddComponent<RawImage>();
            shade.raycastTarget = false;
            shade.texture = _shade;
            shade.rectTransform.Fill();
        }

        // ---- How it went: the crowd's word on a scale, and the night in a sentence ----

        private void BuildHowItWent(RectTransform body)
        {
            float y = HeroHeight + 18f, x = 0f;
            Ui.Text(body, "HowLabel", "How it went", CareerTheme.EyebrowStyle, CareerTheme.Eyebrow).rectTransform.Place(0f, y, 600f, 28f);
            if (Best != null)
            {
                var band = Words.ReactionBandOf(CareerApp.World.Tuning.Words, _gig.Reaction);
                var lit = band == ReactionBand.Poor || band == ReactionBand.Lost ? ReactionBand.Poor : band;
                var color = CareerStack.Reaction(band).Color;
                var faded = CareerTheme.Muted;
                faded.a = 0.7f;
                foreach (var (word, step) in new[] { ("cold", ReactionBand.Poor), ("flat", ReactionBand.Flat), ("decent", ReactionBand.Fine), ("warm", ReactionBand.Warm), ("a storm", ReactionBand.Storm) })
                {
                    bool on = step == lit;
                    var text = Ui.Text(body, "Word", word, on ? new TextStyle("Barlow-Bold", 46f) : new TextStyle("Barlow-Medium", 34f), on ? color : faded, TextAlignmentOptions.BottomLeft);
                    float w = Ui.WidthOf(text) + 4f;
                    text.rectTransform.Place(x, y + 30f, w, 62f);
                    x += w + 34f;
                }
            }

            float width = Wide - x - 40f;
            if (_recovered)
                Ui.Text(body, "Recovered", "The game closed mid-gig, so it ended there.", CareerTheme.Small, CareerTheme.Amber, TextAlignmentOptions.TopRight)
                    .rectTransform.Place(Wide - width, y - 2f, width, 30f);
            var sentence = Ui.Text(body, "Short", _text.Short, new TextStyle("Barlow-Medium", 30f), CareerTheme.Title, TextAlignmentOptions.Right, true);
            while (Ui.HeightOf(sentence, width) > 76f && sentence.fontSize > 21f) sentence.fontSize -= 1f;
            sentence.rectTransform.Place(Wide - width, y + 26f, width, 76f);
        }

        // ---- The set, as cards ----

        private void BuildSet(RectTransform body)
        {
            var slots = _gig.Slots;
            Ui.Text(body, "SetLabel", "The set · " + CareerApp.Count(slots.Count, "song"), CareerTheme.EyebrowStyle, CareerTheme.Eyebrow).rectTransform.Place(0f, SetTop, 600f, 28f);
            if (Aside() is string aside)
                Ui.Text(body, "Aside", aside, CareerTheme.Small, CareerTheme.Muted, TextAlignmentOptions.TopRight).rectTransform.Place(560f, SetTop - 2f, Wide - 560f, 30f);
            if (slots.Count == 0) return;

            // Four across where they fit in three rows; more across for a long set.
            _columns = 4;
            while (_columns < 6 && Mathf.CeilToInt(slots.Count / (float) _columns) > (_columns == 4 ? 3 : 4)) _columns++;
            int rows = Mathf.CeilToInt(slots.Count / (float) _columns);
            const float gapX = 18f, gapY = 14f, top = SetTop + 36f;
            float width = (Wide - (_columns - 1) * gapX) / _columns;
            float height = Mathf.Min(150f, (_full - top - (rows - 1) * gapY) / rows);
            int selected = Mathf.Max(0, slots.FindIndex(s => s.SongKey == _selected));
            for (int i = 0; i < slots.Count; i++)
                Card(body, i, i % _columns * (width + gapX), top + i / _columns * (height + gapY), width, height, i == selected);
        }

        private void Card(RectTransform body, int index, float x, float y, float width, float height, bool on)
        {
            var slot = _gig.Slots[index];
            var card = on ? Ui.Highlight(body, "Card", CareerTheme.PanelRadius) : Ui.Panel(body, "Card");
            card.Place(x, y, width, height);
            Ui.OnClick(card, () =>
            {
                _selected = slot.SongKey;
                Redraw();
            });

            // The song's art, or a quiet note where it will go.
            float art = Mathf.Min(88f, height - 26f), pad = 14f;
            var image = Ui.Rect(card, "Art").gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            image.rectTransform.Place(pad, 13f, art, art);
            var texture = CareerSongArt.Of(slot.SongKey);
            if (texture != null) image.texture = texture;
            else
            {
                image.color = new Color(1f, 1f, 1f, 0.08f);
                var note = on ? CareerTheme.OnSelected : CareerTheme.Muted;
                note.a = 0.5f;
                CareerIcons.Draw(image.transform, Glyph.Song, art * 0.25f, art * 0.25f, art * 0.5f, note);
                _waiting.Add((image, slot.SongKey));
            }

            float left = pad + art + 16f, inner = width - left - pad;
            var title = Ui.Text(card, "Title", slot.Position + ". " + _text.Songs[index].Title, new TextStyle("Barlow-SemiBold", 29f), on ? CareerTheme.Bright : CareerTheme.Title);
            while (Ui.WidthOf(title) > inner && title.fontSize > 22f) title.fontSize -= 1f;
            title.rectTransform.Place(left, 12f, inner, 40f);
            bool roomy = height >= 140f;
            if (height >= 96f)
                Ui.Text(card, "Words", Sentence(_text.Songs[index].Words), new TextStyle("Barlow-Medium", 22f), on ? CareerTheme.OnSelected : slot.Reaction == null ? CareerTheme.Muted : CareerTheme.Text)
                    .rectTransform.Place(left, 48f, inner, 30f);

            // Five steps for how it went down, then its labels.
            float rowX = roomy ? pad : left, rowY = roomy ? 13f + art + 14f : height - 34f;
            if (slot.Reaction != null)
            {
                var (steps, color) = CareerStack.Reaction(slot.Reaction.Reaction);
                for (int i = 0; i < 5; i++)
                    Ui.Box(card, "Step", i < steps ? color : new Color(1f, 1f, 1f, 0.14f), 5f).rectTransform.Place(rowX + i * 22f, rowY + 9f, 18f, 10f);
                rowX += 5 * 22f + 18f;
            }

            foreach (var (text, color, filled) in Chips(slot))
            {
                float w = Chip(card, text, on && !filled ? CareerTheme.OnSelected : color, rowX, rowY, filled, width - pad);
                if (w <= 0f) break;
                rowX += w;
            }
        }

        /// <summary>A short word in a pill: outlined, or filled for the one that matters most. Nothing, and 0, when it would run past <paramref name="limit"/>.</summary>
        private static float Chip(RectTransform parent, string text, Color color, float x, float y, bool filled, float limit)
        {
            var label = Ui.Text(parent, "Chip", text, new TextStyle("Barlow-Bold", 17f, 3f, true), filled ? CareerTheme.Background : color, TextAlignmentOptions.Center);
            float w = Ui.WidthOf(label) + 22f;
            if (x + w > limit)
            {
                UnityEngine.Object.Destroy(label.gameObject);
                return 0f;
            }

            if (filled) Ui.Box(parent, "ChipBox", color, 6f).rectTransform.Place(x, y, w, 28f);
            else Ui.Outline(parent, "ChipBox", color, 6f).rectTransform.Place(x, y, w, 28f);
            label.transform.SetAsLastSibling();
            label.rectTransform.Place(x, y + 1f, w, 28f);
            return w + 10f;
        }

        /// <summary>The labels on a song's card: the best of the night, a first time live, and how it was played.</summary>
        private List<(string, Color, bool)> Chips(GigSlotResult slot)
        {
            var chips = new List<(string, Color, bool)>();
            if (slot == Best) chips.Add(("Best", CareerTheme.Gold, true));
            if (slot.Debuted) chips.Add(("Live debut", CareerTheme.LiveColor, false));
            switch (slot.Performance.Outcome)
            {
                case SlotOutcome.Performed:
                    chips.Add(slot.Performance.FullCombo ? ("Full combo", CareerTheme.Cyan, true) : ("Played " + CareerText.Percent(slot.Performance.Percent), CareerTheme.Cyan, false));
                    break;
                case SlotOutcome.Rough: chips.Add(("Fell apart", CareerTheme.Amber, false)); break;
                case SlotOutcome.Slowed: chips.Add(("Slowed down", CareerTheme.Amber, false)); break;
                case SlotOutcome.Simulated: chips.Add(("Simulated", CareerTheme.Muted, false)); break;
                case SlotOutcome.Skipped: chips.Add(("Skipped", CareerTheme.Muted, false)); break;
                default: chips.Add(("Not played", CareerTheme.Muted, false)); break;
            }

            if (_justPlayed && slot.MasteryGained > 0 && CareerApp.State.Repertoire.TryGetValue(slot.SongKey, out var entry))
            {
                int full = CareerApp.World.Tuning.Mastery.MasteredAt;
                if (entry.MasteryPoints >= full && entry.MasteryPoints - slot.MasteryGained < full) chips.Add(("Now mastered", CareerTheme.Green, false));
            }

            return chips;
        }

        /// <summary>Who else was on, or how a festival crowd came and went, in one line beside the set.</summary>
        private string Aside()
        {
            if (_gig.Guest is GuestSet guest)
                return (guest.Opens ? "On first: " : "On after you: ") + guest.Name + ", " + guest.Scene + " · they " + guest.Words + (guest.Won > 0 ? " · +" + guest.Won + " of theirs won over" : "");
            if (_gig.CrowdFlow is FestivalCrowdFlow flow)
                return CareerText.Number(flow.Counts[0]) + " as you came on, " + CareerText.Number(flow.Peak) + " at most, " + CareerText.Number(flow.Counts[flow.Counts.Count - 1]) + " at the end";
            return null;
        }

        // ---- More: the night's story and money, with why each song went the way it did ----

        private void BuildMore(RectTransform body)
        {
            var panel = Ui.Panel(body, "Night");
            float story = BuildNight(panel);
            float room = _full - MoreTop;
            story = Mathf.Min(story, room);
            panel.Place(CareerTheme.DetailX, MoreTop, CareerTheme.DetailWidth, story);
            bool under = story + 16f + WhyHeight <= room;
            float bottom = under ? 0f : WhyHeight + 14f;
            _whyWidth = under ? CareerTheme.DetailWidth : CareerTheme.ListWidth;
            _why = Ui.Panel(body, "Why").Place(under ? CareerTheme.DetailX : 0f, under ? MoreTop + story + 16f : _full - WhyHeight, _whyWidth, WhyHeight);

            _list = new CareerList(Ui.Rect(body, "Songs").Column(0f, CareerTheme.ListWidth, MoreTop, bottom));
            var items = new List<ListItem> { ListItem.Heading("The set", "How it went down") };
            for (int i = 0; i < _gig.Slots.Count; i++)
            {
                var slot = _gig.Slots[i];
                var (steps, color) = slot.Reaction == null ? (0, CareerTheme.Muted) : CareerStack.Reaction(slot.Reaction.Reaction);
                items.Add(new ListItem
                {
                    // In five steps, as the words say it: the number behind them stays hidden.
                    Meter = slot.Reaction == null ? (float?) null : steps / 5f, MeterSteps = steps, MeterColor = color,
                    Key = slot.SongKey, Title = slot.Position + ".  " + _text.Songs[i].Title, Sub = Performance(slot), Right = Sentence(_text.Songs[i].Words),
                    RightColor = slot.Reaction == null ? CareerTheme.Muted : CareerTheme.Text,
                    Tag = slot == Best ? "Best" : null, TagColor = CareerTheme.Gold,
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
            stack.Space(6f).Chips(new[] { (Venue.Name + " · " + CareerWho.Kind(Venue), CareerTheme.Cyan) });
            return stack.Y + 24f;
        }

        private GigSlotResult Best => _gig.Slots.Where(s => s.Reaction != null).OrderByDescending(s => s.Reaction.Reaction).FirstOrDefault();

        /// <summary>Why the selected song went down the way it did: who took to it, and what about it did it.</summary>
        private void ShowWhy()
        {
            if (_list?.Selected?.Key is string key) _selected = key;
            if (_why == null) return;
            Ui.Clear(_why);
            var slot = _gig.Slots.FirstOrDefault(s => s.SongKey == _list.Selected?.Key);
            string why = slot == null ? null : Words.WhySong(CareerApp.World, CareerApp.State, _gig, slot);
            _why.gameObject.SetActive(why != null);
            if (why == null) return;
            new CareerStack(_why, CareerTheme.PanelPadding, 16f, _whyWidth - 2f * CareerTheme.PanelPadding).Eyebrow(CareerApp.State.Repertoire.TryGetValue(slot.SongKey, out var e) ? e.Song.Title : "This one", CareerTheme.Pink).Body(why, CareerTheme.Title);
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

        private static string Sentence(string words) => string.IsNullOrEmpty(words) ? "" : char.ToUpper(words[0], CultureInfo.InvariantCulture) + words.Substring(1);

        public override IEnumerable<CareerButton> Buttons()
        {
            yield return new CareerButton(MenuAction.Green, "Done", Back);
            if (_justPlayed) yield return new CareerButton(MenuAction.Yellow, "BookNext", () => Host.ShowVenue(_gig.Record.VenueId));
            yield return new CareerButton(MenuAction.Orange, _more ? "Less" : "More", () => { _more = !_more; Redraw(); });
            if (_story != null) yield return new CareerButton(MenuAction.Blue, "SeeHighlight", () => Host.Go(new BigNewsScreen(_story)));
            if (!_more && _gig.Slots.Count > 1)
            {
                yield return new CareerButton(MenuAction.Left, "Across", () => Step(-1));
                yield return new CareerButton(MenuAction.Right, "Across", () => Step(1));
            }
        }

        public override Breakdown Numbers() => _gig.Breakdown;

        public override void Move(int step, bool repeat)
        {
            if (_more) _list?.Move(step, repeat);
            else Step(step * _columns);
        }

        private void Step(int by)
        {
            int at = _gig.Slots.FindIndex(s => s.SongKey == _selected);
            int next = Mathf.Clamp(at + by, 0, _gig.Slots.Count - 1);
            if (next == at || next < 0) return;
            _selected = _gig.Slots[next].SongKey;
            Redraw();
        }

        public override void Tick()
        {
            _list?.Tick();
            // Song art arrives a moment after the cards are drawn.
            if (_waiting.Count == 0 || CareerSongArt.Version == _artVersion) return;
            _artVersion = CareerSongArt.Version;
            for (int i = _waiting.Count - 1; i >= 0; i--)
            {
                var (image, key) = _waiting[i];
                if (image == null)
                {
                    _waiting.RemoveAt(i);
                    continue;
                }

                var texture = CareerSongArt.Of(key);
                if (texture == null) continue;
                Ui.Clear(image.transform);
                image.texture = texture;
                image.color = Color.white;
                _waiting.RemoveAt(i);
            }
        }
    }
}
