"""Generate the US draft city files. Run: python3 gen_us.py <cities dir>"""
import json
import os
import sys

OUT = sys.argv[1]
LONDON = {"indie": 60000, "rock": 80000, "pop": 120000, "punk": 25000, "metal": 35000, "folk": 20000, "prog": 12000}
ORDER = ["indie", "rock", "pop", "punk", "metal", "folk", "prog"]
NOTE = ("DRAFT, not loaded by the game. Real venues; capacities are approximate standing capacities (seated for halls "
        "and theatres). Each venue has a status: 'open', 'closed, historic' (a venue that made the city's scene, kept on "
        "purpose and bookable; 'closed' gives the year) or 'unconfirmed' (real, but current status not confirmed). "
        "sceneAudience = the city's gig-goers per scene, a placeholder estimate (metro size x gig-going x scene strength, "
        "scaled from London). Fees, slots and lead days by tier unless a venue overrides them. All values provisional.")


def rnd(x):
    step = 1000 if x > 20000 else 500
    return max(500, int(round(x / step)) * step)


def audience(metro, gg, strength):
    return {s: rnd(LONDON[s] * metro / 14.0 * gg * strength[s]) for s in ORDER}


def S(text):
    p = text.split()
    d = {p[i]: float(p[i + 1]) for i in range(0, len(p), 2)}
    assert abs(sum(d.values()) - 1) < 0.001, text
    return d


def V(id_, name, area, cap, scenes, status="open", closed=None):
    v = {"id": id_, "name": name, "area": area, "capacity": cap, "status": status}
    if closed:
        v["closed"] = closed
    v["scenes"] = S(scenes)
    return v


def H(id_, name, area, cap, scenes, year):
    return V(id_, name, area, cap, scenes, "closed, historic", str(year))


def st(indie, rock, pop, punk, metal, folk, prog):
    return dict(zip(ORDER, [indie, rock, pop, punk, metal, folk, prog]))


CITIES = []


def city(id_, name, region, lat, lon, metro, gg, strength, venues):
    CITIES.append((id_, name, region, lat, lon, metro, gg, strength, venues))


# ---------------------------------------------------------------- Nashville
city("nashville", "Nashville", "US South", 36.1627, -86.7816, 2.1, 1.0, st(0.9, 1.3, 1.1, 0.6, 0.7, 2.5, 0.8), [
    V("bluebird-cafe", "The Bluebird Cafe", "Green Hills", 90, "folk .8 pop .2"),
    V("rudys-jazz-room", "Rudy's Jazz Room", "Midtown", 100, "prog .9 folk .1"),
    V("springwater-supper-club", "Springwater Supper Club & Lounge", "West End (by Centennial Park)", 150, "punk .4 indie .3 rock .3"),
    V("the-end-nashville", "The End", "Elliston Place", 150, "rock .4 punk .3 metal .3"),
    V("drkmttr", "DRKMTTR", "East Nashville (Dickerson Pike)", 150, "punk .4 metal .4 indie .2"),
    V("roberts-western-world", "Robert's Western World", "Lower Broadway", 150, "folk .8 rock .2"),
    V("the-basement-nashville", "The Basement", "8th Avenue South", 150, "indie .4 rock .4 folk .2"),
    V("station-inn", "The Station Inn", "The Gulch", 175, "folk .9 prog .1"),
    V("the-5-spot", "The 5 Spot", "East Nashville (Five Points)", 200, "folk .4 rock .3 indie .3"),
    V("third-man-blue-room", "The Blue Room at Third Man Records", "SoBro (7th Avenue South)", 250, "rock .5 indie .3 punk .2"),
    V("basement-east", "The Basement East", "East Nashville", 400, "rock .4 indie .4 punk .2"),
    V("exit-in", "Exit/In", "Elliston Place", 500, "rock .4 indie .3 punk .3"),
    V("3rd-and-lindsley", "3rd & Lindsley", "SoBro", 600, "folk .5 rock .4 pop .1"),
    V("the-mil-nashville", "The Mil (formerly Mercy Lounge)", "Cannery Hall (8th Avenue South)", 625, "indie .5 rock .3 pop .2"),
    V("brooklyn-bowl-nashville", "Brooklyn Bowl Nashville", "Germantown", 1200, "rock .4 folk .3 pop .3"),
    V("cannery-hall-mainstage", "Cannery Hall Mainstage (formerly Cannery Ballroom)", "Cannery Hall (8th Avenue South)", 1275, "rock .4 indie .3 pop .3"),
    V("marathon-music-works", "Marathon Music Works", "Marathon Village", 1500, "rock .3 indie .3 pop .2 metal .2"),
    V("war-memorial-auditorium", "War Memorial Auditorium", "Downtown (Capitol Hill)", 2000, "rock .4 pop .3 indie .3"),
    V("ryman-auditorium", "Ryman Auditorium", "Downtown (5th Avenue North)", 2362, "folk .5 rock .3 pop .2"),
    V("grand-ole-opry-house", "Grand Ole Opry House", "Music Valley (Opryland)", 4400, "folk .6 pop .4"),
])

