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

## Songs to rate (batch 1 of 7, 43 songs)

- `at:the killers|mr brightside` The Killers – Mr. Brightside (Hot Fuss, 2004)
- `rb:776798532` Pink Floyd – Comfortably Numb (The Wall, 1979)
- `at:ramones|blitzkrieg bop` Ramones – Blitzkrieg Bop
- `at:tokio hotel|monsoon` Tokio Hotel – Monsoon
- `rb:1005700135` Fountains of Wayne – Stacy's Mom (Welcome Interstate Managers, 2003)
- `rb:1019701595` John Lennon – (Just Like) Starting Over (Double Fantasy, 1980)
- `rb:1107900091` Peter Gabriel – Solsbury Hill (Peter Gabriel (Car), 1978)
- `rb:1710700074` Wipers – Window Shop for Love (Is This Real?, 1980)
- `rb:637549142` The Lonely Island – Finest Girl (Bin Laden Song) (Popstar: Never Stop Never Stopping, 2016)
- `at:james brown|get up i feel like being a sex machine pt 1` James Brown – Get Up (I Feel Like Being a) Sex Machine - Pt 1 (20 All-Time Greatest Hits, 1970)
- `rb:375538754` Miley Cyrus – The Climb (Hannah Montana: The Movie, 2009)
- `rb:1005870` The Psychedelic Furs – Love My Way (Forever Now, 1982)
- `rb:2066400700` Avenged Sevenfold – A Little Piece of Heaven (Avenged Sevenfold, 2007)
- `at:metallica|enter sandman` Metallica – Enter Sandman
- `rb:1682700547` Gram Parsons – $1000 Wedding (Grievous Angel, 1974)
- `rb:1186300068` The Cure – Close to Me (The Head on the Door, 1985)
- `rb:1010567` Kenny Loggins – Footloose (The Essential Kenny Loggins, 1984)
- `rb:486353019` Sunny Day Real Estate – Guitar and Video Games (How It Feels to Be Something On, 1998)
- `rb:1710700373` Sir Chloe – Michelle (Party Favors, 2020)
- `rb:1006187` T. Rex – Cosmic Dancer (Electric Warrior, 1971)
- `rb:501586293` Commodores – Easy (Commodores, 1977)
- `rb:197102100` Jeff Rosenstock – Festival Song (WORRY., 2016)
- `rb:1050200483` Rihanna – Umbrella (Good Girl Gone Bad, 2007)
- `at:judas priest|you ve got another thing comin` Judas Priest – You've Got Another Thing Comin'
- `rb:1010288` a-ha – Take on Me (Hunting High and Low, 1985)
- `rb:1005939` Snoop Dogg – Who Am I (What's My Name)? (Snoop Dogg Rock Band Re-Records, 2010)
- `rb:1010067` Bon Jovi – Livin' on a Prayer (RB3 version) (Greatest Hits, 1986)
- `rb:1000001204` The Lemon Twigs – Baby, Baby (Do Hollywood, 2016)
- `at:screaming trees|nearly lost you` Screaming Trees – Nearly Lost You (Sweet Oblivion, 1992)
- `at:iron maiden|run to the hills` Iron Maiden – Run to the Hills
- `rb:439860899` Camera Obscura – French Navy (My Maudlin Career, 2009)
- `rb:231788022` Fred Neil – The Dolphins (Fred Neil, 1966)
- `rb:1839600178` The Smiths – Sheila Take A Bow (Louder Than Bombs, 1987)
- `rb:130434954` Tom Waits – Goin' Out West (Bone Machine, 1992)
- `rb:719144703` Skeeter Davis – The End of the World (The End of the World, 1963)
- `rb:1000002321` Pulp – Common People (Different Class, 1995)
- `rb:1010324` Johnny Cash – Ring of Fire (RB3 version) (Ring of Fire: The Best of Johnny Cash, 1963)
- `rb:1682700747` The Zombies – Care of Cell 44 (Odessey and Oracle, 1968)
- `rb:1967100144` Ozzy Osbourne – Hellraiser (No More Tears, 1991)
- `rb:126715937` Pixies – Where Is My Mind? (Surfer Rosa, 1988)
- `rb:1005700151` Lustra – Scotty Doesn't Know (Eurotrip, 2004)
- `rb:17153853` ABBA – Dancing Queen (Arrival, 1976)
- `at:the who|baba o riley` The Who – Baba O'Riley (Who's Next, 1971)
