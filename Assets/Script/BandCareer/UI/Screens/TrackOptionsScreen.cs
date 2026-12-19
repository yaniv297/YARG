using System;
using System.Collections.Generic;
using BandCareer.Sim;
using UnityEngine;
using YARG.Core.Input;
using YARG.Menu.Persistent;

namespace BandCareer.Game.UI
{
    /// <summary>Everything that can be done with one recording of a record in the works.</summary>
    public sealed class TrackOptionsScreen : CareerScreen
    {
        private readonly int _projectId, _recordingId;
        private string _selected;
        private CareerList _list;
        private CareerMedia _media;

        public override string Title => CareerRecords.Song(Recording).Title;
        public override string Eyebrow => CareerAlbums.Project(_projectId).DisplayName();

        public TrackOptionsScreen(int projectId, int recordingId)
        {
            _projectId = projectId;
            _recordingId = recordingId;
        }

        private Recording Recording => CareerRecords.Recording(_recordingId);

        protected override void Build(RectTransform body)
        {
            _media = new CareerMedia();
            _list = new CareerList(Ui.Rect(body, "List").Column(0f, CareerTheme.ListWidth));
            var tracks = CareerAlbums.Project(_projectId).Tracks;
            var r = Recording;
            int at = tracks.IndexOf(r.Id), last = tracks.Count - 1;
            var items = new List<ListItem>();
            void Add(string key, string title, string sub, Action run) => items.Add(new ListItem { Key = key, Title = title, Sub = sub, Data = run });

            if (at > 0) Add("up", "Move it up", "To track " + at, () => MoveTo(at - 1));
            if (at >= 0 && at < last) Add("down", "Move it down", "To track " + (at + 2), () => MoveTo(at + 1));
            if (at > 0) Add("first", "Open the record with it", "It's track " + (at + 1) + " now", () => MoveTo(0));
            if (at >= 0 && at < last) Add("last", "Close the record with it", "It's track " + (at + 1) + " now", () => MoveTo(last));
            if (CareerRecords.Single(r) == null) Add("single", "Put it out as a single", "It can be on the record as well", () => Host.Replace(ReleaseDateScreen.ForRecording(r.Id)));
            if (r.FirstReleaseId == null) Add("again", "Record it again", "The new take replaces this one", RecordAgain);
            if (at >= 0) Add("off", "Take it off the record", "The recording is kept", TakeOff);
            else Add("on", "Put it on the record", "At the end", PutOn);
            Add("page", "Its song page", "Everything that's happened to it", () => Host.Go(new SongPageScreen(r.Id)));

            _list.SetItems(items, _selected);
            _list.SelectionChanged += () => _selected = _list.Selected?.Key;
            _list.Confirmed += Do;
            var detail = Ui.DetailPanel(body);
            ProjectScreen.ShowTrack(detail, new CareerStack(detail, CareerTheme.PanelPadding, 36f, CareerTheme.DetailTextWidth), _media, r);
        }

        public override void Detach()
        {
            _media?.Dispose();
            _media = null;
            base.Detach();
        }

        public override IEnumerable<CareerButton> Buttons()
        {
            yield return new CareerButton(MenuAction.Green, "DoThis", Do);
            yield return new CareerButton(MenuAction.Orange, _media?.Playing != null ? "StopPreview" : "Preview", () => _media.Toggle(CareerApp.Song(Recording.SongKey)));
        }

        public override void Move(int step, bool repeat) => _list.Move(step, repeat);
        public override void Tick() => _list?.Tick();

        private void Do() => (_list.Selected?.Data as Action)?.Invoke();

        private void MoveTo(int place)
        {
            CareerApp.Save.Run("move track", s => CareerApp.Career.MoveTrack(s, _projectId, _recordingId, place));
            Host.Back();
        }

        private void PutOn()
        {
            ProjectScreen.AddTrack(_projectId, _recordingId);
            Host.Back();
        }

        private void TakeOff()
        {
            CareerApp.Save.Run("remove track", s => CareerApp.Career.RemoveTrack(s, _projectId, _recordingId));
            ToastManager.ToastInformation(CareerRecords.Song(Recording).Title + " is off the record. The recording is kept.");
            Host.Back();
        }

        private void RecordAgain()
        {
            var day = Studio.Check(CareerApp.State, CareerAlbums.StudioDays(1));
            if (day.Free) Host.Replace(new StudioScreen(new StudioSession(_projectId, new[] { Recording.SongKey })));
            else ToastManager.ToastWarning(Studio.Refusal(CareerApp.State, day, "project:" + _projectId));
        }
    }
}
