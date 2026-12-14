# Rating songs for a band-career game

You are rating songs on musical attributes for a rhythm-game career mode. The numbers are hidden from the player;
the game uses them to decide how different audiences react to a song. Rate what the song *is*, never how good it is.

## Scale

- Integers from 0 to 10 for every attribute.
- **5 = typical of popular music as a whole**, not typical of the song's own genre. A gentle metal song can still be heaviness 7;
  a loud folk song can still be heaviness 2.
- Use the whole range. 0–2 and 8–10 should both be common across a varied list.
- Rate the recording as released (the studio version unless the title says live).
- The attributes are independent: energy, heaviness and aggression are three different things, and so are
  catchiness, accessibility and sing-along potential.

## Attributes (in column order)

| Column | Attribute | What it means | Low anchor | High anchor |
|---|---|---|---|---|
| `catchiness` | Catchiness | How memorable and hook-driven it is: melodies, riffs or choruses that stick after one listen. | "Revolution 9" (The Beatles) = 0 | "Hey Ya!" (OutKast) = 10 |
| `accessibility` | Accessibility | How easily a casual listener with no taste for the genre enjoys it on first listen. Not the same as catchiness: a song can be catchy and abrasive. | "Raining Blood" (Slayer) = 1 | "Here Comes the Sun" (The Beatles) = 10 |
| `sing_along` | Sing-along potential | How much a crowd would sing along: a big chorus, chants, wordless hooks, call and response. | "Frankenstein" (The Edgar Winter Group, instrumental) = 0 | "Hey Jude" (The Beatles) = 10 |
| `danceability` | Danceability | How much a crowd would dance or move to it. | "Blackbird" (The Beatles) = 0 | "Billie Jean" (Michael Jackson) = 10 |
| `heaviness` | Heaviness | The weight of the sound: distortion, low tuning, density, crushing riffs. | "Blackbird" (The Beatles) = 0 | "Raining Blood" (Slayer) = 10 |
| `energy` | Energy | Drive and intensity: tempo feel, loudness, momentum. | "Blackbird" (The Beatles) = 1 | "Killing in the Name" (Rage Against the Machine) = 10 |
| `aggression` | Aggression | Hostility, anger and attack in the performance and tone. | "Here Comes the Sun" (The Beatles) = 0 | "Angel of Death" (Slayer) = 10 |
| `groove` | Groove | The rhythmic pocket and feel of the rhythm section (funk, swing, a riff you nod along to). Not tempo. | "Imagine" (John Lennon) = 2 | "Get Up (I Feel Like Being a) Sex Machine" (James Brown) = 10 |
| `rawness` | Rawness | Unpolished, live-sounding, rough edges in production and performance. | "Aja" (Steely Dan) = 0 | "Search and Destroy" (The Stooges) = 10 |
| `atmosphere` | Atmosphere | Texture, space and mood built from the sound itself: reverb, layers, ambience. | "Johnny B. Goode" (Chuck Berry) = 1 | "Shine On You Crazy Diamond" (Pink Floyd) = 10 |
| `melancholy` | Melancholy | Sadness, wistfulness, longing. | "Walking on Sunshine" (Katrina and the Waves) = 0 | "Hurt" (Johnny Cash) = 10 |
| `emotional_intensity` | Emotional intensity | How strongly it pushes any emotion: joy, rage, grief, longing. | "Yellow Submarine" (The Beatles) = 1 | "Hurt" (Johnny Cash) = 10 |
| `intimacy` | Intimacy | Closeness: quiet, personal, confessional; sounds like one person in the room with you. | "We Will Rock You" (Queen) = 0 | "Pink Moon" (Nick Drake) = 10 |
| `playfulness` | Playfulness | Humour, fun, lightness, silliness. | "Hurt" (Johnny Cash) = 0 | "Yellow Submarine" (The Beatles) = 10 |
| `complexity` | Complexity | Structural, harmonic and rhythmic sophistication: odd meters, many sections, unusual chords. | "Louie Louie" (The Kingsmen) = 1 | "Metropolis Part I" (Dream Theater) = 10 |
| `experimentalism` | Experimentalism | How far it departs from the conventions of its genre and era: unusual sounds, forms or techniques. | "Sweet Home Alabama" (Lynyrd Skynyrd) = 1 | "Revolution 9" (The Beatles) = 10 |
| `technical_musicianship` | Technical musicianship | Instrumental virtuosity on display: chops, precision, solos. Not how hard it is in a rhythm game. | "Louie Louie" (The Kingsmen) = 1 | "Eruption" (Van Halen) = 10 |
| `lyrical_emphasis` | Lyrical emphasis | How much the song is about its words, as opposed to its sound, riff or groove. Instrumentals = 0. | "Frankenstein" (The Edgar Winter Group) = 0 | "Subterranean Homesick Blues" (Bob Dylan) = 10 |
| `lyrical_depth` | Lyrical depth | How much meaning, imagery and ambiguity the lyrics carry. Instrumentals = 0. | "Da Da Da" (Trio) = 1 | "Famous Blue Raincoat" (Leonard Cohen) = 10 |
| `euphoria` | Euphoria | Uplift, joy, triumph, release: the feeling of a crowd with its arms in the air. Not the same as playfulness (fun) or energy (drive). | "Hurt" (Johnny Cash) = 0 | "Mr. Blue Sky" (Electric Light Orchestra) = 10 |
| `melodicism` | Melodicism | How much the song is built on strong, shapely melodic lines, sung or played. Not the same as catchiness: a melody can be beautiful without being a hook. | "Fight the Power" (Public Enemy) = 1 | "Yesterday" (The Beatles) = 10 |
| `dynamics` | Dynamics | How much the song moves between quiet and loud: builds, drops, contrasts. A song that stays at one level all the way through is low. | "Highway to Hell" (AC/DC) = 1 | "Stairway to Heaven" (Led Zeppelin) = 10 |

