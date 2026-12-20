using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace BandCareer.Sim
{
    /// <summary>Builds a <see cref="World"/> from the JSON texts in StreamingAssets/BandCareer. Never touches files.</summary>
    public static class WorldLoader
    {
        public static List<AttributeDef> Attributes(string attributesJson) =>
            JObject.Parse(attributesJson)["attributes"].ToObject<List<AttributeDef>>();

        public static List<SceneDef> Scenes(string scenesJson) =>
            JObject.Parse(scenesJson)["scenes"].ToObject<List<SceneDef>>();

        /// <summary>publications.json: <c>{ "publications": [ { "id", "name", "kind", "reach", "taste", "temperament", ... } ] }</c></summary>
        public static List<PublicationDef> Publications(string publicationsJson) =>
            string.IsNullOrEmpty(publicationsJson)
                ? new List<PublicationDef>()
                : JObject.Parse(publicationsJson)["publications"]?.ToObject<List<PublicationDef>>() ?? new List<PublicationDef>();

        public static CityDef City(string cityJson) => JsonConvert.DeserializeObject<CityDef>(cityJson);

        /// <summary>
        /// tuning.json over the code defaults. Missing sections and fields keep the defaults; what the file gives replaces
        /// them whole (Replace), so a dictionary such as release.worldSize or a curve is the file's, never merged with the code's.
        /// </summary>
        public static Tuning Tuning(string tuningJson) =>
            JsonConvert.DeserializeObject<Tuning>(tuningJson, new JsonSerializerSettings { ObjectCreationHandling = ObjectCreationHandling.Replace });

        /// <summary>
        /// song_attributes.json: <c>{ "attributes": [...], "songs": [ { "key", "artist", "title", "genre", "values": {..}, "recordingDemands": 1-5 (optional) } ] }</c>
        /// </summary>
        public static List<RatedSong> RatedSongs(string songAttributesJson)
        {
            var root = JObject.Parse(songAttributesJson);
            var list = new List<RatedSong>();
            foreach (var s in root["songs"] ?? new JArray())
            {
                list.Add(new RatedSong
                {
                    Key = (string) s["key"],
                    Artist = (string) s["artist"],
                    Title = (string) s["title"],
                    Genre = (string) s["genre"],
                    Values = s["values"]?.ToObject<Dictionary<string, double>>() ?? new Dictionary<string, double>(),
                    RecordingDemands = (int?) s["recordingDemands"], // MONEY T126: optional
                });
            }

            return list;
        }

        /// <summary>
        /// The world from its files' texts. The S4 files are optional: without events.json or cast.json there are no events or
        /// cast roles, and without real_artists.json (not written until the ratings are in) no event can name a real artist.
        /// </summary>
        private sealed class WorldSongsFile
        {
            public List<WorldSongRow> songs = new List<WorldSongRow>();
        }

        private sealed class WorldSongRow
        {
            public string a, n, t;
            public int? y;
        }

        /// <summary>Checked against the library as it is now, so no artist ever puts out a song the band could take up.</summary>
        private static List<WorldSongDef> WorldSongs(string json, World world)
        {
            var library = new HashSet<string>(world.Songs.Library.Select(s => s.ArtistTitleKey));
            return JsonConvert.DeserializeObject<WorldSongsFile>(json).songs
                .Where(r => world.RealArtist(r.a) != null && !library.Contains(SongKey.From(null, null, r.n, r.t)))
                .Select(r => new WorldSongDef { ArtistKey = r.a, Title = r.t, Year = r.y }).ToList();
        }

        public static World Load(string attributesJson, string scenesJson, string cityJson, string tuningJson,
            string songAttributesJson, IEnumerable<LibrarySong> library, string publicationsJson = null, string eventsJson = null,
            string castJson = null, string realArtistsJson = null, string quotesJson = null, string worldSongsJson = null,
            IEnumerable<string> otherCitiesJson = null)
        {
            var attributes = Attributes(attributesJson);
            var rated = string.IsNullOrEmpty(songAttributesJson) ? new List<RatedSong>() : RatedSongs(songAttributesJson);
            var catalog = new SongCatalog(attributes.Select(a => a.Id).ToList(), rated, library);
            var scenes = Scenes(scenesJson);
            var tuning = Tuning(tuningJson);
            var cast = EventsLoader.Cast(castJson);
            var events = EventsLoader.Events(eventsJson, EventsLoader.ScopeFor(scenes, attributes, tuning, cast));
            var world = new World(attributes, scenes, City(cityJson), tuning, catalog, Publications(publicationsJson), events, cast,
                EventsLoader.RealArtists(realArtistsJson), (otherCitiesJson ?? Enumerable.Empty<string>()).Select(City).ToList());
            if (!string.IsNullOrEmpty(worldSongsJson)) world.WorldSongs = WorldSongs(worldSongsJson, world);
            if (!string.IsNullOrEmpty(quotesJson)) world.Quotes = JsonConvert.DeserializeObject<Dictionary<string, Dictionary<string, List<string>>>>(quotesJson);
            return world;
        }
    }
}
