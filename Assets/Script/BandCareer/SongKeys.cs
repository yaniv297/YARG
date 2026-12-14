using BandCareer.Sim;
using YARG.Core.Song;

namespace BandCareer.Game
{
    public static class SongKeys
    {
        public static string For(SongEntry song)
        {
            string rbSongId = song is RBCONEntry rb ? rb.RBSongId : null;
            return SongKey.From(rbSongId, song.YargGuid, song.Artist.Original, song.Name.Original);
        }
    }
}
