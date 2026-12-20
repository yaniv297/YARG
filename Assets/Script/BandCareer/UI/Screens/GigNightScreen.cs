using System.Collections.Generic;
using System.Linq;
using BandCareer.Save;
using BandCareer.Sim;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using YARG.Core.Input;

namespace BandCareer.Game.UI
{
    /// <summary>
    /// The gig as it happens: the set as a timeline, a snippet of each simulated song with the crowd's reaction in a live
    /// feed, and a vibe meter that moves after every song. The set stops on each song the band plays for real; Green
    /// plays it in YARG, and back here the crowd's reaction to it is shown. At the end, the normal gig report. It only
    /// tells the night (CareerGig.Night): the gig is worked out once, from the save, as it always was.
    /// </summary>
    public sealed class GigNightScreen : CareerScreen
    {
        /// <summary>Seconds of each simulated song heard, when its halfway line comes, and how long a reaction stays up before the next song.</summary>
        private const float Snippet = 9f, Halfway = 4.5f, Hold = 3.5f;
        /// <summary>How fast the vibe meter moves, in whole meters a second.</summary>
        private const float VibeSpeed = 0.4f;
        private const float TimelineHeight = 112f, PanelTop = 142f, PanelHeight = 430f, VibeTop = 598f, VibeHeight = 150f;
        private const int FeedLines = 8;

        private CareerMedia _media;
        private int _snippetOf = -1, _revealOf = -1;
        /// <summary>How long the other band's set plays before how it went shows.</summary>
        private const float GuestTime = 6f;
        private float _guestAt = -1f;
        private bool _guestTold;
        private float _snippetAt, _revealAt;
        private float _shownVibe = (float) GigVibe.Start;
        private bool _endArmed;

        private RectTransform _progress, _vibeFill;
        private Image _vibeFillImage;
        private TextMeshProUGUI _vibeWord;
        /// <summary>A festival set: the number watching, counting towards the real one.</summary>
        private TextMeshProUGUI _crowdNumber;
        private float _shownCrowd = -1f;
        private const float CrowdWidth = 280f;
        private float _progressWidth, _vibeWidth;

        private static CareerGigNight Night => CareerGig.Night;

        public override string Title => Night?.Before.Bookings.FirstOrDefault(b => b.Id == Night.BookingId) is Booking booking
            ? CareerText.WhereName(booking)
            : "Gig night";

        public override string Eyebrow => "Gig night";
        public override CareerMood Mood => CareerTheme.Stage;

        protected override void Build(RectTransform body)
        {
            var night = Night;
            if (night == null) return;
            float width = CareerTheme.Width - 2f * CareerTheme.Margin;
            BuildTimeline(body, night, width);

            float nowWidth = 860f;
            BuildNow(Ui.Panel(body, "Now").Place(0f, PanelTop, nowWidth, PanelHeight), night, nowWidth);
            float feedX = nowWidth + CareerTheme.Gap;
            BuildFeed(Ui.Panel(body, "Feed").Place(feedX, PanelTop, width - feedX, PanelHeight), night, width - feedX);
            BuildVibe(Ui.Panel(body, "Vibe").Place(0f, VibeTop, width, VibeHeight), width);
            UpdateBars();
        }

        private static void BuildTimeline(RectTransform body, CareerGigNight night, float width)
        {
            int n = night.Songs.Count;
            const float gap = 10f;
            float block = Mathf.Min(300f, (width - (n - 1) * gap) / Mathf.Max(1, n));
            float x = (width - n * block - (n - 1) * gap) / 2f;
            for (int i = 0; i < n; i++)
            {
                var song = night.Songs[i];
                bool now = i == night.At && night.Phase != NightPhase.Over, done = i < night.At || (now && night.Phase == NightPhase.Reveal);
                RectTransform box;
                if (now) box = Ui.Highlight(body, "Song", 10f);
                else
                {
                    box = Ui.Box(body, "Song", done ? CareerTheme.Panel : CareerTheme.Row, 10f).rectTransform;
                    Ui.Outline(box, "Edge", CareerTheme.PanelEdge, 10f).rectTransform.Fill();
                }

                box.Place(x + i * (block + gap), 0f, block, TimelineHeight);
                var ink = now ? CareerTheme.OnSelected : done ? CareerTheme.Text : CareerTheme.Muted;
                Ui.Text(box, "Title", song.Title, CareerTheme.RowSub, ink).rectTransform.Place(14f, 16f, block - 28f, 34f);
                if (song.Mode == SlotMode.Play)
                    Ui.Text(box, "Mode", "You play", CareerTheme.Tag, now ? CareerTheme.OnSelected : CareerTheme.Pink).rectTransform.Place(14f, 58f, block - 28f, 26f);
                if (done && song.Tonight != null)
                    Ui.Box(box, "Band", BandColour(song.Tonight.Band), 3f).rectTransform.Place(14f, TimelineHeight - 16f, block - 28f, 6f);
            }
        }

