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

## Songs to rate (batch 5 of 7, 43 songs)

- `at:the killers|mr brightside` The Killers – Mr. Brightside (Hot Fuss, 2004)
- `rb:776798532` Pink Floyd – Comfortably Numb (The Wall, 1979)
- `at:ramones|blitzkrieg bop` Ramones – Blitzkrieg Bop
- `rb:1715400016` Devo – Mongoloid (Q: Are We Not Men? A: We Are Devo!, 1978)
- `rb:137132078` Purple Mountains – Darkness and Cold (Purple Mountains, 2019)
- `rb:533316114` The National – The System Only Dreams In Total Darkness (Sleep Well Beast, 2017)
- `rb:1047400648` Little Richard – Tutti Frutti (Here's Little Richard, 1957)
- `rb:1710700101` Minutemen – History Lesson, Pt. 2 (Double Nickels On The Dime, 1984)
- `rb:1006181` Bob Marley and the Wailers – No Woman No Cry (Legend, 1984)
- `at:spongebob squarepants|the best day ever` SpongeBob SquarePants – The Best Day Ever (SpongeBob's Greatest Hits, 2009)
- `rb:85621681` Madness – One Step Beyond (One Step Beyond..., 1979)
- `rb:463503176` Queens of the Stone Age – Monsters in the Parasol (Rated R, 2000)
- `rb:264404516` The Magnetic Fields – The Book of Love (69 Love Songs, 1999)
- `rb:1010429` Travie McCoy (ft. Bruno Mars) – Billionaire (Lazarus, 2010)
- `rb:249634551` Manic Street Preachers – Faster (The Holy Bible, 1994)
- `rb:1682700700` Nick Cave and the Bad Seeds – Jubilee Street (Push the Sky Away, 2013)
- `rb:1645306512` Twenty One Pilots – No Chances (Scaled and Icy, 2021)
- `at:stevie ray vaughan and double trouble|mary had a little lamb` Stevie Ray Vaughan and Double Trouble – Mary Had a Little Lamb (Texas Flood, 1983)
- `rb:896144761` Camel – Rhayader Goes to Town (The Snow Goose, 1975)
- `rb:446605428` Bruce Springsteen – Born to Run (Born To Run, 1975)
- `rb:1011700707` Dream Theater – A Change of Seasons (A Change of Seasons, 1995)
- `rb:1775392562` Gene Clark – No Other (No Other, 1974)
- `at:megadeth|holy wars the punishment due` Megadeth – Holy Wars... The Punishment Due (Rust in Peace, 1990)
- `rb:936435534` Pink Floyd – Money (Dark Side of the Moon, 1973)
- `rb:1710700268` Modest Mouse – Bukowski (Good News for People Who Love Bad News, 2004)
- `rb:1967100230` The Stone Roses – I Wanna Be Adored (The Stone Roses, 1989)
- `rb:1005774` Avenged Sevenfold – Bat Country (City of Evil, 2005)
- `rb:507722420` Fontaines D.C. – Jackie Down The Line (Skinty Fia, 2022)
- `rb:1006063` Spoon – I Turn My Camera On (Gimme Fiction, 2005)
- `rb:1873900022` The Microphones – I Want to Be Cold (The Glow Pt. 2, 2001)
- `rb:1710700368` Creedence Clearwater Revival – Ramble Tamble (Cosmo's Factory, 1970)
- `rb:1715400098` Neil Young – Cortez the Killer (Zuma, 1974)
- `rb:1965200116` Randy Newman – Short People (Little Criminals, 1977)
- `rb:879547368` Chris Isaak – Wicked Game (Heart Shaped World, 1989)
- `rb:313553106` Bauhaus – Dark Entries (In The Flat Field, 1980)
- `at:franz ferdinand|take me out` Franz Ferdinand – Take Me Out (Franz Ferdinand, 2004)
- `rb:110042403` Paul McCartney & Wings – Let 'Em In (Wings at the Speed of Sound, 1976)
- `rb:337822613` Bruce Springsteen – Bobby Jean (Born in the U.S.A., 1984)
- `rb:1011701078` Opeth – The Drapery Falls (Blackwater Park, 2001)
- `rb:123460068` Mitski – Washing Machine Heart (Be the Cowboy, 2018)
- `rb:509287598` Mac DeMarco – Chamber of Reflection (Salad Days, 2014)
- `rb:653502903` The Avett Brothers – No Hard Feelings (True Sadness, 2016)
- `rb:154018863` The Allman Brothers Band – Blue Sky (Yaniv Test) (Eat a Peach, 1972)
