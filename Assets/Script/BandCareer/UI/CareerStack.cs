using System.Linq;
using TMPro;
using UnityEngine;

namespace BandCareer.Game.UI
{
    /// <summary>Lays text and facts out from top to bottom inside a panel: the detail side of every screen.</summary>
    public sealed class CareerStack
    {
        private readonly RectTransform _parent;
        private readonly float _x, _width;

        public float Y { get; private set; }

        public CareerStack(RectTransform parent, float x, float y, float width)
        {
            _parent = parent;
            _x = x;
            _width = width;
            Y = y;
        }

        public CareerStack Space(float height)
        {
            Y += height;
            return this;
        }

        public CareerStack Eyebrow(string text, Color? color = null) => Add(text, CareerTheme.EyebrowStyle, color ?? CareerTheme.Muted, 12f);
        public CareerStack Title(string text) => Add(text, CareerTheme.PanelTitle, CareerTheme.Pink, 14f);
        public CareerStack Heading(string text, Color? color = null) => Add(text, CareerTheme.Heading, color ?? CareerTheme.Title, 8f);
        public CareerStack Quote(string text) => Add(text, CareerTheme.Quote, CareerTheme.Title, 14f);
        public CareerStack Body(string text, Color? color = null) => Add(text, CareerTheme.Body, color ?? CareerTheme.Text, 12f);
        public CareerStack Small(string text, Color? color = null) => Add(text, CareerTheme.Small, color ?? CareerTheme.Muted, 10f);

        /// <summary>"Cash ........ £1,240"</summary>
        public CareerStack Fact(string label, string value, Color? valueColor = null)
        {
            if (string.IsNullOrEmpty(value)) return this;
            var left = Ui.Text(_parent, "Fact", label, CareerTheme.Body, CareerTheme.Muted);
            float labelWidth = Mathf.Min(Ui.WidthOf(left) + 4f, _width * 0.5f);
            left.rectTransform.Place(_x, Y, labelWidth, 36f);
            var right = Ui.Text(_parent, "Value", value, CareerTheme.Body, valueColor ?? CareerTheme.Text, TextAlignmentOptions.TopRight, true);
            float valueWidth = _width - labelWidth - 20f;
            float height = Mathf.Max(36f, Ui.HeightOf(right, valueWidth) + 2f);
            right.rectTransform.Place(_x + labelWidth + 20f, Y, valueWidth, height);
            Y += height + 9f;
            return this;
        }

        /// <summary>A bar filled to a share of its width, with words under it.</summary>
        public CareerStack Meter(float share, Color color, string caption = null)
        {
            Ui.Box(_parent, "Meter", CareerTheme.PanelEdge, 5f).rectTransform.Place(_x, Y, _width, 12f);
            float fill = Mathf.Clamp01(share) * _width;
            if (fill > 0f) Ui.Box(_parent, "MeterFill", color, 5f).rectTransform.Place(_x, Y, Mathf.Max(fill, 12f), 12f);
            Y += 22f;
            return caption == null ? this : Small(caption);
        }

        /// <summary>What the songs sound like, as bars (<see cref="CareerSound"/>). Nothing for an empty profile.</summary>
        public CareerStack Sound(BandCareer.Sim.SoundProfile.Result profile, bool compact = false)
        {
            float height = CareerSound.Draw(_parent, _x, Y, _width, profile, compact);
            if (height > 0f) Y += height + 12f;
            return this;
        }

        /// <summary>A label and its number over a bar.</summary>
        public CareerStack Bar(string label, string value, float share, Color color)
        {
            Ui.Text(_parent, "Label", label, CareerTheme.EyebrowStyle, CareerTheme.Muted).rectTransform.Place(_x, Y + 6f, _width * 0.6f, 28f);
            Ui.Text(_parent, "Value", value, CareerTheme.Heading, color, TextAlignmentOptions.TopRight).rectTransform.Place(_x + _width * 0.4f, Y, _width * 0.6f, 38f);
            Y += 44f;
            return Meter(share, color).Space(12f);
        }

