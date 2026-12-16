using BandCareer.Sim;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BandCareer.Game.UI
{
    /// <summary>The top of every song's detail: album art, title, artist and length, and a status line.</summary>
    public static class SongCard
    {
        private const float ArtSize = 150f;

        public static void Draw(RectTransform panel, CareerStack stack, CareerMedia media, LibrarySong song, string status, Color? statusColor = null)
        {
            float x = CareerTheme.PanelPadding, y = stack.Y;
            Ui.Box(panel, "ArtFrame", CareerTheme.PanelEdge, 8f).rectTransform.Place(x, y, ArtSize, ArtSize);
            var art = Ui.Rect(panel, "Art").gameObject.AddComponent<RawImage>();
            art.raycastTarget = false;
            art.rectTransform.Place(x, y, ArtSize, ArtSize);
            media.ShowArt(CareerApp.Song(song.Key), art);

            float textX = x + ArtSize + 28f, width = CareerTheme.DetailTextWidth - ArtSize - 28f;
            var title = Ui.Text(panel, "SongTitle", song.Title, new TextStyle("Barlow-Bold", 40f), CareerTheme.Bright, TextAlignmentOptions.TopLeft, true);
            float height = Mathf.Min(Ui.HeightOf(title, width), 98f);
            title.rectTransform.Place(textX, y - 4f, width, height + 2f);
            float below = y - 4f + height + 4f;
            string genre = string.IsNullOrEmpty(song.Genre) ? "" : " · " + song.Genre;
            Ui.Text(panel, "Artist", song.Artist + genre + " · " + CareerApp.Length(song.LengthSeconds), CareerTheme.RowSub, CareerTheme.Text)
                .rectTransform.Place(textX, below, width, 32f);
            if (!string.IsNullOrEmpty(status))
                Ui.Text(panel, "Status", status, new TextStyle("Barlow-Bold", 22f, 5f, true), statusColor ?? CareerTheme.Amber)
                    .rectTransform.Place(textX, below + 36f, width, 30f);
            stack.Space(Mathf.Max(ArtSize, below + 66f - y) + 26f);
        }
    }
}
