using System;
using System.Collections.Generic;
using System.Linq;

namespace BandCareer.Sim
{
    public enum VideoStyle
    {
        /// <summary>The band playing the song.</summary>
        Performance,
        /// <summary>A little story, acted out.</summary>
        Story,
        /// <summary>Cheap, home-made and odd: usually ignored, now and then it takes off.</summary>
        Odd,
    }

    /// <summary>A song's music video (Yaniv, 2026-12-20). It never runs out: its views keep climbing week by week.</summary>
    public sealed class MusicVideo
    {
        public int Id, RecordingId, Cost;
        public VideoStyle Style;
        public GameDate Made;
        /// <summary>The week, counting from one, in which it takes off; nought for never.</summary>
        public int Takeoff;
        public List<int> WeeklyViews = new List<int>();

        public int Views => WeeklyViews.Sum();
        public MusicVideo Copy()
        {
            var copy = (MusicVideo) MemberwiseClone();
            copy.WeeklyViews = new List<int>(WeeklyViews);
            return copy;
        }
    }

    public sealed partial class Career
    {
        public static readonly int[] VideoBudgets = { 100, 250, 500, 1000, 2500, 5000 };

        public static MusicVideo VideoOf(CareerState state, int recordingId) => state.Videos.FirstOrDefault(v => v.RecordingId == recordingId);

        /// <summary>
        /// Makes a song's video. It's paid for now, is out today (or on the song's release day) and brings people to the
        /// song like a push for its first weeks.
        /// </summary>
        public Outcome<MusicVideo> MakeVideo(CareerState state, int recordingId, VideoStyle style, int pounds)
        {
            if (VideoOf(state, recordingId) != null) throw new InvalidOperationException("that song already has a video");
            var made = Promote(state, recordingId, PromotionKind.Video, pounds);
            var video = NewVideo(made.State, made.Value, style);
            made.State.Videos.Add(video);
            return new Outcome<MusicVideo>(made.State, video);
        }

        private static MusicVideo NewVideo(CareerState s, Promotion p, VideoStyle style)
        {
            var rng = Rng.For(s.Seed, "video", p.RecordingId);
            double odds = style == VideoStyle.Odd ? 0.2 : style == VideoStyle.Story ? 0.09 : 0.06;
            int takeoff = rng.NextDouble() < odds ? rng.Int(3, 10) : 0;
            return new MusicVideo { Id = p.Id, RecordingId = p.RecordingId, Cost = p.Cost, Style = style, Made = p.Start, Takeoff = takeoff };
        }

        /// <summary>
        /// Monday's views. Videos bought before they were things of their own become real ones here, with the views they'd
        /// have had. A video that takes off says so, and sends people to the song.
        /// </summary>
        internal void VideoWeek(CareerState s)
        {
            foreach (var p in s.Promotions.Where(p => p.Kind == PromotionKind.Video && !p.ReleaseId.HasValue && p.Start <= s.Today))
                if (VideoOf(s, p.RecordingId) == null)
                    s.Videos.Add(NewVideo(s, p, VideoStyle.Performance));

            foreach (var video in s.Videos.Where(v => v.Made <= s.Today))
            {
                var rec = s.Recordings.FirstOrDefault(r => r.Id == video.RecordingId);
                if (rec == null || !s.Repertoire.TryGetValue(rec.SongKey, out var entry)) continue;
                int weeks = (s.Today.DaysSince(video.Made) + 6) / 7;
                while (video.WeeklyViews.Count < weeks)
                {
                    int week = video.WeeklyViews.Count + 1;
                    var rng = Rng.For(s.Seed, "video-week", video.Id, week);
                    double first = Tuning.Release.VideoReach * Math.Pow(video.Cost / (double) Tuning.Release.VideoCost, 0.6)
                                   * (video.Style == VideoStyle.Odd ? 0.6 : 1) * (0.6 + rec.Popularity / 100.0);
                    double views = first * (Math.Pow(0.7, week - 1) + 0.08);
                    bool takes = video.Takeoff > 0 && week >= video.Takeoff;
                    if (takes) views += first * 12 * Math.Pow(0.75, week - video.Takeoff);
                    video.WeeklyViews.Add((int) Math.Round(views * (1 + rng.Signed(0.2))));
                    // Only news while it is news: weeks filled in after the fact change nothing.
                    if (week != video.Takeoff || week != weeks || World.Scenes.Count == 0) continue;
                    double world = World.Scenes.Sum(x => Listening.WorldSize(Tuning.Release, x.Id));
                    foreach (var scene in World.Scenes)
                        rec.In(scene.Id).Pending += first * 6 * Listening.WorldSize(Tuning.Release, scene.Id) / world;
                    s.Buzz = Math.Min(1, s.Buzz + 0.05);
                    Post(s, "release", "The video for " + entry.Song.Title + " is taking off",
                        "People keep sending it to each other. Expect plenty more listens.", recordingId: rec.Id, id: -(6000000 + video.Id));
                }
            }
        }
    }
}