        /// <summary>How a crowd took something, as one to five steps and a colour. The word beside it says it; the steps only show where it sits.</summary>
        public static (int Steps, Color Color) Reaction(BandCareer.Sim.ReactionBand band) => band switch
        {
            BandCareer.Sim.ReactionBand.Storm => (5, CareerTheme.Green),
            BandCareer.Sim.ReactionBand.Warm => (4, CareerTheme.Green),
            BandCareer.Sim.ReactionBand.Fine => (3, CareerTheme.Cyan),
            BandCareer.Sim.ReactionBand.Flat => (2, CareerTheme.Amber),
            _ => (1, CareerTheme.Red),
        };

        public static (int Steps, Color Color) Reaction(double reaction) => Reaction(BandCareer.Sim.Words.ReactionBandOf(CareerApp.World.Tuning.Words, reaction));

        /// <summary>A label and a word over five steps, the first few lit.</summary>
        public CareerStack Steps(string label, string value, int steps, Color color)
        {
            Ui.Text(_parent, "Label", label, CareerTheme.EyebrowStyle, CareerTheme.Muted).rectTransform.Place(_x, Y + 6f, _width * 0.6f, 28f);
            Ui.Text(_parent, "Value", value, CareerTheme.Heading, color, TextAlignmentOptions.TopRight).rectTransform.Place(_x + _width * 0.4f, Y, _width * 0.6f, 38f);
            Y += 44f;
            const float gap = 8f;
            float width = (_width - 4f * gap) / 5f;
            for (int i = 0; i < 5; i++)
                Ui.Box(_parent, "Step", i < steps ? color : CareerTheme.PanelEdge, 5f).rectTransform.Place(_x + i * (width + gap), Y, width, 12f);
            Y += 34f;
            return this;
        }

        /// <summary>A short line with its icon in front, for a rule or a fact told once.</summary>
        public CareerStack Icon(Glyph glyph, string text, Color? color = null)
        {
            CareerIcons.Draw(_parent, glyph, _x, Y + 2f, 30f);
            var tmp = Ui.Text(_parent, "Text", text, CareerTheme.Body, color ?? CareerTheme.Text, TextAlignmentOptions.TopLeft, true);
            float height = Ui.HeightOf(tmp, _width - 46f) + 2f;
            tmp.rectTransform.Place(_x + 46f, Y, _width - 46f, height);
            Y += Mathf.Max(height, 34f) + 10f;
            return this;
        }

        /// <summary>A box across the stack's width for something drawn into it (a map), moved past.</summary>
        public RectTransform Box(float height, float after = 20f)
        {
            var box = Ui.Rect(_parent, "Box");
            box.Place(_x, Y, _width, height);
            Y += height + after;
            return box;
        }

        private void Label(string label, string value, Color color)
        {
            Ui.Text(_parent, "Label", label, CareerTheme.EyebrowStyle, CareerTheme.Muted).rectTransform.Place(_x, Y + 6f, _width * 0.45f, 28f);
            var text = Ui.Text(_parent, "Value", value, CareerTheme.Heading, color, TextAlignmentOptions.TopRight);
            text.rectTransform.Place(_x + _width * 0.3f, Y, _width * 0.7f, 38f);
            while (Ui.WidthOf(text) > _width * 0.7f && text.fontSize > 22f) text.fontSize -= 1f;
            Y += 44f;
        }

        /// <summary>One bar split into parts, each its share of the whole in its colour (who comes to a venue, by music).</summary>
        public CareerStack Parts(string label, string value, System.Collections.Generic.IEnumerable<(double Share, Color Color)> parts)
        {
            Label(label, value, CareerTheme.Text);
            var list = new System.Collections.Generic.List<(double Share, Color Color)>(parts);
            double all = 0;
            foreach (var p in list) all += System.Math.Max(0, p.Share);
            float at = _x;
            if (all > 0)
            {
                foreach (var (share, color) in list)
                {
                    float w = (float) (_width * System.Math.Max(0, share) / all);
                    if (w >= 3f) Ui.Box(_parent, "Part", color, 3f).rectTransform.Place(at, Y, w - 3f, 12f);
                    at += w;
                }
            }

            Y += 34f;
            return this;
        }

