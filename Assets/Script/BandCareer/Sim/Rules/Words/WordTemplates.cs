namespace BandCareer.Sim
{
    /// <summary>
    /// Every sentence the Words module can say, in one place. Each entry is a list of variants; the seed picks one.
    /// Placeholders: {venue} {band} {song} {scene} {n} {date}.
    /// Style: plain spoken English, like a mate telling you how the gig went. Never use "landed"/"land" or
    /// "the room", no polished AI-ish phrasing, never quote lyrics.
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
            },
            /* Warm */ new[]
            {
                "Good night at {venue}",
                "{venue} liked you",
                "A good one at {venue}",
                "Solid gig at {venue}",
            },
            /* Fine */ new[]
            {
                "Decent night at {venue}",
                "An OK gig at {venue}",
                "{venue} was fine",
                "Not bad at {venue}",
            },
            /* Flat */ new[]
            {
                "Flat night at {venue}",
                "{venue} wasn't really into it",
                "Quiet one at {venue}",
                "Meh at {venue}",
            },
            /* Poor */ new[]
            {
                "Tough night at {venue}",
                "{venue} didn't like it",
                "Hard going at {venue}",
                "Not your night at {venue}",
            },
            /* Lost */ new[]
            {
                "Bad night at {venue}",
                "{venue} hated it",
                "That went badly at {venue}",
                "Rough one at {venue}",
            },
        };
        public static readonly string[] HeadlineCutShort =
        {
            "Cut short at {venue}",
            "You stopped early at {venue}",
            "Walked off early at {venue}",
        };
        public static readonly string[] HeadlineNothing =
        {
            "Nothing played at {venue}",
            "No show at {venue}",
        };

        // ---- gig: how the night went ----
        public static readonly string[][] Night =
        {
            /* Storm */ new[]
            {
                "Everyone was singing along and shouting for more at the end.",
                "They were with you from the first song to the last.",
                "People were dancing at the back by the second song, and it only got louder.",
                "One of the best gigs you've played.",
            },
            /* Warm */ new[]
            {
                "The crowd were into it for most of the set and gave you a big cheer at the end.",
                "Good response all night, and a few songs went down really well.",
                "Heads nodding, people dancing a bit. They liked you.",
                "It went well. You'd happily play that one again.",
            },
            /* Fine */ new[]
            {
                "Polite clapping, and a few people really into it.",
                "Friendly enough crowd, but you didn't win them over.",
                "It was fine. You played the set and it did the job.",
                "People listened, clapped and went back to their pints.",
            },
            /* Flat */ new[]
            {
                "It never really got going. People watched but didn't join in.",
                "Lots of folded arms. A couple of good bits, but it didn't build.",
                "Lukewarm. Not many people got into it.",
                "At times the bar was louder than the clapping.",
            },
            /* Poor */ new[]
            {
                "The crowd got restless and the set never got going. A couple of songs worked, most didn't.",
                "Hard work. People kept wandering off to the bar.",
                "A cold reception. It felt like they were waiting for you to finish.",
                "They weren't into it, and you could tell.",
            },
            /* Lost */ new[]
            {
                "You lost them early and never got them back.",
                "It went badly. By the end more people were on their phones than watching you.",
                "People wanted something else and started leaving.",
                "Nothing worked. It was a long half hour.",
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
            },
            /* Busy */ new[]
            {
                "Busy night: {n} came to {venue}.",
                "{n} turned up, so it felt lively.",
                "A good crowd of {n} at {venue}.",
            },
            /* Fair */ new[]
            {
                "{n} came to {venue}, which isn't bad.",
                "A fair crowd of {n}.",
                "{n} through the door.",
            },
            /* Thin */ new[]
            {
                "Only {n} came to {venue}.",
                "Small crowd: {n} people at {venue}.",
                "{n} people and a lot of empty floor.",
            },
            /* Empty */ new[]
            {
                "Just {n} people, in a place built for far more.",
                "{venue} was nearly empty: {n} came.",
                "Barely anyone: {n} showed up.",
            },
        };
        public static readonly string[] SoldOut =
        {
            "Sold out, with {n} turned away at the door.",
            "It sold out, and {n} more couldn't get in.",
            "Sold out. {n} people were left outside.",
        };
        public static readonly string[] SoldOutNoQueue =
        {
            "Sold out.",
            "Completely full.",
        };

        // ---- gig: money ----
        public static readonly string[] MoneyProfit =
        {
            "The fee was {fee} and the night cost {costs}, so you made {net}.",
            "You got {fee}, minus {costs} in costs: {net} profit.",
            "{fee} fee, {costs} costs, {net} in your pocket.",
        };
        public static readonly string[] MoneyLoss =
        {
            "The fee was {fee} and the night cost {costs}, so you lost {net}.",
            "You got {fee} against {costs} in costs: {net} down.",
            "{fee} fee, {costs} costs. You're {net} down on the night.",
        };
        public static readonly string[] MoneyEven =
        {
            "The fee was {fee} and the costs were {costs}, so you broke even.",
            "{fee} in, {costs} out: you broke even.",
        };
        public static readonly string[] MoneyNoFee =
        {
            "No fee, and the night still cost you {costs}.",
            "You didn't get paid, and costs were still {costs}.",
        };

        // ---- gig: notable songs (words only) ----
        public static readonly string[] BestSong =
        {
            "{song} was the best song of the night.",
            "{song} went down best.",
            "The biggest cheer was for {song}.",
            "{song} got people moving more than anything else.",
        };
        public static readonly string[] WorstSong =
        {
            "{song} didn't work.",
            "{song} fell flat.",
            "People went quiet during {song}.",
            "{song} got the weakest response.",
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
            },
            /* handful */ new[]
            {
                "A handful of new people will be back next time.",
                "You picked up a few new fans.",
            },
            /* good few */ new[]
            {
                "Quite a few people left as new fans.",
                "You won over a good few new people.",
            },
            /* lots */ new[]
            {
                "Loads of people left as fans, and the merch table was busy.",
                "You picked up a lot of new fans tonight.",
            },
        };
        public static readonly string[] Spreading =
        {
            "People in the {scene} scene are starting to hear about you.",
            "People in the {scene} scene are talking about you.",
            "The {scene} crowd are starting to notice you.",
        };
        public static readonly string[] Promoted =
        {
            "Some of your regulars are proper fans now.",
            "A few regulars are now properly into the band.",
        };

        // ---- gig: bad gig, drifting fans, cut short ----
        public static readonly string[] BadGig =
        {
            "You'll need a good gig to make up for this one.",
            "{venue} won't forget this one in a hurry.",
            "{venue} won't be rushing to book you again.",
        };
        public static readonly string[] Drifted =
        {
            "A few casual fans won't be coming back.",
            "Some of the casual fans have had enough.",
        };
        public static readonly string[] CutShort =
        {
            "You left the stage before the set was over. {venue} wasn't happy.",
            "The set was cut short, and people noticed.",
            "You didn't finish the set, and it cost you.",
        };
        public static readonly string[] NothingPlayed =
        {
            "You didn't actually play anything.",
            "The set never really started.",
        };

        // ---- per-song crowd words (index = ReactionBand) ----
        public static readonly string[][] SongCrowd =
        {
            /* Storm */ new[] { "went down a storm", "brought the house down", "had everyone singing" },
            /* Warm */ new[] { "went down well", "got a good response", "got people dancing" },
            /* Fine */ new[] { "got polite applause", "went down OK", "was fine" },
            /* Flat */ new[] { "didn't do much", "got a muted response", "didn't really work" },
            /* Poor */ new[] { "fell flat", "got a cool response", "struggled" },
            /* Lost */ new[] { "lost them", "cleared the floor", "was met with silence" },
        };
        public static readonly string[] SongSkipped = { "was skipped, and people noticed", "was dropped halfway through the set" };
        public static readonly string[] SongNotReached = { "never got played" };

        // ---- First sell-out milestone ----
        public static readonly string[] FirstSellOutTitle =
        {
            "First sell-out!",
            "Your first sell-out",
        };
        public static readonly string[] FirstSellOutBody =
        {
            "{venue} was full, and {n} people were turned away at the door. First time that's happened.",
            "You sold out {venue}, with {n} people left outside. Your first sell-out.",
        };

        // ---- Booking ----
        public static readonly string[] BookedTitle = { "Booked: {venue}", "Yes from {venue}", "{venue} said yes" };
        public static readonly string[] BookedBody =
        {
            "Good news: {venue} has you down for {date}. See you then.",
            "Happy to have you at {venue} on {date}.",
            "{date} at {venue} is yours. Don't be late for soundcheck.",
        };
        public static readonly string[] RefusedTitle = { "Not yet: {venue}", "{venue} says not yet", "A no from {venue}, for now" };
        public static readonly string[] RefusedDateUnavailable =
        {
            "Sorry, we're already booked on {date}. Try another night.",
            "{date} is gone, I'm afraid. Have a look at the other dates.",
            "We've got something on that night. Pick another one.",
        };
        public static readonly string[] RefusedNotEnoughDraw =
        {
            "We like your stuff, but we need to see you pull a bigger crowd first. Come back when you're bringing more people.",
            "Not yet, sorry. We need bands that can fill the place, and you're not there yet. Play some smaller venues and try again.",
            "It's a no for now. Get a few more people coming to your gigs and ask again.",
        };
        public static readonly string[] RefusedCancelledOnUs =
        {
            "You pulled out on us last time. Ask again in a while.",
            "After the cancellation we'd rather wait before booking you again. Try later.",
            "Not this soon after you let us down. Give it some time.",
        };
        public static readonly string[] RefusedBadLastShow =
        {
            "Your last gig here didn't go well, so we'd like to wait a bit. You can bring a crowd, we just need some time.",
            "The crowd didn't like it last time. Give it a few weeks and ask again.",
            "We'd want to see you have a better night somewhere else first. Try again in a month or so.",
        };
        public static readonly string[] RefusedBadReputation =
        {
            "We've heard your last few gigs haven't gone well. Get a couple of good ones under your belt and try us again.",
            "People are saying your shows have been rough lately. We'll pass for now.",
            "Word is your recent gigs have been hard going. Ask again in a while.",
        };
        public static readonly string[] RepDamagedTitle = { "Word is getting round", "People are talking, and not in a good way" };
        public static readonly string[] RepDamagedBody =
        {
            "A few bad gigs in a row and people have noticed. Venues will be warier for a while and fewer curious locals will come. One good run puts it right.",
            "Your last few shows didn't go well, and it's getting about. Expect fewer walk-ins and pickier promoters for a couple of months.",
        };
        public static readonly string[] RefusedNone = { "Not this time." };

        // ---- Cancellation ----
        public static readonly string[] CancelTitle = { "Cancelled: {venue}", "You cancelled {venue}" };
        public static readonly string[] CancelEarly =
        {
            "You cancelled with plenty of notice, so no harm done. {venue} won't take new bookings from you until {date}.",
            "Thanks for letting us know. {venue} will take bookings from you again from {date}.",
        };
        public static readonly string[] CancelLate =
        {
            "You cancelled on the day. It cost you {cost}, and people heard about it. {venue} won't book you until {date}.",
            "Cancelling on the night looks bad. It cost {cost}, and {venue} won't book you until {date}.",
        };
    }
}
