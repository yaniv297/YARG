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

## Songs to rate (batch 3 of 7, 43 songs)

- `at:the killers|mr brightside` The Killers – Mr. Brightside (Hot Fuss, 2004)
- `rb:776798532` Pink Floyd – Comfortably Numb (The Wall, 1979)
- `at:ramones|blitzkrieg bop` Ramones – Blitzkrieg Bop
- `rb:1967100139` Santana – Evil Ways (Santana, 1969)
- `rb:327584520` Nekrogoblikon – No One Survives (Stench, 2010)
- `rb:442916066` Cream – Sunshine Of Your Love (Disraeli Gears, 1967)
- `rb:616200823` Parquet Courts – Tenderness (Wide Awake!, 2018)
- `rb:607573464` The Smiths – There is a Light That Never Goes Out (The Queen is Dead, 1986)
- `rb:262` Kansas – Carry On Wayward Son (Leftoverture, 1976)
- `rb:1689100402` Wolf Alice – Giant Peach (My Love is Cool, 2015)
- `rb:2136602199` Fountains of Wayne – Valley Winter Song (Welcome Interstate Managers, 2003)
- `rb:1010201` Queen – Don't Stop Me Now (Jazz, 1978)
- `rb:1743300138` Jeff Beck – Scatterbrain (Blow By Blow, 1975)
- `rb:817262468` Lorde – Royals (Pure Heroine, 2013)
- `rb:506522600` The Handsome Family – Far from Any Road (Singing Bones, 2003)
- `rb:1682700595` Screaming Females – Glass House (All at Once, 2018)
- `rb:251` Motörhead – Ace of Spades '08 (Ace of Spades '08, 1980)
- `rb:213168145` Crosby, Stills, Nash & Young – Almost Cut My Hair (DÃ©jÃ  Vu, 1970)
- `rb:866726247` The Alan Parsons Project – Time (The Turn of a Friendly Card, 1980)
- `rb:2047000286` Slowdive – Star Roving (Slowdive, 2017)
- `rb:1743300709` Randy Newman – I Love L.A. (Trouble in Paradise, 1983)
- `rb:1693406940` The Black Eyed Peas – Where is the Love (Elephunk, 2003)
- `rb:1005700023` The Beatles – Girl (Rubber Soul, 1965)
- `rb:182659970` John Prine – Speed of the Sound of Loneliness (German Afternoons, 1986)
- `rb:1082600145` The Rolling Stones – Emotional Rescue (Emotional Rescue, 1980)
- `rb:258` Jethro Tull – Aqualung (Aqualung, 1971)
- `rb:527432871` James Bond – Skyfall (The Best of Bond...James Bond, 2012)
- `rb:1694000339` Albert King – Born Under a Bad Sign (Born Under a Bad Sign, 1967)
- `rb:412738261` The Beach Boys – Disney Girls (1957) (Surf's Up, 1971)
- `rb:969360049` Elton John & John Lennon – I Saw Her Standing There (Live) (Here And There, 1976)
- `rb:1010391` Coldplay – The Scientist (A Rush of Blood to the Head, 2002)
- `rb:1649900222` Garbage – Queer (Garbage, 1995)
- `rb:1682700775` Royal Blood – Boilermaker (Typhoons, 2021)
- `rb:563281149` Elvis Costello – Beyond Belief (Imperial Bedroom, 1982)
- `rb:166417170` Genesis – Firth of Fifth (Selling England by the Pound, 1973)
- `rb:1000100046` The Strokes – Last Nite (Is This It?, 2001)
- `rb:1010534` Iron Maiden – Rime of the Ancient Mariner (Powerslave, 1984)
- `rb:33836135` The Interrupters – She's Kerosene (Fight the Good Fight, 2018)
- `at:roy orbison|in dreams` Roy Orbison – In Dreams (In Dreams: The Greatest Hits, 1987)
- `rb:176327698` Grey – Medusa (Ish Katan Sovel, 2011)
- `at:blink 182|all the small things` Blink-182 – All the Small Things
- `rb:1818400138` King Crimson – Starless (Red, 1974)
- `rb:695367126` Supertramp – The Logical Song (The Very Best of Supertramp, 1979)
