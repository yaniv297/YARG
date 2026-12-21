namespace BandCareer.Sim
{
    /// <summary>
    /// Album news for the inbox and the album story (S3 T47, specs/S3-albums.md "Words and inbox", "The album story and page
    /// data"). Same style rules as WordTemplates: plain spoken English, British spelling, no "landed"/"land", "the room",
    /// "moment", "electric", "testament", "palpable", "unforgettable", no em dashes, no digits (numbers come in through
    /// placeholders). Situations first: each list is one thing that happened to this band's record. Never a ranking.
    /// Placeholders: {record} {kind} ("album", "EP") {song} {single} {nth} ("ninth") {n} {peak} {pub} {scene} {era} {oldera}
    /// {prev} (the record before) {years} ("three"); each list only uses the ones its caller fills.
    /// Tone (Yaniv, 2026-12-16): the band's mate or a cheeky music paper, not a press release. Song-title nods welcome, as
    /// long as the line reads fine without the reference.
    /// </summary>
    public static class AlbumNewsWordTemplates
    {
        // ---- the release-week report ----
        public static readonly string[] ReleasedTitle =
        {
            "{record} is out",
            "{record}: the first week",
            "The first numbers for {record}",
            "{record} is finally out",
            "How {record} started",
            "{record}: early numbers",
            "First week for {record}",
            "The {kind} is out: {record}",
            "{record}: week one",
            "{record} is out in the world",
            "{record}: the first few days",
            "{record}, the new {kind}, one week in",
            "{record} has had its first week",
            "How's {record} doing?",
            "Week one of {record}",
            "{record}, first week report",
            "{record}: here's how it went",
            "{record} gets going",
            "The {kind} is out there now: {record}",
            "{record} has left the building",
            "{record}: the early word",
            "Checking in on {record}",
            "{record}, brand new and out there",
            "So, how's {record} going?",
            "{record}: the story so far",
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
                "{n} people tried {record}, and loads of them stayed for the whole ride.",
                "{n} people put {record} on, and most of them never went near the skip button.",
                "{n} listeners this week, and a lot of them heard it from the first note to the last.",
                "{n} people pressed play on {record}, and a big chunk of them never pressed stop.",
                "Great start: {n} people tried {record}, and lots of them heard every song.",
                "{n} people tried it this week, and plenty played it like a proper record: side one, side two, done.",
                "{n} people took a chance on {record}, and most of them stayed to the end.",
                "{n} people gave the {kind} a spin, and a lot of them went straight through without stopping.",
                "{n} people tried {record}. The ones who started it mostly saw it through. Good sign.",
            },
            new[]
            {
                "{n} people tried {record} this week. Some of them stuck with it to the end.",
                "{n} people gave the {kind} a go, and a fair few listened all the way through.",
                "A decent start: {n} people tried it, some of them right to the last track.",
                "{n} people put {record} on. Some played the lot, others dipped in.",
                "{n} people have tried it so far. A good handful heard every song.",
                "{n} people tried {record}. A fair chunk made it to the end, the rest dipped in and out.",
                "{n} people pressed play on the {kind}. Some went the distance.",
                "{n} people had a listen. Some heard the lot, some picked out a few songs.",
                "{n} people tried {record}, and a decent number of them got to the end.",
                "{n} listeners so far. Some stayed for every song, some cherry-picked.",
                "{n} people tried it. Not bad: a good few played it top to bottom.",
                "{n} people gave {record} a spin. Some stuck around for the last song, others wandered off.",
                "{n} people have had a go. About what you'd hope: some all the way, some just the highlights.",
            },
            new[]
            {
                "{n} people tried {record} this week, but most of them stopped after a few songs.",
                "{n} people gave it a go. Not many made it to the end.",
                "{n} people tried {record}. Most bailed after a song or two.",
                "A mixed start: {n} people tried it, few of them all the way through.",
                "{n} people have tried it, mostly dipping a toe in before moving on.",
                "{n} people pressed play on {record}. Most of them pressed stop pretty quickly.",
                "{n} people tried the {kind}, but few stuck around past the first few songs.",
                "{n} people had a go at {record}. The last few songs are still waiting to be heard.",
                "{n} people tried it. Most wandered off before the halfway mark.",
                "{n} people gave {record} a chance, and most gave up early. Their loss, maybe.",
                "{n} people tried {record}. Short attention spans all round.",
                "{n} listeners, but most of them had a quick taste and left.",
                "{n} people started {record}. Not many finished it.",
            },
            new[]
            {
                "A quiet first week for {record}. Hardly anyone has found it yet.",
                "Not many people have heard {record} so far.",
                "{record} is out, but it hasn't reached many people yet.",
                "A slow start. The {kind} needs people to know it's there.",
                "Very few listeners so far. Early days.",
                "Quiet week. {record} is out, but the world hasn't noticed yet.",
                "Hardly anyone has pressed play on {record} so far.",
                "Is there anybody out there? Not many yet, for {record}.",
                "{record} is out, and it's still waiting for its first proper audience.",
                "Barely a ripple so far. People need to hear about the {kind} first.",
                "{record} has crept out very quietly. Time to tell people.",
                "Early days, and very few ears on {record}.",
            },
        };

        /// <summary>Most samplers got past the opener.</summary>
        public static readonly string[] OpenerStrong =
        {
            "Most people who put it on got past {song} and kept going.",
            "{song} does its job: people who start with it tend to carry on.",
            "Opening with {song} is working. Few people stop there.",
            "{song} pulls people in, and most of them stay for more.",
            "{song} kicks the door in, and people follow it inside.",
            "Starting with {song} was the right call. People are sticking around.",
            "{song} gets people hooked from the off.",
            "People hear {song} first and want to know what comes next.",
            "Good opener. After {song}, most people keep the record playing.",
            "{song} is doing what a first track should: getting people through the door.",
            "Hard to stop after {song}. Most people don't.",
            "{song} sets the hook early, and people stay on the line.",
        };

        /// <summary>Many samplers stopped after the opener.</summary>
        public static readonly string[] OpenerWeak =
        {
            "A lot of people stopped after {song}, the first track.",
            "Plenty of people heard {song} and went no further.",
            "{song} is where a lot of people stopped.",
            "People are trying {song} and leaving it there, more often than not.",
            "{song} is losing people. A lot of them stop right there.",
            "{song} opens the record, and for a lot of people it closes it too.",
            "People are bailing after {song}. Shame, there's more to hear.",
            "First track, last stop: a lot of listeners leave after {song}.",
            "{song} isn't pulling people in. Many don't get past it.",
            "A lot of people pressed stop once {song} finished.",
            "Plenty of listeners got as far as {song} and called it a day.",
            "{song} is the front door, and a lot of people aren't coming in.",
        };

        /// <summary>An advance single had caught on before the record.</summary>
        public static readonly string[] AdvanceHelped =
        {
            "{song} did the groundwork: plenty of people came to the record through it.",
            "People who already knew {song} went looking for the rest.",
            "{song} had people waiting for this one.",
            "The listeners {song} won you showed up for the whole record.",
            "{song} warmed people up. Now they're here for the rest.",
            "{song} did the legwork. Its fans came straight to the record.",
            "Everyone who loved {song} went looking for the record, and plenty found it.",
            "{song} built the queue, and the queue showed up.",
            "Putting {song} out first paid off. People came ready.",
            "{song} got the word out early, and it shows.",
            "The {song} crowd turned up for the record, as hoped.",
            "{song} was the trailer. People wanted the film.",
        };

        /// <summary>The difficult follow-up: after a loved record, fewer people are taking to this one.</summary>
        public static readonly string[] FollowUp =
        {
            "People who loved {prev} aren't sure about this one yet.",
            "Some of the {prev} crowd are holding this one up against it, and it isn't winning them over yet.",
            "{prev} is a hard act to follow, and some fans are saying so.",
            "Some fans wanted {prev} part two. This isn't it.",
            "The people who wore out {prev} are taking their time with this one.",
            "After {prev}, expectations were sky high. {record} is finding that tough.",
            "Following {prev} was never going to be easy, and {record} is feeling it.",
            "Some {prev} fans keep comparing. {record} keeps losing the argument, for now.",
            "{prev} still casts a long shadow over {record}.",
            "A few fans who loved {prev} are going back to it instead.",
            "The difficult follow-up: fans keep holding {record} up against {prev}.",
            "Lots of people are hearing {record} with {prev} still ringing in their ears.",
        };

        public static readonly string[] ReviewsNone =
        {
            "No reviews yet.",
            "Nobody has written about it yet.",
            "No word from the press so far.",
            "The papers and blogs haven't picked it up yet.",
            "Not a peep from the press yet.",
            "The critics haven't got round to it yet.",
            "No reviews so far. The press is busy elsewhere.",
            "Radio silence from the reviewers, for now.",
            "No write-ups yet. Give it time.",
            "Nothing in the magazines yet.",
        };

        public static readonly string[] ReviewsIntroOne =
        {
            "One review so far:",
            "The first review is in:",
            "One write-up already:",
            "Here's the first review:",
            "The press has spoken, once:",
            "Just the one review:",
            "Somebody's written about it:",
            "First word from the press:",
        };

        /// <summary>{n} is a number in words.</summary>
        public static readonly string[] ReviewsIntroMany =
        {
            "{n} reviews already:",
            "The first {n} reviews:",
            "{n} write-ups this week:",
            "{n} reviews came in:",
            "The press has had its say, {n} times over:",
            "{n} reviews, hot off the press:",
            "Here's what {n} critics made of it:",
            "{n} verdicts so far:",
            "{n} opinions from the press:",
            "Reviews are in, {n} of them:",
        };

        /// <summary>After the one or two quoted reviews. {n} is a number in words.</summary>
        public static readonly string[] ReviewsMore =
        {
            "{n} more on the record's page.",
            "And {n} more - they're all on the record's page.",
            "The other {n} are on the record's page.",
            "{n} others had their say too; see the record's page.",
        };

        // ---- later reviews, bundled one message a week per record ----
        public static readonly string[] ReviewsTitleOne =
        {
            "{pub} reviewed {record}",
            "A review of {record}",
            "{pub} on {record}",
            "New review: {record}",
            "{pub} have had their say on {record}",
            "{record}, according to {pub}",
            "{pub} have heard {record}",
            "What {pub} made of {record}",
            "Word from {pub}",
            "{pub} weigh in on {record}",
        };

        /// <summary>{n} is a number in words.</summary>
        public static readonly string[] ReviewsTitleMany =
        {
            "{n} more reviews of {record}",
            "More reviews of {record}",
            "{record}: more reviews",
            "The press on {record}",
            "{record}: the reviews keep coming",
            "More press for {record}",
            "Another batch of {record} reviews",
            "The critics on {record}",
            "{record} in the papers",
            "Fresh reviews of {record}",
        };

        /// <summary>Reviews that came weeks after release, because the record kept growing.</summary>
        public static readonly string[] ReviewsLateIntro =
        {
            "It's still growing, and the press has noticed.",
            "Weeks on, and people are still writing about it.",
            "It's kept going long enough to get noticed.",
            "Late to it, but they got there.",
            "Better late than never: the press has caught up.",
            "Slow burner. The reviewers are only now catching on.",
            "The record kept going, so the reviews kept coming.",
            "It took a while, but the papers have noticed.",
            "A second wave of reviews, all because people kept listening.",
            "Fashionably late, here come the reviews.",
        };

        /// <summary>A publication started championing the band (not the first ever: that's a milestone of its own).</summary>
        public static readonly string[] ChampionLine =
        {
            "{pub} sound like they're turning into fans of yours.",
            "{pub} are clearly on your side now.",
            "Sounds like {pub} have taken a shine to you.",
            "{pub} want everyone to hear this.",
            "{pub} keep banging on about you. In a good way.",
            "{pub} are firmly in your corner now.",
            "{pub} are telling anyone who'll listen about you.",
            "Looks like {pub} have joined the fan club.",
            "{pub} have got your back.",
            "{pub} are well and truly on board.",
        };

        /// <summary>A champion went off the band.</summary>
        public static readonly string[] SouredLine =
        {
            "{pub} have gone off you. Now they tell everyone they preferred the early stuff.",
            "{pub} used to be in your corner. Not so much now.",
            "{pub} have gone cold as ice on you.",
            "{pub} aren't the fans they were.",
            "{pub} have cooled on you. It happens.",
            "{pub} have jumped off the bandwagon.",
            "{pub} have fallen out of love with you.",
            "Looks like {pub} have moved on to someone else.",
            "{pub} have changed their tune about you.",
            "{pub} have stopped singing your praises.",
        };

        // ---- the first publication to champion the band: a milestone ----
        public static readonly string[] ChampionTitle =
        {
            "{pub} are on your side",
            "{pub} love you",
            "Your first real fan in the press",
            "{pub} want people to hear you",
            "Someone in the press gets it",
            "Hallelujah: {pub} get it",
            "A champion in the press",
            "{pub} have your back",
            "Friends in the press: {pub}",
            "{pub} are in your corner",
            "{pub} are fans",
            "The press has a soft spot for you",
        };

        public static readonly string[] ChampionBody =
        {
            "{pub} loved {record}, and they're the first in the press to really get behind you. They'll be keeping an eye on what you do next.",
            "{pub} have fallen for {record}. Nobody else has made a fuss about you yet, but they are.",
            "It's not every day a band gets a champion. {pub} heard {record} and want everyone else to hear it too.",
            "{pub} wrote about {record} like it mattered to them. Expect them to notice whatever comes next.",
            "Out of everyone, {pub} were first to really back you. They loved {record}.",
            "{pub} heard {record} and fell head over heels. They're the first in the press to really back you.",
            "{pub} have gone big on {record}. First in the press to properly get behind you, and they mean it.",
            "Somebody in the press finally gets it: {pub} love {record}, and they'll be watching what you do next.",
            "{pub} called {record} one of the best things they've heard in ages. Your first real champion.",
            "{pub} have taken {record} to heart. Nobody in the press has backed you like this before.",
            "Every band needs someone shouting about them. {pub} heard {record} and started shouting.",
            "{pub} are the first in the press to really fall for you, and {record} is what did it.",
        };

        // ---- a surprise favourite ----
        public static readonly string[] SurpriseTitle =
        {
            "{song} is the one",
            "Everybody's favourite: {song}",
            "{song} has crept up on people",
            "The song people love on {record}",
            "{song}, of all songs",
            "The underdog: {song}",
            "{song} came from nowhere",
            "Nobody saw {song} coming",
            "{song} is everyone's pick",
            "{song}, the dark horse of {record}",
            "Fans have chosen: {song}",
            "{song} steals the show",
        };

        public static readonly string[] SurpriseBody =
        {
            "{song} was never a single. It's the {nth} song on {record}, and now more people love it than {single}.",
            "Nobody pushed {song}, but the people who stuck with {record} found it, and it's overtaken {single}.",
            "The people who play {record} all the way through have picked their favourite, and it's {song}, not {single}.",
            "{single} was meant to be the big one. Turns out the {nth} song, {song}, is the one people keep going back to.",
            "{song} is tucked away as the {nth} song on {record}, and it's now loved by more people than {single}.",
            "You picked {single} as the single. Your fans picked {song}, the {nth} song on {record}. Fans win.",
            "All eyes were on {single}. Meanwhile {song}, the {nth} song on {record}, quietly became the favourite.",
            "{single} got the push, but {song} got the love. People keep coming back to it.",
            "Surprise: the song people can't stop playing isn't {single}. It's {song}, the {nth} track on {record}.",
            "{song} was never meant to be the one. It's overtaken {single} anyway.",
            "Turns out {single} wasn't the big one after all. People have gone for {song} instead.",
            "Nobody wrote {song} off, but nobody pushed it either. Now it's more loved than {single}.",
        };

        // ---- listeners past set points ----
        public static readonly string[] RisingTitle =
        {
            "{record} keeps growing",
            "{record} is still picking up listeners",
            "More and more people are finding {record}",
            "{record} is on the up",
            "{record} is still climbing",
            "{record} is catching on",
            "Word is spreading about {record}",
            "{record} is picking up speed",
            "Up and up for {record}",
            "{record} won't stop growing",
        };

        public static readonly string[] RisingBody =
        {
            "{record} is past {n} listens a week now, and still climbing.",
            "Over {n} listens a week for {record}. Word is getting round.",
            "{record} has gone past {n} listens a week. People are telling their friends.",
            "{n} listens a week and rising. {record} is finding its people.",
            "It took a while, but {record} is now past {n} listens a week.",
            "{record} just passed {n} listens a week. Word of mouth is doing its thing.",
            "Past {n} listens a week now. {record} is snowballing.",
            "{n} listens a week for {record}, and still going up. Somebody's telling their mates.",
            "{record} is on a roll: past {n} listens a week.",
            "{record} has gone past {n} listens a week, and nothing's slowing it down.",
            "Still growing: {record} is over {n} listens a week.",
            "{record} keeps finding new ears. Over {n} listens a week now.",
        };

        public static readonly string[] FallingTitle =
        {
            "{record} has settled down",
            "Things are quieter for {record}",
            "{record} is past its busiest",
            "{record} has calmed down",
            "{record} is winding down",
            "Quieter days for {record}",
            "{record} is easing off",
            "{record} has found its level",
            "Things are settling for {record}",
            "The dust settles on {record}",
        };

        public static readonly string[] FallingBody =
        {
            "{record} is under {n} listens a week now, down from {peak} at its busiest. The people who love it are still there.",
            "The rush is over. {record} is under {n} listens a week, down from {peak}. The diehards are still spinning it.",
            "{record} peaked at {peak} listens a week. It's now under {n}, with its regulars still coming back.",
            "New listeners have slowed to a trickle. {record} is under {n} listens a week, from a peak of {peak}.",
            "{record} has come down from {peak} listens a week to under {n}. The ones who stuck with it really stuck.",
            "From {peak} a week at the top to under {n} now. {record} has settled into a smaller, loyal crowd.",
            "Under {n} listens a week for {record} now, down from a high of {peak}. Every record has its season.",
            "The buzz has faded: {record} peaked at {peak} listens a week and is now below {n}.",
            "{record} was doing {peak} a week at its height. Now it's under {n}, and the faithful are still there.",
            "{peak} a week at its height, under {n} now. {record} belongs to its regulars these days.",
        };

        // ---- an advance single catching on before its record ----
        public static readonly string[] AdvanceTitle =
        {
            "{song} is catching on",
            "People are getting into {song}",
            "{song} is getting around",
            "Good news for {record}",
            "{song} is building the hype",
            "Early buzz for {record}",
            "{song} is doing the rounds",
            "{song} is warming people up for {record}",
            "A taste of {record} is going down well",
            "{song} has people talking",
        };

        public static readonly string[] AdvanceBody =
        {
            "{song} is catching on, and {record} isn't even out yet. There'll be people waiting for it.",
            "People are getting into {song}. When {record} comes out, they'll be looking for it.",
            "{song} is doing the job an advance single should: people know it now, and {record} is still to come.",
            "{song} is getting around. A good sign for the {kind}.",
            "More people are hearing {song} every week. They'll want the rest of {record}.",
            "{song} is out ahead of {record}, and people are already hooked.",
            "The taster is working: {song} has people hungry for the {kind}.",
            "{song} keeps picking up listeners, and they'll all want {record} when it comes.",
            "{song} is building a queue for {record}. Good sign.",
            "People are humming {song} already. Imagine when the rest of {record} comes out.",
            "Nice work, {song}. There'll be a crowd waiting for the {kind}.",
            "{song} is out there doing the warm-up act's job for {record}.",
        };

        // ---- a new era recognised ----
        public static readonly string[] EraTitle =
        {
            "A new chapter",
            "Looking back, things changed",
            "The start of {era}",
            "People are talking about {era}",
            "Ch-ch-changes",
            "A new era: {era}",
            "Welcome to {era}",
            "You've turned a corner",
            "Something's different now",
            "Before and after",
        };

        public static readonly string[] EraBody =
        {
            "Looking back, {record} was where things changed. People now talk about {era} as something different from {oldera}.",
            "It wasn't a one-off. Since {record} you've sounded like a different band from {oldera}, and people have started calling it {era}.",
            "{record} turned out to be the start of something. {oldera} is behind you; this is {era}.",
            "The change stuck. {oldera} has a beginning and an end now, and {era} started with {record}.",
            "Nobody could tell at the time, but {record} opened a new stretch after {oldera}. People call it {era}.",
            "People have stopped lumping you in with {oldera}. Since {record}, it's {era}, and it sounds like it.",
            "{record} drew a line under {oldera}. People are calling what came next {era}.",
            "There's a before and after now. Before was {oldera}. After, starting with {record}, is {era}.",
            "Turns out {record} wasn't a detour. It was the start of {era}, and {oldera} is done.",
            "You've moved on from {oldera}, and people have noticed. They're calling this stretch {era}, and it began with {record}.",
            "Fans now talk about {oldera} and {era} like two different bands. The dividing line is {record}.",
            "{oldera} feels like a while ago now. {era} kicked off with {record}, and the name has stuck.",
        };

        // ---- a retrospective article ----
        public static readonly string[] ArticleTitle =
        {
            "{pub} look back at {record}",
            "{record}, looked at again",
            "{pub} on {record}, years on",
            "A second look at {record}",
            "{pub} revisit {record}",
            "Back to {record}, with {pub}",
            "{record} revisited",
            "{pub} dig out {record}",
            "{pub} give {record} another spin",
            "Remember {record}? {pub} do",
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
                "{pub} dug out {record}, {years} years on, and reckon it was ahead of its time.",
                "Glory days, say {pub}. {years} years on, they reckon {record} was better than anyone noticed.",
                "{years} years on, {pub} are calling {record} a lost gem.",
                "{pub} have given {record} the second chance it deserved, {years} years after it came out.",
                "{pub} went back to {record}, {years} years on, and found a record people walked straight past.",
            },
            new[]
            {
                "{pub} have gone back to {record}, {years} years on, and they don't hear what people heard at the time.",
                "{years} years on, {pub} think {record} hasn't aged well.",
                "{pub} took another listen to {record}, {years} years later. They were kinder to it back then.",
                "The shine has come off {record}, {pub} say, {years} years after it came out.",
                "{pub} looked back at {record} after {years} years and found it lighter than they remembered.",
                "{pub} played {record} again after {years} years. Some of it hasn't kept.",
                "{pub} reckon {record} sounds very much of its time now, {years} years on.",
                "Don't look back in anger, but {pub} did: {years} years on, they're cooler on {record}.",
                "{years} years on, {pub} say the fuss about {record} was overdone.",
                "{pub} gave {record} another go, {years} years later, and it didn't hold up for them.",
            },
            new[]
            {
                "{pub} are calling {record} the record that sums you up, {years} years on.",
                "{years} years after it came out, {pub} say {record} is the one people will remember you for.",
                "When people talk about you now, {pub} say, they mean {record}. That's {years} years after it came out.",
                "{pub} have written about {record}, {years} years on, as the heart of everything you've done.",
                "{pub} reckon that, {years} years on, {record} is still the first thing anyone mentions about you.",
                "{pub} ran a big piece on {record}, {years} years on. Their verdict: it's the one that defines you.",
                "Ask anyone about you, {pub} say, and they'll mention {record}. {years} years on, it's still the one.",
                "{years} years after release, {pub} have crowned {record} your defining record.",
                "{pub} looked back on {record} after {years} years and called it the essential one.",
            },
        };

        // ---- fans drifting over a new sound, and coming back ----
        public static readonly string[] DriftingTitle =
        {
            "Some fans have gone quiet",
            "Not everyone likes the new sound",
            "Some {scene} fans are drifting off",
            "A few fans have moved on",
            "Wish you were here",
            "The {scene} crowd isn't sure",
            "Some {scene} fans have wandered off",
            "Not everyone came along",
            "Losing a few {scene} fans",
            "Some fans miss the old sound",
        };

        public static readonly string[] DriftingBody =
        {
            "Since {record}, some of your {scene} fans have gone quiet, about {n} of them. It isn't what they signed up for.",
            "Not everyone is happy with {record}. Around {n} {scene} fans have drifted away.",
            "{record} lost you some {scene} fans, about {n}. They wanted something more like before.",
            "Some of your {scene} fans didn't take to {record}. Around {n} of them have stopped following you, for now.",
            "About {n} {scene} fans have drifted off since {record}. Go your own way, they said.",
            "{record} wasn't for everyone. About {n} {scene} fans have quietly stepped away.",
            "Around {n} of your {scene} fans have gone off since {record}. They miss the old you.",
            "Some {scene} fans heard {record} and decided it wasn't for them. About {n} have drifted off.",
            "About {n} {scene} fans have stopped coming round since {record}. Wish they were here.",
            "{record} moved on, and about {n} {scene} fans didn't move with it.",
            "Not everyone followed you into {record}. Around {n} {scene} fans stayed behind with the old records.",
            "You've lost about {n} {scene} fans over {record}. Some of them may come back.",
        };

        public static readonly string[] ReturnedTitle =
        {
            "Some old fans are back",
            "Welcome back",
            "{scene} fans coming back",
            "Some familiar faces",
            "Homeward bound",
            "Look who's back",
            "{scene} fans are back",
            "Old friends return",
            "Some {scene} fans have come home",
            "The prodigal fans",
        };

        public static readonly string[] ReturnedBody =
        {
            "{record} has brought some old fans back. About {n} {scene} fans who'd drifted away are listening again.",
            "Around {n} {scene} fans who'd gone quiet are back for {record}.",
            "Some of the people who lost interest are back. {record} won round about {n} {scene} fans.",
            "{record} did it for some of your old {scene} fans: about {n} of them are back.",
            "Look who's back: about {n} {scene} fans who'd wandered off have returned for {record}.",
            "{record} won back about {n} {scene} fans. Nice to see them again.",
            "About {n} {scene} fans who gave up on you are listening again, thanks to {record}.",
            "{record} sounded like home to some old {scene} fans. About {n} have come back.",
            "The door was open, and about {n} {scene} fans walked back in. {record} did that.",
            "Around {n} lapsed {scene} fans are back on board for {record}.",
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
            "Mention your name and people still think of {era}.",
            "You've moved on. Most people still have {era} on the stereo.",
            "Ask around and people still say {era}.",
            "{era} is still what most people picture when they hear your name.",
            "People still want {era} from you. You've changed, and they haven't caught up.",
            "As far as most people are concerned, your glory days are {era}.",
        };

        /// <summary>Known for something else, inside the same era.</summary>
        public static readonly string[] KnownForOther =
        {
            "Most people know you for something quite different from what you're making now.",
            "What you're making now isn't what people know you for yet.",
            "People know you for one thing, and you're making another.",
            "What you're making now and what you're known for haven't met yet.",
            "Your name still brings a different sound to mind.",
            "Most people haven't caught up with where you are now.",
        };

        // ---- the album story: dated events ----
        public static readonly string[] StoryAdvance =
        {
            "{song} came out as a single ahead of the record.", "{song} went out first, as a taster.", "{song} was released ahead of it.",
            "{song} went out early to whet appetites.", "First taste: {song}, as a single.", "{song} led the way as an advance single.",
        };

        public static readonly string[] StoryReleased =
        {
            "{record} came out.", "The {kind} was released.", "Out in the world: {record}.",
            "{record} hit the shops.", "Release day for {record}.", "{record} went out into the world.", "The {kind} came out at last.",
        };

        public static readonly string[] StoryReview =
        {
            "{pub} reviewed it.", "A review from {pub}.", "{pub} wrote about it.",
            "{pub} had their say.", "{pub} gave it a review.", "{pub} weighed in.",
        };

        public static readonly string[] StoryLateReview =
        {
            "{pub} reviewed it weeks later.", "{pub} came to it late.", "A late review from {pub}.",
            "{pub} got round to it eventually.", "Weeks on, {pub} reviewed it.", "{pub} caught up with it late.",
        };

        public static readonly string[] StoryChampion =
        {
            "{pub} got behind the band.", "{pub} became a champion of yours.", "{pub} took you to heart.",
            "{pub} fell for the band.", "{pub} got right behind you.", "{pub} started championing you.",
        };

        public static readonly string[] StorySoured =
        {
            "{pub} went off the band.", "{pub} cooled on you.", "{pub} stopped being in your corner.",
            "{pub} lost interest.", "{pub} fell out of love with you.", "{pub} went cold on you.",
        };

        public static readonly string[] StoryPeak =
        {
            "Its busiest week: {n} listens.", "{n} listens, its busiest week.", "Busiest week, {n} listens.",
            "Peak week: {n} listens.", "{n} listens at its height.", "Its high point: {n} listens in a week.",
        };

        public static readonly string[] StorySurprise =
        {
            "{song} became the song people love most on it.", "{song} overtook the singles.", "People picked {song} as their favourite.",
            "{song} came from behind to be the favourite.", "Fans made {song} the one.", "{song} turned out to be the people's pick.",
        };

        public static readonly string[] StoryLater =
        {
            "{song} came out as a single afterwards.", "{song} went out as a single later.", "A later single: {song}.",
            "{song} got its own single release later.", "Later on, {song} came out as a single.", "{song} was pulled off it as a single.",
        };

        public static readonly string[] StoryRediscovered =
        {
            "People started finding it again.", "A second wave of listeners.", "New listeners found it, long after release.",
            "It found a new audience.", "People came back to it.", "A late revival.", "It got a second life.",
        };

        /// <summary>Index = ReassessmentStory - 1: rose, fell, defining.</summary>
        public static readonly string[][] StoryReassessed =
        {
            new[]
            {
                "{years} years on, {pub} said it was better than people thought.", "{pub} looked back on it fondly, {years} years on.",
                "{pub} gave it a second look, {years} years on, and liked it more.", "{pub} took another look, {years} years on, and warmed to it.",
                "{years} years on, {pub} called it overlooked.", "{pub} said, {years} years later, that people had missed it.",
            },
            new[]
            {
                "{years} years on, {pub} said it hadn't aged well.", "{pub} looked back on it less kindly, {years} years on.",
                "{pub} gave it a second look, {years} years on, and liked it less.", "{years} years on, {pub} were cooler on it.",
                "{pub} said, {years} years later, that it had dated.", "{pub} went back to it after {years} years and weren't impressed.",
            },
            new[]
            {
                "{years} years on, {pub} called it the record that sums you up.", "{pub} named it your defining record, {years} years on.",
                "{years} years on, {pub} said this is the one people will remember.", "{pub} called it the essential one, {years} years on.",
                "{years} years later, {pub} said it defines you.", "{pub} said, {years} years on, that it's the heart of your story.",
            },
        };

        public static readonly string[] StoryEraStart =
        {
            "Looking back, {era} began here.", "The start of {era}.", "{era} started with this record.",
            "{era} kicked off here.", "Where {era} began.", "Day one of {era}.",
        };

        public static readonly string[] StoryEraJoined =
        {
            "It became part of {era}.", "Looking back, it belongs to {era}.", "One of the records of {era}.",
            "Another record from {era}.", "Part of the run that made {era}.", "It sits in {era}.",
        };
    }
}