        private void BuildNow(RectTransform panel, CareerGigNight night, float width)
        {
            float pad = CareerTheme.PanelPadding, inner = width - 2f * pad;
            if (night.GuestOn)
            {
                BuildGuest(panel, night.Guest, pad, inner);
                return;
            }

            if (night.Crowd != null) BuildCrowd(panel, night, width, pad);
            if (night.Crowd != null) inner -= CrowdWidth;
            var song = night.Current;
            string eyebrow;
            switch (night.Phase)
            {
                case NightPhase.Song: eyebrow = "Now playing"; break;
                case NightPhase.Turn: eyebrow = "Your turn"; break;
                case NightPhase.Playing: eyebrow = "On stage"; break;
                case NightPhase.Reveal: eyebrow = "How it went down"; break;
                case NightPhase.Encore: eyebrow = "One more?"; break;
                default: eyebrow = "That's the set"; break;
            }

            Ui.Text(panel, "Eyebrow", eyebrow, CareerTheme.EyebrowStyle, night.Phase == NightPhase.Turn ? CareerTheme.Pink : CareerTheme.Eyebrow)
                .rectTransform.Place(pad, 36f, inner, 30f);

            if (song == null)
            {
                Ui.Text(panel, "Title", night.Phase == NightPhase.Encore ? "They want more" : "Time to see how it went", CareerTheme.PanelTitle, CareerTheme.Title, TextAlignmentOptions.TopLeft, true)
                    .rectTransform.Place(pad, 76f, inner, 140f);
                return;
            }

            string title = night.Phase == NightPhase.Turn ? "Your turn: " + song.Title : song.Title;
            Ui.Text(panel, "Title", title, CareerTheme.PanelTitle, CareerTheme.Title).rectTransform.Place(pad, 76f, inner, 66f);
            string artist = night.Before.Repertoire.TryGetValue(song.SongKey, out var entry) ? entry.Song.Artist : null;
            Ui.Text(panel, "Artist", artist, CareerTheme.Heading, CareerTheme.Muted).rectTransform.Place(pad, 148f, inner, 40f);

            if (night.Phase == NightPhase.Song)
            {
                var track = Ui.Box(panel, "Track", CareerTheme.Row, 4f).rectTransform.Place(pad, 214f, inner, 8f);
                _progress = Ui.Box(track, "Fill", CareerTheme.Cyan, 4f).rectTransform.Place(0f, 0f, 0f, 8f);
                _progressWidth = inner;
            }
            else _progress = null;

            string line = null;
            if (night.Phase == NightPhase.Reveal) line = night.Verdict(song) ?? "Hard to tell how that one went.";
            else if (night.Phase == NightPhase.Turn) line = "The crowd's waiting. Over to you.";
            if (line != null)
                Ui.Text(panel, "Verdict", line, CareerTheme.Quote, night.Phase == NightPhase.Reveal && song.Tonight != null ? BandColour(song.Tonight.Band) : CareerTheme.Text,
                    TextAlignmentOptions.TopLeft, true).rectTransform.Place(pad, 250f, inner, 140f);
        }

