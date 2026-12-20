using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;

namespace BandCareer.Game
{
    public enum NightPhase
    {
        /// <summary>A simulated song is on: its snippet plays.</summary>
        Song,
        /// <summary>A song has finished and the crowd's reaction is shown.</summary>
        Reveal,
        /// <summary>The set has stopped on a song the band plays for real.</summary>
        Turn,
        /// <summary>That song is being played in YARG.</summary>
        Playing,
        /// <summary>The set is done and the crowd wants one more.</summary>
        Encore,
        /// <summary>The set is over; the gig report is next.</summary>
        Over,
    }

    /// <summary>One line of the gig night's live feed.</summary>
    public readonly struct FeedLine
    {
        public readonly string Text;
        /// <summary>A song's title, before its lines.</summary>
        public readonly bool Heading;

        public FeedLine(string text, bool heading)
        {
            Text = text;
            Heading = heading;
        }
    }

    /// <summary>
    /// Tonight's gig as the gig night screen goes through it, song by song. It only tells the night: the reactions come
    /// from the Sim (worked out against the state before the gig, exactly as the gig will count them) and the gig is
    /// still resolved once, at the end, from the save. Lives in CareerGig across YARG's scene changes.
    /// </summary>
    public sealed class CareerGigNight
    {
        public readonly int BookingId;
        /// <summary>The state before the gig, which every reaction is told against.</summary>
        public readonly CareerState Before;
        public readonly List<GigNightSong> Songs;
        /// <summary>The other band on the bill, and whether their set is still on stage.</summary>
        public readonly GuestSet Guest;
        public bool GuestOn;

        /// <summary>The other band's set is over: the crowd is left how they left it. For show only.</summary>
        public void GuestPlayed() => Vibe = (Vibe + Guest.Reaction) / 2.0;
        public readonly List<FeedLine> Feed = new List<FeedLine>();

        /// <summary>A festival set: how many are watching, song by song (null at any other gig).</summary>
        public readonly FestivalCrowdFlow Crowd;
        /// <summary>How many came or went after the last song.</summary>
        public int CrowdMoved { get; private set; }

        /// <summary>The meter's level, nought to one: the crowd's running mood, as the gig's momentum counts it.</summary>
        public double Vibe { get; private set; } = GigVibe.Start;

        public int At { get; private set; }
        public NightPhase Phase { get; private set; }
        public GigNightSong Current => At < Songs.Count ? Songs[At] : null;
        public bool HalfwayTold { get; private set; }

        /// <summary>The songs' bands so far, in order (null where nobody could tell).</summary>
        public readonly List<ReactionBand?> Heard = new List<ReactionBand?>();

        /// <summary>Tonight's lines so far, newest first, so the feed doesn't repeat itself.</summary>
        private readonly List<string> _used = new List<string>();

        /// <summary>Only a long set can earn an encore, and only one.</summary>
        public const int EncoreSetMinutes = 60;
        private const double EncoreVibe = 0.5;
        private bool _encoreDue;

        /// <summary>The encore that was chosen, or null.</summary>
        public GigNightSong EncoreSong { get; private set; }

        public void AddEncore(GigNightSong song)
        {
            if (Phase != NightPhase.Encore) return;
            EncoreSong = song;
            Songs.Add(song);
            Begin();
        }

        public void DeclineEncore()
        {
            if (Phase != NightPhase.Encore) return;
            Phase = NightPhase.Over;
            Say(GigNightWords.SetOver(Before, BookingId));
        }

        public CareerGigNight(CareerState before, int bookingId, List<GigNightSong> songs)
        {
            Before = before;
            BookingId = bookingId;
            Songs = songs;
            Guest = global::BandCareer.Game.UI.CareerApp.Career.GuestSetOf(before, before.Bookings.FirstOrDefault(b => b.Id == bookingId));
            GuestOn = Guest?.Opens == true;
            var booking = before.Bookings.FirstOrDefault(b => b.Id == bookingId);
            _encoreDue = booking != null && global::BandCareer.Game.UI.CareerApp.Career.SlotMinutes(before, booking) >= EncoreSetMinutes;
            if (booking?.Festival != null)
            {
                // The same crowd the gig will count, from the same state: the counter and the report agree.
                var world = global::BandCareer.Game.UI.CareerApp.World;
                var venue = world.City.Find(booking.VenueId);
                if (venue != null)
                    Crowd = global::BandCareer.Game.UI.CareerApp.Career.CrowdFlowFor(before, booking, Attendance.Compute(world, before, venue, booking.Date, false), songs.Count);
            }

            Begin();
        }

