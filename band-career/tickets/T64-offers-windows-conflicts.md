# T64 Offers, windows and conflicts

**Status:** todo · **Where:** Mac · **Depends on:** T56, T57 · **Spec:** S4-events "Offers, windows and conflicts"

Test first. Offer lifecycle (open, accepted, declined, expired, cancelled after accepting); windows by kind from `events.windows`; conflicts (a booked gig that day, studio days, a locked release) listed on the offer and checked again on accept, with a plain refusal naming the clash; decline and ignore change only the log; the person can ask again later. Continue stops only for an offer that would otherwise expire before its next normal stop (a gig day or 7 days); never for news, reviews or fan stories; the offer can be dismissed at once, no forced decision. Cancelling an accepted special gig uses the normal cancellation rules, with consequences that grow the shorter the notice, and counts as a let-down with the person. The outstanding offers list: every open offer and decision with its deadline and conflicts.

**Done when:**
- [ ] Each kind's window comes from tuning
- [ ] Accepting with a conflict is refused with a plain message naming it
- [ ] Declining or ignoring changes nothing but the log
- [ ] Continue stops on the day an offer arrives that would expire before its next normal stop, and for no other event
- [ ] Cancelling two months ahead costs less than cancelling on the day; the outstanding offers list holds every open offer with its deadline
