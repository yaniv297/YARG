using BandCareer.Sim;
using TMPro;
using UnityEngine;

namespace BandCareer.Game.UI
{
    /// <summary>
    /// What a bunch of songs sounds like, as bars and no numbers: a stacked bar of its genres, then a bar for each scale
    /// (Quiet to Loud with a marker, Catchy filled up). The same picture for the band, a set, a record or one song.
    /// </summary>
    public static class CareerSound
    {
        private const float LabelWidth = 150f;
        private const float RowHeight = 32f, SmallRowHeight = 26f;
        private const float Track = 10f, Marker = 16f;

        private static readonly Color[] GenreColors = { CareerTheme.Cyan, CareerTheme.Pink, CareerTheme.Amber, CareerTheme.Green };
        private static readonly Color OtherColor = new Color(0.72f, 0.81f, 0.9f, 0.45f);
        private static readonly TextStyle SmallLabel = new TextStyle("Barlow-Medium", 19f);

        /// <summary>Draws the profile from (x, y) across the width and returns the height used. Compact leaves the genres out.</summary>
        public static float Draw(RectTransform parent, float x, float y, float width, SoundProfile.Result profile, bool compact = false)
        {
            if (profile == null || profile.IsEmpty) return 0f;
            float top = y;
            if (!compact && profile.Genres.Count > 0) y += Genres(parent, x, y, width, profile);
            if (profile.Known == 0) return y - top;

            var label = compact ? SmallLabel : CareerTheme.Small;
            float labelWidth = compact ? 110f : LabelWidth, row = compact ? SmallRowHeight : RowHeight;
            foreach (var axis in SoundProfile.Axes)
            {
                float position = (float) profile.PositionOn(axis);
                float trackX = x + labelWidth + 12f, trackWidth = width - 2f * (labelWidth + 12f);
                float mid = y + row / 2f;
                if (axis.TwoEnded)
                {
                    Ui.Text(parent, "Low", axis.Low, label, CareerTheme.Muted, TextAlignmentOptions.MidlineRight).rectTransform.Place(x, y, labelWidth, row);
                    Ui.Text(parent, "High", axis.High, label, CareerTheme.Muted, TextAlignmentOptions.MidlineLeft).rectTransform.Place(trackX + trackWidth + 12f, y, labelWidth, row);
                    Ui.Box(parent, "Track", CareerTheme.PanelEdge, 5f).rectTransform.Place(trackX, mid - Track / 2f, trackWidth, Track);
                    Ui.Box(parent, "Middle", CareerTheme.Line, 0f).rectTransform.Place(trackX + trackWidth / 2f - 1f, mid - Track / 2f - 3f, 2f, Track + 6f);
                    Ui.Box(parent, "Marker", CareerTheme.Cyan, 8f).rectTransform.Place(trackX + position * (trackWidth - Marker), mid - Marker / 2f, Marker, Marker);
                }
                else
                {
                    Ui.Text(parent, "Name", axis.High, label, CareerTheme.Muted, TextAlignmentOptions.MidlineRight).rectTransform.Place(x, y, labelWidth, row);
                    Ui.Box(parent, "Track", CareerTheme.PanelEdge, 5f).rectTransform.Place(trackX, mid - Track / 2f, trackWidth, Track);
                    Ui.Box(parent, "Fill", CareerTheme.Cyan, 5f).rectTransform.Place(trackX, mid - Track / 2f, Mathf.Max(Track, position * trackWidth), Track);
                }

                y += row;
            }

            return y - top;
        }

        /// <summary>The genres as one bar cut into shares, each named under its piece when there's space for the name.</summary>
        private static float Genres(RectTransform parent, float x, float y, float width, SoundProfile.Result profile)
        {
            const float bar = 14f;
            float at = x;
            int i = 0;
            foreach (var (genre, share) in profile.Genres)
            {
                var color = genre == SoundProfile.OtherGenre ? OtherColor : GenreColors[i++ % GenreColors.Length];
                float w = (float) share * width;
                if (w < 1f) continue;
                Ui.Box(parent, "Genre", color, 0f).rectTransform.Place(at, y, Mathf.Max(1f, w - 2f), bar);
                var name = Ui.Text(parent, "GenreName", genre, SmallLabel, color);
                if (Ui.WidthOf(name) <= w - 4f) name.rectTransform.Place(at, y + bar + 4f, w, 26f);
                else UnityEngine.Object.Destroy(name.gameObject);
                at += w;
            }

            return bar + 4f + 26f + 14f;
        }
    }
}