# ---------------------------------------------------------------- Chicago
city("chicago", "Chicago", "US Midwest", 41.8781, -87.6298, 9.4, 0.95, st(1.2, 1.1, 1.0, 1.4, 1.0, 1.0, 1.3), [
    V("green-mill", "Green Mill Cocktail Lounge", "Uptown", 140, "prog .9 folk .1"),
    V("rosas-lounge", "Rosa's Lounge", "Logan Square", 150, "folk .5 rock .4 prog .1"),
    V("the-hideout", "The Hideout", "Goose Island", 150, "indie .4 folk .4 punk .2"),
    V("schubas", "Schubas Tavern", "Lakeview", 165, "indie .4 folk .4 pop .2"),
    V("jazz-showcase", "Jazz Showcase", "Printer's Row", 170, "prog .9 pop .1"),
    H("checkerboard-lounge", "Checkerboard Lounge (43rd Street)", "Bronzeville", 200, "folk .5 rock .5", 2003),
    V("beat-kitchen", "Beat Kitchen", "Roscoe Village", 250, "punk .4 rock .3 indie .3"),
    V("fireside-bowl", "Fireside Bowl", "Logan Square", 300, "punk .8 indie .2"),
    H("lounge-ax", "Lounge Ax", "Lincoln Park", 300, "indie .6 punk .3 rock .1", 2000),
    V("cobra-lounge", "Cobra Lounge", "West Town (Ashland Avenue)", 350, "metal .5 punk .4 rock .1"),
    V("empty-bottle", "Empty Bottle", "Ukrainian Village", 400, "indie .5 punk .3 rock .2"),
    V("kingston-mines", "Kingston Mines", "Lincoln Park", 400, "folk .5 rock .5"),
    V("reggies-rock-club", "Reggies Rock Club", "South Loop", 400, "punk .5 metal .3 rock .2"),
    V("subterranean-chicago", "Subterranean", "Wicker Park", 400, "indie .5 pop .3 punk .2"),
    V("old-town-school", "Old Town School of Folk Music (Maurer Hall)", "Lincoln Square", 425, "folk .8 prog .2"),
    V("buddy-guys-legends", "Buddy Guy's Legends", "South Loop", 500, "rock .5 folk .5"),
    V("lincoln-hall", "Lincoln Hall", "Lincoln Park", 500, "indie .6 pop .2 folk .2"),
    H("double-door", "Double Door", "Wicker Park", 500, "rock .4 indie .3 punk .3", 2017),
    V("bottom-lounge", "Bottom Lounge", "West Loop", 700, "punk .4 metal .3 rock .3"),
    V("thalia-hall", "Thalia Hall", "Pilsen", 800, "indie .5 rock .3 folk .2"),
    V("metro-chicago", "Metro", "Wrigleyville", 1100, "rock .4 indie .3 punk .3"),
    V("house-of-blues-chicago", "House of Blues Chicago", "River North", 1300, "rock .4 metal .3 pop .3"),
    V("vic-theatre", "The Vic Theatre", "Lakeview", 1400, "rock .4 indie .4 pop .2"),
    V("riviera-theatre", "Riviera Theatre", "Uptown", 2500, "metal .4 rock .4 punk .2"),
    V("salt-shed", "The Salt Shed (indoor)", "Goose Island", 3600, "indie .4 rock .3 pop .3"),
    V("chicago-theatre", "The Chicago Theatre", "The Loop", 3600, "pop .4 folk .3 prog .3"),
    V("aragon-ballroom", "Aragon Ballroom", "Uptown", 4500, "metal .4 rock .3 pop .3"),
])

# ---------------------------------------------------------------- Austin
city("austin", "Austin", "US South", 30.2672, -97.7431, 2.5, 1.05, st(1.3, 1.3, 0.9, 1.2, 1.1, 1.5, 1.0), [
    V("elephant-room", "Elephant Room", "Downtown (Congress Avenue)", 100, "prog .9 folk .1"),
    V("hole-in-the-wall-atx", "Hole in the Wall", "The Drag (Guadalupe Street)", 120, "indie .4 rock .3 punk .3"),
    V("cactus-cafe", "Cactus Cafe", "UT campus", 150, "folk .9 indie .1"),
    V("white-horse-atx", "The White Horse", "East Austin", 150, "folk .7 rock .3"),
    H("rauls-austin", "Raul's", "The Drag (Guadalupe Street)", 200, "punk .8 rock .2", 1981),
    V("c-boys", "C-Boy's Heart & Soul", "South Congress", 200, "folk .5 rock .3 prog .2"),
    V("continental-club-atx", "The Continental Club", "South Congress", 300, "rock .5 folk .4 pop .1"),
    V("hotel-vegas", "Hotel Vegas", "East 6th Street", 300, "punk .4 indie .4 rock .2"),
    V("lost-well", "The Lost Well", "East Austin (Airport Boulevard)", 300, "metal .7 punk .3"),
    V("cheer-up-charlies", "Cheer Up Charlies", "Red River", 300, "indie .5 pop .4 punk .1"),
    V("the-parish-atx", "The Parish", "6th Street", 450, "indie .5 pop .3 rock .2"),
    V("antones", "Antone's Nightclub", "Downtown (5th Street)", 500, "rock .5 folk .4 prog .1"),
    V("broken-spoke", "Broken Spoke", "South Lamar", 500, "folk .8 rock .2"),
    V("mohawk-atx", "Mohawk (outdoor stage)", "Red River", 900, "indie .4 punk .3 rock .3"),
    V("scoot-inn", "Scoot Inn", "East Austin", 1000, "indie .4 rock .3 punk .3"),
    H("liberty-lunch", "Liberty Lunch", "Warehouse District (2nd Street)", 1100, "rock .4 indie .3 punk .3", 1999),
    V("paramount-theatre-austin", "Paramount Theatre", "Congress Avenue", 1270, "folk .4 pop .3 prog .3"),
    H("armadillo-world-hq", "Armadillo World Headquarters", "South Austin (Barton Springs Road)", 1500, "folk .4 rock .4 prog .2", 1980),
    V("emos-austin", "Emo's", "East Riverside", 1700, "punk .4 metal .3 indie .3"),
    V("stubbs", "Stubb's Waller Creek Amphitheater", "Red River", 2200, "rock .4 indie .3 folk .3"),
    V("acl-live-moody", "ACL Live at the Moody Theater", "2nd Street District", 2750, "rock .4 folk .3 pop .3"),
])

# ---------------------------------------------------------------- Seattle
city("seattle", "Seattle", "US West Coast", 47.6062, -122.3321, 4.1, 0.95, st(1.4, 1.3, 0.8, 1.2, 1.4, 1.0, 0.9), [
    V("kraken-bar", "The Kraken Bar & Lounge", "Roosevelt", 100, "punk .5 metal .4 rock .1"),
    V("royal-room", "The Royal Room", "Columbia City", 150, "prog .6 folk .4"),
    V("conor-byrne-pub", "Conor Byrne Pub", "Ballard", 150, "folk .5 indie .3 rock .2"),
    V("clock-out-lounge", "Clock-Out Lounge", "Beacon Hill", 200, "indie .4 punk .3 rock .3"),
    V("sunset-tavern", "Sunset Tavern", "Ballard", 200, "indie .5 rock .3 punk .2"),
    V("substation-seattle", "Substation", "Fremont (NW 45th Street)", 200, "metal .5 punk .4 rock .1"),
    V("barboza", "Barboza", "Capitol Hill", 200, "indie .5 pop .3 punk .2"),
    V("central-saloon", "Central Saloon", "Pioneer Square", 200, "rock .5 metal .3 punk .2", "unconfirmed"),
    V("chop-suey", "Chop Suey", "Capitol Hill", 300, "punk .4 metal .3 indie .3"),
    H("ok-hotel", "OK Hotel", "Pioneer Square", 300, "rock .5 punk .3 indie .2", 2001),
    V("vera-project", "The Vera Project", "Seattle Center", 300, "punk .5 indie .4 pop .1"),
    V("jazz-alley", "Dimitriou's Jazz Alley", "Belltown", 350, "prog .8 pop .2"),
    V("tractor-tavern", "Tractor Tavern", "Ballard", 400, "folk .6 rock .3 indie .1"),
    V("neumos", "Neumos", "Capitol Hill", 650, "indie .5 pop .3 rock .2"),
    V("the-crocodile", "The Crocodile", "Belltown", 750, "rock .4 indie .4 metal .2"),
    V("el-corazon", "El Corazón (the old Off Ramp Café)", "Eastlake", 800, "metal .5 punk .4 rock .1"),
    V("neptune-theatre", "Neptune Theatre", "University District", 1000, "indie .4 pop .3 folk .3"),
    V("showbox-seattle", "The Showbox", "Pike Place", 1100, "rock .4 indie .3 pop .3"),
    V("showbox-sodo", "Showbox SoDo", "SoDo", 1800, "metal .4 rock .3 pop .3"),
    V("moore-theatre", "The Moore Theatre", "Belltown", 1800, "rock .4 folk .3 prog .3"),
    V("paramount-theatre-seattle", "Paramount Theatre", "Downtown", 2800, "rock .4 pop .3 indie .3"),
])

