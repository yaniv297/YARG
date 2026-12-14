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

## Songs to rate (batch 2 of 7, 43 songs)

- `at:the killers|mr brightside` The Killers – Mr. Brightside (Hot Fuss, 2004)
- `rb:776798532` Pink Floyd – Comfortably Numb (The Wall, 1979)
- `at:ramones|blitzkrieg bop` Ramones – Blitzkrieg Bop
- `rb:1010465` Mr. Big – To Be With You (Lean Into It, 1991)
- `rb:1967100114` Simon & Garfunkel – Mrs. Robinson (Bookends, 1968)
- `at:evanescence|bring me to life` Evanescence – Bring Me to Life (Fallen, 2003)
- `rb:1675600602` Sam Cooke – Cupid (The Best of Sam Cooke, 1962)
- `rb:506035337` Pavement – Box Elder (Westing (By Musket and Sextant), 1989)
- `rb:1096300014` Snarky Puppy – Lingus (We Like It Here, 2014)
- `rb:1005624` The Jackson 5 – ABC (ABC, 1970)
- `rb:570948022` Twisted Sister – We're Not Gonna Take It (Stay Hungry, 1984)
- `rb:1005972` X – I Must Not Think Bad Thoughts (More Fun in the New World, 1983)
- `rb:765109036` Arcade Fire – Put Your Money On Me (Everything Now, 2017)
- `rb:1010036` Bee Gees – Stayin' Alive (Saturday Night Fever: The Original Movie Sound Track, 1977)
- `rb:1010239` Stevie Wonder – Superstition (Talking Book, 1972)
- `rb:1000000955` Real Estate – It's Real (Days, 2011)
- `rb:1123300624` Bruno Mars – Locked Out of Heaven (Unorthodox Jukebox, 2012)
- `rb:988693442` Robbie Williams – Angels (Life thru a Lens, 1997)
- `rb:1005996` The Jimi Hendrix Experience – One Rainy Wish (Axis: Bold as Love, 1967)
- `at:the pretenders|brass in pocket` The Pretenders – Brass In Pocket
- `rb:1098900106` Symphony X – The Divine Wings of Tragedy (The Divine Wings of Tragedy, 1997)
- `rb:48081822` Bruce Springsteen – Candy's Room (Darkness on the Edge of Town, 1978)
- `rb:1010078` The Police – Every Breath You Take (Synchronicity, 1983)
- `rb:764011092` Kendrick Lamar – HUMBLE. (DAMN., 2017)
- `rb:1711800801` Los del Río – Macarena (Fiesta Macarena, 1993)
- `rb:402440225` King Crimson – 21st Century Schizoid Man (In the Court of the Crimson King, 1969)
- `rb:1026300078` Radiohead – Climbing Up the Walls (OK Computer, 1997)
- `rb:397767705` The Undertones – Teenage Kicks (The Undertones, 1979)
- `rb:602665978` Ben Lee – Catch My Disease (Awake Is the  New Sleep, 2005)
- `rb:1670200101` Wilco – Heavy Metal Drummer (Yankee Hotel Foxtrot, 2002)
- `rb:421926572` Fiona Apple – Shameika (Fetch the Bolt Cutters, 2020)
- `rb:1019701038` Bob Dylan – Highway 61 Revisited (Highway 61 Revisited, 1965)
- `rb:785` Europe – The Final Countdown (The Final Countdown, 1986)
- `rb:64958921` Violent Femmes – Never Tell (Hallowed Ground, 1984)
- `rb:927791220` Prince and The Revolution – Kiss (Parade, 1986)
- `at:pearl jam|black` Pearl Jam – Black (Ten, 1991)
- `rb:1085` WAR – Low Rider (Why Can't We Be Friends?, 1975)
- `rb:1129700034` Death Cab for Cutie – The New Year (Transatlanticism, 2003)
- `rb:2047000411` Ride – Vapour Trail (Nowhere, 1990)
- `rb:1038701741` Weezer – King of The World (The White Album, 2016)
- `rb:1775315641` U2 – So Cruel (Achtung Baby, 1991)
- `rb:749875987` Silver Jews – Punks in the Beerlight (Tanglewood Numbers, 2005)
- `rb:1778169327` Yard Act – We Make Hits (Where's My Utopia?, 2024)
