using System;
using System.Collections.Generic;
using System.Linq;

namespace BandCareer.Sim
{
    public sealed class ProjectSessionResult
    {
        /// <summary>New recordings made for the project, in studio order.</summary>
        public List<Recording> Recordings = new List<Recording>();
        /// <summary>Unreleased recordings whose take this session replaced (same recording, new take).</summary>
        public List<Recording> Replaced = new List<Recording>();
        /// <summary>Takes played this session, as rehearsal plays (mastery).</summary>
        public RehearsalSummary Takes;
        /// <summary>Songs that still need mastering; they weren't recorded or paid for.</summary>
        public List<string> NotMastered = new List<string>();
        public int Cost;
        /// <summary>The studio days used (only when something was recorded).</summary>
        public GameDate? FirstDay;
        public GameDate? LastDay;
        /// <summary>Set when a booked gig is in the way: nothing happened.</summary>
        public string Refusal;
        public GameDate? NextFree;
        /// <summary>Per recorded song: the player's best take and the band's usual take, and which one was used.</summary>
        public List<TakeOption> TakeOptions = new List<TakeOption>();
    }

    public sealed class TracklistChange
    {
        public bool Added;
        /// <summary>Why it wasn't added, in plain words.</summary>
        public string Refusal;
        /// <summary>Added, with something worth saying (a fourth song by one artist when the cap isn't enforced).</summary>
        public string Note;
    }

    /// <summary>Which formats a tracklist is valid as (guidelines, count and duration together).</summary>
    public sealed class FormatCheck
    {
        public int Tracks;
        public double Minutes;
        public bool Ep;
        public bool Album;
        /// <summary>An album past the album's duration range: a long or double album.</summary>
        public bool Long;

        public bool Valid(ReleaseKind kind) => kind == ReleaseKind.EP ? Ep : kind == ReleaseKind.Album && Album;
    }

    public sealed class ArtistCapCheck
    {
        public string Artist;
        /// <summary>Tracks by that original artist already on the tracklist (not counting this song).</summary>
        public int OnRecord;
        public int Max;
        /// <summary>Adding it would go past album.maxTracksPerArtist.</summary>
        public bool OverCap;
        /// <summary>False only when over the cap and album.enforceArtistCap is on.</summary>
        public bool Allowed;
        /// <summary>The plain refusal (enforced) or note (not enforced) when over the cap, else null.</summary>
        public string Message;
    }

    /// <summary>
    /// S3 album projects (specs/S3-albums.md "Album projects", "Formats", "Track picking"). A project only points at
    /// recordings; it stays editable until finalised. Recording follows the S2 mastery rule and the studio rule (Studio).
    /// </summary>
    public sealed partial class Career
    {
        public Outcome<AlbumProject> StartProject(CareerState state, string title, ReleaseKind format, string artwork = null)
        {
            CheckProjectFormat(format);
            var next = state.Clone();
            var p = new AlbumProject
            {
                Id = next.TakeId(), Title = string.IsNullOrWhiteSpace(title) ? null : title.Trim(), Format = format, StartedOn = next.Today, Artwork = artwork,
            };
            next.Projects.Add(p);
            return new Outcome<AlbumProject>(next, p);
        }

        /// <summary>Names (or renames) a record still in the works. It needs a name before it's finalised.</summary>
        public Outcome<AlbumProject> RenameProject(CareerState state, int projectId, string title)
        {
            if (string.IsNullOrWhiteSpace(title)) throw new ArgumentException("a record needs a name", nameof(title));
            var next = state.Clone();
            var p = Editable(next, projectId);
            p.Title = title.Trim();
            return new Outcome<AlbumProject>(next, p);
        }

        public Outcome<AlbumProject> SetFormat(CareerState state, int projectId, ReleaseKind format)
        {
            CheckProjectFormat(format);
            var next = state.Clone();
            var p = Editable(next, projectId);
            p.Format = format;
            return new Outcome<AlbumProject>(next, p);
        }

        /// <summary>The artwork is the player's; it has no effect on anything.</summary>
        /// <summary>A single's cover. It changes nothing but the look.</summary>
        public Outcome<Release> SetSingleArtwork(CareerState state, int releaseId, string artwork)
        {
            var next = state.Clone();
            var release = next.Releases.First(r => r.Id == releaseId && r.Kind == ReleaseKind.Single);
            release.Artwork = artwork;
            return new Outcome<Release>(next, release);
        }

