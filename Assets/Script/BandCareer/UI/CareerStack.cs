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

        /// <summary>A gig in bars: how full it was, how it went down, the fans it won and what it made.</summary>
        public CareerStack Night(BandCareer.Sim.GigRecord gig)
        {
            int made = gig.Fee + gig.Merch - gig.Costs;
            var mood = gig.Reaction >= 0.3 ? CareerTheme.Green : gig.Reaction >= 0.1 ? CareerTheme.Cyan : CareerTheme.Amber;
            Bar("Crowd", CareerText.Number(gig.Attendance) + " of " + CareerText.Number(gig.Capacity), gig.Capacity <= 0 ? 0f : gig.Attendance / (float) gig.Capacity, CareerTheme.Cyan);
            Bar("How it went", gig.Reaction >= 0.55 ? "A storm" : gig.Reaction >= 0.3 ? "Warm" : gig.Reaction >= 0.1 ? "Decent" : gig.Reaction >= -0.1 ? "Flat" : "Cold", 0.5f + (float) gig.Reaction / 2f, mood);
            Bar("New fans", "+" + CareerText.Number(gig.NewFans), gig.Attendance <= 0 ? 0f : gig.NewFans / (float) gig.Attendance, CareerTheme.Pink);
            return Fact("The night made", CareerApp.Money(made), made < 0 ? CareerTheme.Amber : CareerTheme.Green);
        }

        /// <summary>Pills side by side, wrapping.</summary>
        public CareerStack Chips(System.Collections.Generic.IEnumerable<(string Text, Color Color)> chips)
        {
            float at = 0f, y = Y;
            bool any = false;
            foreach (var (text, color) in chips)
            {
                var box = Ui.Outline(_parent, "Chip", color, 8f).rectTransform;
                var label = Ui.Text(box, "Text", text, CareerTheme.Small, color, TextAlignmentOptions.Center);
                label.rectTransform.Fill();
                float w = Mathf.Min(_width, Ui.WidthOf(label) + 28f);
                if (at > 0f && at + w > _width) { at = 0f; y += 46f; }
                box.Place(_x + at, y, w, 38f);
                at += w + 10f;
                any = true;
            }

            if (any) Y = y + 52f;
            return this;
        }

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
