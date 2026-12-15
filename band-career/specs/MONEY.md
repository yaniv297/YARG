---
id: MONEY
title: Money - control over the scale of your ambition
labels: [draft]
status: draft 2026-12-16, from DECISIONS.md "Early career and money", "Money, grilling round 1" and "round 2"
builds on: S1-rules.md (gig fees and costs, funds), S2-singles.md (recording, promotion), S3-albums.md (album recording and campaigns), PACKED-rooms.md (fill), FANS-devotion.md (tiers)
tickets: BOARD.md (T126-T134)
---

# MONEY: Money

## Problem Statement

Money was never designed. A band starts with £500; its only income is gig fees minus costs (a small pub nets about £20) and the odd event fee; a single costs £400 to record plus £100-600 to promote. A band that gigs monthly can never afford a record, so the game quietly requires weekly gigging, and a studio-first band can't fund its debut. Records earn nothing, devoted fans spend nothing, and promotion is three fixed packages that never grow with the band. Money doesn't buy choices or ambition; it just blocks.

## Solution

Money buys opportunities and artistic freedom, never success. A small steady day-job income means every band can always make affordable recordings. Income grows with the career: gigs paid by venue deal (a packed club pays, a half-empty big room can lose), merch that rewards devotion, a little per listen from every record, direct sales that keep going for years, syncs as windfalls, and a catalogue that can eventually fund the band. Recording comes in three levels chosen per song, with songs that need more resources costing more. Promotion is channels the player can scale, from a local push to a £50,000 album campaign. Committed costs are reserved, there's no debt and no game over, and the player always sees exact money, money available after commitments, a monthly summary and estimates before deciding. Quiet milestones mark the band's money growing up.

## User Stories

1. As a player, I want a little money coming in every week from day jobs, so that I can always afford a cheap recording.
2. As a player gigging monthly, I want to afford home-recorded singles and a basic-studio album within my first year, so that a monthly rhythm is a real career.
3. As a studio-first player, I want to fund a cheap debut album without gigging, so that I can start with records.
4. As a player, I want gigs paid by the venue's deal (flat fee, door split, or guarantee plus a percentage), so that choosing the right room matters.
5. As a player booking a gig, I want to see the worst-case loss, the expected earnings and the sold-out earnings, so that I understand the risk without doing sums.
6. As a player, I want the worst-case cost of a booking reserved when I confirm it, so that losses are real and I can't over-commit.
7. As a player cancelling, I want reserved money back minus any real cancellation charge, so that reserved money isn't treated as spent.
8. As a player, I want merch money at gigs, more from devoted fans and packed rooms, so that a devoted following pays its way.
9. As a player, I want a little money from every listen of every record, so that old records keep earning.
10. As a player, I want devoted and established fans to buy new records in their first weeks, and new fans to buy old ones later, so that direct sales feel like real support.
11. As a player with a beloved cult album, I want strong sales for its size, so that depth pays as well as breadth.
12. As a player, I want syncs and event fees as occasional windfalls, so that luck can fund a big idea.
13. As a player, I want to record each song at home, in a basic studio or in a professional studio, so that I can spend where it matters.
14. As a player, I want songs that need strings, horns or heavy layering to cost more to record, so that ambitious arrangements are a real decision.
15. As a player, I want a better studio to help demanding songs more, never to change a song's character, so that expensive isn't automatically better.
16. As a player, I want to mix studio levels on one album, so that the closing track can get the big budget.
17. As a player, I want promotion channels (local, specialist publicity, radio, general publicity) that reach different audiences, so that I choose who hears a record.
18. As a player, I want to scale a campaign's budget as the band grows, so that a successful band can put real money behind an album.
19. As a player, I want promotion to raise exposure, never appeal, with diminishing returns, so that money can't buy a hit.
20. As a player, I want exact money, money available after commitments and a monthly summary on the home screen, so that I always know where I stand.
21. As a player, I want a transaction history linked to gigs, releases and projects, so that I can see what a record cost and earned.
22. As a player, I want quiet milestones when a single or album pays for itself and when my catalogue can fund the next record, so that money growing up feels like progress.
23. As a player, I want no debt and nothing I can't recover from, so that a bad stretch never ends the career.
24. As an established band, I want money to stop blocking small things, so that ambition, not £150, is the question.
25. As a designer, I want CareerSim to report money by approach and by effort, so that every rhythm is viable and constraints ease as bands grow.

## Implementation Decisions

**Ledger.** Every money movement is a ledger entry in the save: date, kind (gig fee, merch, streaming, direct sales, sync, event, day job; recording, promotion, gig costs, cancellation), amount, and a link to its gig, booking, recording, release, project or campaign. Funds are the ledger's balance. Commitments are separate reserved entries released on fulfilment or cancellation. The monthly summary, transaction history and per-release finances are queries over it.

