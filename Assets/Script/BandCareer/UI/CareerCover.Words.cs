using System.Linq;
using TMPro;
using UnityEngine;

namespace BandCareer.Game.UI
{
    /// <summary>Words over a picture, kept after the cover's own text: "photo:id|x,y,shown,dark|x,y,shown,dark".</summary>
    public static partial class CareerCover
    {
        public sealed class Label
        {
            public const int Steps = 16;
            public int X, Y;
            public bool Shown, Dark;
        }

        /// <summary>The cover without its words.</summary>
        public static string Picture(string artwork)
        {
            int at = artwork == null ? -1 : artwork.IndexOf('|');
            return at < 0 ? artwork : artwork.Substring(0, at);
        }

        /// <summary>The title's place, then the band name's.</summary>
        public static Label[] Labels(string artwork)
        {
            var labels = new[] { new Label { X = Label.Steps / 2, Y = 2 }, new Label { X = Label.Steps / 2, Y = Label.Steps - 1 } };
            var parts = artwork?.Split('|');
            for (int i = 0; parts != null && i < 2 && i + 1 < parts.Length; i++)
            {
                var n = parts[i + 1].Split(',').Select(p => int.TryParse(p, out int v) ? v : 0).ToArray();
                if (n.Length < 4) continue;
                labels[i] = new Label { X = Mathf.Clamp(n[0], 0, Label.Steps), Y = Mathf.Clamp(n[1], 0, Label.Steps), Shown = n[2] == 1, Dark = n[3] == 1 };
            }

            return labels;
        }

        public static string WithLabels(string artwork, Label[] labels) => artwork == null || labels.All(l => !l.Shown) ? Picture(artwork)
            : Picture(artwork) + string.Concat(labels.Select(l => "|" + l.X + "," + l.Y + "," + (l.Shown ? 1 : 0) + "," + (l.Dark ? 1 : 0)));

        private static void DrawLabels(RectTransform cover, float size, string artwork, string title, string band)
        {
            if (artwork == null || artwork.IndexOf('|') < 0 || size < 60f) return;
            var labels = Labels(artwork);
            for (int i = 0; i < 2; i++)
            {
                var label = labels[i];
                if (!label.Shown) continue;
                var style = i == 0 ? new TextStyle("Barlow-Bold", size * 0.1f) : new TextStyle("Barlow-SemiBold", size * 0.055f, 10f, true);
                // Lines up by its left at the left edge, by its right at the right, and by its middle in between.
                float across = label.X / (float) Label.Steps, down = label.Y / (float) Label.Steps, width = size * 0.9f, height = size * 0.13f;
                float x = size * 0.05f + width * across - width * across, centre = size * 0.05f + width * across;
                var align = across < 0.3f ? TextAlignmentOptions.Left : across > 0.7f ? TextAlignmentOptions.Right : TextAlignmentOptions.Center;
                x = across < 0.3f ? centre : across > 0.7f ? centre - width : centre - width / 2f;
                var text = Ui.Text(cover, "Words", i == 0 ? title : band, style, label.Dark ? Color.black : Color.white, align);
                text.enableAutoSizing = true;
                text.fontSizeMin = size * 0.03f;
                text.fontSizeMax = i == 0 ? size * 0.1f : size * 0.055f;
                text.rectTransform.Place(x, size * 0.02f + (size * 0.96f - height) * down, width, height);
            }
        }
    }
}
