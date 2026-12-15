namespace BandCareer.Sim
{
    /// <summary>
    /// Every sentence the Words module can say, in one place. Each entry is a list of variants; the seed picks one, steering
    /// away from wording the band read in its last few messages (<see cref="WordVariety"/>).
    /// Placeholders: {venue} {song} {scene} {n} {date} {fee} {costs} {net} {cost}; each list only uses the ones its caller
    /// fills (WordsTests.EveryPlaceholderIsOneItsCallerFills).
    /// Style: plain spoken English, like a mate telling you how the gig went. British spelling. Never "landed"/"land",
    /// "the room" or "room", "moment", "electric", "testament", "palpable", "unforgettable", no em dashes, no
    /// polished AI-ish phrasing, never quote lyrics, no digits (numbers only come in through placeholders).
    /// Variety is the point: mix long and short lines, statements and fragments.
    /// Tone (Yaniv, 2026-12-16): never too formal. Lighthearted, a bit amusing, rock and roll: the band's mate or a
    /// cheeky music paper, not a press release. Not every line is a joke; bad nights can be funny, good nights can swagger.
    /// Famous song titles make good names and nods (events, achievements, headlines); lyrics only as a wink of a few
    /// words, never a quoted passage. Use them a lot, anywhere, as long as the line still reads fine without the reference.
    /// </summary>
    public static class WordTemplates
    {
        // ---- gig: headline by how the night went (index = ReactionBand) ----
        public static readonly string[][] Headline =
        {
            /* Storm */ new[]
            {
                "{venue} went mental",
                "Huge night at {venue}",
                "{venue} loved you",
                "What a gig at {venue}",
                "A blinder at {venue}",
                "{venue} didn't want you to stop",
                "You owned {venue} tonight",
                "Proper night at {venue}",
                "{venue} lost it",
                "Best gig in ages at {venue}",
                "{venue} was shouting for more",
                "Big, big night at {venue}",
            },
            /* Warm */ new[]
            {
                "Good night at {venue}",
                "{venue} liked you",
                "A good one at {venue}",
                "Solid gig at {venue}",
                "{venue} warmed to you",
                "Nice one at {venue}",
                "Happy crowd at {venue}",
                "{venue} was on your side",
                "Good stuff at {venue}",
                "{venue} came round to you",
                "{venue} went well",
                "A gig to be pleased with at {venue}",
            },
            /* Fine */ new[]
            {
                "Decent night at {venue}",
                "An OK gig at {venue}",
                "{venue} was fine",
                "Not bad at {venue}",
                "Steady night at {venue}",
                "{venue}: no complaints",
                "Fair enough at {venue}",
                "A so-so night at {venue}",
                "{venue} was all right",
                "Middling at {venue}",
                "{venue} was polite about it",
            },
            /* Flat */ new[]
            {
                "Flat night at {venue}",
                "{venue} wasn't really into it",
                "Quiet one at {venue}",
                "Meh at {venue}",
                "{venue} kept its arms folded",
                "Lukewarm at {venue}",
                "Not much going on at {venue}",
                "A bit of a damp squib at {venue}",
                "{venue} never really woke up",
                "Hard to read {venue}",
                "{venue} stayed at the bar",
            },
            /* Poor */ new[]
            {
                "Tough night at {venue}",
                "{venue} didn't like it",
                "Hard going at {venue}",
                "Not your night at {venue}",
                "Uphill all the way at {venue}",
                "{venue} wasn't having it",
                "A slog at {venue}",
                "{venue} gave you nothing",
                "Grim at {venue}",
                "Wrong crowd at {venue}",
                "One to forget at {venue}",
            },
            /* Lost */ new[]
            {
                "Bad night at {venue}",
                "{venue} hated it",
                "That went badly at {venue}",
                "Rough one at {venue}",
                "{venue} turned on you",
                "A disaster at {venue}",
                "Car crash at {venue}",
                "{venue} emptied out",
                "Nightmare at {venue}",
                "{venue} wanted you off",
                "Best forgotten: {venue}",
            },
        };
        public static readonly string[] HeadlineCutShort =
        {
            "Cut short at {venue}",
            "You stopped early at {venue}",
            "Walked off early at {venue}",
            "Half a set at {venue}",
            "{venue} didn't get the full set",
            "Early finish at {venue}",
            "It ended early at {venue}",
            "{venue}: set cut short",
        };
        public static readonly string[] HeadlineNothing =
        {
            "Nothing played at {venue}",
            "No show at {venue}",
            "Silence at {venue}",
            "{venue} never heard a note",
            "A non-gig at {venue}",
        };

        // ---- gig: how the night went (no placeholders) ----
        public static readonly string[][] Night =
        {
            /* Storm */ new[]
            {
                "Everyone was singing along and shouting for more at the end.",
                "They were with you from the first song to the last.",
                "People were dancing at the back by the second song, and it only got louder.",
                "One of the best gigs you've played.",
                "From the first chord they were going for it.",
                "Madness down the front, and the back wasn't far behind.",
                "They wouldn't let you off. You could've played another hour.",
                "Loud, sweaty and brilliant.",
                "Brilliant. Just brilliant.",
                "People were up on shoulders by the end.",
                "The whole place was jumping.",
                "Every song got a roar. Even the new ones.",
                "Mental. That's the only word for it.",
                "At times you could barely hear yourselves over the crowd.",
            },
            /* Warm */ new[]
            {
                "The crowd were into it for most of the set and gave you a big cheer at the end.",
                "Good response all night, and a few songs went down really well.",
                "Heads nodding, people dancing a bit. They liked you.",
                "It went well. You'd happily play that one again.",
                "People stayed till the end and clapped like they meant it.",
                "Plenty of people dancing near the front.",
                "They warmed up quickly and stayed with you.",
                "Nice one. A few people were singing along by the end.",
                "People were properly listening, which isn't always the case.",
                "Good crowd, good set, good night.",
                "Not mad, but really nice. People were smiling.",
                "They took a song or two to get going, then they were with you.",
                "You got a proper cheer at the end.",
                "Hardly anyone was on their phone. Good sign.",
            },
            /* Fine */ new[]
            {
                "Polite clapping, and a few people really into it.",
                "Friendly enough crowd, but you didn't win them over.",
                "It was fine. You played the set and it did the job.",
                "People listened, clapped and went back to their pints.",
                "OK. Some people got into it, most just watched.",
                "Nothing went wrong, nothing really took off.",
                "A decent enough night. You've had better and worse.",
                "A few songs got going, a few didn't.",
                "Fine. People seemed to enjoy it well enough.",
                "Steady. Nobody left, nobody went wild.",
                "People were nice about it.",
                "Some nodding heads, some chatting at the back.",
                "Middle of the road, but not a bad night's work.",
            },
            /* Flat */ new[]
            {
                "It never really got going. People watched but didn't join in.",
                "Lots of folded arms. A couple of good bits, but it didn't build.",
                "Lukewarm. Not many people got into it.",
                "At times the bar was louder than the clapping.",
                "You were working hard and not getting much back.",
                "People stood and watched. That was about it.",
                "A few claps between songs and not much else.",
                "It felt like a soundcheck with an audience.",
                "Half the crowd were talking through it.",
                "You never quite got them.",
                "Quiet. Too quiet.",
                "It never took off. Shame, because you played all right.",
                "Polite, but only just.",
            },
            /* Poor */ new[]
            {
                "The crowd got restless and the set never got going. A couple of songs worked, most didn't.",
                "Hard work. People kept wandering off to the bar.",
                "A cold reception. It felt like they were waiting for you to finish.",
                "They weren't into it, and you could tell.",
                "The chat at the bar got louder as the set went on.",
                "Most of the crowd drifted off before the end.",
                "Grim. You could hear glasses clinking between songs.",
                "Not good. A few people stuck it out, the rest went outside for a smoke.",
                "Hard going from start to finish.",
                "They didn't want what you were playing.",
                "You kept going, but it was a struggle.",
                "It dragged. For you and for them.",
                "A few heckles. Not many cheers.",
            },
            /* Lost */ new[]
            {
                "You lost them early and never got them back.",
                "It went badly. By the end more people were on their phones than watching you.",
                "People wanted something else and started leaving.",
                "Nothing worked. It was a long half hour.",
                "Horrible. People were walking out mid-song.",
                "Somebody shouted for you to get off. Nobody argued.",
                "You'd lost them by the third song.",
                "By the last song it was you, the bar staff and a few diehards.",
                "Painful.",
                "The floor cleared and didn't fill back up.",
                "A disaster, to be honest.",
                "Nobody was having it. Not one song.",
                "Dead silence after most songs.",
            },
        };

        // ---- gig: how full it was (index = FullBand) ----
        public static readonly string[][] Full =
        {
            /* Packed */ new[]
            {
                "{n} people packed into {venue}.",
                "{venue} was rammed: {n} through the door.",
                "{n} in, and you couldn't move at the front.",
                "{venue} was heaving: {n} people.",
                "{n} people crammed into {venue}.",
                "Rammed. {n} in, and hot as anything.",
                "{n} people, shoulder to shoulder.",
                "Packed out. {n} through the door.",
                "Not an inch of space left with {n} in.",
                "{venue} was full to bursting with {n} in.",
            },
            /* Busy */ new[]
            {
                "Busy night: {n} came to {venue}.",
                "{n} turned up, so it felt lively.",
                "A good crowd of {n} at {venue}.",
                "{n} came down, so there was a proper crowd.",
                "{venue} was busy: {n} people.",
                "Good turnout. {n} at {venue}.",
                "{n} people. Not packed, but busy.",
                "A healthy {n} through the door at {venue}.",
                "Plenty of people about: {n} in total.",
                "{n} in, and the bar was doing well.",
            },
            /* Fair */ new[]
            {
                "{n} came to {venue}, which isn't bad.",
                "A fair crowd of {n}.",
                "{n} through the door.",
                "{n} people. Respectable.",
                "{n} came along. Half full, give or take.",
                "A decent {n} at {venue}.",
                "{n} people turned up at {venue}. Could have been worse.",
                "{n} in, with plenty of space at the back.",
                "Not a bad crowd: {n} people.",
                "{n} people, a bit spread out.",
            },
            /* Thin */ new[]
            {
                "Only {n} came to {venue}.",
                "Small crowd: {n} people at {venue}.",
                "{n} people and a lot of empty floor.",
                "{n} people. You could see the back wall.",
                "A thin crowd of {n} at {venue}.",
                "{n} came. Plenty of elbow space.",
                "Just {n} at {venue} tonight.",
                "{n} people, most of them near the bar.",
                "Not many in: {n}.",
                "{n} at {venue}. A quiet night for them too.",
            },
            /* Empty */ new[]
            {
                "Just {n} people, in a place built for far more.",
                "{venue} was nearly empty: {n} came.",
                "Barely anyone: {n} showed up.",
                "{n} people. The bar staff nearly outnumbered the crowd.",
                "{venue} was dead: {n} people.",
                "{n} people in a big empty space.",
                "{n} came. You could hear every word at the bar.",
                "Hardly anyone: {n} at {venue}.",
                "{n} people. You could hear your own echo.",
                "Nearly empty. {n} turned up.",
            },
        };
        /// <summary>Every line says it sold out (or was full) and names the {n} turned away.</summary>
        public static readonly string[] SoldOut =
        {
            "Sold out, with {n} turned away at the door.",
            "It sold out, and {n} more couldn't get in.",
            "Sold out. {n} people were left outside.",
            "Sold out, and {n} people were turned away.",
            "Full, with {n} more stuck outside.",
            "{n} people were turned away. Sold out.",
            "Sold out. The door turned away {n}.",
            "It sold out, and {n} people missed out.",
            "No tickets left, and {n} still turned up hoping. Sold out.",
        };
        public static readonly string[] SoldOutNoQueue =
        {
            "Sold out.",
            "Completely full.",
            "Not a ticket left.",
            "Sold out, just.",
            "Every ticket gone.",
            "Full house.",
        };

        // ---- gig: money (Profit and Loss always name {net}, NoFee always names {costs}) ----
        public static readonly string[] MoneyProfit =
        {
            "The fee was {fee} and the night cost {costs}, so you made {net}.",
            "You got {fee}, minus {costs} in costs: {net} profit.",
            "{fee} fee, {costs} costs, {net} in your pocket.",
            "{fee} for the night, {costs} in costs. {net} profit.",
            "You cleared {net}: {fee} fee against {costs} costs.",
            "After costs of {costs}, the {fee} fee left you {net} up.",
            "{net} up on the night. The fee was {fee}, costs {costs}.",
            "Money-wise: {fee} in, {costs} out, {net} to the good.",
            "You walked away with {net} after costs.",
            "Paid {fee}. Spent {costs}. {net} profit.",
        };
        public static readonly string[] MoneyLoss =
        {
            "The fee was {fee} and the night cost {costs}, so you lost {net}.",
            "You got {fee} against {costs} in costs: {net} down.",
            "{fee} fee, {costs} costs. You're {net} down on the night.",
            "{fee} fee, but {costs} in costs. {net} down.",
            "You lost {net} on the night.",
            "Costs of {costs} ate the {fee} fee and then some. {net} down.",
            "{net} out of pocket after costs.",
            "The fee was {fee}. The costs were {costs}. You're {net} worse off.",
            "Paid {fee}, spent {costs}: a {net} loss.",
            "Not a money-maker: {net} down.",
        };
        public static readonly string[] MoneyEven =
        {
            "The fee was {fee} and the costs were {costs}, so you broke even.",
            "{fee} in, {costs} out: you broke even.",
            "{fee} fee, {costs} costs. No profit, no loss.",
            "Broke even. The {fee} fee just covered the {costs} costs.",
            "Square on the night: {fee} in, {costs} out.",
            "You broke even. {fee} in, {costs} out.",
        };
        public static readonly string[] MoneyNoFee =
        {
            "No fee, and the night still cost you {costs}.",
            "You didn't get paid, and costs were still {costs}.",
            "No fee tonight, and {costs} in costs.",
            "Unpaid, and it cost you {costs}.",
            "Nothing from the venue. Costs were {costs}.",
            "You played for free and spent {costs} doing it.",
        };

        // ---- gig: notable songs (words only, always name {song}) ----
        public static readonly string[] BestSong =
        {
            "{song} was the best song of the night.",
            "{song} went down best.",
            "The biggest cheer was for {song}.",
            "{song} got people moving more than anything else.",
            "{song} got the loudest cheer.",
            "{song} was the one tonight.",
            "Everyone went for {song}.",
            "{song} was the highlight.",
            "If one song stood out, it was {song}.",
            "People were still talking about {song} afterwards.",
            "{song} went off.",
            "{song} got the best reaction by a mile.",
        };
        /// <summary>The best song when it only went down fine (a weak night): no big claims.</summary>
        public static readonly string[] BestSongModest =
        {
            "{song} did best, for what it's worth.",
            "{song} was the pick of the set.",
            "{song} got the warmest response, such as it was.",
            "At least {song} got a decent clap.",
            "{song} was the one bright spot.",
            "{song} did OK.",
            "{song} held up better than the rest.",
            "If anything worked, it was {song}.",
        };
        public static readonly string[] WorstSong =
        {
            "{song} didn't work.",
            "{song} fell flat.",
            "People went quiet during {song}.",
            "{song} got the weakest response.",
            "{song} died a death.",
            "Nobody cared much for {song}.",
            "{song} lost a few people.",
            "{song} was the low point.",
            "The chat got louder during {song}.",
            "{song} didn't go down well.",
            "Maybe rethink {song}.",
            "{song} was a bit of a dud tonight.",
        };
        public static readonly string[] BestAndWorstSame = { "It was all about {song}." };

        // ---- gig: new fans (index = FansBand: 1 = couple, 2 = handful, 3 = good few, 4 = lots) ----
        public static readonly string[][] NewFaces =
        {
            /* 0 none */ new string[0],
            /* couple */ new[]
            {
                "A couple of people came over to say hello afterwards.",
                "One or two people asked where they could hear more.",
                "A couple of people grabbed you at the bar after.",
                "One or two new faces said they'd come again.",
                "Someone asked when you're next on.",
                "A couple of strangers said they'd be back.",
            },
            /* handful */ new[]
            {
                "A handful of new people will be back next time.",
                "You picked up a few new fans.",
                "A few new people said they'd come again.",
                "A small bunch of new fans.",
                "Several people wanted to know when you're playing next.",
                "A few strangers are fans now.",
            },
            /* good few */ new[]
            {
                "Quite a few people left as new fans.",
                "You won over a good few new people.",
                "A fair few new fans tonight.",
                "Lots of new faces asked about the next gig.",
                "Plenty of people left as fans.",
                "You'll see a good few of tonight's crowd again.",
            },
            /* lots */ new[]
            {
                "Loads of people left as fans, and the merch table was busy.",
                "You picked up a lot of new fans tonight.",
                "A load of new fans. The merch table ran low.",
                "Loads of new fans tonight.",
                "So many new faces wanted to know more.",
                "Tonight won you a lot of new fans.",
            },
        };
        public static readonly string[] Spreading =
        {
            "People in the {scene} scene are starting to hear about you.",
            "People in the {scene} scene are talking about you.",
            "The {scene} crowd are starting to notice you.",
            "Word's getting round the {scene} scene.",
            "The {scene} lot are catching on.",
            "You're getting a name with the {scene} crowd.",
            "Some {scene} people are going to tell their mates.",
            "The {scene} scene is starting to pay attention.",
            "More {scene} people know your name now.",
        };
        public static readonly string[] Promoted =
        {
            "Some of your regulars are proper fans now.",
            "A few regulars are now properly into the band.",
            "Some of the casual fans are now regulars.",
            "A few people who'd seen you once are now hooked.",
            "Some familiar faces are now proper fans.",
            "A few of your casual fans are in for good now.",
        };

        // ---- gig: bad gig, drifting fans, cut short ----
        public static readonly string[] BadGig =
        {
            "You'll need a good gig to make up for this one.",
            "{venue} won't forget this one in a hurry.",
            "{venue} won't be rushing to book you again.",
            "{venue} will remember this, and not fondly.",
            "One to put behind you.",
            "Word gets round after nights like that.",
            "You'll want to bounce back quickly.",
            "{venue} was not impressed.",
        };
        public static readonly string[] Drifted =
        {
            "A few casual fans won't be coming back.",
            "Some of the casual fans have had enough.",
            "You lost a few casual fans tonight.",
            "Some casual fans walked away for good.",
            "A few people who used to come won't any more.",
            "Some of the casual crowd have gone off you.",
        };
        public static readonly string[] CutShort =
        {
            "You left the stage before the set was over. {venue} wasn't happy.",
            "The set was cut short, and people noticed.",
            "You didn't finish the set, and it cost you.",
            "Stopping early didn't go down well at {venue}.",
            "People paid for a full set and didn't get one.",
            "{venue} won't be pleased about the early finish.",
            "Half a set, and the crowd noticed.",
        };
        public static readonly string[] NothingPlayed =
        {
            "You didn't actually play anything.",
            "The set never really started.",
            "Not a single song got played.",
            "You never got going at all.",
            "Nobody heard a thing from you.",
            "The set didn't happen.",
        };

        // ---- gig: context lines (at most one "where and when" and one "who" per report, see Words.GigReport) ----

        /// <summary>The band's first gig ever.</summary>
        public static readonly string[] CtxFirstGigEver =
        {
            "Your first ever gig.",
            "First gig done.",
            "Gig number one, done.",
            "That's your first gig out of the way.",
            "The first one's always the hardest. Done.",
            "Your first proper gig.",
        };
        /// <summary>First time at this venue (the band has played elsewhere).</summary>
        public static readonly string[] CtxFirstTimeHere =
        {
            "First time playing {venue}.",
            "Your first gig at {venue}.",
            "First time at {venue}.",
            "{venue} hadn't seen you before tonight.",
            "A new one for you: {venue}.",
            "Never played {venue} before tonight.",
            "Your {venue} debut.",
            "{venue} was new to you, and you were new to them.",
            "First visit to {venue}.",
            "A first go at {venue}.",
        };
        public static readonly string[] CtxSecondTimeHere =
        {
            "Second time at {venue}.",
            "Back at {venue} for the second time.",
            "Your second gig at {venue}.",
            "Round two at {venue}.",
            "Second visit to {venue}.",
            "{venue} had you back.",
        };
        /// <summary>The third or fourth time here.</summary>
        public static readonly string[] CtxBackAgain =
        {
            "Back at {venue} again.",
            "Another one at {venue}.",
            "{venue} again.",
            "You know your way round {venue} by now.",
            "Back on the {venue} stage.",
            "{venue} keeps having you back.",
        };
        /// <summary>A venue the band keeps coming back to (five or more times).</summary>
        public static readonly string[] CtxRegular =
        {
            "{venue} is starting to feel like home.",
            "You're practically the house band at {venue} now.",
            "The staff at {venue} know you by name.",
            "Another night at your local, {venue}.",
            "{venue} again. You could set up there blindfolded.",
            "The {venue} regulars know what to expect from you now.",
            "You've played {venue} so often the sound guy barely bothers with a soundcheck.",
            "Back at {venue}, as usual.",
        };
        /// <summary>The first gig in a while, and it went fine or better.</summary>
        public static readonly string[] CtxLongGapGood =
        {
            "First gig in a while, and you weren't rusty at all.",
            "Good to be back after a break.",
            "A few weeks off, and it didn't show.",
            "Back after a break, and straight into it.",
            "It's been a while since your last gig. Worth the wait.",
            "After a quiet spell, a proper return.",
        };
        /// <summary>The first gig in a while, and it went flat or worse.</summary>
        public static readonly string[] CtxLongGapBad =
        {
            "First gig in a while, and it showed.",
            "You looked a bit rusty after the break.",
            "A few weeks off, and you felt it.",
            "It's been a while, and the set was creaky.",
            "Out of practice, and it showed.",
            "The break did you no favours.",
        };
        public static readonly string[] CtxBiggestCrowd =
        {
            "Your biggest crowd yet.",
            "Biggest crowd you've ever played to.",
            "Nobody's come to see you in those numbers before.",
            "More people than you've ever played to.",
            "A record crowd for you.",
            "That's the most people you've had at a gig.",
            "Biggest audience so far.",
            "Never had a crowd that big before.",
        };
        public static readonly string[] CtxNearlySoldOut =
        {
            "A few more and it would have sold out.",
            "So close to a sell-out.",
            "Nearly sold out {venue}.",
            "{venue} was a few tickets short of sold out.",
            "Almost full. Next time, maybe.",
            "Not quite a sell-out, but close.",
        };
        /// <summary>Most of the crowd were the band's own fans.</summary>
        public static readonly string[] CtxOwnFans =
        {
            "Most of the crowd were already fans.",
            "Lots of familiar faces in.",
            "It was mostly your lot tonight.",
            "Plenty of people there knew the songs already.",
            "Your regulars made up most of the crowd.",
            "A home crowd, more or less.",
            "Mostly people who'd seen you before.",
            "The faithful turned out.",
        };
        /// <summary>Most of the crowd had never been fans.</summary>
        public static readonly string[] CtxStrangers =
        {
            "Hardly anyone there knew who you were.",
            "Mostly strangers in tonight.",
            "Mostly new faces. Not many fans in.",
            "It was a crowd of strangers, more or less.",
            "Most of them had never heard of you.",
            "Not many fans in. Mostly locals out for a drink.",
            "Few familiar faces tonight.",
            "Mainly the {venue} regulars, not yours.",
        };
        /// <summary>Most of the crowd were friends and family.</summary>
        public static readonly string[] CtxFriends =
        {
            "Mostly mates and family tonight.",
            "Your mates made up most of the crowd.",
            "Friends and family were most of the crowd.",
            "A lot of the crowd were people you know.",
            "Your mum was there. So were most of your mates.",
            "The guest list was most of the crowd.",
        };
        /// <summary>A scene where the band already had fans grew noticeably tonight.</summary>
        public static readonly string[] CtxSceneWarming =
        {
            "The {scene} crowd are warming to you.",
            "More {scene} people are coming round to you.",
            "You're winning over the {scene} lot.",
            "The {scene} scene is starting to take you seriously.",
            "Your {scene} following is growing.",
            "The {scene} people keep coming back, and bringing mates.",
            "There are more {scene} fans every time.",
            "Things are picking up with the {scene} crowd.",
        };

        // ---- per-song crowd words (index = ReactionBand; follow the song title, so lower case) ----
        public static readonly string[][] SongCrowd =
        {
            /* Storm */ new[]
            {
                "went down a storm", "brought the house down", "had everyone singing", "went off", "got the biggest cheer",
                "had the whole place jumping", "got a massive reaction", "nearly took the roof off", "was a big one",
                "had them going mad",
            },
            /* Warm */ new[]
            {
                "went down well", "got a good response", "got people dancing", "got a big cheer", "went down nicely",
                "got heads nodding", "had people moving", "got a warm reception", "went well", "won people over",
            },
            /* Fine */ new[]
            {
                "got polite applause", "went down OK", "was fine", "did the job", "got a decent clap", "was all right",
                "got a fair reaction", "went by fine", "got some nods", "held its own",
            },
            /* Flat */ new[]
            {
                "didn't do much", "got a muted response", "didn't really work", "came and went", "passed people by",
                "got a few claps", "didn't catch fire", "was a bit flat", "barely got a clap", "didn't go anywhere",
            },
            /* Poor */ new[]
            {
                "fell flat", "got a cool response", "struggled", "went down badly", "lost a few people", "got talked over",
                "sent people to the bar", "didn't go down well", "left them cold", "was hard work",
            },
            /* Lost */ new[]
            {
                "lost them", "cleared the floor", "was met with silence", "emptied the front", "died a death",
                "got nothing back", "had people heading for the door", "went down terribly", "got a few boos", "was a disaster",
            },
        };
        public static readonly string[] SongSkipped =
        {
            "was skipped, and people noticed", "was dropped halfway through the set", "got skipped", "got left out on the night",
            "was cut from the set", "got dropped, and a few people asked why",
        };
        public static readonly string[] SongNotReached = { "never got played", "didn't get played", "never came round", "didn't get a look-in" };

        // ---- First sell-out milestone ----
        public static readonly string[] FirstSellOutTitle =
        {
            "First sell-out!",
            "Your first sell-out",
            "Sold out!",
            "You sold one out",
            "Full house",
            "No tickets left",
        };
        /// <summary>Always names {venue} and the {n} turned away.</summary>
        public static readonly string[] FirstSellOutBody =
        {
            "{venue} was full, and {n} people were turned away at the door. First time that's happened.",
            "You sold out {venue}, with {n} people left outside. Your first sell-out.",
            "First sell-out: {venue} was full and {n} people couldn't get in.",
            "{n} people turned away at {venue}. You've sold out a gig for the first time.",
            "{venue} had to turn {n} people away. That's never happened to you before.",
            "Your first sold-out show, at {venue}. {n} people didn't make it in.",
        };

        // ---- Booking ----
        public static readonly string[] BookedTitle =
        {
            "Booked: {venue}", "Yes from {venue}", "{venue} said yes", "{venue} is on", "Gig booked at {venue}", "You're on at {venue}",
            "Sorted: {venue}", "{venue}: confirmed",
        };
        /// <summary>Always names {venue}.</summary>
        public static readonly string[] BookedBody =
        {
            "Good news: {venue} has you down for {date}. See you then.",
            "Happy to have you at {venue} on {date}.",
            "{date} at {venue} is yours. Don't be late for soundcheck.",
            "You're on at {venue} on {date}. Bring your mates.",
            "{venue} have pencilled you in for {date}. Well, inked.",
            "Confirmed: {date} at {venue}.",
            "{venue} says yes to {date}. Get rehearsing.",
            "All sorted. {venue}, {date}.",
            "{date} at {venue}. Doors are early, so be there on time.",
            "{venue} have you down for {date}. Load-in's in the afternoon.",
        };
        public static readonly string[] RefusedTitle =
        {
            "Not yet: {venue}", "{venue} says not yet", "A no from {venue}, for now", "No from {venue}", "{venue} passed",
            "Not this time: {venue}", "{venue} turned you down", "Knocked back by {venue}",
        };
        public static readonly string[] RefusedDateUnavailable =
        {
            "Sorry, we're already booked on {date}. Try another night.",
            "{date} is gone, I'm afraid. Have a look at the other dates.",
            "We've got something on that night. Pick another one.",
            "{date} is already taken, sorry.",
            "Someone's got {date} already. Any other night?",
            "No can do on {date}. We're full that night.",
            "That night's booked up. Try us for another date.",
        };
        public static readonly string[] RefusedNotEnoughDraw =
        {
            "We like your stuff, but we need to see you pull a bigger crowd first. Come back when you're bringing more people.",
            "Not yet, sorry. We need bands that can fill the place, and you're not there yet. Play some smaller venues and try again.",
            "It's a no for now. Get a few more people coming to your gigs and ask again.",
            "Love to, but you'd need to bring more people for a place this size.",
            "We need a bigger crowd than you're pulling right now. Give it time.",
            "Come back when a few more people know your name.",
            "Honestly, we don't think you'd fill it yet. Build up a bit first.",
        };
        public static readonly string[] RefusedCancelledOnUs =
        {
            "You pulled out on us last time. Ask again in a while.",
            "After the cancellation we'd rather wait before booking you again. Try later.",
            "Not this soon after you let us down. Give it some time.",
            "You cancelled on us. We're not ready to book you again just yet.",
            "We're still sore about the cancellation. Try later.",
            "Burned once. Give us a bit.",
            "Not after last time. Ask again in a few weeks.",
        };
        public static readonly string[] RefusedBadLastShow =
        {
            "Your last gig here didn't go well, so we'd like to wait a bit. You can bring a crowd, we just need some time.",
            "The crowd didn't like it last time. Give it a few weeks and ask again.",
            "We'd want to see you have a better night somewhere else first. Try again in a month or so.",
            "Last time didn't go great here. Let's leave it a while.",
            "Our regulars weren't keen last time. Give it a few weeks.",
            "We'll have you back, just not yet.",
            "After the last show, we'd rather wait a bit.",
        };
        public static readonly string[] RefusedBadReputation =
        {
            "We've heard your last few gigs haven't gone well. Get a couple of good ones under your belt and try us again.",
            "People are saying your shows have been rough lately. We'll pass for now.",
            "Word is your recent gigs have been hard going. Ask again in a while.",
            "Your name's come up, and not in a good way. Not right now.",
            "We've heard mixed things about your recent gigs. Maybe later.",
            "A few people told us your last gigs were rough. Ask again later.",
            "Get some good nights in at other venues first.",
        };
        public static readonly string[] RepDamagedTitle =
        {
            "Word is getting round", "People are talking, and not in a good way", "Your name's taking a knock", "Bad word going round",
            "People have noticed", "Not a good run",
        };
        public static readonly string[] RepDamagedBody =
        {
            "A few bad gigs in a row and people have noticed. Venues will be warier for a while and fewer curious locals will come. One good run puts it right.",
            "Your last few shows didn't go well, and it's getting about. Expect fewer walk-ins and pickier promoters for a couple of months.",
            "Too many rough nights lately. Promoters are hearing about it, and casual punters will stay away for a bit. A couple of good gigs will turn it round.",
            "Word's got out that your gigs have been hit and miss. It'll be harder to book places and pull walk-ins for a while.",
            "The last few gigs have done some damage. Venues will be careful and fewer people will take a chance on you, at least for now.",
            "People are saying you've gone off the boil live. Fewer walk-ins and fussier venues for a while. Some good gigs will fix it.",
        };
        public static readonly string[] RefusedNone = { "Not this time.", "Not this time, sorry.", "We'll pass for now." };
        /// <summary>The band's own diary, not the venue: a studio day can't take a gig.</summary>
        public static readonly string[] RefusedInTheStudio =
        {
            "You're in the studio on {date}. Pick another night.",
            "{date} is a studio day. Try another night.",
            "You can't play {venue} on {date}: you're in the studio.",
            "You're booked into the studio on {date}, so that night's out.",
        };

        // ---- Cancellation ----
        public static readonly string[] CancelTitle = { "Cancelled: {venue}", "You cancelled {venue}", "{venue} is off", "Pulled out of {venue}", "Gig off: {venue}" };
        public static readonly string[] CancelEarly =
        {
            "You cancelled with plenty of notice, so no harm done. {venue} won't take new bookings from you until {date}.",
            "Thanks for letting us know. {venue} will take bookings from you again from {date}.",
            "Plenty of notice, so {venue} doesn't mind much. They'll take bookings from you again from {date}.",
            "No harm done. {venue} will look at new dates from you from {date}.",
            "{venue} has taken it off the calendar. You can book again from {date}.",
            "Cancelled in good time. Ask {venue} again from {date}.",
        };
        public static readonly string[] CancelLate =
        {
            "You cancelled on the day. It cost you {cost}, and people heard about it. {venue} won't book you until {date}.",
            "Cancelling on the night looks bad. It cost {cost}, and {venue} won't book you until {date}.",
            "Pulling out on the day cost you {cost} and some goodwill. {venue} won't book you until {date}.",
            "A late cancellation: {cost} gone, and people noticed. No more {venue} until {date}.",
            "That was too late to cancel. {cost} down, and {venue} won't have you until {date}.",
            "{venue} is not happy. Cancelling that late cost you {cost}, and they won't book you before {date}.",
        };
    }
}
