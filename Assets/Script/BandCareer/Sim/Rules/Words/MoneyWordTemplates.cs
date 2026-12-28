namespace BandCareer.Sim
{
    /// <summary>
    /// MONEY T132: the money milestones, each told once. Same style rules as WordTemplates (VOICE.md). Understated: the band
    /// notices, nobody hands it a trophy. Placeholders: {title} (the release).
    /// </summary>
    public static class MoneyWordTemplates
    {
        public static readonly string[] SingleTitle =
        {
            "A single that paid for itself", "The single's in profit", "Money for something", "Back in the black", "{title} has paid its way", "The sums add up",
        };
        public static readonly string[] SingleBody =
        {
            "{title} has made back everything you spent on it. From here on it's all chips.",
            "You checked twice. {title} has earned more than it cost. A single, in profit. Imagine.",
            "{title} has paid off the studio and the posters. It's working for you now.",
            "That's {title} square with the bank. Every play after this is yours.",
            "{title} cost you a bit and it's given it all back. Good song. Pays its debts.",
            "Somebody did the maths on {title} on the back of a setlist. You're up. Not by much, but up.",
            "Takin' care of business: {title} has covered its own costs.",
            "{title} owes you nothing any more. Not many singles can say that.",
        };

        public static readonly string[] RecordTitle =
        {
            "The record's paid for", "{title} is in profit", "Square with the studio", "All debts paid", "{title} has earned its keep", "Out of the red and into the black",
        };
        public static readonly string[] RecordBody =
        {
            "{title} has made back every penny: the studio, the promotion, the lot. Whoever said nobody buys records can do one.",
            "It took a whole record to spend that much and the same record to earn it back. {title} is in profit.",
            "{title} has paid for itself. The next one starts from nothing owed.",
            "The last of what {title} cost came back this month. The songs did that.",
            "Every quid that went into {title} has come home, and it's brought a few friends.",
            "{title} is officially not a mad idea any more. It's paid for.",
            "You made {title}, and now {title} is making you. A bit. It's a start.",
            "Nobody has to sell a guitar over {title}. It's covered its costs, with change for a round.",
        };

        public static readonly string[] BasicTitle =
        {
            "The old songs are buying the new ones", "The records could pay for a record", "The back catalogue gets a job", "Songs that pay for songs", "Keep on running",
        };
        public static readonly string[] BasicBody =
        {
            "Your records made enough in the last year to pay for a whole new album in a decent small studio. Songs paying for songs.",
            "Add up a year of plays and sales and there's an album's worth of studio time in it. You didn't even have to leave the house.",
            "A year of people playing your records would now cover making another one. The old songs are looking after you.",
            "The records bring in enough in a year to record the next one. Not in a palace, but with the lights on.",
            "Here's a nice thing: last year's record money would pay for a new album. The wheel turns, and turns, and turns.",
            "The songs you've already written could pay for an album of songs you haven't. Good lads, those songs.",
        };

        public static readonly string[] ProTitle =
        {
            "The records could buy the big studio", "Abbey Road money", "The songs can afford the good microphones", "Big studio, paid by the songs", "Champagne supernova money, nearly",
        };
        public static readonly string[] ProBody =
        {
            "A year of record money would now pay for a full album in a proper studio. The sort with a nice sofa and a desk the size of a bus.",
            "Your records earned enough last year to make the next one anywhere you like. Nobody to ask, either.",
            "The plays and the sales from the last year add up to a whole album in a professional studio. You could walk in and walk out owing nothing.",
            "Last year's record money would cover the big studio, start to finish. The tea there is free. It had better be.",
            "The old songs could now pay for an album with all the trimmings. Strings, if you must.",
            "A year of people playing your records buys a professional album these days. Remember recording on that laptop?",
        };

        public static readonly string[] JobsTitle =
        {
            "The band earns more than the jobs", "Not just a hobby", "The band's winning", "Takin' care of business", "The side job is the day job",
        };
        public static readonly string[] JobsBody =
        {
            "Over the last year the band has made a good few times what the day jobs did. Nobody's said anything yet, but everybody's noticed.",
            "Add it all up and the band brings in far more than the jobs do. Your mum would like that in writing.",
            "The music made more than the wages this year, and it wasn't close. Funny what happens when you keep turning up.",
            "Gigs, shirts, records: last year they beat the jobs by a mile. You can stop calling it a hobby.",
            "The jobs kept the band going for a while. A year of this and it's the other way round.",
            "It's official, or official enough: you make your money out of music. Mostly music. Some of it's T-shirts.",
        };

        // ---- the gig report: ticket money, and merch on top ----

        /// <summary>Paid by the door (or by a promoter): {fee} is the band's share of the tickets.</summary>
        public static readonly string[] DoorProfit =
        {
            "Your share of the tickets was {fee} and the night cost {costs}, so you made {net}.",
            "The door paid {fee}, costs took {costs}. {net} up.",
            "{fee} from the tickets, {costs} in costs, {net} for the band.",
            "Ticket money: {fee}. Costs: {costs}. Yours: {net}.",
            "The tickets brought you {fee}. Take off {costs} and that's {net} profit.",
            "{net} up on the night, after {costs} in costs. Thank everyone who paid to get in.",
            "{fee} on the door, {costs} out, {net} to the good.",
            "Every ticket helped: {fee} your end, {net} after costs.",
            "The crowd paid for it, literally. {fee} in, {costs} out, {net} profit.",
            "You cleared {net}: {fee} in tickets against {costs} in costs.",
            "{net} profit from the door. Dollar bills, y'all. Well, pounds.",
            "{fee} of the ticket money was yours. {net} once the night was paid for.",
        };
        public static readonly string[] DoorLoss =
        {
            "Your share of the tickets was {fee} and the night cost {costs}, so you lost {net}.",
            "The door paid {fee}, costs took {costs}. {net} down.",
            "{fee} from the tickets didn't cover {costs} in costs. {net} down.",
            "Not enough tickets. {fee} in, {costs} out, {net} gone.",
            "The place cost more than the crowd paid. {net} down.",
            "{costs} to put on, {fee} back in tickets. That's {net} you won't see again.",
            "Too few through the door: {net} down after costs.",
            "A door deal cuts both ways. This one cut {net} out of your pocket.",
            "You lost {net}: {fee} in tickets against {costs} in costs.",
            "{net} down. A few more on the door and it'd be a different story.",
            "The tickets made {fee}, the bills made {costs}. {net} in the red.",
            "{net} out of pocket. The big places charge like the light brigade.",
        };
        public static readonly string[] DoorEven =
        {
            "{fee} from the tickets, {costs} in costs. You broke even.",
            "The door paid {fee} and the night cost {costs}. Square.",
            "Tickets: {fee}. Costs: {costs}. Even, to the penny.",
            "Broke even: {fee} in tickets, {costs} in costs.",
        };
        /// <summary>A promoter's night with no costs for the band.</summary>
        public static readonly string[] PromoterPaid =
        {
            "The promoter paid the bills and you got {fee} of the ticket money.",
            "{fee} for your share of the tickets, and the promoter covered the rest.",
            "The promoter took the risk, you took {fee}.",
            "Your cut of the tickets was {fee}, with no costs. Somebody else's headache, for once.",
            "The promoter handed over {fee}. No bills, no arguments.",
            "{fee} from the promoter and nothing to pay. You could get used to that.",
            "No costs tonight. The promoter paid for everything and gave you {fee}.",
            "{fee} in an envelope from the promoter. Very old school.",
        };
        /// <summary>After the money line, when shirts and records sold: {merch}.</summary>
        public static readonly string[] Merch =
        {
            "Merch made another {merch}.",
            "The merch table took {merch} on top.",
            "T-shirts and records: {merch} more.",
            "{merch} on top from the merch table.",
            "Plus {merch} in T-shirts.",
            "And {merch} from merch. Mediums went first.",
            "Merch brought in {merch} as well.",
            "The T-shirts did {merch}. Good old T-shirts.",
            "Another {merch} in the merch tin.",
            "People bought shirts: {merch}.",
            "{merch} of merch went home with people.",
            "The merch table added {merch}.",
        };

        /// <summary>After the merch line: what the night made in all.</summary>
        public static readonly string[] NightUp =
        {
            "That's {total} up on the night.", "All told, {total} up.", "{total} up, all in.", "So you went home {total} up.",
            "Call it {total} up on the night.", "That makes {total} for the night.",
        };

        /// <summary>After the merch line: the night still lost money.</summary>
        public static readonly string[] NightDown =
        {
            "That's still {total} down on the night.", "All told, {total} down.", "{total} down, all in.", "So you went home {total} down.",
            "Call it {total} down on the night.", "The night still cost you {total}.",
        };

        /// <summary>T174: a standing monthly budget the money ran out for. {title} = the record, {pounds} = a month of it.</summary>
        public static readonly string[] BudgetStoppedTitle =
        {
            "The money for {title} has run out", "{title}'s budget has stopped", "No more pushing {title} for now", "The campaign for {title} ran dry",
            "Can't pay for another month of {title}", "Skint: the {title} push stops here",
        };
        public static readonly string[] BudgetStoppedBody =
        {
            "Another month of promotion for {title} would cost {pounds} and the account doesn't have it. The campaign stops here. Start it again whenever you can.",
            "You set aside {pounds} a month to push {title}. This month there isn't {pounds}. So it stops, and nobody's chasing you for it.",
            "The monthly push for {title} has ended: {pounds} is more than you've got spare right now.",
            "{title} has had its last paid month for now. The next {pounds} isn't there. What it's already won stays won.",
            "No more money behind {title} this month. {pounds} would have kept it going; the bank says otherwise.",
            "The campaign for {title} stopped itself rather than spend money you haven't got. It was {pounds} a month. Pick it up again later.",
        };
    }
}