        public Outcome<AlbumProject> SetArtwork(CareerState state, int projectId, string artwork)
        {
            var next = state.Clone();
            var p = Project(next, projectId);
            p.Artwork = artwork;
            if (p.ReleaseId.HasValue)
            {
                var rel = next.Releases.FirstOrDefault(r => r.Id == p.ReleaseId.Value);
                if (rel != null) rel.Artwork = artwork;
            }

            return new Outcome<AlbumProject>(next, p);
        }

        /// <summary>
        /// A studio session for the project: about album.studioDaysPerTrack days per song, starting today. Takes played for
        /// real count as rehearsal plays (mastery); a mastered song needs no take (simulated, capped at the band's best).
        /// Songs still unmastered are left out. A song with an unreleased recording gets its take replaced (same recording);
        /// a released recording can't be replaced. Refused, with nothing done, when a booked gig falls on the studio days.
        /// The usual take works as for singles (<see cref="RecordSingle"/>): drawn before the session, and the player can pick it.
        /// </summary>
        /// <param name="levels">MONEY T130: each song's studio level (basic when not given); one album can mix them freely.</param>
        public Outcome<ProjectSessionResult> RecordForProject(CareerState state, int projectId, IEnumerable<string> songKeys,
            IEnumerable<RawSlotResult> takes = null, IEnumerable<string> useUsualTake = null, IDictionary<string, StudioLevel> levels = null)
        {
            var t = Tuning.Album;
            var keys = (songKeys ?? Enumerable.Empty<string>()).ToList();
            if (keys.Count == 0) throw new ArgumentException("no songs for the session", nameof(songKeys));
            if (keys.Distinct().Count() != keys.Count) throw new ArgumentException("a song is in the session twice", nameof(songKeys));
            Editable(state, projectId);
            foreach (var k in keys)
            {
                if (!state.Repertoire.ContainsKey(k)) throw new ArgumentException("song not in the repertoire: " + k);
                var existing = state.Recordings.FirstOrDefault(r => r.SongKey == k);
                if (existing != null && existing.FirstReleaseId.HasValue)
                    throw new ArgumentException("this song's recording is already released and can't be replaced; add it to the tracklist as it is: " + k);
            }

            var takeList = (takes ?? Enumerable.Empty<RawSlotResult>()).ToList();
            if (takeList.Any(x => !keys.Contains(x.SongKey))) throw new ArgumentException("a take is for a song not in this session", nameof(takes));
            var usualWanted = UsualWanted(keys, useUsualTake);

            var studio = Studio.Check(state, SessionDays(t, keys.Count));
            if (!studio.Free)
            {
                return new Outcome<ProjectSessionResult>(state.Clone(), new ProjectSessionResult
                {
                    Refusal = Studio.Refusal(state, studio, "project:" + projectId), NextFree = studio.NextFree,
                });
            }

            var usual = keys.ToDictionary(k => k, k => UsualTakeOf(state, k));
            foreach (var k in usualWanted)
                if (usual[k] == null) throw new ArgumentException("only a song mastered before the session has a usual take: " + k, nameof(useUsualTake));
            var rehearsed = RecordRehearsal(state, takeList);
            var next = rehearsed.State;
            var result = new ProjectSessionResult { Takes = rehearsed.Value };
            var project = Project(next, projectId);
            var toRecord = new List<string>();
            foreach (var k in keys)
            {
                if (RepertoireRules.IsMastered(next.Repertoire[k], Tuning)) toRecord.Add(k);
                else result.NotMastered.Add(k);
            }

            if (toRecord.Count == 0) return new Outcome<ProjectSessionResult>(next, result);

            // MONEY T130: every song at its level; the whole session must be affordable before anything is recorded.
            result.Cost = SessionCost(next, toRecord, levels);
            if (Money.Available(next) < result.Cost) throw new InvalidOperationException("not enough money for the studio");

            var first = next.Today;
            for (int i = 0; i < toRecord.Count; i++)
            {
                string k = toRecord[i];
                var day = first.AddDays((int) Math.Floor(i * Math.Max(0, t.StudioDaysPerTrack)));
                var option = ChooseTake(next, k, takeList, usual[k], usualWanted.Contains(k));
                result.TakeOptions.Add(option);
                var take = option.UsedUsual ? option.Usual : option.Played;
                bool simulated = option.UsedUsual;
                next.UsualTakes.Remove(k);
                var rec = next.Recordings.FirstOrDefault(r => r.SongKey == k);
                if (rec == null)
                {
                    rec = new Recording { Id = next.TakeId(), SongKey = k, ProjectId = project.Id };
                    next.Recordings.Add(rec);
                    result.Recordings.Add(rec);
                }
                else
                {
                    if (!rec.ProjectId.HasValue) rec.ProjectId = project.Id;
                    result.Replaced.Add(rec);
                }

                rec.RecordedOn = day;
                rec.TakePercent = take.Percent;
                rec.TakeFullCombo = take.FullCombo;
                rec.TakeSimulated = simulated;
                PutInStudio(next, rec, StudioMoney.LevelOf(levels, k), TakeQuality(Tuning.Release, take), project.Id);
                if (!project.Recordings.Contains(rec.Id)) project.Recordings.Add(rec.Id);
            }

            var last = first.AddDays(SessionDays(t, toRecord.Count) - 1);
            result.FirstDay = first;
            result.LastDay = last;
            if (!project.LastSessionOn.HasValue || project.LastSessionOn.Value < last) project.LastSessionOn = last;
            next.StudioSessions.Add(new StudioSession { First = first, Last = last, ProjectId = project.Id });
            return new Outcome<ProjectSessionResult>(next, result);
        }