        private void BuildCrowd(RectTransform panel, CareerGigNight night, float width, float pad)
        {
            float x = width - pad - CrowdWidth;
            if (_shownCrowd < 0f) _shownCrowd = night.Crowd.Counts[0];
            Ui.Text(panel, "Watching", "Watching", CareerTheme.EyebrowStyle, CareerTheme.Eyebrow, TextAlignmentOptions.Right).rectTransform.Place(x, 36f, CrowdWidth, 30f);
            _crowdNumber = Ui.Text(panel, "Count", CareerText.Number(Mathf.RoundToInt(_shownCrowd)), CareerTheme.PanelTitle, CareerTheme.Title, TextAlignmentOptions.Right);
            _crowdNumber.rectTransform.Place(x, 76f, CrowdWidth, 66f);
            int moved = night.Phase == NightPhase.Reveal ? night.CrowdMoved : 0;
            if (moved != 0)
                Ui.Text(panel, "Moved", (moved > 0 ? "+" : "-") + CareerText.Number(Mathf.Abs(moved)), CareerTheme.Heading, moved > 0 ? CareerTheme.Green : CareerTheme.Amber,
                    TextAlignmentOptions.Right).rectTransform.Place(x, 148f, CrowdWidth, 40f);
        }

        private void BuildGuest(RectTransform panel, GuestSet guest, float pad, float inner)
        {
            var colour = CareerWho.Genre(guest.Scene);
            Ui.Text(panel, "Eyebrow", "On first", CareerTheme.EyebrowStyle, CareerTheme.Pink).rectTransform.Place(pad, 36f, inner, 30f);
            Ui.Text(panel, "Title", guest.Name, CareerTheme.PanelTitle, colour).rectTransform.Place(pad, 76f, inner, 66f);
            var scene = CareerApp.World.Scenes.FirstOrDefault(x => x.Id == guest.Scene);
            var stack = new CareerStack(panel, pad, 148f, inner);
            stack.Chips(new[] { (guest.Scene + " band", colour), ("About " + guest.Fans + " of theirs in", CareerTheme.Muted) });
            var theirs = CareerBandSongs.Of(CareerApp.State.Cast.FirstOrDefault(c => c != null && c.Name == guest.Name)?.Key);
            if (scene != null) stack.Small("Sounds: " + (theirs?.sound ?? scene.Name).ToLowerInvariant(), colour);
            stack.Small(CareerApp.World.Cast.Locals.FirstOrDefault(l => l.Name == guest.Name)?.About, CareerTheme.Text).Space(8f);
            Ui.Text(panel, "Playing", _guestTold ? "How they did" : "Playing now", CareerTheme.EyebrowStyle, CareerTheme.Muted).rectTransform.Place(pad, stack.Y, inner, 28f);
            stack.Space(34f);
            // The bar fills as they play, then stands for how well it went.
            var track = Ui.Box(panel, "Track", CareerTheme.Row, 8f).rectTransform.Place(pad, stack.Y, inner, 16f);
            _progress = Ui.Box(track, "Fill", colour, 8f).rectTransform.Place(0f, 0f, _guestTold ? inner * (float) guest.Reaction : 0f, 16f);
            _progressWidth = inner;
            stack.Space(28f);
            if (_guestTold) stack.Heading("They " + guest.Words + ".");
            if (_guestTold && theirs?.songs.Count > 0) stack.Small("Best of theirs tonight: " + theirs.songs[0], colour);
        }

        private static void BuildFeed(RectTransform panel, CareerGigNight night, float width)
        {
            float pad = CareerTheme.PanelPadding, inner = width - 2f * pad;
            Ui.Text(panel, "Eyebrow", "Live", CareerTheme.EyebrowStyle, CareerTheme.Eyebrow).rectTransform.Place(pad, 36f, inner, 30f);
            var lines = night.Feed.Skip(Mathf.Max(0, night.Feed.Count - FeedLines)).ToList();
            float y = 80f;
            foreach (var line in lines)
            {
                Ui.Text(panel, line.Heading ? "Song" : "Line", line.Text, line.Heading ? CareerTheme.Tag : CareerTheme.Body,
                    line.Heading ? CareerTheme.Cyan : CareerTheme.Text).rectTransform.Place(pad, y + (line.Heading ? 8f : 0f), inner, 38f);
                y += 41f;
            }
        }