        /// <summary>
        /// How many it holds as a track, the likely range of a crowd shaded on it and the expected crowd filled: "about 425 of 800"
        /// seen, not read.
        /// </summary>
        public CareerStack Crowd(string label, string value, int capacity, int expected, int low, int high, Color color)
        {
            Label(label, value, color);
            float Of(int n) => capacity <= 0 ? 0f : Mathf.Clamp01(n / (float) capacity) * _width;
            Ui.Box(_parent, "Holds", CareerTheme.PanelEdge, 5f).rectTransform.Place(_x, Y, _width, 12f);
            var range = color;
            range.a = 0.3f;
            if (high > low) Ui.Box(_parent, "Likely", range, 5f).rectTransform.Place(_x + Of(low), Y, Mathf.Max(12f, Of(high) - Of(low)), 12f);
            Ui.Box(_parent, "Expected", color, 5f).rectTransform.Place(_x, Y, Mathf.Max(12f, Of(expected)), 12f);
            Y += 34f;
            return this;
        }

        /// <summary>
        /// A night's money as a line from the most it can cost (red end) to everything sold (green end), with a mark where it's
        /// expected to land and nothing in between marked at zero.
        /// </summary>
        public CareerStack Money(string label, string value, int worst, int expected, int best, string worstText = null, string bestText = null)
        {
            var color = expected < 0 ? CareerTheme.Amber : CareerTheme.Green;
            Label(label, value, color);
            int from = System.Math.Min(worst, 0), to = System.Math.Max(best, 1);
            float At(int n) => _x + _width * (n - from) / (float) (to - from);
            var red = CareerTheme.Red;
            red.a = 0.45f;
            var green = CareerTheme.Green;
            green.a = 0.45f;
            float zero = At(0);
            if (zero > _x + 1f) Ui.Box(_parent, "Loss", red, 5f).rectTransform.Place(_x, Y + 2f, zero - _x, 8f);
            if (zero < _x + _width - 1f) Ui.Box(_parent, "Gain", green, 5f).rectTransform.Place(zero, Y + 2f, _x + _width - zero, 8f);
            Ui.Box(_parent, "Zero", CareerTheme.Text).rectTransform.Place(zero - 1f, Y - 4f, 2f, 20f);
            float mark = Mathf.Clamp(At(expected), _x + 9f, _x + _width - 9f);
            var dot = Ui.Box(_parent, "Expected", color, 9f);
            dot.rectTransform.Place(mark - 9f, Y - 3f, 18f, 18f);
            Ui.Outline(dot.transform, "Edge", CareerTheme.Background, 9f, 3).rectTransform.Fill();
            Y += 22f;
            if (worst < 0) Ui.Text(_parent, "Worst", worstText ?? "-" + CareerApp.Money(-worst), CareerTheme.Small, CareerTheme.Muted).rectTransform.Place(_x, Y, _width * 0.5f, 30f);
            Ui.Text(_parent, "Best", bestText ?? (best > 0 ? "+" : "") + CareerApp.Money(best) + " sold out", CareerTheme.Small, CareerTheme.Muted, TextAlignmentOptions.TopRight)
                .rectTransform.Place(_x + _width * 0.4f, Y, _width * 0.6f, 30f);
            Y += 40f;
            return this;
        }

        /// <summary>A gig in bars: how full it was, how it went down, the fans it won and what it made.</summary>
        public CareerStack Night(BandCareer.Sim.GigRecord gig)
        {
            int made = gig.Fee + gig.Merch - gig.Costs;
            Bar("Crowd", CareerText.Number(gig.Attendance) + " of " + CareerText.Number(gig.Capacity), gig.Capacity <= 0 ? 0f : gig.Attendance / (float) gig.Capacity, CareerTheme.Cyan);
            var (steps, mood) = Reaction(gig.Reaction);
            Steps("How it went", gig.Reaction >= 0.55 ? "A storm" : gig.Reaction >= 0.3 ? "Warm" : gig.Reaction >= 0.1 ? "Decent" : gig.Reaction >= -0.1 ? "Flat" : "Cold", steps, mood);
            Bar("New fans", "+" + CareerText.Number(gig.NewFans), gig.Attendance <= 0 ? 0f : gig.NewFans / (float) gig.Attendance, CareerTheme.Pink);
            return Fact("The night made", CareerApp.Money(made), made < 0 ? CareerTheme.Amber : CareerTheme.Green);
        }

        /// <summary>Pills side by side, wrapping, in the one chip style.</summary>
        public CareerStack Chips(System.Collections.Generic.IEnumerable<(string Text, Color Color)> chips) =>
            Pills(chips.Select(c => (c.Text, c.Color, false)));

        /// <summary>A pill for everyone and everywhere the text names.</summary>
        public CareerStack Names(string text) => Chips(CareerWho.In(text));

