# T86 Voice pass: lighter, funnier, more rock and roll

**Status:** done 2026-12-16 (four batches: gig reports, records, albums and magazines, events) · **Where:** Mac (text + tests) · **Depends on:** none · **Spec:** DECISIONS "The game's voice (2026-12-16)"

The ~1,400 template lines (Rules/Words/*Templates.cs, events.json variants) read plain and friendly but a bit flat and earnest in places ("Too soon to say how it will be remembered."). Yaniv wants them lighthearted, a bit amusing and rock and roll, never formal.

- Go pool by pool: keep the lines that already have character, rewrite the flat or formal ones, and add funnier and cockier variants so every pool mixes straight lines with a few jokes. Bad and middling outcomes are where humour works best; publication reviews can be snarky in each magazine's own voice.
- Add lines that use the band's history (third sell-out here, the song they always end on, the act they opened for) where the caller already has the fact.
- Famous song nods (Yaniv, 2026-12-16): lots of them, anywhere (names, descriptions, inbox, reports, reviews, achievements); titles freely, lyrics only as a few-word wink, never a quoted passage; every line still reads fine without the reference.
- Keep every rule the tests enforce (banned words, placeholders, no digits, no em dashes); no lyrics quoted, nothing unflattering pinned on a real person.

**Volume (Yaniv, 2026-12-16): "we should probably have agents creating as much text as possible for variety".** Once Yaniv likes the voice sample, agents write the bulk: one pool family at a time (gig reports, songs and records, albums and album news, events), each several times bigger than today, deduplicated and checked by the Words tests. Run them one after another (token budget), ideally overnight.

**Done when:**
- [ ] Every pool reviewed; a sample of 40 lines before and after goes to Yaniv first, and the rest follows once he likes the voice
- [ ] Words tests pass