# ---------------------------------------------------------------- Boston
city("boston", "Boston", "US Northeast", 42.3601, -71.0589, 4.9, 0.95, st(1.2, 1.1, 0.9, 1.3, 1.0, 1.3, 1.1), [
    V("wallys-cafe", "Wally's Café Jazz Club", "South End", 80, "prog .9 folk .1"),
    V("midway-cafe", "Midway Café", "Jamaica Plain", 99, "punk .6 rock .3 indie .1"),
    V("club-passim", "Club Passim", "Harvard Square (Cambridge)", 100, "folk .9 indie .1"),
    V("lizard-lounge", "Lizard Lounge", "Cambridge (Mass Ave)", 100, "folk .4 indie .4 rock .2"),
    V("obriens-pub", "O'Brien's Pub", "Allston", 100, "punk .5 metal .4 rock .1"),
    V("cantab-lounge", "The Cantab Lounge", "Central Square (Cambridge)", 150, "folk .6 rock .3 prog .1"),
    V("middle-east-upstairs", "The Middle East (Upstairs)", "Central Square (Cambridge)", 190, "indie .4 punk .4 metal .2"),
    H("great-scott", "Great Scott", "Allston", 240, "indie .5 punk .3 rock .2", 2020),
    H("the-rathskeller", "The Rathskeller (The Rat)", "Kenmore Square", 250, "punk .7 rock .3", 1997),
    V("brighton-music-hall", "Brighton Music Hall", "Allston", 476, "indie .5 punk .3 rock .2"),
    V("the-sinclair", "The Sinclair", "Harvard Square (Cambridge)", 525, "indie .5 folk .3 pop .2"),
    V("middle-east-downstairs", "The Middle East (Downstairs)", "Central Square (Cambridge)", 575, "punk .4 metal .4 rock .2"),
    V("paradise-rock-club", "Paradise Rock Club", "Allston (Commonwealth Avenue)", 933, "rock .5 indie .3 pop .2"),
    V("royale-boston", "Royale", "Theatre District", 1200, "pop .5 indie .3 rock .2"),
    V("berklee-performance-center", "Berklee Performance Center", "Back Bay", 1215, "prog .7 folk .2 pop .1"),
    H("the-channel-boston", "The Channel", "Fort Point", 1700, "punk .4 metal .3 rock .3", 1991),
    V("house-of-blues-boston", "House of Blues Boston", "Fenway", 2425, "rock .4 metal .3 pop .3"),
    V("orpheum-boston", "Orpheum Theatre", "Downtown Crossing", 2700, "rock .4 indie .3 folk .3"),
    V("roadrunner-boston", "Roadrunner", "Brighton (Boston Landing)", 3500, "indie .4 rock .3 punk .3"),
    V("mgm-music-hall", "MGM Music Hall at Fenway", "Fenway", 5000, "rock .4 pop .4 metal .2"),
])

# ---------------------------------------------------------------- Philadelphia
city("philadelphia", "Philadelphia", "US Northeast", 39.9526, -75.1652, 6.3, 0.85, st(1.2, 1.1, 1.0, 1.2, 0.9, 1.1, 1.0), [
    V("chris-jazz-cafe", "Chris' Jazz Café", "Center City (Sansom Street)", 125, "prog .9 pop .1"),
    V("ortliebs", "Ortlieb's", "Northern Liberties", 150, "prog .4 indie .3 punk .3"),
    V("kung-fu-necktie", "Kung Fu Necktie", "Fishtown", 150, "punk .4 metal .4 indie .2"),
    V("milkboy-philly", "MilkBoy", "Center City (Chestnut Street)", 200, "indie .4 folk .3 pop .3"),
    V("johnny-brendas", "Johnny Brenda's", "Fishtown", 250, "indie .6 rock .2 folk .2"),
    H("the-main-point", "The Main Point", "Bryn Mawr", 250, "folk .7 rock .3", 1981),
    V("first-unitarian-church", "First Unitarian Church (R5 shows)", "Rittenhouse", 350, "punk .7 indie .2 metal .1", "unconfirmed"),
    V("the-foundry-philly", "The Foundry", "Fishtown (inside the Fillmore)", 450, "indie .4 punk .3 pop .3"),
    V("ardmore-music-hall", "Ardmore Music Hall", "Ardmore", 600, "rock .4 folk .4 prog .2"),
    V("underground-arts", "Underground Arts", "Callowhill", 650, "metal .4 punk .4 indie .2"),
    H("world-cafe-live", "World Cafe Live (World Stage)", "University City", 650, "folk .5 indie .3 pop .2", 2026),
    V("tla-philly", "Theatre of Living Arts (TLA)", "South Street", 1000, "punk .4 rock .3 metal .3"),
    V("union-transfer", "Union Transfer", "Callowhill", 1200, "indie .5 punk .3 rock .2"),
    H("the-trocadero", "The Trocadero Theatre", "Chinatown", 1200, "punk .4 metal .4 indie .2", 2019),
    V("fillmore-philadelphia", "The Fillmore Philadelphia", "Fishtown", 2500, "rock .4 indie .3 pop .3"),
    V("franklin-music-hall", "Franklin Music Hall (formerly Electric Factory)", "Callowhill (7th Street)", 3000, "rock .4 metal .3 punk .3"),
    V("tower-theater", "Tower Theater", "Upper Darby", 3100, "rock .4 prog .3 folk .3"),
    V("the-met-philadelphia", "The Met Philadelphia", "North Broad Street", 3500, "pop .5 rock .3 folk .2"),
])

