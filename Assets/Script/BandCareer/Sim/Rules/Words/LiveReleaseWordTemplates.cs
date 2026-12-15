namespace BandCareer.Sim
{
    /// <summary>
    /// Gig lines and the inbox milestone for released songs played live (S2, T31). Same style rules as WordTemplates:
    /// plain spoken English, no "landed"/"land", no "the room", no polished AI phrasing, never lyrics, no digits.
    /// Placeholders: {song} {venue}. Lines start with a capital or a placeholder (the filled text is capitalised).
    /// Tone (Yaniv, 2026-12-16): the band's mate or a cheeky music paper; song-title nods welcome if the line reads fine without them.
    /// </summary>
    public static class LiveReleaseWordTemplates
    {
        // ---- the first sung-back gig: an inbox milestone (titles carry no placeholders) ----
        // A plain milestone, common on purpose: none of these lines frames it as the crowd changing its mind. A redemption
        // line ("they doubted it, now they sing it back") would need an actively bad live debut for that song: a reaction
        // below words.reactionFlat (the "Poor" words or worse), never a quiet first hearing of an unfamiliar song.
        public static readonly string[] SungBackTitle =
        {
            "They sang it back",
            "The whole crowd knew the words",
            "A singalong",
            "Everyone joined in",
            "They knew the words",
            "Singalong!",
            "The crowd sang along",
            "They knew it",
            "Sung back at you",
            "Louder than the band",
            "Sing it back",
            "All together now",
            "The crowd took the vocals",
            "Your first singalong",
            "Everybody sing",
            "Word for word",
            "The crowd joined the band",
            "You've got a choir",
            "Sing, sing, sing",
            "The whole place sang",
            "They know your song",
            "Somebody's been listening",
            "Mic to the crowd",
            "Your song, their voices",
            "Every word",
            "The crowd sang lead",
            "A proper singalong",
            "Who needs a singer?",
            "Sing it loud",
            "The record got out there",
        };

        public static readonly string[] SungBackBody =
        {
            "When you played {song} at {venue}, half the crowd sang along. People know your record now.",
            "{song} at {venue}: you could hear the crowd over the band. That's what a release does.",
            "The crowd at {venue} knew {song} before you started it, and they sang every chorus.",
            "At {venue} people sang {song} back to you. Not just your regulars, either.",
            "{song} got the biggest singalong of the night at {venue}. They've been listening to it at home.",
            "{song} at {venue}, and the crowd sang the lot. People have been playing your record.",
            "At {venue} the crowd knew {song} word for word. First time that's happened.",
            "You started {song} at {venue} and the crowd took over.",
            "People at {venue} sang {song} back to you. The record's doing its job.",
            "{song} at {venue}: you could have stopped singing and nobody would have noticed.",
            "The crowd at {venue} sang {song} louder than you did.",
            "First proper singalong: {song} at {venue}. People know the record.",
            "You played {song} at {venue} and the crowd sang it back, word for word. The record's out there now.",
            "{venue} sang {song} back at you. Not just the front row, the whole lot.",
            "Halfway through {song} at {venue} you could have gone to the bar. The crowd had the vocals covered.",
            "{song} at {venue}: you stepped back from the mic and the crowd carried it.",
            "The crowd at {venue} sang {song} like they'd written it.",
            "At {venue} people knew every word of {song}. That's what putting a record out does.",
            "{song} at {venue} turned into a big, messy, happy singalong. People have clearly had it on at home.",
            "All together now: {venue} sang {song} with you, start to finish.",
            "{venue} gave {song} the full choir treatment. People know your record.",
            "You got two lines into {song} at {venue} before the crowd drowned you out.",
            "{song} at {venue}, and for once you were the backing singer.",
            "At {venue}, {song} came back at you from the crowd, louder than the PA.",
            "{song} at {venue}: people sang along like it was an old favourite. It's not old. It's yours.",
            "People at {venue} sang {song} back to you, and plenty of them were strangers. The record's travelling.",
            "The crowd at {venue} sang every word of {song}. Not a lyric sheet in sight.",
            "{song} at {venue} belonged to the crowd. They sang the lot.",
            "{venue} knew {song} better than your drummer does.",
            "You played {song} at {venue} and heard it come straight back at you. People have been playing the record.",
            "At {venue}, {song} was a proper singalong. Arms round shoulders, the works.",
            "{song} at {venue}: the crowd knew the words and weren't shy about it.",
            "The record's done its job. At {venue}, people sang {song} right back at you.",
            "{venue} turned {song} into a terrace chant. Your first singalong.",
            "{song} at {venue} got a singalong. People don't learn the words by accident.",
            "Somebody at {venue} sang {song} louder than you, and so did everyone else.",
        };

        /// <summary>The same night, as a line in the gig report.</summary>
        public static readonly string[] SungBackLine =
        {
            "People sang {song} back to you.",
            "Half the crowd knew {song} and sang along.",
            "{song} turned into a singalong.",
            "You could hear the crowd singing {song} over the band.",
            "The crowd sang {song} with you.",
            "{song} got sung back at you.",
            "Everyone knew {song}.",
            "People knew every word of {song}.",
            "{song} was a singalong.",
            "The crowd took over on {song}.",
            "{song} was a singalong from the first chorus.",
            "The crowd sang {song} louder than the band.",
            "{song} came straight back at you from the crowd.",
            "You could have put the mic down for {song}.",
            "Everybody knew the words to {song}.",
            "{song} got the full choir treatment.",
            "People sang {song} like it was an old favourite.",
            "{song}: arms in the air, every word.",
            "The crowd took the vocals on {song}.",
            "{song} had the whole place singing.",
            "Nobody needed a lyric sheet for {song}.",
            "{song} turned into a big, happy singalong.",
            "Half the bar sang {song} with you.",
            "On {song}, the singer was mostly a passenger.",
            "All together now on {song}.",
            "{song} had people singing at the bar, in the queue for the loos, everywhere.",
            "The crowd knew {song} by heart.",
            "{song} got sung, loudly, by people who'd clearly been playing the record.",
            "Sing it back? The crowd did, all through {song}.",
            "{song} was the crowd's song tonight.",
        };

        // ---- a released song that caught on, played live for the first time ----
        public static readonly string[] FirstPlayCaughtOnLine =
        {
            "First time playing {song} live, and plenty of people already knew it from the record.",
            "{song} got its first live outing, and people cheered from the opening bars.",
            "You finally played {song} live. People had been waiting for it.",
            "The first live {song}. Some people had clearly come for that one.",
            "{song} live for the first time, and people already knew it.",
            "First outing for {song}, and the crowd knew it from the record.",
            "You played {song} live at last. A lot of people had been waiting.",
            "{song} got played live for the first time, and people cheered as soon as they heard it.",
            "Some people came just for {song}. You played it live for the first time.",
            "First live {song}. The record's done its job: people knew it.",
            "People knew {song} before you'd ever played it live.",
            "The live debut of {song} got a big cheer from the off.",
            "{song} live for the first time, and the cheer started on the first note.",
            "First ever live {song}, and people sang along like they'd been rehearsing at home.",
            "You'd never played {song} live before. The crowd knew it anyway.",
            "{song} finally got its live debut. Plenty of people had come for it.",
            "The first live {song}, and a big roar when people clocked what it was.",
            "{song} had never been played live until tonight. You'd never have guessed it from the crowd.",
            "People had been shouting for {song} before you'd ever played it live. Tonight you did.",
            "First outing on stage for {song}, and people knew every turn of it.",
            "{song} live at last. Some of the crowd had been waiting since the record came out.",
            "You played {song} live for the first time and the crowd beat you to the chorus.",
            "{song} got its first live go. Judging by the cheer, people already had it on repeat.",
            "First live {song}. The crowd treated it like an old favourite.",
            "{song}, live for the very first time. People knew it from the off.",
            "Finally, {song} live. The crowd had done their homework.",
            "{song} hadn't been played live before tonight, but people had been playing the record plenty.",
            "The record got there first: {song} was new on stage, but not to the crowd.",
            "First time {song} has been out of the studio, and people greeted it like a friend.",
            "You tried {song} live for the first time, and people already knew it inside out.",
            "{song} live? Yes, finally. The cheer said people had been waiting.",
            "{song} made its live debut to a crowd that already knew the words.",
            "Live debut for {song}, and the opening bars got a roar.",
            "First time playing {song} on stage. People knew it better than you'd rehearsed it.",
            "{song} had its first live outing. The crowd had clearly heard it before tonight.",
            "New to the stage, not to the crowd: {song} got a hero's welcome on its first live outing.",
        };

        // ---- rare sing-along stories (inbox): a song first sung back long after release, or an overlooked track ----
        // Ordinary sing-alongs after the career's first are only logged on the song. These are about time and surprise,
        // never about the crowd changing its mind. Titles carry no placeholders.
        public static readonly string[] SungBackLateTitle =
        {
            "An old one, sung back",
            "They still know it",
            "Years on, a singalong",
            "Not forgotten",
            "Still singing it",
            "It took its time",
            "Better late than never",
            "Took its time, got there",
            "A slow burner, sung back",
            "Old song, new choir",
            "Still got it",
            "Glory days",
            "Yesterday's song, today's singalong",
            "Back from the vaults",
            "The long way round",
            "Time was on its side",
            "An old one comes good",
            "Worth the wait",
        };

        public static readonly string[] SungBackLateBody =
        {
            "{song} has been out for years, and at {venue} the crowd sang it back for the first time.",
            "At {venue} people sang {song} back to you. It's been out a long while, but it's found its people.",
            "Nobody sang {song} back when it was new. At {venue}, years later, the whole crowd did.",
            "{song} at {venue}: an old record, and the first time anyone has sung it back to you.",
            "It took a few years, but {song} got its singalong. The crowd at {venue} knew every word.",
            "The crowd at {venue} sang {song}, a song you put out years ago. It's still finding people.",
            "Better late than never. {song} has been out for ages, and at {venue} the crowd finally sang it back.",
            "{song} is an old one, but at {venue} the crowd sang it back to you for the first time. Time was on its side.",
            "Years after it came out, {song} got its first singalong at {venue}. Some songs take the long way round.",
            "Nobody sang along to {song} back in the day. At {venue}, the whole crowd did.",
            "{song} sat on the record for years, minding its own business. At {venue} the crowd knew every word.",
            "Old song, new choir: the crowd at {venue} sang {song} back to you, years after it came out.",
            "At {venue} people sang {song}, a song plenty of bands would have given up on. Good thing you didn't.",
            "{song} is older than some of the people who sang it at {venue}.",
            "It took its sweet time, but {song} finally got sung back at {venue}.",
            "The crowd at {venue} sang {song} back to you. It's been out for years. Somebody's been digging.",
            "At {venue}, an old one came good: {song} got its first ever singalong.",
            "{song} has been knocking about for years. At {venue} it finally found its voice, and it was the crowd's.",
        };

        public static readonly string[] SungBackOverlookedTitle =
        {
            "They know the deep cut",
            "Not just the singles",
            "The one nobody pushed",
            "A singalong out of nowhere",
            "Somebody's been listening closely",
            "They found that one",
            "Deep cut, big singalong",
            "Album track, big voices",
            "The quiet one speaks up",
            "Fans know the album tracks",
            "Hidden gem, found",
            "Not a single, still sung",
            "Who knew they knew that?",
            "The one you forgot about",
            "Off the beaten track",
            "Dug out by the fans",
            "Straight from the back of the record",
            "The sleeper wakes up",
        };

        public static readonly string[] SungBackOverlookedBody =
        {
            "{song} was never a single, but the crowd at {venue} sang it back to you.",
            "At {venue} people sang {song}. You never pushed it, and they found it anyway.",
            "Nobody expected {song} to be the one, but the crowd at {venue} knew every word.",
            "{song} at {venue}: a song hardly anyone talked about, and the crowd sang the lot.",
            "People at {venue} sang {song} back to you. Your fans have been digging through the records.",
            "{song} has never had much attention, but at {venue} it turned into a singalong.",
            "{song} is no single, but you'd never know it at {venue}. The crowd sang every word.",
            "Nobody pushed {song}, nobody reviewed it, and the crowd at {venue} sang it anyway.",
            "{song} is the one tucked away on the record. At {venue}, people knew it inside out.",
            "At {venue} the crowd sang {song}, a song you'd half forgotten was out there.",
            "Your fans have been playing the whole record, not just the singles. {song} at {venue} proved it.",
            "{song} never had its day in the sun, but at {venue} it got a full-blown singalong.",
            "A deep cut, sung back: {song} at {venue}. Your fans go further than the singles.",
            "{song} at {venue}: an album track nobody talked about, and the crowd knew every line.",
            "Hidden gem? Not to the crowd at {venue}. They sang {song} start to finish.",
            "Funny how it goes. {song} never got a push, and at {venue} it got a proper singalong.",
            "People at {venue} sang {song} back to you. Somebody's been listening to the whole record, properly.",
            "{song} was never anyone's pick, until the crowd at {venue} sang the lot.",
        };
    }
}
