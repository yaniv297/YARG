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

## Songs to rate (batch 4 of 7, 43 songs)

- `at:the killers|mr brightside` The Killers – Mr. Brightside (Hot Fuss, 2004)
- `rb:776798532` Pink Floyd – Comfortably Numb (The Wall, 1979)
- `at:ramones|blitzkrieg bop` Ramones – Blitzkrieg Bop
- `rb:200471490` The Replacements – Color Me Impressed (Hootenanny, 1983)
- `rb:1010141` The Clash – London Calling (London Calling, 1979)
- `rb:3023` Green Day – Basket Case (Dookie, 1994)
- `rb:1072300130` Mr. Bungle – Retrovertigo (California, 1999)
- `rb:1006158` The Doobie Brothers – Long Train Runnin' (The Captain and Me, 1973)
- `rb:1010241` Loverboy – Working for the Weekend (Get Lucky, 1981)
- `rb:769` David Bowie – Let's Dance (Let's Dance, 1983)
- `rb:125460622` Meshuggah – ObZen (ObZen, 2008)
- `rb:773937839` Modern Baseball – The Weekend (Sports, 2012)
- `rb:456161352` Nina Simone – My Baby Just Cares for Me (Little Girl Blue, 1958)
- `rb:396967820` Steely Dan – Kid Charlemagne (The Royal Scam, 1976)
- `rb:780` Blur – Song 2 (Blur, 1997)
- `rb:1005600175` Bill Medley and Jennifer Warnes – (I've Had) The Time of My Life (Dirty Dancing, 1987)
- `rb:632168570` mclusky – Day of the Deadringers (mclusky Do Dallas, 2002)
- `rb:1690500717` IDLES – Grounds (Ultra Mono, 2020)
- `rb:1682700713` Pulp – Acrylic Afternoons (His 'n' Hers, 1994)
- `rb:1072300476` Magma – K.A I (K.A, 2004)
- `rb:1547707683` Depeche Mode – Shake The Disease (Catching Up With Depeche Mode, 1985)
- `rb:1053` Elton John – Saturday Night's Alright for Fighting (Goodbye Yellow Brick Road, 1973)
- `rb:1010048` 38 Special – Hold On Loosely (Wild-Eyed Southern Boys, 1981)
- `rb:2047000316` Black Sabbath – Paranoid (Paranoid, 1970)
- `rb:1654900242` Billie Eilish – bad guy (When We All Fall Asleep, Where Do We Go?, 2019)
- `rb:762` Ray Parker Jr. – Ghostbusters (Ghostbusters: Original Soundtrack, 1984)
- `rb:763046457` They Might Be Giants – Experimental Film (The Spine, 2004)
- `rb:1123300637` Avril Lavigne – What the Hell (Goodbye Lullaby, 2011)
- `rb:1649900261` Dolly Parton – Jolene (Jolene, 1974)
- `rb:1055600115` Death from Above 1979 – Black History Month (You're a Woman, I'm a Machine, 2004)
- `rb:629488052` Bill Withers – Grandma's Hands (Just As I Am, 1971)
- `rb:1682700720` Andrew Bird – Fake Palindromes (Andrew Bird & the Mysterious Production of Eggs, 2005)
- `rb:2136150082` Eduard Anatolyevich Jil – Ya Ochen' Rad, Ved' ya, Nakonets, Vozvrashchayus' Domoy (Ya Ochen' Rad, Ved' ya, Nakonets, Vozvrashchayus' Domoy (Single), 1976)
- `rb:1682700798` Judee Sill – There's a Rugged Road (Heart Food, 1973)
- `rb:1959300068` The Mars Volta – Son et Lumiere/Inertiatic ESP (De-Loused in the Comatorium, 2003)
- `at:soundgarden|black hole sun` Soundgarden – Black Hole Sun
- `rb:564614121` Frank Sinatra – Fly Me to the Moon (In Other Words) (It Might as Well Be Swing, 1964)
- `rb:264047348` The Dismemberment Plan – The City (Emergency & I, 1999)
- `rb:1682700656` The Gaslight Anthem – Blue Dahlia (Handwritten, 2012)
- `rb:1659200018` The The – This Is the Day (Soul Mining, 1983)
- `rb:1072300305` Arctic Monkeys – D is for Dangerous (Favourite Worst Nightmare, 2007)
- `rb:1682700525` Stephen Malkmus and the Jicks – Animal Midnight (Pig Lib, 2003)
- `rb:237315258` The Original Broadway Cast of Hamilton – My Shot (Hamilton (Original Broadway Cast Recording), 2015)