# ---------------------------------------------------------------- Atlanta
city("atlanta", "Atlanta", "US South", 33.749, -84.388, 6.3, 0.85, st(1.0, 0.9, 1.3, 0.9, 1.2, 0.8, 0.8), [
    V("northside-tavern", "Northside Tavern", "West Midtown", 100, "folk .5 rock .5"),
    V("the-529", "529", "East Atlanta Village", 150, "punk .4 metal .4 indie .2"),
    V("eddies-attic", "Eddie's Attic", "Decatur", 185, "folk .8 pop .2"),
    V("star-community-bar", "The Star Community Bar", "Little Five Points", 250, "punk .4 rock .4 indie .2"),
    V("smiths-olde-bar", "Smith's Olde Bar", "Morningside (Piedmont Avenue)", 300, "rock .5 indie .3 folk .2"),
    V("the-earl", "The EARL", "East Atlanta Village", 300, "indie .5 punk .3 rock .2"),
    V("aisle-5", "Aisle 5", "Little Five Points", 300, "indie .4 pop .4 rock .2"),
    V("masquerade-purgatory", "The Masquerade (Purgatory)", "Underground Atlanta", 300, "punk .5 metal .3 indie .2"),
    V("masquerade-hell", "The Masquerade (Hell)", "Underground Atlanta", 550, "metal .5 punk .3 rock .2"),
    V("terminal-west", "Terminal West", "West Midtown", 600, "indie .4 rock .3 pop .3"),
    H("masquerade-excelsior-mill", "The Masquerade (Excelsior Mill)", "Old Fourth Ward (North Avenue)", 1000, "metal .4 punk .4 rock .2", 2016),
    V("masquerade-heaven", "The Masquerade (Heaven)", "Underground Atlanta", 1000, "metal .4 punk .3 rock .3"),
    V("variety-playhouse", "Variety Playhouse", "Little Five Points", 1050, "rock .4 folk .3 indie .3"),
    V("center-stage-atl", "Center Stage", "Midtown", 1050, "pop .5 rock .3 metal .2"),
    V("buckhead-theatre", "Buckhead Theatre", "Buckhead", 1800, "pop .5 rock .3 indie .2"),
    V("the-eastern", "The Eastern", "Reynoldstown", 2300, "indie .4 rock .3 pop .3"),
    V("tabernacle-atl", "The Tabernacle", "Downtown", 2600, "rock .4 pop .4 metal .2"),
    V("fox-theatre-atlanta", "Fox Theatre", "Midtown", 4665, "pop .4 rock .3 folk .3"),
])

# ---------------------------------------------------------------- San Francisco and Oakland
city("san-francisco", "San Francisco and Oakland", "US West Coast", 37.7749, -122.4194, 4.6, 0.9, st(1.2, 1.1, 1.0, 1.3, 1.2, 1.0, 1.1), [
    V("benders-bar", "Bender's Bar", "Mission", 100, "punk .5 metal .4 rock .1"),
    V("the-knockout", "The Knockout", "Mission", 150, "punk .5 indie .3 rock .2"),
    V("hotel-utah", "Hotel Utah Saloon", "SoMa", 150, "folk .4 indie .4 rock .2"),
    V("mabuhay-gardens", "Mabuhay Gardens (The Mab)", "North Beach (Broadway)", 250, "punk .8 rock .2"),
    V("cafe-du-nord", "Café du Nord", "Castro (Market Street)", 300, "indie .5 folk .3 pop .2"),
    V("gilman-924", "924 Gilman Street", "Berkeley", 300, "punk .9 metal .1"),
    V("yoshis-oakland", "Yoshi's", "Jack London Square (Oakland)", 310, "prog .8 pop .2"),
    V("bottom-of-the-hill", "Bottom of the Hill", "Potrero Hill", 350, "indie .5 punk .4 rock .1"),
    V("rickshaw-stop", "Rickshaw Stop", "Hayes Valley", 400, "indie .5 pop .4 punk .1"),
    V("the-chapel-sf", "The Chapel", "Mission", 450, "indie .5 folk .3 rock .2"),
    V("freight-and-salvage", "Freight & Salvage", "Downtown Berkeley", 450, "folk .9 prog .1"),
    V("the-independent-sf", "The Independent", "NoPa (Divisadero)", 500, "indie .5 rock .3 pop .2"),
    H("slims-sf", "Slim's", "SoMa (11th Street)", 550, "rock .4 punk .4 metal .2", 2020),
    V("great-american-music-hall", "Great American Music Hall", "Tenderloin", 600, "folk .3 indie .3 prog .2 rock .2"),
    V("sfjazz-center", "SFJAZZ Center (Miner Auditorium)", "Hayes Valley", 700, "prog .9 folk .1"),
    V("bimbos-365", "Bimbo's 365 Club", "North Beach", 800, "indie .4 pop .4 rock .2"),
    V("dna-lounge", "DNA Lounge", "SoMa", 900, "punk .4 metal .3 pop .3"),
    V("the-fillmore-sf", "The Fillmore", "Fillmore District", 1150, "rock .5 indie .3 prog .2"),
    V("regency-ballroom", "The Regency Ballroom", "Polk Gulch (Van Ness)", 1400, "metal .4 rock .3 punk .3"),
    V("uc-theatre", "The UC Theatre", "Downtown Berkeley", 1400, "punk .3 rock .3 indie .2 metal .2"),
    V("the-warfield", "The Warfield", "Tenderloin (Market Street)", 2300, "rock .4 pop .3 indie .3"),
    V("fox-theater-oakland", "Fox Theater", "Uptown Oakland", 2800, "rock .4 indie .3 pop .3"),
    H("fillmore-west", "Fillmore West (Carousel Ballroom)", "Market Street and South Van Ness", 3000, "rock .5 prog .3 folk .2", 1971),
    V("paramount-theatre-oakland", "Paramount Theatre", "Uptown Oakland", 3000, "pop .4 prog .3 folk .3"),
    H("winterland", "Winterland Ballroom", "Fillmore District (Post and Steiner)", 5000, "rock .5 punk .2 prog .2 metal .1", 1978),
])