**Day jobs.** A fixed weekly amount (placeholder £40) on each Monday, whatever the band does. No expenses, job management or energy; "go full-time" waits for a time or energy system.

**Gigs and venue deals.** Each venue has a deal: flat fee, door split, or guarantee plus a percentage, with defaults by size and kind (pubs flat fee; clubs guarantee plus percentage; theatres and up door split; a seated arts centre may guarantee). Ticket prices rise with tier and the band's stature. Booking shows three estimates from the attendance forecast: maximum loss, expected earnings, sold-out earnings. Under a door split the band's share of venue costs is the maximum unavoidable expense and is reserved at confirmation; fill (PACKED) decides the result.

**Merch.** Per person at each gig by crowd group (locals and casual a little, established more, devoted most), times a small packed-room lift, after merch costs. Automatic, no inventory.

**Record income.** Every listen of every released recording pays a small rate (streaming). Direct sales: a share of deeper fans buy a new record in its first weeks, at a lower rate thereafter for good (new fans buy older records); a record's attachment raises its purchase rate (beloved records sell better for their listeners). Prices per single and album are placeholders. Syncs and event fees as today, through the ledger.

**Recording.** Three levels chosen per song: home, basic studio, professional (premium production and producers in S6). Cost per song = level price x a recording-demands multiplier (T126: an optional 1-5 song attribute, default 2; about 0.7x at 1 to about 2.5x at 5). Better facilities raise recorded appeal a little for demanding songs (recording demands and the song's dynamics or complexity), never change its character; a demanding song on thin resources has a small risk of a shortcoming. Album tracks mix levels freely.

**Promotion.** Channels: local promotion (fans near home, gig-goers), specialist publicity (compatible scenes, through the press), radio (repeated exposure, broad), general publicity (awareness beyond existing fans); international promotion with S5. A campaign = channels x budget, optionally with an objective (an album campaign builds anticipation and sustained listening). Presets first (small, medium, large per release kind), built on the channels so they can later be set one by one. Returns diminish within the same audience; budgets scale with no fixed cap. Promotion raises exposure only.

**No debt.** A purchase needs money available after commitments. Losses come only from reserved commitments, so funds never go negative and nothing is forgiven.

**Milestones.** Inbox news, in the game's voice, the first time: a single recovers its recording and promotion costs; an album does; rolling twelve months of catalogue income covers a standard basic-studio album; it covers a professional one; music income clearly exceeds the day jobs. Understated, not objectives.

**What the player sees.** Exact money and money available after commitments in the header; a monthly summary by default (income by source, spending by kind, net, upcoming commitments); the history; estimates before deciding (bookings, campaigns, recording costs per song and level).

**Calibration targets (CareerSim).** Monthly gigging plus day jobs affords a basic-studio album in year one; studio first funds a cheap debut without gigs; weekly gigging affords studio singles and promotion sooner; established local bands regularly afford studio recording and modest promotion; cult bands fund ambitious albums; major independents fund big campaigns; established bands never agonise over small costs. All rates in tuning.json and the C# defaults.

**Seams.** Funds and commitments on the state; gig resolution (deal, merch); booking (estimates, reservations, cancellation); Monday (day jobs, streaming, sales); recording (levels, demands); promotion (channels, budgets); words; CareerSim. Through the Career facade as always.

## Testing Decisions

- Facade-level behaviour tests, like the existing records and gig tests: day jobs arrive weekly; a flat-fee pub pays its fee; a door-split room pays more packed and loses half empty, never more than reserved; booking estimates bracket the result; cancelling releases the reservation minus the charge; merch rises with devotion and fill; streaming pays per listen and old records keep earning; direct sales spike at release and continue; a beloved record sells more per listener; recording cost follows level and demands; a better studio helps a demanding song more than a simple one; promotion raises exposure, never like rates, with diminishing returns; milestones fire once.
- Ledger tests: the balance equals the sum of entries; links resolve; save round trip and copy (StateCopyTests, Save tests).
- CareerSim (heavy, one run at a time): money by approach (weekly, monthly, studio first, album routes) and by effort checkpoints (20, 50, 100, 250 songs played), checking the calibration targets; no sensible approach stalls for money.

## Out of Scope

- Labels, advances, label recording budgets, producers, ownership, publishing and royalty splits (S6).
- International promotion and touring costs (S5).
- Personal expenses, jobs, energy and going full-time.
- Merch designs and inventory, vinyl pressings.

## Further Notes

- Today's numbers (£500 start, pub nets £20, single £400) are replaced, not tuned: CareerSim calibrates the new economy against the targets above.
- Financial progression should feel liberating: hard choices early, artistic freedom later.
