# T77 Real artists: player exclusion list, the support role, Bones Garage

**Status:** todo · **Where:** Mac (Sim), Windows (settings screen) · **Depends on:** T55, T61 · **Spec:** S4-events "Real artists"; DECISIONS "Overnight review: rulings (2026-12-16)"

No artist is left out for real-world controversy. Instead the career settings hold an **exclusion list** of real artists (empty by default) that the player edits. An excluded artist never appears in that save: not in events, festival lineups, support slots or world releases. Changing the list mid-save affects only what happens next; history stays.

The `support` role (opens a show the band headlines) joins the selectors next to `headline`. Bones Garage is a very small Israeli independent artist (`known_in: il`) with a tiny chance to appear on an Israeli festival lineup or to take a support slot. Its songs stay out of the world catalogue.

**Done when:**
- [ ] `CareerSettings` carries the exclusion list (artist keys); it saves, loads and copies (StateCopyTests)
- [ ] The cast, festival lineup and world-release pickers skip excluded artists (a test per picker)
- [ ] A `support` artist selector, tested like `headline`
- [ ] Bones Garage in real_artists.json after the rating import; one Israeli festival pool lists it at a tiny weight
- [ ] Settings screen: a searchable artist list with checkboxes (Windows, with T75)
