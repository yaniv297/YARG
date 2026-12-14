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

## Songs to rate (batch 1 of 2, 128 songs)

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
- `rb:200471490` The Replacements – Color Me Impressed (Hootenanny, 1983)
- `rb:1010141` The Clash – London Calling (London Calling, 1979)
- `rb:3023` Green Day – Basket Case (Dookie, 1994)
- `rb:1072300130` Mr. Bungle – Retrovertigo (California, 1999)
- `rb:1006158` The Doobie Brothers – Long Train Runnin' (The Captain and Me, 1973)
