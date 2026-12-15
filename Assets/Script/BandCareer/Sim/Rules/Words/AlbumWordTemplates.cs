namespace BandCareer.Sim
{
    /// <summary>
    /// Album lines (S3): a record's sound in words, track-suggestion reasons and tracklist messages. Same style rules as
    /// WordTemplates: plain spoken English, British spelling, no "landed"/"land", "the room", "moment", "vibe", "electric",
    /// "testament", "palpable", "unforgettable", no em dashes, no digits. A record's sound is never a fault: a sad record is
    /// a sad record, sameness and range are both sounds.
    /// Placeholders: {scene} (suggestions), {artist} {nth} {max} {record} (the artist cap), {song} {record} (already on it).
    /// </summary>
    public static class AlbumWordTemplates
    {
        // ---- the record's sound: its strongest mood (index = AlbumMood). Every Sad line says "sad". ----
        public static readonly string[][] Lead =
        {
            /* Sad */ new[]
            {
                "A sad record, and it doesn't pretend to be anything else.",
                "It's a sad one. Heartbreak from the first song to the last.",
                "A sad, aching record.",
                "Sad songs, one after another, and that's the point of it.",
                "This is a sad record. The kind you put on when you need one.",
                "A properly sad record. Lights off, headphones on.",
            },
            /* Joyful */ new[]
            {
                "A happy record. It wants you to feel good and mostly gets its way.",
                "Joyful from start to finish.",
                "A big, bright, arms-in-the-air record.",
                "It's an uplifting record, full of release.",
                "Pure joy, most of the way through.",
            },
            /* Loud */ new[]
            {
                "A loud record. It comes at you fast.",
                "Fast and loud, and it rarely lets up.",
                "It's a record with its foot down.",
                "Loud, driving, full of go.",
                "A high-energy record from the off.",
            },
            /* Quiet */ new[]
            {
                "A quiet record. It never raises its voice.",
                "Slow and hushed, most of the way.",
                "It's a soft, quiet record.",
                "Quiet songs, given lots of space.",
                "A record that stays low and slow.",
            },
            /* Heavy */ new[]
            {
                "A heavy record. Big, thick, crushing sound.",
                "It's heavy. Really heavy.",
                "Riffs like slabs of concrete.",
                "A dense, heavy wall of a record.",
                "Heavy all the way down.",
            },
            /* Angry */ new[]
            {
                "An angry record. It's got a lot to get off its chest.",
                "There's real fury in this one.",
                "It snarls, start to finish.",
                "A record with its fists up.",
                "Furious, and proud of it.",
            },
            /* Intimate */ new[]
            {
                "A close, personal record, like someone singing just to you.",
                "It feels like a private conversation.",
                "An intimate record. Small, close and honest.",
                "Confessional, close up, very personal.",
                "It sits right next to you and talks.",
            },
            /* Atmospheric */ new[]
            {
                "An atmospheric record, all space and texture.",
                "Washes of sound you can sink into.",
                "It's a record about the sound itself: layers, echo and space.",
                "A big, hazy, atmospheric record.",
                "It makes whole worlds out of reverb.",
            },
            /* Playful */ new[]
            {
                "A playful record. It doesn't take itself seriously.",
                "Good fun, start to finish.",
                "Cheeky, silly and a lot of fun.",
                "It's a record with a grin on its face.",
                "Light on its feet and full of jokes.",
            },
            /* Intricate */ new[]
            {
                "An intricate record, full of twists and turns.",
                "Clever, complicated songs that reward a proper listen.",
                "There's a lot going on in every song.",
                "A record of odd turns, sudden changes and long roads.",
                "Ambitious, detailed writing all the way through.",
            },
            /* Direct */ new[]
            {
                "Simple songs, played straight.",
                "A direct record. No frills, no detours.",
                "It gets straight to the point.",
                "Straightforward songs that say what they mean.",
                "Nothing fancy, and it doesn't want to be.",
            },
            /* Adventurous */ new[]
            {
                "An adventurous record that goes looking for new sounds.",
                "Strange, curious and unlike most things.",
                "It goes off the map and enjoys it.",
                "A record that tries things.",
                "Odd sounds and odd shapes, on purpose.",
            },
            /* Raw */ new[]
            {
                "A raw record. Rough edges left in.",
                "It sounds like it was cut live in one go.",
                "Scrappy, unpolished and alive.",
                "A rough and ready record.",
                "No polish, all nerve.",
            },
            /* Hooky */ new[]
            {
                "A record full of hooks.",
                "Every song has something that sticks.",
                "Catchy, all the way through.",
                "Chorus after chorus you'll be humming for days.",
                "It's stuffed with tunes.",
            },
            /* Danceable */ new[]
            {
                "A record to dance to.",
                "It moves. Hard to sit still to.",
                "Made for the dance floor.",
                "Grooves all the way through.",
                "Your feet will get there before you do.",
            },
            /* Wordy */ new[]
            {
                "A record about its words. Every line is doing something.",
                "The lyrics are the heart of this one.",
                "It's a songwriter's record: words first.",
                "Lots to read into, song after song.",
                "A record you end up reading along to.",
            },
            /* Intense */ new[]
            {
                "An intense record. Everything is felt at full strength.",
                "Heart on its sleeve the whole way.",
                "It pushes every feeling as far as it goes.",
                "Big emotions, no holding back.",
                "A record that means every second of it.",
            },
            /* Showy */ new[]
            {
                "There's a lot of playing on this one, and they want you to hear it.",
                "Chops everywhere.",
                "A players' record: solos, runs and fireworks.",
                "Show-off playing, in the best way.",
                "Serious musicianship on display.",
            },
        };

        // ---- a second mood, shorter (index = AlbumMood) ----
        public static readonly string[][] Also =
        {
            /* Sad */ new[] { "And it's sad underneath.", "There's a lot of sadness in it.", "A sad streak runs through it.", "Melancholy, mostly." },
            /* Joyful */ new[] { "And it's joyful with it.", "There's joy all over it.", "Uplifting, mostly.", "It leaves you feeling good." },
            /* Loud */ new[] { "Loud, mind.", "And it's fast and loud.", "Plenty of energy in it.", "It rarely slows down." },
            /* Quiet */ new[] { "Mostly quiet and slow.", "It keeps its voice down.", "Hushed, mostly.", "Slow and soft." },
            /* Heavy */ new[] { "Heavy, mind.", "It's heavy with it.", "Thick, heavy sound.", "Weighty riffs underneath." },
            /* Angry */ new[] { "And there's anger in it.", "A real snarl to it.", "It's angry underneath.", "Plenty of bite." },
            /* Intimate */ new[] { "Close and personal.", "It feels very personal.", "Intimate, mostly.", "Like it's just for you." },
            /* Atmospheric */ new[] { "Lots of atmosphere.", "Hazy and spacious.", "Lots of space and echo.", "It's thick with atmosphere." },
            /* Playful */ new[] { "And it's fun with it.", "A playful streak runs through it.", "It has a sense of humour.", "Cheeky in places." },
            /* Intricate */ new[] { "Clever writing, mind.", "Lots of twists in the songs.", "Intricate, mostly.", "Plenty going on under the bonnet." },
            /* Direct */ new[] { "Simple and direct.", "No frills.", "Straight to the point.", "Plain, honest songs." },
            /* Adventurous */ new[] { "And it goes looking for new sounds.", "A bit strange, in a good way.", "Adventurous in places.", "Curious sounds everywhere." },
            /* Raw */ new[] { "Rough round the edges.", "Raw, with the edges left in.", "Unpolished and live-sounding.", "Scrappy in a good way." },
            /* Hooky */ new[] { "Hooks everywhere.", "Catchy, mind.", "Plenty of tunes that stick.", "Big choruses." },
            /* Danceable */ new[] { "And you can dance to it.", "Lots of groove.", "It moves.", "Made for dancing." },
            /* Wordy */ new[] { "The words matter here.", "Lyrics worth reading.", "Lots to read into.", "Words first." },
            /* Intense */ new[] { "Heart on its sleeve.", "Intense with it.", "Big feelings.", "It means it." },
            /* Showy */ new[] { "Lots of fancy playing.", "Some serious chops on show.", "Plenty of solos.", "The playing is a big part of it." },
        };

        /// <summary>When no mood stands out. Balance is a sound too.</summary>
        public static readonly string[] Neutral =
        {
            "Hard to sum up in a word: a bit of this, a bit of that, nothing pushed to the edge.",
            "A balanced record. Nothing in it is extreme.",
            "It sits in the middle of things, easy company.",
            "Mid-paced, even-tempered songs.",
            "A record of steady, well-rounded songs.",
            "Not extreme in any direction. It just plays.",
        };

        // ---- its shape (index = AlbumShape; None says nothing) ----
        public static readonly string[][] Shape =
        {
            /* None */ new string[0],
            /* Steady */ new[]
            {
                "It holds one mood from start to finish.",
                "Track after track it stays in the same place, and that's its pull.",
                "It finds its sound and stays there.",
                "One long, steady mood you can live inside.",
                "It never breaks the spell.",
                "Consistent all the way through.",
            },
            /* Restless */ new[]
            {
                "A restless record that never sits still.",
                "It swings from hush to noise and back again.",
                "Quiet one minute, flat out the next.",
                "It keeps you guessing, loud then soft then loud.",
                "All highs and lows, and it moves between them fast.",
            },
            /* Eclectic: range as its sound */ new[]
            {
                "It goes everywhere, and the range is the sound of it.",
                "A bit of everything, held together by the band.",
                "No two songs alike, and that's what makes it theirs.",
                "A wide-ranging record. The variety is its identity.",
                "Every song is a different place, and it's all one trip.",
                "It roams far and wide, and it's richer for it.",
            },
            /* Build */ new[]
            {
                "It builds from quiet to overwhelming.",
                "It starts small and keeps climbing until it's huge.",
                "A slow climb from a whisper to a roar.",
                "Every song pushes a bit harder than the last, right up to the end.",
                "Quiet at the start, enormous by the finish.",
            },
            /* WindDown */ new[]
            {
                "It starts loud and winds all the way down.",
                "It comes in hot and slowly lets go.",
                "From a roar at the start to a whisper at the end.",
                "It burns bright early and ends somewhere very quiet.",
                "Loud up front, gentle by the close.",
            },
            /* Arc */ new[]
            {
                "It climbs to a peak in the middle and comes back down.",
                "Quiet at both ends with a big storm in the middle.",
                "It rises, peaks halfway and eases off again.",
                "The middle is where it all goes off.",
                "A big swell in the middle, calm either side.",
            },
        };

        // ---- its length (index = AlbumLength; None says nothing) ----
        public static readonly string[][] Length =
        {
            /* None */ new string[0],
            /* ShortSongs */ new[]
            {
                "Short songs, no hanging about.",
                "Quick, sharp songs, in and out.",
                "Most songs are over before you know it.",
                "Short and to the point.",
                "Nothing outstays its welcome.",
            },
            /* LongPieces */ new[]
            {
                "Long pieces that take their time.",
                "Big, long songs that go on journeys.",
                "Long tracks, and it uses every minute.",
                "Songs that stretch out and wander.",
                "Epic lengths, in no hurry.",
            },
            /* Double */ new[]
            {
                "A long record, a proper double album.",
                "A sprawling double album.",
                "There's loads of it: a real double album.",
                "Big and long, a double album to get lost in.",
                "It's a long one. Settle in.",
            },
        };

        // ---- track suggestions: why a song would fit (never a word about the chosen tracks, never a score) ----
        /// <summary>The song shares the record's mood (index = AlbumMood).</summary>
        public static readonly string[][] SuggestMood =
        {
            /* Sad */ new[] { "Just as sad as the record so far.", "Fits the record's sad streak.", "Another sad one." },
            /* Joyful */ new[] { "Just as joyful as the record so far.", "Same bright, happy feel.", "Keeps the joy going." },
            /* Loud */ new[] { "Loud and fast like the record.", "Keeps the energy up.", "Same drive." },
            /* Quiet */ new[] { "Quiet like the record.", "Keeps things hushed.", "Same slow, soft feel." },
            /* Heavy */ new[] { "Just as heavy.", "Same weight to it.", "Heavy like the record so far." },
            /* Angry */ new[] { "Same anger in it.", "Just as furious.", "Keeps the snarl going." },
            /* Intimate */ new[] { "Same close, personal feel.", "Just as intimate.", "Fits the record's honesty." },
            /* Atmospheric */ new[] { "Same washes of sound.", "Just as atmospheric.", "Fits the record's space and texture." },
            /* Playful */ new[] { "Same sense of fun.", "Just as playful.", "Keeps the jokes going." },
            /* Intricate */ new[] { "Just as intricate.", "Same clever, twisting writing.", "Fits the record's ambition." },
            /* Direct */ new[] { "Simple and direct like the record.", "Same no-frills feel.", "Straight to the point, like the record so far." },
            /* Adventurous */ new[] { "Just as adventurous.", "Same curious streak.", "Fits the record's odd edges." },
            /* Raw */ new[] { "Just as raw.", "Same rough edges.", "Fits the record's scrappy sound." },
            /* Hooky */ new[] { "Another one with hooks.", "Just as catchy.", "Same big tunes." },
            /* Danceable */ new[] { "Another one to dance to.", "Same groove.", "Keeps people moving." },
            /* Wordy */ new[] { "Words first, like the record.", "Same lyrical weight.", "Another one to read into." },
            /* Intense */ new[] { "Same big feelings.", "Just as intense.", "Heart on its sleeve like the record." },
            /* Showy */ new[] { "Same serious playing.", "Just as much to show off.", "Fits the record's chops." },
        };

        /// <summary>The song suits one of the scenes the record fits best.</summary>
        public static readonly string[] SuggestScene =
        {
            "Suits the {scene} crowd.",
            "The {scene} lot would like it.",
            "Right up the {scene} crowd's street.",
            "Would suit {scene} fans.",
        };

        /// <summary>For a wide-ranging record: the song widens or matches its range.</summary>
        public static readonly string[] SuggestRange =
        {
            "Fits the record's range.",
            "Another side of the record's wide sound.",
            "Adds to the record's range.",
        };

        public static readonly string[] SuggestSound =
        {
            "Close to the record's sound.",
            "In the same mood.",
            "Sounds like it belongs.",
            "Fits the record's sound.",
        };

        // ---- tracklist messages (one plain line each) ----
        /// <summary>The artist cap, enforced (album.enforceArtistCap).</summary>
        public static readonly string[] ArtistCapRefusal =
        {
            "That would be a {nth} song by {artist} on this {record}. {max} is the most one artist can have.",
        };

        /// <summary>The artist cap, not enforced: the track goes on, and the record just notes it.</summary>
        public static readonly string[] ArtistCapNote =
        {
            "That's a {nth} song by {artist} on this {record}.",
        };

        public static readonly string[] AlreadyOn =
        {
            "{song} is already on this {record}.",
        };

        // ---- review lines (T43): quote-style, one per review, by the publication's style and the verdict band ----
        // Placeholders: {record} (the record's title), {song} (the track its ears like best), {band}. A review can say a
        // record didn't work for it; it never calls a track filler or a record wrong for being sad, quiet, long or short.

        /// <summary>Measured: mainstream magazines, broadsheets, radio. Index = VerdictBand (rave, warm, mixed, cool, pan).</summary>
        public static readonly string[][] ReviewPlain =
        {
            new[]
            {
                "{record} is the best thing {band} have done, and it isn't close.",
                "A complete record. {song} alone would be worth the money.",
                "Confident, generous and full of songs. {record} is one to live with.",
                "Every track earns its place. This is {band} at full strength.",
                "{band} have made a record people will still be playing in years to come.",
                "Start with {song}, then play the whole thing again.",
                "As good a record as you'll hear this year, and {song} is the reason to start.",
            },
            new[]
            {
                "A strong, likeable record with {song} as its high point.",
                "{record} rarely puts a foot wrong. Well worth your time.",
                "Solid songwriting and a clear sense of who {band} are.",
                "Not every track hits, but {record} holds together nicely.",
                "{song} is the one you'll come back to, and the rest is good company.",
                "A record that grows on you. Give it a few plays.",
                "Warm, well made and easy to like.",
            },
            new[]
            {
                "Some fine songs, some that drift. {song} is the pick.",
                "{record} is uneven, but the good parts are very good.",
                "Half a great record. {song} shows what {band} can do.",
                "Pleasant enough, though it rarely surprises.",
                "There's a better record hiding in here somewhere.",
                "{band} play it safe on {record}, and it shows in places.",
            },
            new[]
            {
                "A few good ideas, not enough songs.",
                "{record} never quite comes into focus.",
                "Hard to love, though {song} has something.",
                "It sounds fine and leaves little behind.",
                "{band} seem unsure what this record is for.",
                "Competent and forgettable, sadly.",
            },
            new[]
            {
                "A long way short of what {band} can do.",
                "{record} is a slog, and {song} can't rescue it.",
                "Hard to recommend to anyone but the faithful.",
                "Flat and tired from start to finish.",
                "Nothing here sticks.",
                "We kept waiting for it to start.",
            },
        };

        /// <summary>Casual and excited: zines, blogs, pop sites. Index = VerdictBand.</summary>
        public static readonly string[][] ReviewFan =
        {
            new[]
            {
                "Played {record} five times in a row and we're not stopping.",
                "Honestly? Record of the year. {song} is ridiculous.",
                "{band} have done it. Buy this, then buy it for a friend.",
                "Absolutely loved this. {song} on repeat all week.",
                "This is why we started writing about music.",
                "Turn it up and leave it there. {record} is a beast.",
                "We can't shut up about this one. Go and hear {song} now.",
            },
            new[]
            {
                "Really good stuff. {song} is a proper earworm.",
                "Nice one, {band}. This one's staying on the stereo.",
                "Lots to love here, especially {song}.",
                "Big fan of this. Not perfect, but who cares.",
                "{record} is a grower. Stick with it.",
                "Good fun from start to finish.",
            },
            new[]
            {
                "Some great tracks, some we skipped.",
                "{song} is great. The rest? Depends on your mood.",
                "We wanted to love it more than we did.",
                "Fine on a lazy afternoon, but it didn't grab us.",
                "A few songs stuck. Most didn't.",
                "Not bad, not their best.",
            },
            new[]
            {
                "Didn't do much for us, sorry {band}.",
                "We tried. {song} was alright.",
                "Bit of a let-down, if we're honest.",
                "It's fine. Just fine.",
                "Couldn't get into it.",
                "Not for us, this one.",
            },
            new[]
            {
                "Nope. Not having it.",
                "Skip this one.",
                "Honestly a chore to get through.",
                "We wanted to like it. We really did.",
                "Turned it off halfway.",
                "Not even {song} could save it for us.",
            },
        };

        /// <summary>Considered: indie weeklies, specialist and retrospective titles. Index = VerdictBand.</summary>
        public static readonly string[][] ReviewCritic =
        {
            new[]
            {
                "{record} is a remarkably assured record, and {song} sits at its heart.",
                "Few records this year carry such a clear sense of purpose.",
                "{band} have found their voice, and it's a striking one.",
                "A record that rewards close listening and never demands it.",
                "Bold, coherent and deeply felt. {record} stays with you.",
                "The kind of record that changes how you hear a band.",
            },
            new[]
            {
                "Thoughtful, well made and often lovely. {song} stands out.",
                "{record} takes its time and mostly earns it.",
                "A clear step forward, with {song} pointing the way.",
                "Quietly impressive, if a little cautious in places.",
                "There's real craft here, and real feeling.",
                "Not a perfect record, but a very honest one.",
            },
            new[]
            {
                "Ambitious in parts, ordinary in others.",
                "{record} has ideas to spare but too few of them settle.",
                "Admirable more often than it's enjoyable.",
                "{song} hints at a better record than this one.",
                "Well played and oddly distant.",
                "It never quite decides what kind of record it wants to be.",
            },
            new[]
            {
                "Tasteful to a fault, and rarely more than that.",
                "{record} goes through the motions with some care.",
                "Pleasant surfaces, very little underneath.",
                "A record that seems to be waiting for something to happen.",
                "Hard to say who this is for.",
                "There's little here that {band} seem to believe in.",
            },
            new[]
            {
                "A misjudged record from first track to last.",
                "{record} mistakes effort for ideas.",
                "Little here suggests {band} believed in it either.",
                "Laboured and joyless, despite {song}.",
                "It's hard to find much to say about it, which says enough.",
                "An honest effort, but a dull one.",
            },
        };

        /// <summary>Automatic era names (T45), from the era's defining record. The player can rename any era.</summary>
        public static readonly string[] EraNames =
        {
            "the {record} years",
            "the {record} days",
            "the {record} period",
        };

        /// <summary>The review lines for a publication style: plain, fan or critic.</summary>
        public static string[][] ReviewLines(string style) => style == "fan" ? ReviewFan : style == "critic" ? ReviewCritic : ReviewPlain;
    }
}
