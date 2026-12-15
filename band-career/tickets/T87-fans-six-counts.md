# T87 Fans: six counts, alienated and lost, era attachment

**Status:** done 2026-12-16 · **Where:** Mac (needs dotnet) · **Depends on:** T46 · **Spec:** FANS-devotion "State" and "Era attachment"

Per scene and place (London, elsewhere): casual, established, devoted, each engaged or dormant; alienated (replaces lapsed) and lost; overlapping era-attachment counts. Unique-fan totals for crowds, listeners and ticket buyers never add era counts. Existing rules read the new totals so behaviour is unchanged until T88-T92 (casual = casual, devoted = established + devoted for now). No save migration.

**Done when:**
- [ ] State, copy (StateCopyTests), save round-trip and Normalize (Save tests)
- [ ] All existing Sim tests pass with the old behaviour preserved
