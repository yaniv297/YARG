using System.Text;

namespace BandCareer.Sim
{
    /// <summary>
    /// A song's identity in the career. YARG's song hash changes whenever a chart is edited,
    /// so the career keys songs by something that survives edits.
    /// </summary>
    public static class SongKey
    {
        public static string From(string rbSongId, string yargGuid, string artist, string title)
        {
            // Some library songs carry the placeholder id "0"; it identifies nothing.
            if (!string.IsNullOrWhiteSpace(rbSongId) && rbSongId.Trim() != "0")
            {
                return "rb:" + rbSongId.Trim();
            }

            if (!string.IsNullOrWhiteSpace(yargGuid))
            {
                return "guid:" + yargGuid.Trim().ToLowerInvariant();
            }

            return "at:" + Normalize(artist) + "|" + Normalize(title);
        }

        /// <summary>
        /// Lowercase letters and digits, single spaces between words, no punctuation.
        /// </summary>
        public static string Normalize(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }

            var builder = new StringBuilder(text.Length);
            bool pendingSpace = false;
            foreach (char c in text.ToLowerInvariant())
            {
                if (char.IsLetterOrDigit(c))
                {
                    if (pendingSpace && builder.Length > 0)
                    {
                        builder.Append(' ');
                    }

                    builder.Append(c);
                    pendingSpace = false;
                }
                else
                {
                    pendingSpace = true;
                }
            }

            return builder.ToString();
        }
    }
}
