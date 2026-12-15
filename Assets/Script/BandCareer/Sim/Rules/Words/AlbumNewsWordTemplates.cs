namespace BandCareer.Sim
{
    /// <summary>
    /// Album news for the inbox and the album story (S3 T47, specs/S3-albums.md "Words and inbox", "The album story and page
    /// data"). Same style rules as WordTemplates: plain spoken English, British spelling, no "landed"/"land", "the room",
    /// "moment", "vibe", "electric", "testament", "palpable", "unforgettable", no em dashes, no digits (numbers come in through
    /// placeholders). Situations first: each list is one thing that happened to this band's record. Never a ranking.
    /// Placeholders: {record} {kind} ("album", "EP") {song} {single} {nth} ("ninth") {n} {peak} {pub} {scene} {era} {oldera}
    /// {prev} (the record before) {years} ("three"); each list only uses the ones its caller fills.
    /// </summary>
    public static class AlbumNewsWordTemplates
    {
        // ---- the release-week report ----
        public static readonly string[] ReleasedTitle =
        {
            "{record} is out",
            "{record}: the first week",
            "A week of {record}",
            "{record} has been out a week",
            "How {record} started",
            "{record}, seven days in",
            "First week for the new {kind}",
            "The {kind} is out: {record}",
            "{record}: week one",
            "{record} is out in the world",
        };

        /// <summary>Index: 0 lots of them played it right through, 1 some, 2 most stopped early, 3 hardly anyone has heard it.</summary>
        public static readonly string[][] ReleasedTried =
        {
            new[]
            {
                "{n} people tried {record} this week, and a lot of them played it right through.",
                "{n} people have had a go at {record}, and plenty of them listened to the whole thing.",
                "{n} people put {record} on this week. Most of the ones who started it finished it.",
                "A good start: {n} people tried the {kind}, and lots of them went start to finish.",
                "{n} people have heard {record} so far, and a good share are playing it top to bottom.",
                "{n} people tried it, and a lot of them are treating it as a whole record, not a playlist.",
            },
            new[]
            {
                "{n} people tried {record} this week. Some of them stuck with it to the end.",
                "{n} people gave the {kind} a go, and a fair few listened all the way through.",
                "A decent start: {n} people tried it, some of them right to the last track.",
                "{n} people put {record} on. Some played the lot, others dipped in.",
                "{n} people have tried it so far. A good handful heard every song.",
            },
            new[]
            {
                "{n} people tried {record} this week, but most of them stopped after a few songs.",
                "{n} people gave it a go. Not many made it to the end.",
                "{n} people put the {kind} on, and most drifted off early.",
                "A mixed start: {n} people tried it, few of them all the way through.",
                "{n} people have tried it, mostly a song or two before moving on.",
            },
            new[]
            {
                "A quiet first week for {record}. Hardly anyone has found it yet.",
                "Not many people have heard {record} so far.",
                "{record} is out, but it hasn't reached many people yet.",
                "A slow start. The {kind} needs people to know it's there.",
                "Very few listeners so far. Early days.",
            },
        };

        /// <summary>Most samplers got past the opener.</summary>
        public static readonly string[] OpenerStrong =
        {
            "Most people who put it on got past {song} and kept going.",
            "{song} does its job: people who start with it tend to carry on.",
            "Opening with {song} is working. Few people stop there.",
            "{song} pulls people in, and most of them stay for more.",
        };

        /// <summary>Many samplers stopped after the opener.</summary>
        public static readonly string[] OpenerWeak =
        {
            "A lot of people stopped after {song}, the first track.",
            "Plenty of people heard {song} and went no further.",
            "{song} is where a lot of people stopped.",
            "People are trying {song} and leaving it there, more often than not.",
        };

        /// <summary>An advance single had caught on before the record.</summary>
        public static readonly string[] AdvanceHelped =
        {
            "{song} did the groundwork: plenty of people came to the record through it.",
            "People who already knew {song} went looking for the rest.",
            "{song} had people waiting for this one.",
            "The listeners {song} won you showed up for the whole record.",
        };

        /// <summary>The difficult follow-up: after a loved record, fewer people are taking to this one.</summary>
        public static readonly string[] FollowUp =
        {
            "People who loved {prev} aren't sure about this one yet.",
            "Some of the {prev} crowd are holding this one up against it, and it isn't winning them over yet.",
            "{prev} is a hard act to follow, and some fans are saying so.",
            "A few fans of {prev} wanted more of the same.",
            "The people who wore out {prev} are taking their time with this one.",
        };

        public static readonly string[] ReviewsNone =
        {
            "No reviews yet.",
            "Nobody has written about it yet.",
            "No word from the press so far.",
            "The papers and blogs haven't picked it up yet.",
        };

        public static readonly string[] ReviewsIntroOne =
        {
            "One review so far:",
            "The first review is in:",
            "One write-up already:",
        };

        /// <summary>{n} is a number in words.</summary>
        public static readonly string[] ReviewsIntroMany =
        {
            "{n} reviews already:",
            "The first {n} reviews:",
            "{n} write-ups this week:",
            "{n} reviews came in:",
        };

        // ---- later reviews, bundled one message a week per record ----
        public static readonly string[] ReviewsTitleOne =
        {
            "{pub} reviewed {record}",
            "A review of {record}",
            "{pub} on {record}",
            "New review: {record}",
        };

        /// <summary>{n} is a number in words.</summary>
        public static readonly string[] ReviewsTitleMany =
        {
            "{n} more reviews of {record}",
            "More reviews of {record}",
            "{record}: more reviews",
            "The press on {record}",
        };

        /// <summary>Reviews that came weeks after release, because the record kept growing.</summary>
        public static readonly string[] ReviewsLateIntro =
        {
            "It's still growing, and the press has noticed.",
            "Weeks on, and people are still writing about it.",
            "It's kept going long enough to get noticed.",
            "Late to it, but they got there.",
        };

        /// <summary>A publication started championing the band (not the first ever: that's a milestone of its own).</summary>
        public static readonly string[] ChampionLine =
        {
            "{pub} sound like they're turning into fans of yours.",
            "{pub} are clearly on your side now.",
            "Sounds like {pub} have taken a shine to you.",
            "{pub} want everyone to hear this.",
        };

        /// <summary>A champion went off the band.</summary>
        public static readonly string[] SouredLine =
        {
            "{pub} have gone off you a bit.",
            "{pub} used to be in your corner. Not so much now.",
            "{pub} don't like where you're heading.",
            "{pub} preferred the old stuff.",
        };

        // ---- the first publication to champion the band: a milestone ----
        public static readonly string[] ChampionTitle =
        {
            "{pub} are on your side",
            "{pub} love you",
            "Your first real fan in the press",
            "{pub} want people to hear you",
            "Someone in the press gets it",
        };

        public static readonly string[] ChampionBody =
        {
            "{pub} loved {record}, and they're the first in the press to really get behind you. They'll be keeping an eye on what you do next.",
            "{pub} have fallen for {record}. Nobody else has made a fuss about you yet, but they are.",
            "It's not every day a band gets a champion. {pub} heard {record} and want everyone else to hear it too.",
            "{pub} wrote about {record} like it mattered to them. Expect them to notice whatever comes next.",
            "Out of everyone, {pub} were first to really back you. They loved {record}.",
        };

        // ---- a surprise favourite ----
        public static readonly string[] SurpriseTitle =
        {
            "{song} is the one",
            "Everybody's favourite: {song}",
            "{song} has crept up on people",
            "The song people love on {record}",
            "{song}, of all songs",
        };

        public static readonly string[] SurpriseBody =
        {
            "{song} was never a single. It's the {nth} song on {record}, and now more people love it than {single}.",
            "Nobody pushed {song}, but the people who stuck with {record} found it, and it's overtaken {single}.",
            "The people who play {record} all the way through have picked their favourite, and it's {song}, not {single}.",
            "{single} was meant to be the big one. Turns out the {nth} song, {song}, is the one people keep going back to.",
            "{song} is tucked away as the {nth} song on {record}, and it's now loved by more people than {single}.",
        };

        // ---- listeners past set points ----
        public static readonly string[] RisingTitle =
        {
            "{record} keeps growing",
            "{record} is still picking up listeners",
            "More and more people are finding {record}",
            "{record} is on the up",
        };

        public static readonly string[] RisingBody =
        {
            "{record} is past {n} listens a week now, and still climbing.",
            "Over {n} listens a week for {record}. Word is getting round.",
            "{record} has gone past {n} listens a week. People are telling their friends.",
            "{n} listens a week and rising. {record} is finding its people.",
            "It took a while, but {record} is now past {n} listens a week.",
        };

        public static readonly string[] FallingTitle =
        {
            "{record} has settled down",
            "Things are quieter for {record}",
            "{record} is past its busiest",
            "{record} has calmed down",
        };

        public static readonly string[] FallingBody =
        {
            "{record} is under {n} listens a week now, down from {peak} at its busiest. The people who love it are still there.",
            "The rush is over: {record} has dropped below {n} listens a week, after peaking at {peak}.",
            "{record} peaked at {peak} listens a week. It's now under {n}, with its regulars still coming back.",
            "Fewer new people are finding {record} now. Under {n} listens a week, from a peak of {peak}.",
        };

        // ---- an advance single catching on before its record ----
        public static readonly string[] AdvanceTitle =
        {
            "{song} is catching on",
            "People are getting into {song}",
            "{song} is getting around",
            "Good news for {record}",
        };

        public static readonly string[] AdvanceBody =
        {
            "{song} is catching on, and {record} isn't even out yet. There'll be people waiting for it.",
            "People are getting into {song}. When {record} comes out, they'll be looking for it.",
            "{song} is doing the job an advance single should: people know it now, and {record} is still to come.",
            "{song} is getting around. A good sign for the {kind}.",
            "More people are hearing {song} every week. They'll want the rest of {record}.",
        };

        // ---- a new era recognised ----
        public static readonly string[] EraTitle =
        {
            "A new chapter",
            "Looking back, things changed",
            "The start of {era}",
            "People are talking about {era}",
        };

        public static readonly string[] EraBody =
        {
            "Looking back, {record} was where things changed. People now talk about {era} as something different from {oldera}.",
            "It wasn't a one-off. Since {record} you've sounded like a different band from {oldera}, and people have started calling it {era}.",
            "{record} turned out to be the start of something. {oldera} is behind you; this is {era}.",
            "The change stuck. {oldera} has a beginning and an end now, and {era} started with {record}.",
            "Nobody could tell at the time, but {record} opened a new stretch after {oldera}. People call it {era}.",
        };

        // ---- a retrospective article ----
        public static readonly string[] ArticleTitle =
        {
            "{pub} look back at {record}",
            "{record}, looked at again",
            "{pub} on {record}, years on",
            "A second look at {record}",
        };

        /// <summary>Index = ReassessmentStory - 1: rose, fell, defining.</summary>
        public static readonly string[][] ArticleBody =
        {
            new[]
            {
                "{pub} have gone back to {record}, {years} years on, and they think people missed it the first time.",
                "{years} years after it came out, {pub} say {record} is better than anyone gave it credit for.",
                "{pub} ran a piece on {record}. {years} years on, it's being talked about as one that got away.",
                "People kept finding {record}, and now {pub} have written it up properly, {years} years late.",
                "{pub} reckon {record} has aged well, {years} years on. Better than it was given credit for at the time.",
            },
            new[]
            {
                "{pub} have gone back to {record}, {years} years on, and they don't hear what people heard at the time.",
                "{years} years on, {pub} think {record} hasn't aged well.",
                "{pub} took another listen to {record}, {years} years later. They were kinder to it back then.",
                "The shine has come off {record}, {pub} say, {years} years after it came out.",
                "{pub} looked back at {record} after {years} years and found it lighter than they remembered.",
            },
            new[]
            {
                "{pub} are calling {record} the record that sums you up, {years} years on.",
                "{years} years after it came out, {pub} say {record} is the one people will remember you for.",
                "When people talk about you now, {pub} say, they mean {record}. That's {years} years after it came out.",
                "{pub} have written about {record}, {years} years on, as the heart of everything you've done.",
            },
        };

        // ---- fans drifting over a new sound, and coming back ----
        public static readonly string[] DriftingTitle =
        {
            "Some fans have gone quiet",
            "Not everyone likes the new sound",
            "Some {scene} fans are drifting off",
            "A few fans have moved on",
        };

        public static readonly string[] DriftingBody =
        {
            "Since {record}, some of your {scene} fans have gone quiet, about {n} of them. It isn't what they signed up for.",
            "Not everyone is happy with {record}. Around {n} {scene} fans have drifted away.",
            "{record} lost you some {scene} fans, about {n}. They wanted something more like before.",
            "Some of your {scene} fans didn't take to {record}. Around {n} of them have stopped following you, for now.",
            "About {n} {scene} fans have drifted off since {record}. People who liked the old sound.",
        };

        public static readonly string[] ReturnedTitle =
        {
            "Some old fans are back",
            "Welcome back",
            "{scene} fans coming back",
            "Some familiar faces",
        };

        public static readonly string[] ReturnedBody =
        {
            "{record} has brought some old fans back. About {n} {scene} fans who'd drifted away are listening again.",
            "Around {n} {scene} fans who'd gone quiet are back for {record}.",
            "Some of the people who lost interest are back. {record} won round about {n} {scene} fans.",
            "{record} did it for some of your old {scene} fans: about {n} of them are back.",
        };

        // ---- the album story: page words ----
        /// <summary>Index: EP, album, double album (over the album format's minutes).</summary>
        public static readonly string[] FormatWords = { "an EP", "an album", "a double album" };

        /// <summary>Critical attention. Index: none, one review, a few, widely, almost everywhere.</summary>
        public static readonly string[] AttentionWords =
        {
            "Nobody reviewed it.",
            "One review.",
            "A few reviews.",
            "Reviewed widely.",
            "Reviewed almost everywhere.",
        };

        /// <summary>Acclaim. Index = VerdictBand (rave, warm, mixed, cool, pan); then the critics not agreeing.</summary>
        public static readonly string[] AcclaimWords =
        {
            "The critics loved it.",
            "The critics liked it.",
            "Mixed reviews.",
            "The critics were cool on it.",
            "The critics didn't like it.",
        };

        public static readonly string[] AcclaimSplit = { "The critics couldn't agree on it." };

        /// <summary>How it's seen now. Index: too soon, thought of more highly, less highly, much the same, the record that sums the band up.</summary>
        public static readonly string[] SeenNow =
        {
            "Too soon to say how it will be remembered.",
            "Thought of more highly now than when it came out.",
            "Not as well thought of as it was.",
            "Seen much as it was when it came out.",
            "Now seen as the record that sums you up.",
        };

        /// <summary>Where it sits in the band's history.</summary>
        public static readonly string[] EraPart = { "Part of {era}." };
        public static readonly string[] EraDeparture = { "A one-off during {era}." };

        /// <summary>Artistic reputation. Index: not noticed, a name among one scene's writers, respected, widely respected.</summary>
        public static readonly string[] ReputationWords =
        {
            "Not on the critics' radar yet.",
            "A cult name among {scene} writers.",
            "Respected by the critics.",
            "Widely respected.",
        };

        /// <summary>Known for old material: people still think of an earlier era.</summary>
        public static readonly string[] KnownForOld =
        {
            "People still know you for {era}, though you've moved on since.",
            "To most people you're still the band from {era}.",
            "What you make now and what people know you for are a long way apart: they still think of {era}.",
        };

        /// <summary>Known for something else, inside the same era.</summary>
        public static readonly string[] KnownForOther =
        {
            "Most people know you for something quite different from what you're making now.",
            "What you're making now isn't what people know you for yet.",
        };

        // ---- the album story: dated events ----
        public static readonly string[] StoryAdvance = { "{song} came out as a single ahead of the record.", "{song} went out first, as a taster.", "{song} was released ahead of it." };
        public static readonly string[] StoryReleased = { "{record} came out.", "The {kind} was released.", "Out in the world: {record}." };
        public static readonly string[] StoryReview = { "{pub} reviewed it.", "A review from {pub}.", "{pub} wrote about it." };
        public static readonly string[] StoryLateReview = { "{pub} reviewed it weeks later.", "{pub} came to it late.", "A late review from {pub}." };
        public static readonly string[] StoryChampion = { "{pub} got behind the band.", "{pub} became a champion of yours.", "{pub} took you to heart." };
        public static readonly string[] StorySoured = { "{pub} went off the band.", "{pub} cooled on you.", "{pub} stopped being in your corner." };
        public static readonly string[] StoryPeak = { "Its busiest week: {n} listens.", "{n} listens, its busiest week.", "Busiest week, {n} listens." };
        public static readonly string[] StorySurprise = { "{song} became the song people love most on it.", "{song} overtook the singles.", "People picked {song} as their favourite." };
        public static readonly string[] StoryLater = { "{song} came out as a single afterwards.", "{song} went out as a single later.", "A later single: {song}." };
        public static readonly string[] StoryRediscovered = { "People started finding it again.", "A second wave of listeners.", "New listeners found it, long after release." };

        /// <summary>Index = ReassessmentStory - 1: rose, fell, defining.</summary>
        public static readonly string[][] StoryReassessed =
        {
            new[] { "{years} years on, {pub} said it was better than people thought.", "{pub} looked back on it fondly, {years} years on.", "{pub} gave it a second look, {years} years on, and liked it more." },
            new[] { "{years} years on, {pub} said it hadn't aged well.", "{pub} looked back on it less kindly, {years} years on.", "{pub} gave it a second look, {years} years on, and liked it less." },
            new[] { "{years} years on, {pub} called it the record that sums you up.", "{pub} named it your defining record, {years} years on.", "{years} years on, {pub} said this is the one people will remember." },
        };

        public static readonly string[] StoryEraStart = { "Looking back, {era} began here.", "The start of {era}.", "{era} started with this record." };
        public static readonly string[] StoryEraJoined = { "It became part of {era}.", "Looking back, it belongs to {era}.", "One of the records of {era}." };
    }
}
