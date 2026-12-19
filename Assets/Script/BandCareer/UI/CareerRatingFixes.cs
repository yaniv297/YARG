using System;
using System.Collections.Generic;
using System.IO;
using BandCareer.Sim;
using Newtonsoft.Json;
using YARG.Core.Logging;
using YARG.Helpers;

namespace BandCareer.Game.UI
{
    /// <summary>
    /// The player's own corrections to song ratings ("Fix rating"). One file beside the saves, so they apply to every band
    /// and are there for the next career. Never written into the shared ratings.
    /// </summary>
    public static class CareerRatingFixes
    {
        private static string FilePath => Path.Combine(PathHelper.PersistentDataPath, "bandcareer", "rating_fixes.json");

        public static void Load(World world)
        {
            try
            {
                if (!File.Exists(FilePath)) return;
                var all = JsonConvert.DeserializeObject<Dictionary<string, Dictionary<string, double>>>(File.ReadAllText(FilePath));
                if (all != null) foreach (var kv in all) world.Songs.SetFix(kv.Key, kv.Value);
            }
            catch (Exception e)
            {
                YargLogger.LogException(e, "Band Career: the rating fixes couldn't be read");
            }
        }

        public static void Set(string songKey, Dictionary<string, double> values)
        {
            var songs = CareerApp.World.Songs;
            songs.SetFix(songKey, values);
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                File.WriteAllText(FilePath + ".tmp", JsonConvert.SerializeObject(songs.Fixes, Formatting.Indented));
                if (File.Exists(FilePath)) File.Delete(FilePath);
                File.Move(FilePath + ".tmp", FilePath);
            }
            catch (Exception e)
            {
                YargLogger.LogException(e, "Band Career: the rating fixes couldn't be saved");
            }
        }
    }
}
