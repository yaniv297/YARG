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