# ---------------------------------------------------------------- Portland
city("portland", "Portland", "US West Coast", 45.5152, -122.6784, 2.5, 1.0, st(1.5, 1.1, 0.8, 1.3, 1.1, 1.3, 0.8), [
    V("laurelthirst", "Laurelthirst Public House", "Kerns (NE Glisan)", 100, "folk .7 rock .3"),
    V("kenton-club", "Kenton Club", "Kenton", 100, "punk .5 rock .3 metal .2"),
    V("jack-london-revue", "The Jack London Revue", "Downtown", 120, "prog .9 folk .1", "unconfirmed"),
    V("high-water-mark", "High Water Mark Lounge", "Woodlawn (NE MLK)", 150, "metal .6 punk .4"),
    V("mississippi-studios", "Mississippi Studios", "North Mississippi Avenue", 300, "indie .5 folk .3 pop .2"),
    V("doug-fir-lounge", "Doug Fir Lounge", "Lower Burnside", 300, "indie .6 rock .2 pop .2"),
    V("holocene", "Holocene", "Inner Southeast", 300, "pop .5 indie .4 punk .1"),
    V("alberta-rose-theatre", "Alberta Rose Theatre", "Alberta Arts District", 300, "folk .7 prog .3"),
    H("satyricon", "Satyricon", "Old Town", 300, "punk .7 rock .2 metal .1", 2010),
    V("dantes", "Dante's", "Old Town (West Burnside)", 450, "punk .4 rock .4 metal .2"),
    V("hawthorne-theatre", "Hawthorne Theatre", "Hawthorne", 550, "metal .5 punk .4 rock .1"),
    V("aladdin-theater", "Aladdin Theater", "Brooklyn (SE Milwaukie Avenue)", 600, "folk .5 rock .3 prog .2"),
    V("wonder-ballroom", "Wonder Ballroom", "Eliot (N Russell Street)", 800, "indie .5 punk .3 rock .2"),
    V("revolution-hall", "Revolution Hall", "Buckman", 850, "indie .5 folk .3 pop .2"),
    V("roseland-theater", "Roseland Theater", "Old Town", 1400, "metal .4 rock .4 punk .2"),
    V("crystal-ballroom", "Crystal Ballroom", "West Burnside", 1500, "rock .4 indie .4 pop .2"),
    V("arlene-schnitzer", "Arlene Schnitzer Concert Hall", "Downtown", 2776, "folk .4 prog .3 pop .3"),
])

# ---------------------------------------------------------------- Detroit
city("detroit", "Detroit", "US Midwest", 42.3314, -83.0458, 4.3, 0.85, st(1.0, 1.4, 0.9, 1.3, 1.0, 0.7, 1.0), [
    V("bakers-keyboard-lounge", "Baker's Keyboard Lounge", "Livernois (Avenue of Fashion)", 99, "prog .9 pop .1"),
    H("gold-dollar", "The Gold Dollar", "Cass Corridor", 100, "rock .5 punk .4 indie .1", 2001),
    V("pjs-lager-house", "PJ's Lager House", "Corktown", 150, "punk .5 rock .4 indie .1"),
    V("the-sanctuary-detroit", "The Sanctuary", "Hamtramck", 150, "metal .6 punk .4"),
    V("cliff-bells", "Cliff Bell's", "Downtown (Park Avenue)", 200, "prog .8 pop .2"),
    V("smalls-hamtramck", "Small's", "Hamtramck", 300, "punk .4 rock .4 indie .2"),
    V("the-shelter-detroit", "The Shelter (under Saint Andrew's Hall)", "Downtown", 400, "punk .4 rock .3 metal .3"),
    V("el-club", "El Club", "Mexicantown (Southwest Detroit)", 500, "indie .4 punk .4 pop .2"),
    V("magic-stick", "Magic Stick", "Midtown (Woodward Avenue)", 600, "rock .4 punk .3 indie .3"),
    V("saint-andrews-hall", "Saint Andrew's Hall", "Downtown", 800, "rock .4 punk .3 metal .3"),
    V("majestic-theatre-detroit", "Majestic Theatre", "Midtown (Woodward Avenue)", 1200, "indie .4 rock .4 pop .2"),
    H("grande-ballroom", "Grande Ballroom", "Grand River Avenue", 1500, "rock .6 punk .3 prog .1", 1972),
    V("royal-oak-music-theatre", "Royal Oak Music Theatre", "Royal Oak", 1700, "rock .4 indie .3 pop .3"),
    V("harpos", "Harpos Concert Theatre", "East Side (Harper Avenue)", 2500, "metal .7 rock .3"),
    V("the-fillmore-detroit", "The Fillmore Detroit", "Downtown (Woodward Avenue)", 2900, "rock .4 pop .3 metal .3"),
    V("masonic-temple-detroit", "Masonic Temple (Jack White Theatre)", "Cass Corridor", 4400, "rock .5 indie .3 folk .2"),
])

# ---------------------------------------------------------------- Minneapolis
city("minneapolis", "Minneapolis", "US Midwest", 44.9778, -93.265, 3.7, 1.0, st(1.4, 1.3, 1.0, 1.3, 0.9, 1.1, 0.8), [
    H("palmers-bar", "Palmer's Bar", "West Bank (Cedar-Riverside)", 80, "punk .4 rock .4 folk .2", 2025),
    V("hexagon-bar", "Hexagon Bar", "Seward", 100, "metal .5 punk .5"),
    V("club-331", "331 Club", "Northeast", 100, "indie .5 folk .3 rock .2", "unconfirmed"),
    V("seventh-st-entry", "7th St Entry", "Downtown (First Avenue building)", 250, "indie .5 punk .4 rock .1"),
    V("uptown-vfw", "Uptown VFW", "Lyn-Lake", 300, "punk .6 rock .3 metal .1"),
    V("turf-club", "Turf Club", "Midway (St Paul)", 350, "rock .4 indie .4 punk .2"),
    V("dakota-jazz-club", "Dakota", "Downtown (Nicollet Mall)", 350, "prog .8 pop .2"),
    H("triple-rock", "Triple Rock Social Club", "West Bank (Cedar-Riverside)", 400, "punk .9 rock .1", 2017),
    V("cedar-cultural-center", "The Cedar Cultural Center", "West Bank (Cedar-Riverside)", 550, "folk .7 indie .3"),
    V("fine-line", "Fine Line", "North Loop", 650, "indie .4 rock .3 pop .3"),
    V("varsity-theater", "Varsity Theater", "Dinkytown", 750, "indie .4 pop .4 rock .2"),
    V("the-cabooze", "The Cabooze", "West Bank (Cedar Avenue)", 800, "rock .5 metal .3 folk .2", "unconfirmed"),
    V("fitzgerald-theater", "Fitzgerald Theater", "Downtown St Paul", 1000, "folk .6 indie .2 prog .2"),
    V("first-avenue", "First Avenue", "Downtown", 1550, "rock .3 indie .3 pop .2 punk .2"),
    V("state-theatre-mpls", "State Theatre", "Hennepin Theatre District", 2150, "pop .4 rock .3 folk .3"),
    V("orpheum-mpls", "Orpheum Theatre", "Hennepin Theatre District", 2600, "rock .4 pop .4 prog .2"),
    V("palace-theatre-stpaul", "Palace Theatre", "Downtown St Paul", 2800, "indie .4 rock .3 punk .3"),
])