        /// <summary>
        /// Puts a recording on the tracklist (at <paramref name="position"/>, else at the end): one made for the project, an
        /// unused one from anywhere, or a released single as the same recording. Past the artist cap it is refused only when
        /// album.enforceArtistCap is on; otherwise it goes on with a note.
        /// </summary>
        public Outcome<TracklistChange> AddTrack(CareerState state, int projectId, int recordingId, int? position = null)
        {
            var next = state.Clone();
            var p = Editable(next, projectId);
            var rec = next.Recordings.FirstOrDefault(r => r.Id == recordingId) ?? throw new ArgumentException("no such recording", nameof(recordingId));
            if (p.Tracks.Contains(recordingId))
            {
                var already = AlbumWords.Fill(AlbumWordTemplates.AlreadyOn[0], song: SongTitle(next, rec.SongKey), record: RecordWord(p.Format));
                return new Outcome<TracklistChange>(state.Clone(), new TracklistChange { Refusal = already });
            }

            var cap = CheckArtistCap(next, projectId, rec.SongKey);
            if (!cap.Allowed) return new Outcome<TracklistChange>(state.Clone(), new TracklistChange { Refusal = cap.Message });
            int at = position.HasValue ? Math.Max(0, Math.Min(p.Tracks.Count, position.Value)) : p.Tracks.Count;
            p.Tracks.Insert(at, recordingId);
            return new Outcome<TracklistChange>(next, new TracklistChange { Added = true, Note = cap.Message });
        }

        public Outcome<AlbumProject> RemoveTrack(CareerState state, int projectId, int recordingId)
        {
            var next = state.Clone();
            var p = Editable(next, projectId);
            if (!p.Tracks.Remove(recordingId)) throw new ArgumentException("not on the tracklist", nameof(recordingId));
            return new Outcome<AlbumProject>(next, p);
        }

        public Outcome<AlbumProject> MoveTrack(CareerState state, int projectId, int recordingId, int newIndex)
        {
            var next = state.Clone();
            var p = Editable(next, projectId);
            if (!p.Tracks.Remove(recordingId)) throw new ArgumentException("not on the tracklist", nameof(recordingId));
            p.Tracks.Insert(Math.Max(0, Math.Min(p.Tracks.Count, newIndex)), recordingId);
            return new Outcome<AlbumProject>(next, p);
        }

        /// <summary>The project's recordings that aren't on its tracklist. They stay in the save for good.</summary>
        public IReadOnlyList<Recording> UnusedRecordings(CareerState state, int projectId)
        {
            var p = Project(state, projectId);
            return p.Recordings.Where(id => !p.Tracks.Contains(id)).Select(id => state.Recordings.First(r => r.Id == id)).ToList();
        }

