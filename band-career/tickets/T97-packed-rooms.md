# T97 Packed rooms: atmosphere, conversion, turned-away demand, buzz

**Status:** done 2026-12-16 (packed and turned-away gig words left for T135; tuning in T98) · **Where:** Mac (needs dotnet) · **Depends on:** T88 · **Spec:** PACKED-rooms

Fill (attendance / capacity, demand above capacity = packed) feeds an atmosphere term in reception, an atmosphere factor on every conversion step (multiplying T88's meaning), a turned-away demand memory that brings those people back more readily next time, an extra buzz for sell-outs, and a warmer promoter after a sell-out. A big thin room keeps its exposure but converts a smaller share. Gig report lines for packed, turned away and thin rooms. Tuning section `atmosphere`.

**Done when:**
- [ ] Tests: packed beats thin for the same crowd (reaction and conversion share); turned-away people come back more readily and it fades; sell-out buzz; a thin big room still reaches more new faces in absolute numbers
- [ ] Words tests cover the new lines