        /// <summary>"Loud went down a storm.", once the song's reaction is known.</summary>
        public string Verdict(GigNightSong song) => song?.Tonight == null ? null : song.Title + " " + song.Tonight.Words + ".";

        /// <summary>The snippet is halfway: the crowd's first reaction. False if it was already told.</summary>
        public bool Halfway()
        {
            if (Phase != NightPhase.Song || HalfwayTold) return false;
            HalfwayTold = true;
            var song = Current;
            Say(GigNightWords.During(Before, BookingId, song.SongKey, song.Tonight?.Band, _used));
            return true;
        }

        /// <summary>The simulated song is over (or skipped ahead): its reaction, and the vibe moves.</summary>
        public void Reveal()
        {
            if (Phase != NightPhase.Song && Phase != NightPhase.Playing) return;
            var song = Current;
            var band = song.Tonight?.Band;
            if (!HalfwayTold) Say(GigNightWords.During(Before, BookingId, song.SongKey, band, _used));
            HalfwayTold = true;
            if (GigNightWords.End(Before, BookingId, song.SongKey, band, _used) is string end) Say(end);
            Vibe = GigVibe.After(global::BandCareer.Game.UI.CareerApp.World.Tuning.Reception.SetOrder, Vibe, Heard.Count(b => b != null), song.Tonight?.Reaction, song.Tonight?.FansKnow == true);
            Heard.Add(band);
            CrowdMoved = 0;
            if (Crowd != null && song.Tonight != null)
                foreach (var change in Crowd.Step(song.Tonight.Reaction))
                {
                    CrowdMoved += change.Delta;
                    Say(change.Why);
                }

            Phase = NightPhase.Reveal;
        }

        /// <summary>The band's own song is being played in YARG.</summary>
        public void StartPlaying()
        {
            if (Phase == NightPhase.Turn) Phase = NightPhase.Playing;
        }

        /// <summary>Backed out before the song started: the set waits on it again.</summary>
        public void BackToTurn()
        {
            if (Phase == NightPhase.Playing) Phase = NightPhase.Turn;
        }

        /// <summary>The band's own song has been played to the end; <paramref name="tonight"/> is how it went down (null if it can't be told).</summary>
        public void Played(SongTonight tonight)
        {
            if (Phase != NightPhase.Playing) return;
            Current.Tonight = tonight;
            HalfwayTold = false;
            Reveal();
        }

        /// <summary>On to the next song, or the end of the set.</summary>
        public void Next()
        {
            if (Phase != NightPhase.Reveal) return;
            At++;
            Begin();
        }

        public void End() => Phase = NightPhase.Over;

        private void Begin()
        {
            HalfwayTold = false;
            if (At >= Songs.Count)
            {
                if (_encoreDue && Vibe >= EncoreVibe)
                {
                    _encoreDue = false;
                    Phase = NightPhase.Encore;
                    Say("They're shouting for more.");
                    return;
                }

                Phase = NightPhase.Over;
                Say(GigNightWords.SetOver(Before, BookingId));
                return;
            }

            var song = Current;
            bool played = song.Mode == SlotMode.Play;
            Feed.Add(new FeedLine(song.Title, true));
            Say(GigNightWords.Start(Before, BookingId, song.SongKey, At == 0, played, _used));
            Phase = played ? NightPhase.Turn : NightPhase.Song;
        }

        private void Say(string line)
        {
            if (string.IsNullOrEmpty(line)) return;
            Feed.Add(new FeedLine(line, false));
            _used.Insert(0, line);
        }
    }
}
