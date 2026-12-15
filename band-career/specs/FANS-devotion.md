---
id: FANS
title: Devotion - how deep a band's following is, not just how big
labels: [draft]
status: draft 2026-12-16, from DECISIONS.md "Album questions answered" (question 5), "Devotion, grilling round 1" and "round 2"
builds on: S1-rules.md (fans, conversion, attendance), S2-singles.md (listening, word of mouth), S3-albums.md (album listening, eras, lapsed fans, change), S4-events.md (announcements, comebacks)
tickets: BOARD.md (T87-T95); design ticket T85
---

# FANS: Devotion

## Problem Statement

A band's following is only measured by size. Today every scene has casual and devoted fans; devoted is easy to reach (a fixed share of every album's new fans goes straight there), nobody's attachment ever grows beyond it, and nobody's interest ever fades except after a bad gig or a change of sound. So the game can't tell a commercially successful band from a genuinely beloved one: a band with 800 fans, 400 of whom would travel to another city to see them, looks like a smaller version of a band with 20,000 who know one single. Long careers can't show what real fandom does: patience through long gaps, comebacks that sell out after years away, devoted fans following a band into a new direction, a cult record loved by few but deeply. CareerSim can't judge folk, prog and cult careers fairly, because its success measures reward size.

## Solution

Fans become a ladder of three tiers, casual, established and devoted, each either engaged or dormant. Fans climb through meaningful encounters (great new songs, beloved songs again, standout nights, records that move them), not through repetition. Inactivity makes fans dormant rather than erasing them; devoted attachment is effectively permanent. Devoted fans are the most patient and curious: they give a new direction a chance and survive a divisive album, which gives a band earned artistic freedom. A band can announce an album or a tour at any point; after a long absence, the announcement can wake a dormant following in proportion to the band's legacy, so comebacks reward the relationship built, never the years away. The player sees rough numbers, a rough split and words that explain why the audience is attached. CareerSim reports absolute and relative devotion, retention and growth, with new strategies and hiatus tests, and no universal success threshold.

## User Stories

1. As a player, I want my fans to deepen over time, so that a following feels earned rather than counted.
2. As a player, I want to see roughly how many fans I have and how many are devoted, so that I understand the shape of my audience.
3. As a player, I want words that tell me why my fans love me ("many found you through your second album"), so that the audience feels like people.
4. As a player of a live-only band, I want regulars at my gigs to become devoted without any records, so that a local band can build a real following.
5. As a player, I want a great new song at a gig to win attachment, so that writing and debuting songs matters.
6. As a player, I want my signature songs to keep building loyalty when I play them again, so that I'm not pushed to swap songs constantly.
7. As a player, I want an identical set every week to give less and less, so that grinding the same gig doesn't farm devotion.
8. As a player, I want an exceptional night to strengthen attachment to the band itself, so that great performances matter beyond one song.
9. As a player, I want a record a small audience adores to make some of them devoted straight away, so that a cult album can matter more than its sales.
10. As a player with a big hit, I want lots of casual fans but only some deeper ones, so that a one-hit wonder feels different from a beloved band.
11. As a player, I want fans who discover my older records to grow more attached, so that the catalogue builds the relationship.
12. As a player taking eighteen months over an album, I want my fans to still be there, so that taking time isn't punished.
13. As a player away for five or ten years, I want my devoted fans to still care, so that a hiatus is a legitimate artistic choice.
14. As a player, I want casual fans to drift off over long quiet spells, so that a passing audience behaves like one.
15. As a player, I want fans who still listen to my old records to stay engaged, so that a quiet band can still have an active audience.
16. As a player, I want a London gig to re-engage London fans only, so that activity reaches the people it would reach.
17. As a player, I want to announce my next album or tour at any time, so that teasing a record is part of releasing it.
18. As a beloved band returning after years away, I want the announcement to wake my dormant fans and surge interest, so that comebacks are events.
19. As a forgotten band returning, I want limited interest, so that a comeback reflects the legacy I actually built.
20. As a small cult band, I want an intense niche revival, so that size isn't the only thing that counts.
21. As a band with past hits but weak attachment, I want recognition but uncertain demand, so that commercial history isn't mistaken for devotion.
22. As a player, I want an announcement tied to a real project that fades if nothing comes, so that repeated announcements can't be farmed.
23. As a player changing direction, I want devoted fans to give the new sound a fair chance, so that reinvention doesn't mean starting from scratch.
24. As a player, I want fans who heard the new sound and didn't connect to drift, while fans who haven't heard it yet don't, so that only real alienation costs me.
25. As a player, I want alienated fans to come back when I return to what they loved, so that a style change isn't permanent.
26. As a player, I want one divisive album to rarely cost me devoted fans, but several in a row to wear devotion down, so that patience has limits.
27. As a player, I want fans attached to several of my eras, so that a long career builds layered love.
28. As a player, I want era attachment to shape which songs fans want live and what they listen to, so that my history shows up at gigs.
29. As a player, I want devoted fans to talk about me a lot but only convert people who like my kind of music, so that devotion doesn't override taste.
30. As a player, I want the odd surprise fan from another scene through word of mouth, so that crossovers stay possible.
31. As a player, I want devoted fans to come to most gigs within reason, so that playing a city twice a month doesn't double the turnout.
32. As a designer, I want CareerSim to report total, established and devoted fans, devoted share and one-year retention per scene, so that I can judge careers fairly.
33. As a designer, I want live-only, one-hit-wonder, cult, frequent-singles, reinventing and hiatus strategies, so that the model is tested where it matters.
34. As a designer, I want 2-, 5- and 10-year hiatus tests across four kinds of band, so that comebacks behave as intended.
35. As a designer, I want early pacing, attendance and breakthrough rarity preserved within a broad tolerance, so that the tuned live and single balance survives.
36. As a designer, I want no single success threshold, so that cult, mainstream and underground careers each have their own measures.

