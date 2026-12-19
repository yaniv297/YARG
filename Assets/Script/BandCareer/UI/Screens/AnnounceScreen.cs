using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;
using UnityEngine;
using YARG.Core.Input;

namespace BandCareer.Game.UI
{
    /// <summary>Telling people what's coming: a record in the works, or some shows. The news it makes shows up next to it.</summary>
    public sealed class AnnounceScreen : CareerScreen
    {
        private const string ShowsKey = "shows";

        private string _selected;
        private CareerList _list;
        private RectTransform _detail;

        public override string Title => "Announce something";
        public override string Eyebrow => CareerApp.State.BandName;

        public AnnounceScreen(int? projectId = null)
        {
            if (projectId != null) _selected = Key(projectId.Value);
        }

        private AlbumProject Project => _list?.Selected?.Data as AlbumProject;
        private Announcement Made => _list?.Selected == null ? null : Project != null ? CareerAnnouncements.Of(Project) : CareerAnnouncements.Shows;

        private static string Key(int projectId) => "project:" + projectId;

        protected override void Build(RectTransform body)
        {
            _list = new CareerList(Ui.Rect(body, "List").Column(0f, CareerTheme.ListWidth));
            _detail = Ui.DetailPanel(body);
            var state = CareerApp.State;
            var items = state.Projects.Where(CareerAlbums.InTheWorks).OrderByDescending(p => p.StartedOn).ThenByDescending(p => p.Id)
                .Select(p => Row(Key(p.Id), p.DisplayName(), CareerAlbums.Kind(p.Format) + " in the works · " + CareerAlbums.Size(p), CareerAnnouncements.Of(p), p)).ToList();
            int booked = state.Bookings.Count(b => b.Status == BookingStatus.Booked && b.Date > state.Today);
            items.Add(Row(ShowsKey, "Some shows", booked == 0 ? "Nothing booked yet" : CareerApp.Count(booked, "gig") + " booked", CareerAnnouncements.Shows, null));
            _list.SetItems(items, _selected);
            _list.SelectionChanged += ShowDetail;
            _list.Confirmed += Announce;
            ShowDetail();
        }

        private static ListItem Row(string key, string title, string sub, Announcement made, object data) => new ListItem
        {
            Key = key, Title = title, Sub = sub, Data = data, Tag = made == null ? null : "Announced", TagColor = CareerTheme.Cyan,
        };

        public override IEnumerable<CareerButton> Buttons()
        {
            if (Made == null) yield return new CareerButton(MenuAction.Green, "AnnounceIt", Announce);
        }

        public override void Move(int step, bool repeat) => _list.Move(step, repeat);
        public override void Tick() => _list?.Tick();

        private void Announce()
        {
            if (_list.Selected == null || Made != null) return;
            int? project = Project?.Id;
            CareerApp.Save.Run("announce", s => CareerApp.Career.Announce(s, project != null ? AnnouncementKind.Album : AnnouncementKind.Tour, project));
            Redraw();
        }

        private void ShowDetail()
        {
            _selected = _list.Selected?.Key;
            Ui.Clear(_detail);
            var stack = new CareerStack(_detail, CareerTheme.PanelPadding, 36f, CareerTheme.DetailTextWidth);
            var made = Made;
            if (made != null)
            {
                var news = CareerAnnouncements.News(made);
                stack.Eyebrow("Announced " + CareerText.DateAndYear(made.Date), CareerTheme.Cyan).Title(news?.Title).Quote(news?.Body).Names(news?.Body).Space(10f);
                stack.Fact("People will wait until", CareerText.DateAndYear(made.ExpiresOn));
                return;
            }

            if (Project != null)
            {
                CareerAlbums.Card(_detail, stack, Project, null, CareerAlbums.Kind(Project.Format) + " in the works", CareerAlbums.Size(Project));
                stack.Body("Tells people " + Project.DisplayName(false) + " is coming, whether or not it's finished.");
            }
            else stack.Title("Some shows").Body("Tells people the band's playing again. It counts for whatever gets played next.");

            int weeks = CareerApp.World.Tuning.Fans.AnnounceExpireDays / 7;
            stack.Space(6f);
            stack.Fact("Price", "Free");
            stack.Fact("People will wait", "about " + weeks + " weeks");
            stack.Space(6f).Small("How much noise it makes is down to who's still listening. A second announcement of the same thing isn't news.");
        }
    }
}
