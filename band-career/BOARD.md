# Band Career board

Local tickets only (never ClickUp, no GitHub issues). Spec: `specs/S1-first-playable.md`; rules in detail: `specs/S1-rules.md`. Terms: `GLOSSARY.md`.
Statuses: todo, doing, blocked, done. Update a ticket's status line and this table together.

**Now (Mac, before the laptop):** re-run GigSim on the new audience maths, add player-time + career questions to it, fix the venue ladder for pop/metal/prog, then S2 singles (T26–T35, spec agreed 2026-12-15). ChatGPT is auditing `reports/scenes-for-review.md`. Sim tests: `cd tests/BandCareer.Sim.Tests && ~/.dotnet/dotnet test` (180 passing on 2026-12-15).
**When the laptop arrives:** T14, then T15–T24, then T25.

| Ticket | What | Status | Where | Depends on |
|---|---|---|---|---|
| [T01](tickets/T01-rating-pipeline.md) | Rating pipeline | done | Mac | — |
| [T02](tickets/T02-rate-the-sample.md) | Rate the sample | done | Yaniv + ChatGPT, then Mac | T01 |
| [T03](tickets/T03-world-data-scenes-london-tuning.md) | World data: scenes, London, tuning | done | Mac | — |
| [T04](tickets/T04-sim-foundation-tests-rng-data-song-lookup.md) | Sim foundation: tests, RNG, data, song lookup | done | Mac (code); tests run with dotnet | T03 |
| [T05](tickets/T05-calendar-and-continue.md) | Calendar and Continue | done | Mac | T04 |
| [T06](tickets/T06-repertoire-mastery-debut-rehearsal.md) | Repertoire, mastery, debut, rehearsal | done | Mac | T04 |
| [T07](tickets/T07-performance-rules.md) | Performance rules | done | Mac | T06 |
| [T08](tickets/T08-audience-and-attendance.md) | Audience and attendance | done | Mac | T04 |
| [T09](tickets/T09-booking.md) | Booking | done | Mac | T05, T08 |
| [T10](tickets/T10-reception-and-simulated-slots.md) | Reception and simulated slots | done | Mac | T06, T08 |
| [T11](tickets/T11-gig-resolution-and-breakdown.md) | Gig resolution and breakdown | done | Mac | T07, T09, T10 |
| [T12](tickets/T12-words.md) | Words | done | Mac | T11 |
| [T13](tickets/T13-gigsim-tool.md) | GigSim tool | done | Mac (needs dotnet) | T11 |
| [T14](tickets/T14-laptop-setup-and-spike-checklist.md) | Laptop setup + spike checklist | todo | Windows (Yaniv + Claude) | — |
| [T15](tickets/T15-saving.md) | Saving | todo | Mac (code), Windows (verify) | T11, T14 |
| [T16](tickets/T16-screen-kit.md) | Screen kit | todo | Windows | T14 |
| [T17](tickets/T17-your-bands-and-create-band.md) | Your bands + Create band | todo | Windows | T15, T16 |
| [T18](tickets/T18-home-and-continue-and-inbox-preview.md) | Home + Continue + inbox preview | todo | Windows | T17 |
| [T19](tickets/T19-repertoire.md) | Repertoire | todo | Windows | T17 |
| [T20](tickets/T20-live-venues-and-booking.md) | Live: venues and booking | todo | Windows | T18 |
| [T21](tickets/T21-setlist-builder-and-playing-the-gig.md) | Setlist builder + playing the gig | todo | Windows | T19, T20 |
| [T22](tickets/T22-gig-report.md) | Gig report | todo | Windows | T21 |
| [T23](tickets/T23-inbox.md) | Inbox | todo | Windows | T18 |
| [T24](tickets/T24-designer-view.md) | Designer view | todo | Windows | T22 |
| [T25](tickets/T25-first-playtest-and-tuning.md) | First playtest + tuning | todo | Yaniv | T02, T22 |
| [T26](tickets/T26-recordings-and-releases-data.md) | S2: recordings and releases data | todo | Mac | T11 |
| [T27](tickets/T27-studio-recording.md) | S2: studio recording | todo | Mac | T26 |
| [T28](tickets/T28-weekly-listening-model.md) | S2: weekly listening model | todo | Mac | T27 |
| [T29](tickets/T29-promotion-and-radio.md) | S2: promotion and radio | todo | Mac | T28 |
| [T30](tickets/T30-sparks-and-catalogue.md) | S2: sparks and catalogue | todo | Mac | T28 |
| [T31](tickets/T31-releases-at-gigs.md) | S2: releases at gigs | todo | Mac | T28 |
| [T32](tickets/T32-popularity.md) | S2: popularity | todo | Mac | T28, T31 |
| [T33](tickets/T33-release-words-and-inbox.md) | S2: release words and inbox | todo | Mac | T29, T30, T31 |
| [T34](tickets/T34-careersim.md) | S2: CareerSim | todo | Mac (needs dotnet) | T29, T30, T31 |
| [T35](tickets/T35-s2-tuning-report.md) | S2: tuning report | todo | Mac, then Yaniv + ChatGPT | T34 |
| [T36](tickets/T36-records-screens.md) | S2: Records screens | todo | Windows | T16, T19, T33 |
| [T37](tickets/T37-venue-looks.md) | Venue looks: each gig loads a fitting YARG venue | todo | Windows (Yaniv + Claude) | T14, T21 |

**S2 singles:** spec `specs/S2-singles.md` (agreed 2026-12-15), tickets T26–T36. **After S2:** more cities, invitations, My Band tabs, EP/album.
