# Band Career scenes, for review

The game's scene file (Assets/StreamingAssets/BandCareer/scenes.json) in readable form, drafted by Claude. Regenerate with `python3 band-career/rating/scenes_report.py`. Every song here is from the 252 rated songs. A reference song only needs a rating, not a place in the library.

**How a scene judges a song (compatibility, not appeal):**
- 65%: how closely it resembles its **nearest** reference song, so one branch is enough.
- 35%: soft objections when it falls outside the scene's comfort ranges. Inside a range never adds anything, and crossover stays possible.
- 15%: a small genre nudge.
- **Openness** makes a scene broader (+) or choosier (−).

**Test on unseen songs:** each scene lists its top 8 **non-reference** songs, with the branch each matched.

## Indie & alternative  (openness +0, new-material appetite 0.7; likes 72 of 252 songs)

**Branches and reference songs**

- **slacker & lo-fi**: Pavement – Cut Your Hair; Pavement – Box Elder; Silver Jews – Punks in the Beerlight
- **jangle & indie pop**: The Smiths – There is a Light That Never Goes Out; Camera Obscura – French Navy; Real Estate – It's Real
- **shoegaze & dream pop**: Slowdive – Star Roving; Ride – Vapour Trail; Cocteau Twins – Heaven or Las Vegas
- **alternative rock**: Pixies – Where Is My Mind?; Blur – Song 2; The Breeders – When I Was A Painter
- **post-punk**: Joy Division – Love Will Tear Us Apart; The Psychedelic Furs – Love My Way; Fontaines D.C. – Jackie Down The Line
- **art rock**: Radiohead – Climbing Up the Walls; The Dismemberment Plan – The City
- **melancholic indie**: The National – The System Only Dreams In Total Darkness; Mitski – Washing Machine Heart; Death Cab for Cutie – The New Year
- **garage revival**: The Strokes – Last Nite; Arctic Monkeys – D is for Dangerous; Franz Ferdinand – Take Me Out
- **lo-fi songwriting**: The Microphones – I Want to Be Cold; Mac DeMarco – Chamber of Reflection

**Comfort ranges** (0–10; outside counts against a song): heaviness 0–7 (weight 0.5); technical_musicianship 0–7 (weight 0.5); complexity 2–7 (weight 0.4); accessibility 2–8 (weight 0.3); aggression 0–7 (weight 0.3); rawness 3–10 (weight 0.3)

**Genre nudges**: indierock +1, alternative +0.8, new_wave +0.6, emo +0.5, grunge +0.4, popdanceelectronic -0.2, prog -0.3, metal -0.5, numetal -0.5

**Top non-reference songs**: The Smiths – Sheila Take A Bow (slacker & lo-fi, +0.54); Screaming Females – Glass House (alternative rock, +0.48); The Cure – Close to Me (post-punk, +0.47); Sir Chloe – Michelle (melancholic indie, +0.46); They Might Be Giants – Experimental Film (post-punk, +0.43); Wilco – Heavy Metal Drummer (jangle & indie pop, +0.43); R.E.M. – Man-Sized Wreath (slacker & lo-fi, +0.42); Modern Baseball – The Weekend (slacker & lo-fi, +0.40)

**Least liked**: Darude – Sandstorm (-0.59); James Brown – Get Up (I Feel Like Being a) Sex Machine - Pt 1 (-0.59); Avenged Sevenfold – A Little Piece of Heaven (-0.60); Iron Maiden – Rime of the Ancient Mariner (-0.72)

## Rock  (openness +0.1, new-material appetite 0.35; likes 73 of 252 songs)

**Branches and reference songs**

- **classic hard rock**: AC/DC – Back in Black; Led Zeppelin – Whole Lotta Love (Vault Edition); Cream – Sunshine Of Your Love
- **heartland**: Bruce Springsteen – Born to Run; The Gaslight Anthem – Blue Dahlia
- **arena anthems**: Bon Jovi – Livin' on a Prayer (RB3 version); Queen – Don't Stop Me Now; The Killers – Mr. Brightside
- **modern riff rock**: The White Stripes – Seven Nation Army; Royal Blood – Boilermaker; Queens of the Stone Age – Monsters in the Parasol
- **grunge & 90s rock**: Soundgarden – Black Hole Sun; Pearl Jam – Black; Screaming Trees – Nearly Lost You
- **classic rock songwriting**: The Who – Baba O'Riley; Neil Young – Cortez the Killer
- **southern & boogie**: Creedence Clearwater Revival – Ramble Tamble; The Doobie Brothers – Long Train Runnin'; 38 Special – Hold On Loosely
- **glam**: T. Rex – Cosmic Dancer; Elton John – Saturday Night's Alright for Fighting