        /// <summary>
        /// A format is valid when the record is inside its track-count range or its duration range, and not inside a smaller
        /// format on both. A gap between two formats' ranges (7 tracks) belongs to both. An album has no upper limit: past its
        /// duration range it is a long or double album.
        /// </summary>
        public FormatCheck CheckFormat(CareerState state, int projectId)
        {
            var p = Project(state, projectId);
            int n = p.Tracks.Count;
            double minutes = p.Tracks.Sum(id => TrackMinutes(state, state.Recordings.First(r => r.Id == id).SongKey));
            var f = Tuning.Album.Formats;
            bool InBoth(FormatRange r) => n >= r.MinTracks && n <= r.MaxTracks && minutes >= r.MinMinutes && minutes <= r.MaxMinutes;
            bool epCount = n >= Math.Min(f.Ep.MinTracks, f.Single.MaxTracks + 1) && n <= Math.Max(f.Ep.MaxTracks, f.Album.MinTracks - 1);
            bool epMinutes = minutes >= Math.Min(f.Ep.MinMinutes, f.Single.MaxMinutes) && minutes <= Math.Max(f.Ep.MaxMinutes, f.Album.MinMinutes);
            bool albumCount = n >= Math.Min(f.Album.MinTracks, f.Ep.MaxTracks + 1);
            bool albumMinutes = minutes >= Math.Min(f.Album.MinMinutes, f.Ep.MaxMinutes);
            bool album = n > 0 && (albumCount || albumMinutes) && !InBoth(f.Ep) && !InBoth(f.Single);
            return new FormatCheck
            {
                Tracks = n,
                Minutes = minutes,
                Ep = n > 0 && (epCount || epMinutes) && !InBoth(f.Single),
                Album = album,
                Long = album && minutes > f.Album.MaxMinutes,
            };
        }

        /// <summary>
        /// Would one more song by this song's original artist go past album.maxTracksPerArtist on the tracklist? Artists are
        /// compared normalised like song keys. Used by the tracklist commands and by SuggestTracks.
        /// </summary>
        public ArtistCapCheck CheckArtistCap(CareerState state, int projectId, string songKey)
        {
            var t = Tuning.Album;
            var p = Project(state, projectId);
            string artist = ArtistOf(state, songKey);
            string norm = SongKey.Normalize(artist);
            int count = norm.Length == 0
                ? 0
                : p.Tracks.Select(id => state.Recordings.First(r => r.Id == id).SongKey)
                    .Count(k => k != songKey && SongKey.Normalize(ArtistOf(state, k)) == norm);
            bool over = norm.Length > 0 && count + 1 > t.MaxTracksPerArtist;
            var check = new ArtistCapCheck { Artist = artist, OnRecord = count, Max = t.MaxTracksPerArtist, OverCap = over, Allowed = !over || !t.EnforceArtistCap };
            if (over)
            {
                var pool = t.EnforceArtistCap ? AlbumWordTemplates.ArtistCapRefusal : AlbumWordTemplates.ArtistCapNote;
                check.Message = AlbumWords.Fill(pool[0], artist: artist, record: RecordWord(p.Format), nth: AlbumWords.Ordinal(count + 1),
                    max: AlbumWords.Capitalise(AlbumWords.Number(t.MaxTracksPerArtist)));
            }

            return check;
        }

        /// <summary>
        /// Locks the tracklist and order and creates the EP or album release on <paramref name="releaseDate"/>, at least
        /// release.minDaysToRelease after the last studio day. Needs a name (<see cref="RenameProject"/>) and a valid format. Tracks released before keep their history
        /// and first release; the others come out with the record.
        /// </summary>
        public Outcome<Release> FinalizeProject(CareerState state, int projectId, GameDate releaseDate)
        {
            var next = state.Clone();
            var p = Editable(next, projectId);
            if (!p.HasName()) throw new ArgumentException("a record needs a name before it comes out", nameof(projectId));
            if (p.Tracks.Count == 0) throw new InvalidOperationException("the tracklist is empty");
            var format = CheckFormat(next, projectId);
            if (!format.Valid(p.Format))
                throw new InvalidOperationException("that tracklist isn't a valid " + RecordWord(p.Format) + " (" + format.Tracks + " tracks, " + Math.Round(format.Minutes) + " minutes)");
            if (Tuning.Album.EnforceArtistCap)
            {
                foreach (var id in p.Tracks)
                {
                    var cap = CheckArtistCap(next, projectId, next.Recordings.First(r => r.Id == id).SongKey);
                    if (cap.OverCap) throw new InvalidOperationException(cap.Message);
                }
            }

            var tracks = p.Tracks.Select(id => next.Recordings.First(r => r.Id == id)).ToList();
            var last = p.LastSessionOn ?? next.Today;
            foreach (var r in tracks.Where(r => !r.FirstReleaseId.HasValue && r.RecordedOn > last)) last = r.RecordedOn;
            int minDays = Tuning.Release.MinDaysToRelease;
            if (releaseDate.Day < last.Day + minDays) throw new ArgumentException("a record comes out at least " + minDays + " days after its last studio day", nameof(releaseDate));
            if (releaseDate < next.Today) throw new ArgumentException("the release date has passed", nameof(releaseDate));

            var release = new Release
            {
                Id = next.TakeId(),
                Kind = p.Format,
                Title = p.Title,
                Date = releaseDate,
                Tracks = new List<int>(p.Tracks),
                ProjectId = p.Id,
                Artwork = p.Artwork,
                Album = new AlbumListening(),
            };
            next.Releases.Add(release);
            foreach (var r in tracks)
            {
                if (!r.FirstReleaseId.HasValue || (r.ReleasedOn.HasValue && r.ReleasedOn.Value > releaseDate))
                {
                    r.FirstReleaseId = release.Id;
                    r.ReleasedOn = releaseDate;
                    r.BSide = false;
                }

                AddAppearance(next, r, release);
            }

            p.Status = ProjectStatus.Finalised;
            p.ReleaseDate = releaseDate;
            p.ReleaseId = release.Id;
            return new Outcome<Release>(next, release);
        }

