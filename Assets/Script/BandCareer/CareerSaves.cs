using System.IO;
using BandCareer.Save;
using YARG.Helpers;

namespace BandCareer.Game
{
    /// <summary>
    /// Where the game keeps band saves: <c>&lt;YARG data folder&gt;/bandcareer/bands/*.band.db</c>, one SQLite file per
    /// band, through YARG's own sqlite-net. All the saving logic is in Save/ (plain C#, tested on the Mac); this is
    /// the only Unity-side piece. Written on the Mac, not compiled yet: verify on Windows (T15).
    /// </summary>
    public static class CareerSaves
    {
        public static string Folder => Path.Combine(PathHelper.PersistentDataPath, "bandcareer", "bands");

        public static BandLibrary Library => new BandLibrary(Folder, path => new SqliteNetSaveDb(path));
    }
}