# ---------------------------------------------------------------- New Orleans
city("new-orleans", "New Orleans", "US South", 29.9511, -90.0715, 1.0, 1.1, st(0.8, 1.0, 0.9, 0.9, 1.3, 1.8, 3.0), [
    V("preservation-hall", "Preservation Hall", "French Quarter", 100, "prog .8 folk .2"),
    V("snug-harbor", "Snug Harbor Jazz Bistro", "Frenchmen Street (Marigny)", 100, "prog .9 pop .1"),
    V("spotted-cat", "The Spotted Cat Music Club", "Frenchmen Street (Marigny)", 100, "prog .6 folk .4"),
    V("le-bon-temps-roule", "Le Bon Temps Roulé", "Uptown (Magazine Street)", 100, "prog .5 folk .5"),
    V("hi-ho-lounge", "Hi-Ho Lounge", "St. Roch (St. Claude Avenue)", 150, "folk .4 punk .3 indie .3"),
    V("siberia-nola", "Siberia", "St. Claude Avenue", 200, "punk .4 metal .4 indie .2"),
    V("chickie-wah-wah", "Chickie Wah Wah", "Mid-City", 200, "folk .6 rock .3 prog .1"),
    V("maple-leaf-bar", "Maple Leaf Bar", "Carrollton (Oak Street)", 200, "prog .5 folk .5"),
    V("blue-nile", "Blue Nile", "Frenchmen Street (Marigny)", 250, "prog .5 folk .3 pop .2"),
    V("dba-nola", "d.b.a.", "Frenchmen Street (Marigny)", 300, "prog .4 folk .4 rock .2"),
    V("rock-n-bowl", "Rock 'n' Bowl", "Mid-City", 600, "folk .7 rock .3"),
    V("republic-nola", "Republic NOLA", "Warehouse District", 800, "pop .6 indie .4"),
    V("house-of-blues-nola", "House of Blues New Orleans", "French Quarter", 840, "rock .4 metal .3 pop .3"),
    V("tipitinas", "Tipitina's", "Uptown (Napoleon Avenue)", 900, "folk .4 prog .3 rock .3"),
    V("howlin-wolf", "The Howlin' Wolf", "Warehouse District", 1000, "punk .3 metal .3 rock .2 indie .2"),
    V("joy-theater", "The Joy Theater", "CBD (Canal Street)", 1200, "pop .4 indie .3 rock .3"),
    V("orpheum-nola", "Orpheum Theater", "CBD", 1500, "prog .4 folk .3 pop .3"),
    V("fillmore-new-orleans", "The Fillmore New Orleans", "CBD (Harrah's)", 2200, "rock .4 metal .3 pop .3"),
    V("saenger-theatre", "Saenger Theatre", "CBD (Canal Street)", 2600, "pop .5 rock .3 folk .2"),
])

# ---------------------------------------------------------------- Washington DC
city("washington-dc", "Washington DC", "US Northeast", 38.9072, -77.0369, 6.4, 0.9, st(1.1, 1.0, 1.0, 1.8, 0.9, 1.0, 1.0), [
    V("comet-ping-pong", "Comet Ping Pong", "Chevy Chase (Connecticut Avenue)", 100, "punk .5 indie .5"),
    V("blues-alley", "Blues Alley", "Georgetown", 125, "prog .9 pop .1"),
    V("pie-shop", "Pie Shop", "H Street NE", 150, "punk .5 indie .3 rock .2"),
    V("madams-organ", "Madam's Organ", "Adams Morgan", 150, "folk .5 rock .5"),
    H("dc-space", "d.c. space", "Penn Quarter (7th and E)", 150, "punk .6 prog .2 indie .2", 1991),
    H("old-930-club", "9:30 Club (930 F Street)", "Downtown (F Street NW)", 199, "punk .6 indie .3 rock .1", 1995),
    V("dc9", "DC9 Nightclub", "U Street (Shaw)", 250, "indie .5 punk .3 pop .2"),
    V("songbyrd", "Songbyrd Music House", "Union Market", 250, "indie .4 pop .4 punk .2"),
    V("pearl-street-warehouse", "Pearl Street Warehouse", "The Wharf", 300, "folk .6 rock .4"),
    V("union-stage", "Union Stage", "The Wharf", 450, "indie .4 rock .3 punk .3"),
    V("atlantis-dc", "The Atlantis", "U Street (V Street NW)", 450, "punk .4 indie .4 rock .2"),
    V("the-birchmere", "The Birchmere", "Alexandria VA", 500, "folk .8 rock .2"),
    V("black-cat-dc", "Black Cat", "14th Street (Logan Circle)", 700, "punk .4 indie .4 metal .2"),
    V("howard-theatre", "The Howard Theatre", "Shaw", 1100, "pop .5 prog .3 rock .2"),
    V("nine-thirty-club", "9:30 Club", "U Street (V Street NW)", 1200, "rock .3 indie .3 punk .2 pop .2"),
    V("lincoln-theatre-dc", "Lincoln Theatre", "U Street", 1225, "indie .4 folk .3 pop .3"),
    V("warner-theatre-dc", "Warner Theatre", "Penn Quarter", 1850, "pop .4 rock .3 prog .3"),
    V("fillmore-silver-spring", "The Fillmore Silver Spring", "Silver Spring MD", 2000, "rock .4 metal .3 pop .3"),
    V("echostage", "Echostage", "Ivy City", 3000, "pop .7 indie .3"),
    V("dar-constitution-hall", "DAR Constitution Hall", "Foggy Bottom", 3700, "rock .4 folk .3 pop .3"),
])