        private void BuildVibe(RectTransform panel, float width)
        {
            float pad = CareerTheme.PanelPadding, wordWidth = 300f;
            Ui.Text(panel, "Eyebrow", "The vibe", CareerTheme.EyebrowStyle, CareerTheme.Eyebrow).rectTransform.Place(pad, 30f, 400f, 30f);
            _vibeWidth = width - 2f * pad - wordWidth - CareerTheme.Gap;
            var track = Ui.Box(panel, "Track", CareerTheme.Row, 14f).rectTransform.Place(pad, 76f, _vibeWidth, 32f);
            _vibeFillImage = Ui.Box(track, "Fill", VibeColour(_shownVibe), 14f);
            _vibeFill = _vibeFillImage.rectTransform.Place(0f, 0f, 0f, 32f);
            _vibeWord = Ui.Text(panel, "Word", GigVibe.Words(_shownVibe), CareerTheme.Heading, CareerTheme.Title, TextAlignmentOptions.Right);
            _vibeWord.rectTransform.Place(width - pad - wordWidth, 70f, wordWidth, 44f);
        }

        public override void Detach()
        {
            // A redraw detaches too; only leaving the career menu (a song in YARG) stops the snippet.
            if (Host == null || !Host.isActiveAndEnabled) StopMedia();
            _progress = _vibeFill = null;
            _vibeFillImage = null;
            _vibeWord = null;
            _crowdNumber = null;
            base.Detach();
        }

        public override IEnumerable<CareerButton> Buttons()
        {
            var night = Night;
            if (night == null)
            {
                yield return new CareerButton(MenuAction.Green, "CarryOn", Host.Back);
                yield break;
            }

            if (_endArmed && night.Phase != NightPhase.Over)
            {
                yield return new CareerButton(MenuAction.Green, "KeepPlaying", () => { _endArmed = false; Redraw(); });
                yield return new CareerButton(MenuAction.Yellow, "EndGigSure", EndNight);
                yield break;
            }

            if (night.GuestOn)
            {
                yield return new CareerButton(MenuAction.Green, "OurSet", () => { night.GuestOn = false; Redraw(); });
                yield break;
            }

            switch (night.Phase)
            {
                case NightPhase.Song:
                    // "StopPreview" also keeps YARG's menu music quiet while the set plays.
                    yield return new CareerButton(MenuAction.Blue, "StopPreview", RevealNow);
                    yield return new CareerButton(MenuAction.Green, "SkipAhead", RevealNow);
                    break;
                case NightPhase.Reveal:
                    yield return new CareerButton(MenuAction.Green, "CarryOn", NextSong);
                    yield return new CareerButton(MenuAction.Blue, "StopPreview", NextSong);
                    break;
                case NightPhase.Turn:
                    yield return new CareerButton(MenuAction.Green, "PlayYourSong", PlayTurn);
                    break;
                case NightPhase.Encore:
                    yield return new CareerButton(MenuAction.Green, "PlayEncore", () => Host.Go(new EncoreScreen()));
                    yield return new CareerButton(MenuAction.Yellow, "SayGoodnight", () => { night.DeclineEncore(); Redraw(); });
                    yield break;
                case NightPhase.Over:
                    // Red (Back) goes to the report too.
                    yield return new CareerButton(MenuAction.Green, "ToTheReport", EndNight);
                    yield break;
            }

            // Ending a gig mid-set takes two deliberate presses on buttons that are never the Back key (Orange, then Yellow).
            yield return new CareerButton(MenuAction.Orange, "EndGigAsk", () => { _endArmed = true; Redraw(); });
        }

        /// <summary>Red: ends the gig here, after asking once. Like quitting a song, it's cut short (or dropped if nothing was played yet).</summary>
        public override void Back()
        {
            var night = Night;
            if (night == null)
            {
                Host.Back();
                return;
            }

            if (night.Phase != NightPhase.Over)
            {
                // Back never ends a gig mid-set; it only takes back a pending "end the gig".
                if (_endArmed) { _endArmed = false; Redraw(); }
                return;
            }

            EndNight();
        }