        /// <summary>A venue's name as a panel title, in the venues' own colour.</summary>
        public CareerStack Place(string venue)
        {
            Add(venue, CareerTheme.PanelTitle, CareerTheme.Cyan, 4f);
            var known = CareerApp.World.City.Venues.FirstOrDefault(v => v.Name == venue);
            return known == null ? this : Small(CareerWho.Kind(known), CareerTheme.Cyan);
        }

        /// <summary>A picture across the stack's width (a venue's room), cut to this height. Nothing when there's no picture.</summary>
        public CareerStack Picture(string path, float height, float after = 22f)
        {
            if (CareerPictures.Draw(_parent, path, _x, Y, _width, height) != null) Y += height + after;
            return this;
        }

        /// <summary>The panel's own width, edge to edge, when the stack sits in it with the same padding on both sides.</summary>
        private float Full => _width + 2f * _x;

        private static Texture2D _heroShade;

        /// <summary>
        /// A picture right across the top of the panel, edge to edge, dark at the bottom so the eyebrow and title that follow sit
        /// on it. Nothing when there's no picture. Call it first.
        /// </summary>
        public CareerStack Hero(string path, float height = 300f)
        {
            // Rounded at the top with the panel, square at the bottom: the picture runs on below a box that cuts it off.
            var clip = Ui.Rect(_parent, "Hero");
            clip.Place(0f, 0f, Full, height);
            clip.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();
            var picture = CareerPictures.Draw(clip, path, 0f, 0f, Full, height + CareerTheme.PanelRadius, 0f, CareerTheme.PanelRadius);
            if (picture == null)
            {
                Object.Destroy(clip.gameObject);
                return this;
            }

            _heroBottom = height;
            if (_heroShade == null)
            {
                _heroShade = new Texture2D(1, 64, TextureFormat.RGBA32, false) { name = "HeroShade", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
                for (int i = 0; i < 64; i++)
                {
                    float up = i / 63f;
                    float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.75f, 0f, up)) * 0.97f + Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.8f, 1f, up)) * 0.25f;
                    _heroShade.SetPixel(0, i, new Color(0.03f, 0.08f, 0.17f, Mathf.Clamp01(a)));
                }

