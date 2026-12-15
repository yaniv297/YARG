# World catalogue draft: report

Generated 2026-12-15 by `build_world_catalogue.py`.

## Counts

- Library rows read: 5476 (db: 4465, db-override: 14, sample_songs.csv: 997)
- Library artists considered (3+ songs, top 300): 300
- Artists in the catalogue: **288**
- World songs: **3428** (popular 1749, known 773, deep cut 906)
- Songs with a year: 3412 (musicbrainz 3266, deezer_album 146)
- Excluded as library songs: **4054** (exact_key 3282, same_artist 116, other_artist 612, same_artist_prefix 44)
- Short generic titles shared with a library song by another artist (kept, logged): 1125
- Tracks dropped by cleaning: 18386
  - variant:live 7871, other_main_artist 2159, variant:demo 1715, short 1408, variant:remix 904, variant:alternate 514, variant:medley 392, variant:acoustic 348, not_a_song 251, variant:instrumental 238, variant:outtake 205, variant:session 191
- Artist review entries: 202 (search 186, alias_search 1, alias_id 3, unverified_no_library_overlap 10, merged_into 2); see `review/artist_review.csv`

## Artist mismatches and review

Not matched or not verified, so not in the catalogue (fix with `artist_aliases.json`):

- Wolf Alice (13 songs): unverified_no_library_overlap -> Wolf Alice; Deezer offered: Wolf Alice (id 4710481, fans 71822) ; The Last Dinner Party (id 209051757, fans 52167) ; Metric (id 956, fans 137854) ; Wet Leg (id 134334152, fans 64576) ; Sky
- Grey (9 songs): unverified_no_library_overlap -> Grey; Deezer offered: Grey (id 86338342, fans 22241) ; Chris Grey (id 11075898, fans 57859) ; Grey (id 371843, fans 18961) ; Grey (id 86337542, fans 9) ; The Grey (id 1587299, fans 4
- Aviv Guedj (6 songs): unverified_no_library_overlap -> Aviv Guedj; Deezer offered: Aviv Guedj (id 9049424, fans 290)
- Andrew Bird's Bowl of Fire (4 songs): unverified_no_library_overlap -> Andrew Bird's Bowl of Fire; Deezer offered: Andrew Bird's Bowl of Fire (id 638, fans 412)
- IDLES (4 songs): unverified_no_library_overlap -> IDLES; Deezer offered: IDLES (id 482539, fans 85966) ; The Idles (id 13326687, fans 28) ; Idles (id 74149572, fans 23) ; Viagra Boys (id 9652812, fans 42315) ; shame (id 11263136, fan
- Paul and Linda McCartney (4 songs): unverified_no_library_overlap -> Paul & Linda McCartney; Deezer offered: Paul McCartney (id 1446, fans 1815251) ; Wings (id 2709, fans 129477) ; Linda McCartney (id 211407, fans 46467) ; Paul & Linda McCartney (id 291847, fans 597)
- Wet Leg (4 songs): unverified_no_library_overlap -> Wet Leg; Deezer offered: Wet Leg (id 134334152, fans 64576) ; The Last Dinner Party (id 209051757, fans 52167) ; St. Vincent (id 14630, fans 97272) ; Wolf Alice (id 4710481, fans 71822)
- Yehu Yaron (4 songs): unverified_no_library_overlap -> Yehu Yaron; Deezer offered: Yehu Yaron (id 1461995, fans 620)
- Fontaines D.C. (3 songs): unverified_no_library_overlap -> Fontaines D.C.; Deezer offered: Fontaines D.C. (id 14175163, fans 150619) ; The Strokes (id 569, fans 1767132) ; Interpol (id 1652, fans 483946) ; Grian Chatten (id 49855362, fans 8049) ; Yard
- John Travolta / Olivia Newton-John (3 songs): unverified_no_library_overlap -> John Travolta, Olivia Newton-John; Deezer offered: Olivia Newton-John (id 5632, fans 214140) ; John Travolta (id 7906, fans 105861) ; James Newton Howard (id 6005, fans 392607) ; Olive Jones (id 213381147, fans 

## Examples

### The Beatles (library 156, Deezer songs 208, genre Rock, fans 8203152)

Kept: And I Love Her (popular, 1964); Love Me Do (known, 1962); The Long And Winding Road (known, 1970); Two Of Us (deep cut, 1970); Lady Madonna (deep cut, 1968); Rocky Raccoon (deep cut, 1967); I Feel Fine (deep cut, 1964); Dig A Pony (deep cut, 1970); Baby It's You (deep cut, 1963); Ask Me Why (deep cut, 1963); I'll Cry Instead (deep cut, 1964); When I Get Home (deep cut, 1964)

Excluded as library (151): Let It Be [exact_key]; Here Comes The Sun [exact_key]; Hey Jude [exact_key]; Come Together [exact_key]; Yesterday [exact_key]; Help! [exact_key]; Twist And Shout [exact_key]; While My Guitar Gently Weeps [exact_key]; Day Tripper [exact_key]; Now And Then [exact_key]; Something [exact_key]; Blackbird [exact_key]; Eleanor Rigby [exact_key]; Michelle [exact_key]; I Want You (She's So Heavy) [exact_key] ...

### Bruce Springsteen (library 79, Deezer songs 233, genre Rock, fans 1834550)

Kept: Secret Garden (popular, 1995); Nightshift (popular, 2022); The Ghost of Tom Joad (known, 1995); Streets of Minneapolis (known, 2026); Waitin' On A Sunny Day (known, 2002); Letter To You (known, 2020); Human Touch (known, 1992); Devils & Dust (deep cut, 2005); Tucson Train (deep cut, 2019); Turn Back the Hands of Time (deep cut, 2022); You Can Look (But You Better Not Touch) (deep cut, 1980); Reno (deep cut, 2005)

Excluded as library (67): Streets of Philadelphia [exact_key]; Dancing In the Dark [exact_key]; Born in the U.S.A. [exact_key]; I'm On Fire [exact_key]; The River [exact_key]; Hungry Heart [exact_key]; Santa Claus Is Comin' To Town [other_artist]; Glory Days [exact_key]; Tougher Than the Rest [exact_key]; A Rainy Night in Soho [other_artist]; Atlantic City [same_artist]; Born to Run [exact_key]; Badlands [exact_key]; My Hometown [exact_key]; Downbound Train [exact_key] ...

### Pavement (library 73, Deezer songs 152, genre Alternative, fans 61382)

Kept: 5-4=Unity (known, 1994); Hit the Plane Down (known, 1994); Old to Begin (known, 1997); Extradition (known, 1995); Type Slowly (known, 1997); Best Friends Arm (known, 1995); Speak, See, Remember (known, 1999); Westie Can Drum (deep cut, 2008); Roll with the Wind (deep cut, 1999); For Sale! The Preston School of Industry (deep cut, 2022); She Believes (deep cut, 1993); Hands Off The Bayou (deep cut, 2004)

Excluded as library (67): Harness Your Hopes [exact_key]; Cut Your Hair [exact_key]; Elevate Me Later [exact_key]; Gold Soundz [exact_key]; Grounded [exact_key]; Silence Kid [exact_key]; Shady Lane [same_artist]; Here [exact_key]; Range Life [exact_key]; In The Mouth A Desert [exact_key]; Spit on a Stranger [exact_key]; Stop Breathin [exact_key]; Major Leagues [exact_key]; You Are a Light [exact_key]; Unfair [exact_key] ...

### Radiohead (library 63, Deezer songs 140, genre Alternative, fans 4142614)

Kept: Spectre (known, 2015); House Of Cards (known, 2007); Videotape (known, 2007); Talk Show Host (known, 1996); Go Slowly (known, 2007); Daydreaming (known, 2016); True Love Waits (known, 2016); Lotus Flower (deep cut, 2011); Anyone Can Play Guitar (deep cut, 1993); Give Up The Ghost (deep cut, 2011); Vegetable (deep cut, 1993); Follow Me Around (deep cut, 2021)

Excluded as library (61): Creep [exact_key]; No Surprises [exact_key]; Karma Police [exact_key]; Let Down [exact_key]; Exit Music (For A Film) [exact_key]; Jigsaw Falling Into Place [exact_key]; Everything In Its Right Place [exact_key]; All I Need [exact_key]; Fake Plastic Trees [exact_key]; Paranoid Android [exact_key]; High and Dry [exact_key]; Nude [exact_key]; Street Spirit (Fade Out) [exact_key]; Reckoner [exact_key]; 15 Step [exact_key] ...

### The Cars (library 9, Deezer songs 81, genre Pop, fans 152899)

Kept: Heartbeat City (popular, 1984); Drive (popular, 1984); Shake It Up (popular, 1981); You Might Think (popular, 1984); Since You're Gone (popular, 1981); Touch and Go (popular, 1980); Hello Again (popular, 1984); Candy-O (known, 1979); Shoo Be Doo (known, 1979); Since I Held You (known, 1979); Lust for Kicks (deep cut, 1979); Everything You Say (deep cut, 1987)

Excluded as library (10): Just What I Needed [exact_key]; My Best Friend's Girl [exact_key]; Good Times Roll [exact_key]; All Mixed Up [exact_key]; You're All I've Got Tonight [exact_key]; Moving in Stereo [exact_key]; Bye Bye Love [exact_key]; Don't Cha Stop [exact_key]; I'm in Touch with Your World [exact_key]; Be My Baby [other_artist]

### Duran Duran (library 9, Deezer songs 116, genre Rock, fans 1299946)

Kept: The Reflex (popular, 1983); A Matter of Feeling (popular, 1986); The Wild Boys (popular, 1984); INVISIBLE (popular, 2021); The Chauffeur (popular, 1982); Notorious (popular, 1986); Too Late Marlene (popular, 1988); Last Chance on the Stairway (known, 1982); American Science (known, 1986); Of Crime and Passion (deep cut, 1983); Proposition (deep cut, 1986); Danceophobia (deep cut, 2015)

Excluded as library (13): Ordinary World [exact_key]; A View to a Kill [exact_key]; Save a Prayer [exact_key]; Rio [exact_key]; Come Undone [exact_key]; Hungry Like the Wolf [exact_key]; Girls On Film [exact_key]; Planet Earth [exact_key]; Lay Lady Lay [other_artist]; All She Wants Is [exact_key]; Friends Of Mine [other_artist]; Watching The Detectives [other_artist]; Only in Dreams [other_artist]

### Alice Cooper (library 4, Deezer songs 227, genre Rock, fans 715662)

Kept: I'm Eighteen (popular, 2015); Feed My Frankenstein (popular, 1991); Hey Stoopid (popular, 1991); Only My Heart Talkin' (popular, 1989); How You Gonna See Me Now (popular, 1978); House of Fire (popular, 1989); Ballad of Dwight Fry (popular, 2015); Freedom (known, 1987); Little By Little (deep cut, 1991); Grande Finale (deep cut, 2015); I Never Wrote Those Songs (deep cut, 1977); No Man's Land (deep cut, 2015)

Excluded as library (8): Poison [exact_key]; School's Out [exact_key]; No More Mr. Nice Guy [same_artist]; Be My Lover [exact_key]; Wish You Were Here [other_artist]; Rock & Roll [other_artist]; Give It Up [other_artist]; Wonderful World [other_artist]

### alt-J (library 4, Deezer songs 40, genre Alternative, fans 615426)

Kept: Matilda (popular, 2012); Taro (popular, 2012); Tessellate (popular, 2011); Hunger Of The Pine (popular, 2014); Dissolve Me (popular, 2012); Nara (popular, 2014); Deadcrush (popular, 2017); Ms (known, 2012); Warm Foothills (known, 2014); Bloodflood, Pt. 2 (known, 2014); Lovely Day (deep cut, 2014); Happier When You're Gone (deep cut, 2022)

Excluded as library (4): Breezeblocks [exact_key]; Something Good [exact_key]; Fitzpleasure [exact_key]; House of the Rising Sun [other_artist]

## Files

- `world_catalogue.draft.json`: the catalogue
- `review/excluded_library_matches.csv`: every track excluded as a library song, with the library row it matched
- `review/artist_review.csv`: artist name mismatches, unverified artists, merges
- `review/weak_title_collisions.csv`: short titles shared with another artist's library song (kept)
- `.cache/cleaning_dropped.csv`: every track the cleaning dropped and why (not committed)