        public override void Tick()
        {
            var night = Night;
            if (night == null)
            {
                // The gig was worked out without a report to show (nothing played yet, or it couldn't be): back to the set.
                Host.Back();
                return;
            }

            float now = Time.unscaledTime;

            if (night.GuestOn)
            {
                if (_guestAt < 0f) _guestAt = now;
                float share = Mathf.Clamp01((now - _guestAt) / GuestTime);
                if (_progress != null && !_guestTold) _progress.sizeDelta = new Vector2(_progressWidth * share, _progress.sizeDelta.y);
                if (share >= 1f && !_guestTold) { _guestTold = true; night.GuestPlayed(); Redraw(); }
                _shownVibe = Mathf.MoveTowards(_shownVibe, (float) night.Vibe, VibeSpeed * Time.unscaledDeltaTime);
                UpdateBars();
                return;
            }

            if (night.Phase == NightPhase.Song)
            {
                if (_snippetOf != night.At)
                {
                    _snippetOf = night.At;
                    _snippetAt = now;
                    _media ??= new CareerMedia();
                    var song = CareerApp.Song(night.Current.SongKey);
                    if (song != null) _media.Toggle(song);
                }

                float t = now - _snippetAt;
                if (t >= Halfway && night.Halfway()) Redraw();
                if (t >= Snippet) RevealNow();
            }
            else if (night.Phase == NightPhase.Reveal)
            {
                // A song played in YARG comes back already over: its reaction stays up from now.
                if (_revealOf != night.At)
                {
                    _revealOf = night.At;
                    _revealAt = now;
                }
                else if (now - _revealAt >= Hold) NextSong();
            }

            float target = (float) night.Vibe;
            if (!Mathf.Approximately(_shownVibe, target)) _shownVibe = Mathf.MoveTowards(_shownVibe, target, VibeSpeed * Time.unscaledDeltaTime);
            UpdateBars();
        }

        private void UpdateBars()
        {
            var night = Night;
            if (_progress != null && night != null && !night.GuestOn && night.Phase == NightPhase.Song)
            {
                float t = _snippetOf == night.At ? Mathf.Clamp01((Time.unscaledTime - _snippetAt) / Snippet) : 0f;
                _progress.sizeDelta = new Vector2(_progressWidth * t, _progress.sizeDelta.y);
            }

            if (_crowdNumber != null && night?.Crowd != null)
            {
                float target = night.Crowd.Watching;
                float step = Mathf.Max(20f, Mathf.Abs(target - _shownCrowd) * 1.5f) * Time.unscaledDeltaTime;
                _shownCrowd = Mathf.MoveTowards(_shownCrowd, target, step);
                string shown = CareerText.Number(Mathf.RoundToInt(_shownCrowd));
                if (_crowdNumber.text != shown) _crowdNumber.text = shown;
            }

            if (_vibeFill != null)
            {
                _vibeFill.sizeDelta = new Vector2(Mathf.Max(32f, _vibeWidth * _shownVibe), _vibeFill.sizeDelta.y);
                _vibeFillImage.color = VibeColour(_shownVibe);
                string word = GigVibe.Words(_shownVibe);
                if (_vibeWord.text != word) _vibeWord.text = word;
            }
        }

        private void RevealNow()
        {
            var night = Night;
            if (night == null || night.Phase != NightPhase.Song) return;
            _media?.Stop();
            night.Reveal();
            _revealOf = night.At;
            _revealAt = Time.unscaledTime;
            _endArmed = false;
            Redraw();
        }

        private void NextSong()
        {
            var night = Night;
            if (night == null || night.Phase != NightPhase.Reveal) return;
            night.Next();
            _endArmed = false;
            Redraw();
        }

        private void PlayTurn()
        {
            StopMedia();
            _endArmed = false;
            if (!CareerGig.PlayTurn()) Redraw();
        }

        private void EndNight()
        {
            StopMedia();
            CareerGig.EndNight();
            if (CareerGig.Take() is GigResolution gig) Host.ShowGig(gig);
            else Host.Back();
        }

        private void StopMedia()
        {
            _media?.Dispose();
            _media = null;
        }

        private static Color BandColour(ReactionBand band)
        {
            switch (band)
            {
                case ReactionBand.Storm:
                case ReactionBand.Warm: return CareerTheme.Green;
                case ReactionBand.Fine: return CareerTheme.Cyan;
                case ReactionBand.Flat: return CareerTheme.Amber;
                default: return CareerTheme.Red;
            }
        }

        private static Color VibeColour(float vibe) =>
            vibe < 0.3f ? CareerTheme.Red : vibe < 0.5f ? CareerTheme.Amber : vibe < 0.75f ? CareerTheme.Cyan : CareerTheme.Green;
    }
}