## Confidence and note

- `confidence`: `high` if you know the song well, `medium` if somewhat, `low` if you don't really know it. For `low`,
  rate from what you know of the artist, album and era, and still fill every number.
- `note`: optional, at most 12 words, e.g. what drove an unusual rating. Never quote lyrics.

## Answer format

Reply with **one CSV code block and nothing else**:

- the header line exactly as below;
- one row per song, in the order given, with `song_key` copied exactly;
- no blank values, no extra columns; quote the note if it contains a comma.

```
song_key,catchiness,accessibility,sing_along,danceability,heaviness,energy,aggression,groove,rawness,atmosphere,melancholy,emotional_intensity,intimacy,playfulness,complexity,experimentalism,technical_musicianship,lyrical_emphasis,lyrical_depth,euphoria,melodicism,dynamics,confidence,note
```

## Songs to rate (batch 6 of 7, 43 songs)

- `at:the killers|mr brightside` The Killers – Mr. Brightside (Hot Fuss, 2004)
- `rb:776798532` Pink Floyd – Comfortably Numb (The Wall, 1979)
- `at:ramones|blitzkrieg bop` Ramones – Blitzkrieg Bop
- `rb:1011701929` John Barry Orchestra – James Bond Theme (Dr. No, 1962)
- `at:rush|tom sawyer` Rush – Tom Sawyer
- `rb:1020400012` Alice in Chains – Them Bones (Dirt, 1992)
- `rb:1005963` Pantera – Floods (The Great Southern Trendkill, 1996)
- `rb:1006113` The Stooges – I Wanna Be Your Dog (The Stooges, 1969)
- `rb:400071754` Tool – Schism (Lateralus, 2001)
- `rb:1766300043` Prince – Computer Blue (Purple Rain, 1984)
- `rb:263` System of a Down – Chop Suey (Toxicity, 2001)
- `rb:1000000596` Red Hot Chili Peppers – Aeroplane (One Hot Minute, 1995)
- `rb:102237228` Suede – She (Coming Up, 1996)
- `rb:129829771` Kanye West – All Falls Down (ft. Syleena Johnson) (The College Dropout, 2004)
- `rb:1036400002` Darude – Sandstorm (Before the Storm, 2000)
- `at:radiohead|creep` Radiohead – Creep
- `rb:24799733` Neil Young – Heart of Gold (Harvest, 1972)
- `rb:64538914` Led Zeppelin – Whole Lotta Love (Vault Edition) (Led Zeppelin II, 1969)
- `rb:1123301432` Electric Light Orchestra – Last Train to London (Discovery, 1979)
- `rb:1010153` The Clash – Death or Glory (London Calling, 1979)
- `rb:1005934` The White Stripes – Seven Nation Army (Elephant, 2003)
- `rb:896803356` Beach Bunny – Prom Queen (Prom Queen, 2018)
- `rb:876085276` George Harrison – Rocking Chair in Hawaii (Brainwashed, 2002)
- `rb:1715400030` Pavement – Cut Your Hair (Crooked Rain, Crooked Rain, 1994)
- `rb:1671000030` The Buzzcocks – Ever Fallen In Love (Original Version) (Love Bites, 1978)
- `rb:1657300433` Leonard Cohen – Hallelujah (Various Positions, 1984)
- `rb:125414936` Nicholas Britell – Succession (Main Title Theme) (Succession: Season 1 (Original Series Soundtrack), 2019)
- `rb:1682700574` Blondie – In the Flesh (Blondie, 1976)
- `rb:220498214` Guns N' Roses – Live and Let Die (Use Your Illusion I, 1991)
- `rb:1682700634` Loudon Wainwright III – The Swimming Song (Attempted Mustache, 1973)
- `rb:1010033` Joy Division – Love Will Tear Us Apart (Love Will Tear Us Apart, 1980)
- `rb:457543587` Talking Heads – The Great Curve (Remain in Light, 1980)
- `rb:1010555` Young the Giant – My Body (Young the Giant, 2010)
- `rb:1010479` Good Charlotte – The Anthem (The Young and the Hopeless, 2002)
- `rb:1038701866` R.E.M. – Man-Sized Wreath (Accelerate, 2008)
- `rb:2047000400` Cocteau Twins – Heaven or Las Vegas (Heaven or Las Vegas, 1990)
- `rb:1682700761` Marianne Faithfull – Broken English (Broken English, 1979)
- `rb:1010314` Yes – Heart of the Sunrise (Fragile, 1971)
- `rb:1710700293` The Breeders – When I Was A Painter (Pod, 1990)
- `at:steve miller band|the joker` Steve Miller Band – The Joker (The Joker, 1973)
- `rb:873133067` Billy Joel – New York State of Mind (Turnstiles, 1976)
- `rb:923096958` Bobby "Blue" Bland – Ain't No Love (In The Heart Of The City) (Dreamer, 1974)
- `rb:941508944` Paul McCartney – Junk (McCartney, 1970)