**Comfort ranges** (0–10; outside counts against a song): energy 5–10 (weight 0.6); heaviness 3–9 (weight 0.4); groove 5–10 (weight 0.4); experimentalism 0–6 (weight 0.4); intimacy 0–6 (weight 0.2)

**Genre nudges**: rock +1, classicrock +1, southernrock +0.8, glam +0.7, grunge +0.6, blues +0.5, poprock +0.4, alternative +0.3, country -0.2, popdanceelectronic -0.6

**Top non-reference songs**: Weezer – King of The World (heartland, +0.60); The Shins – Simple Song (arena anthems, +0.52); Death from Above 1979 – Black History Month (modern riff rock, +0.51); Loverboy – Working for the Weekend (southern & boogie, +0.48); Bruce Springsteen – Bobby Jean (arena anthems, +0.48); Suede – She (grunge & 90s rock, +0.47); Young the Giant – My Body (southern & boogie, +0.45); Good Charlotte – The Anthem (glam, +0.43)

**Least liked**: Eduard Anatolyevich Jil – Ya Ochen' Rad, Ved' ya, Nakonets, Vozvrashchayus' Domoy (-0.53); Nicholas Britell – Succession (Main Title Theme) (-0.57); Skeeter Davis – The End of the World (-0.67); Darude – Sandstorm (-0.68)

## Pop  (openness +0.15, new-material appetite 0.3; likes 97 of 252 songs)

**Branches and reference songs**

- **disco & dance**: ABBA – Dancing Queen; Bee Gees – Stayin' Alive; KC and the Sunshine Band – Give It Up
- **synth pop**: a-ha – Take on Me; Depeche Mode – Shake The Disease
- **modern pop**: Rihanna – Umbrella; Lorde – Royals; Billie Eilish – bad guy
- **soul & motown pop**: The Jackson 5 – ABC; Stevie Wonder – Superstition; Sam Cooke – Cupid
- **power pop**: Fountains of Wayne – Stacy's Mom; The Pretenders – Brass In Pocket
- **big ballads**: Robbie Williams – Angels; Roy Orbison – In Dreams
- **britpop**: Pulp – Common People
- **funk pop**: Prince and The Revolution – Kiss; Bruno Mars – Locked Out of Heaven

**Comfort ranges** (0–10; outside counts against a song): catchiness 6–10 (weight 0.8); accessibility 6–10 (weight 0.8); heaviness 0–5 (weight 0.5); aggression 0–4 (weight 0.5); experimentalism 0–5 (weight 0.5); complexity 0–6 (weight 0.3)

**Genre nudges**: popdanceelectronic +1, pop +1, poprock +0.8, rbsoulfunk +0.6, new_wave +0.5, urban +0.5, latin +0.5, novelty +0.4, punk -0.4, prog -0.6, metal -1