## Implementation Decisions

**State: six counts per scene and place.** Each scene's fans, London and elsewhere, become casual, established and devoted, each split into engaged and dormant. Outside the six: **alienated** (today's lapsed pool: heard a new direction and didn't connect; comes back with music closer to what it loved) and **lost** (moved on; returns only by discovering the band again). Attachment is the tier; engagement is the engaged/dormant split; anticipation is calculated, never stored. Every total that matters (crowds, listeners, ticket buyers) sums unique fans only. No save migration: nothing to migrate yet; CareerSim retunes from scratch.

**Era attachment.** Per scene and place, overlapping counts of fans attached to each era (S3 eras): a fan joins the era they discovered the band in, and joins a later era by loving a record from it. Counts overlap and are never added together as people. Towards the current era every fan is unfamiliar (hasn't heard it), receptive (liked it, joins the era) or alienated (heard it, didn't connect). Era attachment mostly shapes listening habits and which songs fans want live.

**Climbing (encounters).** A good encounter gives a fan a chance to move up one tier; each step is harder than the last; an exceptional one can lift some fans two steps. Gig encounters: an excellent unfamiliar song builds new attachment; a beloved song again reinforces it; a standout night strengthens attachment to the band; an identical set in the same city again and again gives diminishing returns (novelty against the city's recent setlists, which the game already stores). Novelty stops grinding; it doesn't dominate. Record encounters: liking a release; exploring older records for the first time. Instant devotion from a record comes from each audience's own response (an experimental record with 800 listeners can make 120 devoted; a huge hit converts a smaller share), replacing the fixed straight-to-devoted share of album fans; CareerSim calibrates.

**Engagement and dormancy.** Inactivity moves engaged fans to dormant, at tier-dependent speeds; dormant casual fans drift to lost over years; devoted fans are almost never lost to inactivity. Targets: 6 months little change; 2 years some casual move on, established mostly remain, devoted loyal; 5 years many casual gone, established increasingly dormant, devoted loyal; 10 years most casual gone, some established reactivatable, a substantial majority of devoted attached. Re-engagement follows reach: a gig re-engages that city's fans; a release re-engages fans in proportion to its reach; press re-engages readers in its scenes; passive catalogue listening keeps fans engaged.

**What each tier does.** Casual, established, devoted: gig attendance (sometimes, often, almost always and travelling), always relative to opportunity (existing fatigue: frequent gigs in one city don't multiply turnout); first weeks of a release (a few, most, nearly all); deep cuts and older records (rarely, some, yes); patience (low, medium, high); word of mouth (devotion raises how much fans talk; compatibility per scene decides whether it converts; a little cross-scene discovery stays possible). Dormant fans act like a much quieter version of their tier.

**Change and resilience.** Devoted fans are the most resilient to a change of sound: they sample it more and give it repeated listens. Casual, established, devoted: give a new direction a chance (low, moderate, high); return to a challenging album (rarely, sometimes, often); stay a fan despite disliking an album (unlikely, likely, very likely); anticipate after a disappointment (low, moderate, high). Disliking a release lowers attachment to that release, not necessarily to the band; only alienation drives style attrition; sustained dissatisfaction over several releases can erode devotion. The existing change model (felt change, lapses, returns) reads these instead of treating all fans alike. A band's history of reinvention shaping fans' appetite for change is a later idea, not built.

**Announcements and anticipation.** A new free player command: announce an album project or a tour, at any point in a career, tied to that project. **Ordinary anticipation** (fans looking forward to the next thing) comes from engaged attached fans. **Pent-up anticipation** accumulates slowly during an absence from dormant fans' attachment and the catalogue's standing (S3 reassessment), has a ceiling, never grows from absence alone, and is mostly consumed by the comeback. The announcement and the first release reactivate dormant fans in proportion to attachment and legacy, lift catalogue listening and ticket demand, and draw press. Effects by band: unknown debut very little; established band normal excitement; beloved band after five years substantial reactivation; cult band after ten years intense niche interest; forgotten band little. Re-announcing gives no new exposure; an announcement whose project never arrives expires. Without an announcement the first release does the same, less.

**What the player sees.** Rough fan numbers, a rough visual split (casual following, regular listeners, devoted) and generated sentences on why fans are attached (the era most found you in, which songs gig regulars love, new listeners beyond the original scene, the size of the devoted core in rough words). No exact tier counts, percentages or scores. Inbox words for comebacks and announcements in the game's voice (VOICE.md).

**Balance.** Preserve: early-career pacing (the first sell-out around 15 evenings; retune if it goes to 35, not 17), reasonable attendance, sensible commercial growth, rarity of exceptional breakthroughs. Allowed to change: long-term composition, retention, catalogue listening, comebacks, differences between strategies. Tuning values in tuning.json and the C# defaults, as everywhere.

**Seams.** The fan state and its copy and save; gig resolution (conversion and promotion); attendance; record listening (new fans, first weeks, word of mouth); album weeks (instant devotion, era attachment); the change model (lapse and return); a new announcement command on the Career facade; the words module; CareerSim. The Career facade stays the one public seam: everything is driven through commands and Continue.

## Testing Decisions

- Tests drive the Career facade (commands and Continue) and read state and words, as the existing Sim tests do; no test reaches into private rules. Prior art: the gig resolution and attendance tests (S1), the listening and catalogue tests (S2), the album listening, change and identity tests (S3), the events-off fingerprint (wording excluded).
- Behaviour tests: a live-only band's regulars become devoted; the same set every week promotes less than varied sets with the same signature songs; a small adoring audience makes devoted fans from one record and a big hit converts a smaller share; inactivity makes fans dormant and devoted fans are almost never lost; a London gig doesn't re-engage elsewhere; an announcement after years away reactivates in proportion to legacy, a re-announcement adds nothing, an unfulfilled one expires; only alienated fans drift on a change of sound and devoted fans drift least; one divisive album keeps most devoted fans, several in a row erode them; overlapping era counts never inflate crowds or listeners.
- State tests: StateCopyTests covers the new fields; save round-trip and Normalize tests in the Save suite.
- CareerSim (Mac, only when Yaniv is away, one run at a time): the five measures per scene and approach; the six new strategies; 2-, 5- and 10-year hiatus runs; the four-band ten-year comeback test; the preserve-list tolerances, failing loudly when broken.

## Out of Scope

- Save migration from the two-tier model.
- Individual fans, names or personalities (counts only).
- Fan clubs, merchandise, crowdfunding and fan mail as systems (events may mention them).
- A band's reinvention history shaping its fans' appetite for change (noted for later).
- Screens (Windows tickets) beyond the audience screen's data.

## Further Notes

- Fans are not subscribers: "release constantly or your fans vanish" must never be the best strategy. Ten years for a masterpiece is a legitimate choice.
- Devotion's strategic payoff is earned artistic freedom: the deeper the relationship, the more room for creative risks.
- Every number here is a placeholder for CareerSim; the behavioural targets above are what tuning aims at.