# ---------------------------------------------------------------- Denver
city("denver", "Denver", "US Mountain West", 39.7392, -104.9903, 3.0, 1.0, st(1.1, 1.2, 0.9, 1.0, 1.1, 1.3, 1.1), [
    V("lions-lair", "Lion's Lair", "East Colfax", 100, "punk .6 rock .4"),
    V("skylark-lounge", "Skylark Lounge", "Baker (South Broadway)", 100, "rock .5 punk .3 folk .2", "unconfirmed"),
    V("dazzle-denver", "Dazzle", "Downtown (Baur's Building)", 200, "prog .9 pop .1"),
    V("larimer-lounge", "Larimer Lounge", "RiNo", 250, "indie .5 punk .3 rock .2"),
    V("globe-hall", "Globe Hall", "Globeville", 250, "folk .4 indie .3 rock .3"),
    V("swallow-hill", "Swallow Hill Music (Daniels Hall)", "Platt Park", 280, "folk .9 indie .1"),
    V("hi-dive-denver", "hi-dive", "Baker (South Broadway)", 300, "indie .4 punk .4 metal .2"),
    V("hq-denver", "HQ (the old 3 Kings Tavern)", "Baker (South Broadway)", 300, "punk .4 metal .4 rock .2"),
    V("hermans-hideaway", "Herman's Hideaway", "South Broadway", 300, "rock .5 metal .3 punk .2", "unconfirmed"),
    V("marquis-theater", "Marquis Theater", "LoDo", 500, "punk .5 metal .4 rock .1"),
    V("bluebird-theater", "Bluebird Theater", "East Colfax", 550, "indie .5 folk .3 rock .2"),
    V("cervantes", "Cervantes' Masterpiece Ballroom", "Five Points", 1000, "prog .4 folk .3 pop .3"),
    V("the-summit-denver", "Summit", "Ballpark (Lawrence Street)", 1100, "metal .5 punk .3 rock .2"),
    V("gothic-theatre", "Gothic Theatre", "Englewood", 1100, "indie .4 rock .4 metal .2"),
    H("rainbow-music-hall", "Rainbow Music Hall", "Southeast Denver (Monaco and Evans)", 1485, "rock .6 pop .2 metal .2", 1989),
    V("ogden-theatre", "Ogden Theatre", "East Colfax", 1600, "rock .4 indie .3 pop .3"),
    V("paramount-theatre-denver", "Paramount Theatre", "Downtown (Glenarm Place)", 1870, "folk .4 rock .3 pop .3"),
    V("fillmore-auditorium-denver", "Fillmore Auditorium", "East Colfax", 3900, "rock .4 metal .3 pop .3"),
    V("mission-ballroom", "Mission Ballroom", "RiNo", 3950, "indie .4 pop .3 folk .3"),
])

# ---------------------------------------------------------------- small cities
city("athens-ga", "Athens GA", "US South", 33.9519, -83.3576, 0.22, 1.3, st(2.2, 1.6, 0.8, 1.3, 0.8, 1.4, 0.8), [
    V("flicker-theatre", "Flicker Theatre & Bar", "Downtown (Washington Street)", 150, "indie .5 punk .3 folk .2"),
    V("hendershots", "Hendershot's", "Prince Avenue", 150, "folk .5 prog .3 indie .2"),
    V("nowhere-bar", "Nowhere Bar", "Downtown (Clayton Street)", 200, "rock .4 folk .4 indie .2", "unconfirmed"),
    V("caledonia-lounge", "Caledonia Lounge", "Downtown (College Avenue)", 250, "indie .4 punk .4 rock .2", "unconfirmed"),
    V("forty-watt-club", "40 Watt Club", "Downtown (Washington Street)", 460, "indie .5 rock .3 punk .2"),
    V("morton-theatre", "Morton Theatre", "Downtown (Hot Corner)", 550, "folk .4 prog .4 pop .2"),
    V("georgia-theatre", "Georgia Theatre", "Downtown (Lumpkin Street)", 1000, "rock .4 indie .3 folk .3"),
    V("hodgson-concert-hall", "Hodgson Concert Hall (UGA Performing Arts Center)", "UGA East Campus", 1100, "prog .7 folk .3"),
    V("classic-center-theatre", "The Classic Center Theatre", "Downtown (Thomas Street)", 2000, "pop .4 rock .3 folk .3"),
])

city("asbury-park", "Asbury Park", "US Northeast", 40.2204, -74.0121, 0.65, 1.1, st(1.0, 2.2, 0.9, 1.4, 0.9, 1.0, 0.6), [
    H("upstage-club", "The Upstage Club", "Cookman Avenue", 150, "rock .7 folk .3", 1971),
    V("the-saint-asbury", "The Saint", "Main Street", 175, "punk .4 indie .3 rock .3", "unconfirmed"),
    V("wonder-bar", "Wonder Bar", "Ocean Avenue", 325, "rock .6 punk .2 pop .2"),
    V("house-of-independents", "House of Independents", "Cookman Avenue", 400, "indie .4 punk .3 rock .3"),
    V("asbury-lanes", "Asbury Lanes", "4th Avenue", 726, "punk .5 indie .3 rock .2"),
    V("stone-pony", "The Stone Pony", "Ocean Avenue", 850, "rock .7 punk .2 pop .1"),
    V("paramount-theatre-asbury", "Paramount Theatre", "Boardwalk", 1600, "rock .4 pop .3 folk .3"),
    V("convention-hall-asbury", "Asbury Park Convention Hall", "Boardwalk", 3600, "rock .5 punk .3 pop .2"),
    V("stone-pony-summer-stage", "Stone Pony Summer Stage", "Ocean Avenue (outdoor lot)", 4500, "rock .6 punk .2 pop .2"),
])

city("memphis", "Memphis", "US South", 35.1495, -90.049, 1.3, 0.85, st(0.9, 1.2, 1.1, 1.0, 0.8, 1.6, 0.9), [
    V("bar-dkdc", "Bar DKDC", "Cooper-Young", 150, "indie .4 punk .3 folk .3", "unconfirmed"),
    V("rum-boogie-cafe", "Rum Boogie Cafe", "Beale Street", 200, "rock .5 folk .5"),
    H("antenna-club", "Antenna Club", "Midtown (Madison Avenue)", 250, "punk .8 indie .2", 1995),
    V("hi-tone", "Hi-Tone", "Crosstown (Cleveland Street)", 300, "punk .4 indie .3 metal .3"),
    V("lafayettes-music-room", "Lafayette's Music Room", "Overton Square", 300, "rock .4 folk .4 pop .2"),
    V("growlers", "Growlers", "Midtown (Poplar Avenue)", 400, "rock .4 metal .3 punk .3"),
    V("bb-kings-memphis", "B.B. King's Blues Club", "Beale Street", 400, "folk .5 rock .5"),
    V("minglewood-hall", "Minglewood Hall", "Midtown (Madison Avenue)", 1300, "rock .4 metal .3 pop .3"),
    V("orpheum-memphis", "Orpheum Theatre", "Downtown (Main and Beale)", 2300, "pop .4 folk .3 rock .3"),
    V("levitt-shell", "Levitt Shell", "Overton Park", 4000, "folk .4 rock .3 indie .3"),
])