**Top non-reference songs**: Electric Light Orchestra – Last Train to London (disco & dance, +0.63); Kenny Loggins – Footloose (funk pop, +0.61); Ben Lee – Catch My Disease (power pop, +0.56); Loverboy – Working for the Weekend (modern pop, +0.55); Shakira – Underneath Your Clothes (big ballads, +0.53); Bill Medley and Jennifer Warnes – (I've Had) The Time of My Life (funk pop, +0.50); WAR – Low Rider (disco & dance, +0.48); Rednex – Cotton Eye Joe (funk pop, +0.48)

**Least liked**: Nicholas Britell – Succession (Main Title Theme) (-0.56); Avenged Sevenfold – A Little Piece of Heaven (-0.68); Violent Femmes – Never Tell (-0.76); Iron Maiden – Rime of the Ancient Mariner (-0.89)

## Punk  (openness -0.1, new-material appetite 0.6; likes 45 of 252 songs)

**Branches and reference songs**

- **77 punk**: Ramones – Blitzkrieg Bop; The Clash – London Calling; The Buzzcocks – Ever Fallen In Love (Original Version)
- **pop punk**: Green Day – Basket Case; Blink-182 – All the Small Things
- **us underground**: Minutemen – History Lesson, Pt. 2; X – I Must Not Think Bad Thoughts; Wipers – Window Shop for Love
- **proto-punk & garage**: The Stooges – I Wanna Be Your Dog; The Undertones – Teenage Kicks
- **goth & post-punk**: Bauhaus – Dark Entries
- **modern uk punk**: IDLES – Grounds; Yard Act – We Make Hits; mclusky – Day of the Deadringers
- **college & modern punk**: The Replacements – Color Me Impressed; The Interrupters – She's Kerosene; Jeff Rosenstock – Festival Song

**Comfort ranges** (0–10; outside counts against a song): energy 6–10 (weight 0.7); rawness 5–10 (weight 0.6); complexity 0–5 (weight 0.6); technical_musicianship 0–6 (weight 0.5); dynamics 0–6 (weight 0.2); atmosphere 0–6 (weight 0.2)

**Genre nudges**: punk +1, emo +0.5, grunge +0.4, new_wave +0.3, popdanceelectronic -0.4, classical -0.6, prog -1

**Top non-reference songs**: The Clash – Death or Glory (college & modern punk, +0.44); Modern Baseball – The Weekend (college & modern punk, +0.37); Death from Above 1979 – Black History Month (us underground, +0.35); Weezer – King of The World (college & modern punk, +0.32); Good Charlotte – The Anthem (college & modern punk, +0.32); R.E.M. – Man-Sized Wreath (college & modern punk, +0.32); The Smiths – Sheila Take A Bow (college & modern punk, +0.32); Elvis Costello – Beyond Belief (us underground, +0.28)

**Least liked**: Iron Maiden – Rime of the Ancient Mariner (-0.68); John Barry Orchestra – James Bond Theme (-0.73); Darude – Sandstorm (-0.74); Nicholas Britell – Succession (Main Title Theme) (-0.82)

## Metal  (openness -0.2, new-material appetite 0.45; likes 30 of 252 songs)

**Branches and reference songs**

- **classic heavy metal**: Iron Maiden – Run to the Hills; Judas Priest – You've Got Another Thing Comin'; Black Sabbath – Paranoid
- **thrash & speed**: Megadeth – Holy Wars... The Punishment Due; Metallica – Enter Sandman; Motörhead – Ace of Spades '08
- **groove & sludge**: Pantera – Floods; Alice in Chains – Them Bones
- **nu & alt metal**: System of a Down – Chop Suey; Linkin Park – Numb; Evanescence – Bring Me to Life
- **modern heavy**: Avenged Sevenfold – Bat Country
- **extreme & progressive**: Meshuggah – ObZen; Opeth – The Drapery Falls; Symphony X – The Divine Wings of Tragedy
- **weird metal**: Nekrogoblikon – No One Survives; Mr. Bungle – Retrovertigo

**Comfort ranges** (0–10; outside counts against a song): heaviness 7–10 (weight 0.9); aggression 5–10 (weight 0.6); energy 6–10 (weight 0.5); playfulness 0–5 (weight 0.2); intimacy 0–5 (weight 0.3)

**Genre nudges**: metal +1, numetal +0.8, grunge +0.3, prog +0.2, rbsoulfunk -0.6, country -0.8, popdanceelectronic -1, pop -1

**Top non-reference songs**: Guns N' Roses – Live and Let Die (modern heavy, +0.43); Ozzy Osbourne – Hellraiser (classic heavy metal, +0.43); Iron Maiden – Rime of the Ancient Mariner (extreme & progressive, +0.38); Twisted Sister – We're Not Gonna Take It (classic heavy metal, +0.27); Muse – Hyper Music (modern heavy, +0.25); Europe – The Final Countdown (classic heavy metal, +0.19); Manic Street Preachers – Faster (groove & sludge, +0.16); Death from Above 1979 – Black History Month (groove & sludge, +0.16)

**Least liked**: Darude – Sandstorm (-0.86); Hank Williams – Hey Good Lookin' (-0.86); Paul McCartney – Junk (-0.88); Los del Río – Macarena (-0.96)

## Folk & singer-songwriter  (openness +0, new-material appetite 0.55; likes 65 of 252 songs)

**Branches and reference songs**

- **troubadours**: Neil Young – Heart of Gold; Simon & Garfunkel – Mrs. Robinson
- **country & americana**: Gram Parsons – $1000 Wedding; Johnny Cash – Ring of Fire (RB3 version); Dolly Parton – Jolene
- **cosmic 70s songwriters**: Judee Sill – There's a Rugged Road; Gene Clark – No Other; Fred Neil – The Dolphins
- **dark songwriters**: Leonard Cohen – Hallelujah; Nick Cave and the Bad Seeds – Jubilee Street; The Handsome Family – Far from Any Road
- **wry storytellers**: John Prine – Speed of the Sound of Loneliness; Randy Newman – Short People; Loudon Wainwright III – The Swimming Song
- **modern indie folk**: Gregory Alan Isakov – Amsterdam; The Avett Brothers – No Hard Feelings; Purple Mountains – Darkness and Cold
- **chamber folk**: The Magnetic Fields – The Book of Love; Andrew Bird – Fake Palindromes

**Comfort ranges** (0–10; outside counts against a song): heaviness 0–4 (weight 0.8); aggression 0–4 (weight 0.6); intimacy 5–10 (weight 0.6); lyrical_depth 5–10 (weight 0.6); lyrical_emphasis 5–10 (weight 0.5); danceability 0–6 (weight 0.2)

**Genre nudges**: country +0.8, world +0.4, inspirational +0.3, indierock +0.2, punk -0.4, popdanceelectronic -0.6, metal -1, numetal -1

**Top non-reference songs**: The Beatles – Girl (wry storytellers, +0.41); U2 – So Cruel (modern indie folk, +0.41); Fountains of Wayne – Valley Winter Song (wry storytellers, +0.38); Modest Mouse – Bukowski (dark songwriters, +0.37); Blondie – In the Flesh (troubadours, +0.35); They Might Be Giants – Experimental Film (troubadours, +0.33); Hank Williams – Hey Good Lookin' (wry storytellers, +0.33); Pulp – Acrylic Afternoons (chamber folk, +0.33)

**Least liked**: Nicholas Britell – Succession (Main Title Theme) (-0.72); Iron Maiden – Rime of the Ancient Mariner (-0.73); John Barry Orchestra – James Bond Theme (-0.84); Darude – Sandstorm (-0.94)

## Prog  (openness -0.15, new-material appetite 0.65; likes 31 of 252 songs)

**Branches and reference songs**

- **symphonic prog**: Yes – Heart of the Sunrise; Genesis – Firth of Fifth; Camel – Rhayader Goes to Town
- **dark 70s prog**: King Crimson – 21st Century Schizoid Man; King Crimson – Starless
- **space rock**: Pink Floyd – Comfortably Numb; Pink Floyd – Money; The Alan Parsons Project – Time
- **prog pop**: Supertramp – The Logical Song; Kansas – Carry On Wayward Son; Peter Gabriel – Solsbury Hill
- **prog metal**: Dream Theater – A Change of Seasons; Tool – Schism
- **avant & fusion**: Magma – K.A I; The Mars Volta – Son et Lumiere/Inertiatic ESP; Snarky Puppy – Lingus; Jeff Beck – Scatterbrain
- **prog rock**: Rush – Tom Sawyer; Jethro Tull – Aqualung; Grey – Medusa

**Comfort ranges** (0–10; outside counts against a song): complexity 6–10 (weight 0.8); technical_musicianship 6–10 (weight 0.6); dynamics 6–10 (weight 0.4); experimentalism 4–10 (weight 0.4); rawness 0–6 (weight 0.2)

**Genre nudges**: prog +1, fusion +0.8, jazz +0.5, classical +0.5, metal +0.1, popdanceelectronic -0.4, novelty -0.5, punk -0.6

**Top non-reference songs**: Iron Maiden – Rime of the Ancient Mariner (symphonic prog, +0.33); The The – This Is the Day (prog pop, +0.32); Arcade Fire – Put Your Money On Me (prog pop, +0.28); Frank Sinatra – Fly Me to the Moon (In Other Words) (prog pop, +0.24); Guns N' Roses – Live and Let Die (prog pop, +0.23); Commodores – Easy (prog pop, +0.22); James Bond – Skyfall (space rock, +0.20); The Shins – Simple Song (prog pop, +0.19)

**Least liked**: Bob Dylan – Highway 61 Revisited (-0.72); Lustra – Scotty Doesn't Know (-0.73); Darude – Sandstorm (-0.82); Los del Río – Macarena (-0.93)