                _heroShade.Apply(false, true);
            }

            var shade = Ui.Rect(picture.transform.parent, "Shade").gameObject.AddComponent<UnityEngine.UI.RawImage>();
            shade.raycastTarget = false;
            shade.texture = _heroShade;
            shade.rectTransform.Fill();
            Y = height - 104f;
            return this;
        }

        private float _heroBottom;

        /// <summary>
        /// An eyebrow and a title set on the hero picture from its bottom up, however many lines the title takes; the stack goes on
        /// under the picture. Without a picture, an ordinary eyebrow and title.
        /// </summary>
        public CareerStack Over(string eyebrow, string title, Color titleColor, Color? eyebrowColor = null)
        {
            if (_heroBottom <= 0f) return Eyebrow(eyebrow, eyebrowColor).Add(title, CareerTheme.PanelTitle, titleColor, 14f);
            var text = Ui.Text(_parent, "Title", title, CareerTheme.PanelTitle, titleColor, TextAlignmentOptions.BottomLeft, true);
            float height = Ui.HeightOf(text, _width) + 2f;
            float top = _heroBottom - 14f - height;
            text.rectTransform.Place(_x, top, _width, height);
            if (!string.IsNullOrEmpty(eyebrow))
                Ui.Text(_parent, "Eyebrow", eyebrow, CareerTheme.EyebrowStyle, eyebrowColor ?? CareerTheme.Eyebrow).rectTransform.Place(_x, top - 30f, _width, 28f);
            Y = _heroBottom + 18f;
            return this;
        }

        /// <summary>
        /// Two to four big figures side by side, each an icon, a number or a word, and a small caption under it: "320 / of 320".
        /// Figures without a value are left out.
        /// </summary>
        public CareerStack Figures(params (Glyph Glyph, string Value, string Caption, Color Color)[] figures)
        {
            var shown = figures.Where(f => !string.IsNullOrEmpty(f.Value)).ToList();
            if (shown.Count == 0) return this;
            float column = _width / shown.Count, x = _x;
            foreach (var (glyph, value, caption, color) in shown)
            {
                // An arrow's shape is small in its box: drawn bigger, in the colour of its number.
                if (glyph == Glyph.Up || glyph == Glyph.Down) CareerIcons.Draw(_parent, glyph, x - 12f, Y + 4f, 60f, color);
                else CareerIcons.Draw(_parent, glyph, x, Y + 16f, 36f);
                var text = Ui.Text(_parent, "Figure", value, new TextStyle("Barlow-Bold", 50f), color);
                while (Ui.WidthOf(text) > column - 60f && text.fontSize > 28f) text.fontSize -= 2f;
                text.rectTransform.Place(x + 48f, Y, column - 52f, 66f);
                if (!string.IsNullOrEmpty(caption))
                {
                    var under = Ui.Text(_parent, "Caption", caption, CareerTheme.EyebrowStyle, CareerTheme.Eyebrow);
                    while (Ui.WidthOf(under) > column - 56f && under.fontSize > 15f) under.fontSize -= 1f;
                    under.rectTransform.Place(x + 50f, Y + 64f, column - 52f, 28f);
                }

                x += column;
            }

            Y += 112f;
            return this;
        }

        /// <summary>Short facts with their icon in front, two to a line when both fit: "Holds 800", "50 minutes". Empty ones are left out.</summary>
        public CareerStack Facts(params (Glyph Glyph, string Text)[] facts)
        {
            var shown = facts.Where(f => !string.IsNullOrEmpty(f.Text)).ToList();
            float half = (_width - 24f) / 2f;
            int i = 0;
            while (i < shown.Count)
            {
                var first = Ui.Text(_parent, "Fact", shown[i].Text, CareerTheme.Body, CareerTheme.Text);
                TMPro.TextMeshProUGUI second = null;
                if (Ui.WidthOf(first) <= half - 46f && i + 1 < shown.Count)
                {
                    second = Ui.Text(_parent, "Fact", shown[i + 1].Text, CareerTheme.Body, CareerTheme.Text);
                    if (Ui.WidthOf(second) > half - 46f)
                    {
                        Object.Destroy(second.gameObject);
                        second = null;
                    }
                }

                CareerIcons.Draw(_parent, shown[i].Glyph, _x, Y + 3f, 30f);
                if (second == null)
                {
                    first.enableWordWrapping = true;
                    float h = Mathf.Max(36f, Ui.HeightOf(first, _width - 46f) + 2f);
                    first.rectTransform.Place(_x + 46f, Y, _width - 46f, h);
                    Y += h + 10f;
                    i++;
                    continue;
                }

                first.rectTransform.Place(_x + 46f, Y, half - 46f, 36f);
                CareerIcons.Draw(_parent, shown[i + 1].Glyph, _x + half + 24f, Y + 3f, 30f);
                second.rectTransform.Place(_x + half + 70f, Y, half - 46f, 36f);
                Y += 46f;
                i += 2;
            }

            return this;
        }

        /// <summary>A scale of words with the one that applies lit, in its colour, the rest faint: "cold flat decent [warm] a storm".</summary>
        public CareerStack Scale(System.Collections.Generic.IReadOnlyList<string> words, int lit, Color color, string label = null)
        {
            if (label != null) Eyebrow(label, CareerTheme.Eyebrow);
            var faded = CareerTheme.Muted;
            faded.a = 0.65f;
            var texts = new System.Collections.Generic.List<TextMeshProUGUI>();
            float total = 0f;
            for (int i = 0; i < words.Count; i++)
            {
                var t = Ui.Text(_parent, "Word", words[i], i == lit ? new TextStyle("Barlow-Bold", 38f) : new TextStyle("Barlow-Medium", 27f), i == lit ? color : faded, TextAlignmentOptions.BottomLeft);
                texts.Add(t);
                total += Ui.WidthOf(t) + 4f;
            }

            float gap = words.Count > 1 ? Mathf.Clamp((_width - total) / (words.Count - 1), 10f, 34f) : 0f, x = _x;
            foreach (var t in texts)
            {
                float w = Ui.WidthOf(t) + 4f;
                t.rectTransform.Place(x, Y, w, 50f);
                x += w + gap;
            }

            Y += 62f;
            return this;
        }

        /// <summary>
        /// Short lines in columns, down each in turn, as many as fit above the panel's bottom; the last place says how many more
        /// there were.
        /// </summary>
        public CareerStack Columns(System.Collections.Generic.IReadOnlyList<string> lines, int columns, float rowHeight = 34f)
        {
            if (lines.Count == 0) return this;
            float room = _parent.rect.height - Y - 20f;
            int rows = Mathf.Max(1, Mathf.FloorToInt(room / rowHeight));
            rows = Mathf.Min(rows, Mathf.CeilToInt(lines.Count / (float) columns));
            int most = rows * columns;
            float gap = 30f, width = (_width - gap * (columns - 1)) / columns;
            for (int i = 0; i < lines.Count && i < most; i++)
            {
                bool more = i == most - 1 && lines.Count > most;
                var t = Ui.Text(_parent, "Line", more ? "and " + (lines.Count - most + 1) + " more" : lines[i], CareerTheme.Small, more ? CareerTheme.Muted : CareerTheme.Text);
                t.overflowMode = TextOverflowModes.Ellipsis;
                t.rectTransform.Place(_x + i / rows * (width + gap), Y + i % rows * rowHeight, width, rowHeight - 2f);
            }

            Y += rows * rowHeight + 10f;
            return this;
        }

        /// <summary>
        /// A line led by a small picture (a room, wider than tall, or a square cover), its words, and a value at the right.
        /// Without a picture the words start where the picture would have been.
        /// </summary>
        public CareerStack PictureRow(Texture picture, bool wide, string label, string value, Color? valueColor = null, Glyph? glyph = null)
        {
            const float height = 46f, slot = 74f;
            float w = wide ? slot : height, left = _x + slot + 18f;
            if (picture != null)
            {
                var image = Ui.Rect(_parent, "Thumb").gameObject.AddComponent<UnityEngine.UI.RawImage>();
                image.raycastTarget = false;
                image.texture = picture;
                float box = w / height, ratio = picture.height > 0 ? (float) picture.width / picture.height : 1f;
                image.uvRect = box > ratio ? new Rect(0f, (1f - ratio / box) / 2f, 1f, ratio / box) : new Rect((1f - box / ratio) / 2f, 0f, box / ratio, 1f);
                image.rectTransform.Place(_x + (slot - w) / 2f, Y, w, height);
            }
            else if (glyph != null) CareerIcons.Draw(_parent, glyph.Value, _x + (slot - 34f) / 2f, Y + 6f, 34f);

            var right = Ui.Text(_parent, "Value", value ?? "", CareerTheme.Body, valueColor ?? CareerTheme.Text, TextAlignmentOptions.TopRight);
            float rw = Ui.WidthOf(right) + 4f;
            right.rectTransform.Place(_x + _width - rw, Y + 6f, rw, 36f);
            var text = Ui.Text(_parent, "Label", label, CareerTheme.Body, CareerTheme.Text);
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.rectTransform.Place(left, Y + 6f, _x + _width - rw - 16f - left, 36f);
            Y += height + 10f;
            return this;
        }

        /// <summary>A stamp askew at the panel's top right, over a hero picture ("Sold out"). Doesn't move the stack.</summary>
        public CareerStack Stamp(string text, Color color, float y = 30f)
        {
            Ui.Stamp(_parent, text, color, _x + _width, y, 34f);
            return this;
        }

        /// <summary>Pills in the one chip style, some filled, wrapping.</summary>
        public CareerStack Pills(System.Collections.Generic.IEnumerable<(string Text, Color Color, bool Filled)> chips)
        {
            float at = 0f, y = Y;
            bool any = false;
            foreach (var (text, color, filled) in chips)
            {
                float w = Ui.Chip(_parent, text, color, _x + at, y, filled, _x + _width);
                if (w <= 0f && at > 0f)
                {
                    at = 0f;
                    y += 38f;
                    w = Ui.Chip(_parent, text, color, _x, y, filled, _x + _width);
                }

                at += w;
                any = true;
            }

            if (any) Y = y + 44f;
            return this;
        }

        private CareerStack Add(string text, TextStyle style, Color color, float after)
        {
            if (string.IsNullOrEmpty(text)) return this;
            var tmp = Ui.Text(_parent, "Text", text, style, color, TextAlignmentOptions.TopLeft, true);
            float height = Ui.HeightOf(tmp, _width) + 2f;
            tmp.rectTransform.Place(_x, Y, _width, height);
            Y += height + after;
            return this;
        }
    }
}
