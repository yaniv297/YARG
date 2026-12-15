# T127 Money: the ledger, commitments and day jobs

**Status:** done 2026-12-16 (booking costs reserved; door-split reservations come with T128) · **Where:** Mac (needs dotnet) · **Depends on:** none · **Spec:** MONEY "Ledger", "Day jobs", "No debt"

Every money movement as a linked ledger entry (date, kind, amount, link to gig, booking, recording, release, project or campaign); funds = the balance; commitments reserved separately and released on fulfilment or cancellation (minus real charges); purchases need money available after commitments; day-job income every Monday. Existing gig fees, costs, recording and promotion spending move onto the ledger unchanged in amount.

**Done when:**
- [ ] Tests: balance = sum of entries; links resolve; reservations block over-commitment and release on cancel minus the charge; day jobs arrive weekly
- [ ] Save round trip, copy, Normalize
