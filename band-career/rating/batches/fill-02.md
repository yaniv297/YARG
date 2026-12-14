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
| `lyrical_emphasis` | Lyrical emphasis | How much the song is about its words, as opposed to its sound, riff or groove. Instrumentals = 0. | "Frankenstein" (The Edgar Winter Group) = 0 | "Subterranean Homesick Blues" (Bob Dylan) = 10 |
| `lyrical_depth` | Lyrical depth | How much meaning, imagery and ambiguity the lyrics carry. Instrumentals = 0. | "Da Da Da" (Trio) = 1 | "Famous Blue Raincoat" (Leonard Cohen) = 10 |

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
song_key,lyrical_emphasis,lyrical_depth,confidence,note
```

## Songs to rate (batch 2 of 2, 127 songs)

- `at:the killers|mr brightside` The Killers – Mr. Brightside (Hot Fuss, 2004)
- `rb:776798532` Pink Floyd – Comfortably Numb (The Wall, 1979)
- `at:ramones|blitzkrieg bop` Ramones – Blitzkrieg Bop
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
- `rb:1005600493` KC and the Sunshine Band – Give It Up (All in a Night's Work, 1982)
- `rb:953166201` AC/DC – Back in Black (Back in Black, 1980)
- `rb:1657300553` Shakira – Underneath Your Clothes (Laundry Service, 2001)
- `rb:1682700436` Hank Williams – Hey Good Lookin' (Memorial Album, 1953)
- `rb:1123300740` Rednex – Cotton Eye Joe (Sex and Violins, 1995)
- `rb:1129800224` The Shins – Simple Song (Port of Morrow, 2012)
- `rb:145686754` Gregory Alan Isakov – Amsterdam (The Weatherman, 2013)
- `rb:1010181` Linkin Park – Numb (Meteora, 2003)
- `rb:1026300152` Muse – Hyper Music (Origin of Symmetry, 2001)