city("omaha", "Omaha", "US Midwest", 41.2565, -95.9345, 1.0, 0.9, st(1.7, 1.0, 0.8, 1.0, 0.9, 1.1, 0.7), [
    V("oleavers", "O'Leaver's Pub", "Midtown (Dodge Street)", 100, "indie .5 punk .4 rock .1", "unconfirmed"),
    V("barley-street-tavern", "Barley Street Tavern", "Benson", 100, "indie .4 folk .4 punk .2"),
    V("reverb-lounge", "Reverb Lounge", "Benson", 200, "indie .5 pop .3 rock .2"),
    V("waiting-room-lounge", "The Waiting Room Lounge", "Benson", 300, "indie .4 punk .3 metal .3"),
    V("the-slowdown", "The Slowdown", "North Downtown", 470, "indie .6 rock .2 folk .2"),
    V("the-admiral", "The Admiral (formerly Sokol Auditorium)", "South Omaha (13th Street)", 1500, "rock .4 metal .3 punk .3"),
    V("holland-center", "Holland Performing Arts Center", "Downtown", 2000, "folk .4 prog .3 pop .3"),
    V("orpheum-omaha", "Orpheum Theater", "Downtown", 2600, "pop .4 rock .3 folk .3"),
    V("steelhouse-omaha", "Steelhouse Omaha", "Downtown", 3000, "rock .4 indie .3 pop .3"),
])

city("louisville", "Louisville", "US South", 38.2527, -85.7585, 1.4, 0.9, st(1.2, 1.1, 0.8, 1.2, 1.0, 1.4, 1.1), [
    V("highlands-tap-room", "Highlands Tap Room", "Highlands (Bardstown Road)", 100, "folk .4 rock .4 punk .2", "unconfirmed"),
    H("tewligans", "Tewligans", "Highlands (Bardstown Road)", 250, "punk .6 indie .3 prog .1", 1996),
    V("zanzabar", "Zanzabar", "Germantown (South Preston)", 300, "indie .5 punk .3 rock .2"),
    V("headliners-music-hall", "Headliners Music Hall", "Clifton (Lexington Road)", 700, "rock .4 punk .3 metal .3"),
    V("mercury-ballroom", "Mercury Ballroom", "Downtown (4th Street Live)", 900, "rock .4 metal .3 indie .3"),
    V("paristown-hall", "Old Forester's Paristown Hall", "Paristown", 2000, "indie .4 folk .3 pop .3"),
    V("iroquois-amphitheater", "Iroquois Amphitheater", "Iroquois Park", 2400, "folk .4 rock .3 indie .3"),
    V("louisville-palace", "The Louisville Palace", "Downtown (4th Street)", 2700, "rock .4 pop .3 folk .3"),
])

city("pittsburgh", "Pittsburgh", "US Northeast", 40.4406, -79.9959, 2.4, 0.85, st(1.0, 1.2, 0.9, 1.1, 1.1, 0.9, 0.9), [
    V("mr-roboto-project", "The Mr. Roboto Project", "Bloomfield", 100, "punk .7 indie .2 metal .1", "unconfirmed"),
    V("club-cafe-pgh", "Club Cafe", "South Side", 150, "folk .4 indie .4 pop .2"),
    V("brillobox", "Brillobox", "Bloomfield (Penn Avenue)", 150, "indie .5 punk .3 pop .2"),
    H("electric-banana", "The Electric Banana", "Bloomfield", 150, "punk .8 rock .2", 2000),
    V("spirit-pgh", "Spirit", "Lawrenceville", 400, "indie .4 punk .3 pop .3"),
    V("thunderbird-cafe", "Thunderbird Café & Music Hall", "Lawrenceville", 450, "rock .5 folk .3 indie .2"),
    V("rex-theater", "Rex Theater", "South Side", 500, "punk .4 metal .4 rock .2"),
    V("mr-smalls-theatre", "Mr. Smalls Theatre", "Millvale", 650, "rock .4 metal .3 indie .3"),
    V("roxian-theatre", "Roxian Theatre", "McKees Rocks", 1400, "rock .4 indie .3 metal .3"),
    V("stage-ae", "Stage AE (indoor)", "North Shore", 2400, "rock .4 metal .3 pop .3"),
    V("benedum-center", "Benedum Center", "Cultural District", 2800, "pop .4 folk .3 prog .3"),
])

city("cleveland", "Cleveland", "US Midwest", 41.4993, -81.6944, 2.2, 0.85, st(0.9, 1.4, 0.9, 1.3, 1.1, 0.8, 0.8), [
    V("bop-stop", "Bop Stop", "Detroit Shoreway", 150, "prog .9 folk .1"),
    V("happy-dog", "Happy Dog", "Gordon Square (Detroit Avenue)", 150, "punk .4 indie .4 rock .2"),
    V("beachland-tavern", "Beachland Tavern", "Collinwood (Waterloo Road)", 150, "indie .4 punk .3 rock .3"),
    V("mahalls", "Mahall's", "Lakewood", 200, "indie .4 punk .3 metal .3"),
    V("music-box-supper-club", "Music Box Supper Club", "The Flats (west bank)", 350, "folk .4 rock .4 prog .2"),
    V("grog-shop", "Grog Shop", "Coventry (Cleveland Heights)", 400, "punk .4 indie .4 metal .2"),
    V("beachland-ballroom", "Beachland Ballroom", "Collinwood (Waterloo Road)", 500, "rock .4 indie .4 folk .2"),
    V("house-of-blues-cleveland", "House of Blues Cleveland", "Downtown (East 4th Street)", 1200, "rock .4 metal .3 pop .3"),
    V("agora-cleveland", "Agora Theatre", "MidTown (Euclid Avenue)", 1800, "rock .5 metal .4 punk .1"),
    V("state-theatre-cleveland", "KeyBank State Theatre", "Playhouse Square", 3200, "pop .4 rock .3 folk .3"),
    V("jacobs-pavilion", "Jacobs Pavilion at Nautica", "The Flats (west bank)", 4500, "rock .5 pop .3 metal .2"),
])


for (id_, name, region, lat, lon, metro, gg, strength, venues) in CITIES:
    venues = sorted(venues, key=lambda v: v["capacity"])
    doc = {
        "format": 1, "id": id_, "name": name, "country": "US", "region": region,
        "lat": lat, "lon": lon, "currency": "$", "currencyCode": "USD", "note": NOTE,
        "sceneAudience": audience(metro, gg, strength), "venues": venues,
    }
    with open(os.path.join(OUT, id_ + ".json"), "w", encoding="utf-8") as f:
        json.dump(doc, f, indent=2, ensure_ascii=False)
        f.write("\n")
    print(id_, len(venues), doc["sceneAudience"])
