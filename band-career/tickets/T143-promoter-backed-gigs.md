# T143 Money: promoter-backed gigs

**Status:** done 2026-12-16 (session 2; the job note called it T140, a number already taken) · **Where:** Mac (needs dotnet) · **Depends on:** T128 · **Spec:** DECISIONS "Records and money reviewed" (money never blocks an audience already earned), S6 Q20 (promoter-backed gigs stay available without an agent)

A band that has the crowd but not the money can still play a big room: a promoter carries every cost of the night (nothing reserved, the band can't lose) and pays the band a share of the ticket money. Self-promoted stays the riskier, better-paid choice.

- `Career.RequestBooking(..., promoterBacked: true)` at any venue but a flat-fee pub; the venue's answer is the same either way.
- `Career.EstimateGig` and a booking answer carry `Estimate.Promoter`: the same night's figures promoter-backed (so a CantCoverCosts refusal shows how it can still happen).
- The band's share is one number: `money.promoterShare` (0.05 of the ticket money), copied onto the deal (`VenueDeal.Share`), through `Deals.PromoterShare` so a booking agent or a promoter's memory of the band can improve it later (S6).
- Who comes, how they take it, fans and merch are the same under both deals.
- GigSim: every band books promoter-backed when a night could cost more than half its money available (`--promoter auto|never|always`); `money` command shows cash and gigs by deal.

**Done when:**
- [x] Tests: a broke band with the crowd plays the hall with a promoter; nothing reserved; never a loss; self-promoted pays more in a full house and loses in a thin one; the share is one number; a pub needs no promoter
