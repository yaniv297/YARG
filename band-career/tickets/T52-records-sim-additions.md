# T52 Records: Sim additions from the screen answers (Mac)

**Status:** todo. Decisions: DECISIONS.md "Recording screens answers (2026-12-15)". Spec: specs/S2-records-screens.md section 7.

1. **Studio days:** a session takes today and tomorrow. `RecordSingle` refuses if a gig is booked on either day and says when the band is next free; `RequestBooking` refuses studio days ("You're in the studio."). The state keeps the studio days for the header strip. Shared with album sessions (T39).
2. **Friday releases:** `ScheduleSingle` allows the first Friday at least 14 days after recording, then Fridays only.
3. **Move or cancel a release:** new commands, free until 7 days before release, then locked. Cancelling unschedules; the recording stays, and booked promotion moves with it.
4. **Usual take:** before a manual studio session, the band's usual (simulated) take is drawn and stored, fixed with no reroll. The result lets the player use either take; playing never leaves you worse off.
5. **Per-song sung-back history:** `SungBackOn` (date, gig) and `TimesSungBack` per song. The inbox milestone stays once per career, plus a rare remarkable case (a song first sung back long after release, or an overlooked track); ordinary sing-alongs are only logged.
6. **Popularity words** (Words, thresholds in tuning) and **standing among fans** as a separate measure (fan favourite: attachment relative to the band's following). Keep **peak popularity** per recording.
7. `Recording.Moments` and `Message.RecordingId` (spec section 7, items 2 and 3).

Test-first, like the rest of the Sim. Run it after the current tuning and S3 agents finish (it touches Listening.cs and Career.Records.cs).
