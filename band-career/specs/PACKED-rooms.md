---
id: PACKED
title: Packed rooms - a full small room is worth something
labels: [draft]
status: draft 2026-12-16, from the studio-first and booking diagnostics (reports to come) and ChatGPT's review of them
builds on: S1-rules.md (attendance, reception, conversion, buzz), FANS-devotion.md (tiers and meaningful encounters)
tickets: BOARD.md (T97-T98)
---

# PACKED: Packed rooms

## Problem Statement

Nothing in the game rewards a full room. How full a room is only nudges buzz. Meanwhile a bigger room brings more walk-in regulars, so the fastest way to grow is always to book the biggest room that will have you and play it half empty. The CareerSim player did exactly that and almost never sold anything out; a sensible player who books rooms it can fill sits in a 70-capacity pub with twenty people for months and grows slower. So the most exciting early milestone of a band's life, packing out a small room, is both rare and a bad idea. A packed sweaty room and a half-empty hall should feel different and pay off differently, and neither should be the right answer every time.

## Solution

How full the room is becomes part of the night. A packed room has atmosphere: the crowd reacts better, people who were there are likelier to become fans and to go deeper, and the people turned away at the door are keener to come next time. A half-empty big room shows the band to more people, but the room feels flat: reactions dip and a smaller share of each crowd is won over. A sold-out show makes more noise around town than the same crowd in a bigger room. Conservative, balanced and ambitious booking each have their own advantages, and CareerSim checks that none of them wins everywhere.

## User Stories

1. As a player, I want a sold-out small room to go down better than the same band half-filling a big one, so that packing a room feels like the achievement it is.
2. As a player, I want the people at a packed gig to be likelier to become fans and to go deeper, so that small sweaty shows build a following.
3. As a player, I want people turned away at the door to be keener to come next time, so that selling out creates demand.
4. As a player, I want a sold-out show to make more noise around town than a half-full big one, so that buzz follows excitement, not capacity.
5. As a player booking ambitiously, I want a half-empty big room to still show me to more new people, so that taking a risk on a bigger room is a real choice.
6. As a player, I want a half-empty room to feel flat, so that overreaching has a cost.
7. As a player with record fans and no live history, I want my first gigs to be able to sell out, so that a studio-first career works.
8. As a player, I want promoters to like a band that sells their room out, so that a sell-out helps the next booking.
9. As a player, I want the gig report to say when the room was packed or felt empty, in the game's voice, so that I can tell what happened.
10. As a designer, I want conservative, balanced and ambitious booking to each come out ahead on something, so that no booking style is always right.
11. As a designer, I want early careers to include small sell-outs, so that the first full room comes early for a sensible player.

## Implementation Decisions

- **Fill:** attendance / capacity, with demand above capacity counted as packed (turned away > 0). **A continuous occupancy curve, not bands or a sell-out bonus** (ChatGPT, 2026-12-16): 98% full feels practically the same as 100%. No large artificial bonus: the effect is a nuance, and the exposure of a bigger room stays real.
- **Venue type moderates it:** a sweaty punk club or small music pub feels the curve most; a seated theatre or concert hall much less (a seated hall two-thirds full can still feel fine). Venues get a small `atmosphere` sensitivity by kind (data in the city files or derived from the venue's kind).
- **Atmosphere in reception:** a fill-based term (from the occupancy curve, times the venue's sensitivity) added to every crowd group's reaction: positive for full rooms, about nothing in the middle, negative for thin ones. Small enough that a great set in a thin room still goes down well; never turns a bad set into a good one.
- **Conversion:** new faces to casual, casual to established, established to devoted, all multiplied by an atmosphere factor from fill (above 1 when packed, below 1 when thin). It multiplies the existing meaningful-encounter factor (FANS T88), so a packed room of beloved songs is the best night there is.
- **Turned away:** people turned away are remembered per scene and venue area as pending demand that decays over a few weeks; they come to the band's next London gig more readily. No new people are invented: they are the band's fans and locals who already wanted in.
- **Buzz:** today's fullness x reaction stays; a sold-out show adds a fixed extra.
- **Song attachment and coming back:** a full room raises the night's attachment to the songs played (sing-alongs) and the chance attendees come again, both from the same curve.
- **Promoters:** a sold-out show warms the venue's relationship (acceptance share or wariness), alongside existing booking rules.
- **Exposure stays:** a big room still holds more regulars and new faces; the trade-off is that a thinner room converts a smaller share of them.
- **Words:** gig reports get lines for packed, sold out with people turned away, and thin rooms (VOICE.md; several of these pools already exist and can carry it).
- **Tuning:** an `atmosphere` section in tuning.json and the C# defaults (fill thresholds, reaction bonus and penalty, conversion factors, turned-away carryover and decay, sold-out buzz). Placeholders for CareerSim.
- **Seams:** reception (atmosphere term), gig resolution (conversion, buzz, promoter, turned-away memory), attendance (turned-away demand), words. Through the Career facade as always.

## Testing Decisions

- Behaviour tests through the facade, like the gig resolution and reception tests: the same crowd reacts better packed than thin; a packed room converts a larger share than a thin one of the same people; people turned away come more readily next time and the effect fades; a sell-out adds buzz; a thin big room still reaches more new faces in absolute numbers.
- The CareerSim booking check (T98): conservative, balanced and ambitious booking, weekly, monthly and studio-first, over every scene. Each style comes out ahead on something (early sell-outs, fans at year five, devoted share, money, reach), and no style wins every measure. A sensible player's first sell-out comes early and in a small room.

## Out of Scope

- Touring and other cities (S5): the same effect applies there later.
- Venue sound, staging and production values.
- Ticket prices and dynamic pricing.

## Further Notes

- Diagnostic that led here: with balanced booking, 500 record fans sold out the 200-capacity Lexington at the first gig and 2,000 sold out Scala; the ambitious player booked rooms about twice its draw and played them half full forever. The audience model was fine; nothing rewarded the full room.
- The goal is the early-career shape ChatGPT sketched: a pub, a small venue that sells out, an independent club that sells out, a larger club. Illustrative, not targets.