        // ---- singles from a project (called by ScheduleSingle) ----

        /// <summary>True when the recording's only release so far is an EP or album that comes out after <paramref name="date"/>.</summary>
        internal static bool OutLaterOnARecord(CareerState s, Recording r, GameDate date)
        {
            if (!r.FirstReleaseId.HasValue) return false;
            var first = s.Releases.FirstOrDefault(x => x.Id == r.FirstReleaseId.Value);
            return first != null && first.Kind != ReleaseKind.Single && first.Date > date;
        }

        /// <summary>
        /// Records where a new single appears, and links it to the project it comes from: as an advance single while the record
        /// isn't out by the single's date, or as a later single of a record on its tracklist that came out before it.
        /// </summary>
        internal static void LinkSingle(CareerState s, Release single, Recording a, Recording b)
        {
            AddAppearance(s, a, single);
            if (b != null) AddAppearance(s, b, single);
            var project = s.Projects.FirstOrDefault(p => (p.Tracks.Contains(a.Id) || p.Recordings.Contains(a.Id))
                                                         && (p.Status == ProjectStatus.InDevelopment || (p.ReleaseDate.HasValue && p.ReleaseDate.Value > single.Date)));
            if (project != null)
            {
                single.ProjectId = project.Id;
                project.AdvanceSingles.Add(single.Id);
                return;
            }

            var record = s.Projects.FirstOrDefault(p => p.Tracks.Contains(a.Id) && p.ReleaseDate.HasValue && p.ReleaseDate.Value <= single.Date);
            if (record != null) single.ProjectId = record.Id;
        }

        private static void AddAppearance(CareerState s, Recording r, Release release)
        {
            if (r.AppearsOn.Contains(release.Id)) return;
            int at = r.AppearsOn.Count;
            for (int i = 0; i < r.AppearsOn.Count; i++)
            {
                var other = s.Releases.FirstOrDefault(x => x.Id == r.AppearsOn[i]);
                if (other != null && other.Date > release.Date)
                {
                    at = i;
                    break;
                }
            }

            r.AppearsOn.Insert(at, release.Id);
        }

        // ---- helpers ----

        private static void CheckProjectFormat(ReleaseKind format)
        {
            if (format != ReleaseKind.EP && format != ReleaseKind.Album) throw new ArgumentException("a project is an EP or an album", nameof(format));
        }

        private static int SessionDays(AlbumTuning t, int tracks) => Math.Max(1, (int) Math.Ceiling(tracks * Math.Max(0, t.StudioDaysPerTrack) - 1e-9));

        internal static AlbumProject Project(CareerState s, int projectId) =>
            s.Projects.FirstOrDefault(p => p.Id == projectId) ?? throw new ArgumentException("no such project", nameof(projectId));

        private static AlbumProject Editable(CareerState s, int projectId)
        {
            var p = Project(s, projectId);
            if (p.Status != ProjectStatus.InDevelopment) throw new InvalidOperationException("the record is finalised; its tracklist can't change");
            return p;
        }

        internal double TrackMinutes(CareerState s, string songKey) => AlbumTracks.Minutes(World, s, songKey);

        internal string ArtistOf(CareerState s, string songKey)
        {
            var song = s.Repertoire.TryGetValue(songKey, out var e) ? e.Song : World.Songs.Song(songKey);
            return song?.Artist ?? "";
        }

        internal string SongTitle(CareerState s, string songKey)
        {
            var song = s.Repertoire.TryGetValue(songKey, out var e) ? e.Song : World.Songs.Song(songKey);
            return song?.Title ?? songKey;
        }

        internal static string RecordWord(ReleaseKind kind) => kind == ReleaseKind.EP ? "EP" : kind == ReleaseKind.Album ? "album" : "single";
    }
}
