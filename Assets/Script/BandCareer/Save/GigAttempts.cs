using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;

namespace BandCareer.Save
{
    /// <summary>
    /// Turns a gig's saved attempts into what the Sim's PlayGig wants (S1-rules §4.3, UI_RESPONSE §3): one raw
    /// result per PLAY slot, from that slot's last attempt, and whether the gig was cut short. The Sim
    /// classifies the outcomes; this only reads what happened.
    /// </summary>
    public static class GigAttempts
    {
        public sealed class Reading
        {
            /// <summary>One entry per PLAY slot in set order; null = not reached.</summary>
            public List<RawSlotResult> Manual = new List<RawSlotResult>();
            /// <summary>Some PLAY slot wasn't finished or skipped: a quit, or a crash found on reopen.</summary>
            public bool CutShort;
            /// <summary>At least one song of the gig was ever loaded.</summary>
            public bool AnyAttempt;
        }

        /// <summary>
        /// Per PLAY slot, its last attempt (a restart makes a new one; the last counts):
        /// <list type="bullet">
        /// <item>completed: reached the end, with its fail flag, speed and best human result;</item>
        /// <item>skipped, or left unfinished while a later slot was then started: skipped;</item>
        /// <item>left unfinished with nothing started after it: the quit (or crash) happened here, not reached;</item>
        /// <item>no attempt, but a later slot was started (YARG couldn't load it): skipped, so later songs still count;</item>
        /// <item>no attempt and nothing later: not reached.</item>
        /// </list>
        /// Bots never count: a slot only bots played has no human result.
        /// </summary>
        public static Reading Read(IEnumerable<GigSlotRow> slots, IEnumerable<AttemptRow> attempts,
            IEnumerable<AttemptResultRow> results)
        {
            var reading = new Reading();
            var all = attempts.OrderBy(a => a.Id).ToList();
            reading.AnyAttempt = all.Count > 0;
            var byAttempt = results.ToLookup(r => r.AttemptId);

            foreach (var slot in slots.Where(s => s.Mode == SlotMode.Play.ToString()).OrderBy(s => s.Position))
            {
                var last = all.LastOrDefault(a => a.Position == slot.Position);
                bool laterStarted = all.Any(a => a.Position > slot.Position && (last == null || a.Id > last.Id));

                RawSlotResult raw;
                if (last == null)
                {
                    raw = laterStarted ? new RawSlotResult { SongKey = slot.SongKey, Skipped = true, ReachedEnd = false, AnyHuman = false } : null;
                }
                else if (last.Status == AttemptState.Completed)
                {
                    var humans = byAttempt[last.Id].Where(r => !r.IsBot).ToList();
                    var best = humans.OrderByDescending(r => r.FullCombo).ThenByDescending(r => r.Percent).FirstOrDefault();
                    raw = new RawSlotResult
                    {
                        SongKey = slot.SongKey,
                        ReachedEnd = true,
                        RealFail = last.RealFail,
                        Speed = last.Speed,
                        AnyHuman = best != null,
                        BestHumanPercent = best?.Percent ?? 0,
                        BestHumanFullCombo = best?.FullCombo ?? false,
                        BestHumanGoldStars = best?.GoldStars ?? false,
                    };
                }
                else if (last.Status == AttemptState.Skipped || laterStarted)
                {
                    raw = new RawSlotResult
                    {
                        SongKey = slot.SongKey, Skipped = true, ReachedEnd = false, RealFail = last.RealFail, Speed = last.Speed,
                    };
                }
                else
                {
                    raw = null;
                }

                reading.Manual.Add(raw);
                if (raw == null) reading.CutShort = true;
            }

            return reading;
        }
    }
}
