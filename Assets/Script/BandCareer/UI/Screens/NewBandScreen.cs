using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;
using UnityEngine;
using YARG.Core.Input;
using YARG.Menu.Persistent;

namespace BandCareer.Game.UI
{
    /// <summary>Forming a band: its name, and the four to six songs it starts with.</summary>
    public sealed class NewBandScreen : CareerScreen
    {
        public const int MinSongs = 4, MaxSongs = 6;

        private const string AddKey = "add", NameKey = "name", FormKey = "form";

        private readonly List<LibrarySong> _songs = new List<LibrarySong>();
        private string _name;
        private string _selected;
        private bool _askedForName;
        private CareerList _list;
        private RectTransform _detail;
        private CareerMedia _media;

        public override string Title => "A new band";
        public override string Eyebrow => "Band Career · Your bands";

        protected override void Build(RectTransform body)
        {
            _media = new CareerMedia();
            _list = new CareerList(Ui.Rect(body, "List").Column(0f, CareerTheme.ListWidth));
            _detail = Ui.DetailPanel(body);

            bool named = !string.IsNullOrEmpty(_name);
            var items = new List<ListItem>
            {
                ListItem.Heading("The name"),
                new ListItem { Key = NameKey, Title = named ? _name : "Name the band", TitleColor = named ? (Color?) null : CareerTheme.Green },
                ListItem.Heading("Songs to start with", _songs.Count + " of " + MaxSongs + (_songs.Count > 0 ? " · " + CareerApp.Length(PlayingTime) : "")),
            };
            foreach (var song in _songs)
            {
                items.Add(new ListItem
                {
                    Key = song.Key, Title = song.Title, Sub = song.Artist, Data = song,
                    Right = CareerApp.Length(song.LengthSeconds),
                });
            }

            if (_songs.Count < MaxSongs) items.Add(new ListItem { Key = AddKey, Title = "+ Add a song", TitleColor = CareerTheme.Green });
            if (IsReady)
            {
                items.Add(ListItem.Heading("Ready"));
                items.Add(new ListItem { Key = FormKey, Title = "Form " + _name, TitleColor = CareerTheme.Green });
            }

            _list.SetItems(items, _selected);
            _list.SelectionChanged += ShowDetail;
            _list.Confirmed += Confirm;
            ShowDetail();

            if (!_askedForName)
            {
                _askedForName = true;
                AskName();
            }
        }

        public override void Detach()
        {
            _media?.Dispose();
            _media = null;
            base.Detach();
        }

        private bool IsReady => !string.IsNullOrEmpty(_name) && _songs.Count >= MinSongs;
        private double PlayingTime => _songs.Sum(s => s.LengthSeconds);
        private LibrarySong SelectedSong => _list?.Selected?.Data as LibrarySong;

        public override IEnumerable<CareerButton> Buttons()
        {
            switch (_list?.Selected?.Key)
            {
                case null: break;
                case NameKey:
                    yield return new CareerButton(MenuAction.Green, "Rename", Confirm);
                    break;
                case AddKey:
                    yield return new CareerButton(MenuAction.Green, "AddSong", Confirm);
                    break;
                case FormKey:
                    yield return new CareerButton(MenuAction.Green, "FormBand", Confirm);
                    break;
                default:
                    yield return new CareerButton(MenuAction.Green, "RemoveSong", Confirm);
                    yield return new CareerButton(MenuAction.Orange, _media?.Playing != null ? "StopPreview" : "Preview", Preview);
                    break;
            }

            if (IsReady && _list?.Selected?.Key != FormKey) yield return new CareerButton(MenuAction.Yellow, "FormBand", Form);
        }

        public override void Move(int step, bool repeat) => _list.Move(step, repeat);
        public override void Tick() => _list?.Tick();

        private void Confirm()
        {
            switch (_list.Selected?.Key)
            {
                case NameKey:
                    AskName();
                    break;
                case AddKey:
                    AddSong();
                    break;
                case FormKey:
                    Form();
                    break;
                case null:
                    break;
                default:
                    _songs.Remove(SelectedSong);
                    _selected = AddKey;
                    Redraw();
                    break;
            }
        }

        private void AskName()
        {
            DialogManager.Instance.ShowRenameDialog("What's the band called?", name =>
            {
                name = name.Trim();
                if (name.Length == 0) return;
                _name = name.Length > 40 ? name.Substring(0, 40).Trim() : name;
                _selected = _songs.Count < MaxSongs ? AddKey : FormKey;
                Redraw();
            });
        }

        private void AddSong()
        {
            Host.Go(new SongPickerScreen("Song " + (_songs.Count + 1) + " of " + MaxSongs, _songs.Select(s => s.Key), "In the band", song =>
            {
                _songs.Add(song);
                _selected = _songs.Count < MaxSongs ? AddKey : FormKey;
            }));
        }

        private void Preview() => _media.Toggle(CareerApp.Song(SelectedSong.Key));

        private void Form()
        {
            if (!IsReady) return;
            CareerApp.CreateBand(_name, _songs);
            Host.Back(); // the new band is open: go through "Your bands" to its Home
            Host.EnterBand();
        }

        private void ShowDetail()
        {
            _selected = _list.Selected?.Key;
            _media.Stop();
            Ui.Clear(_detail);
            var stack = new CareerStack(_detail, CareerTheme.PanelPadding, 36f, CareerTheme.DetailTextWidth);
            var song = SelectedSong;
            if (song != null)
            {
                SongCard.Draw(_detail, stack, _media, song, null);
                return;
            }

            var city = CareerApp.World.City;
            stack.Eyebrow(city.Name + " · " + CareerApp.LongDate(CareerApp.FirstDay) + ", Year " + CareerApp.FirstDay.Year);
            stack.Title(string.IsNullOrEmpty(_name) ? "No name yet" : _name);
            stack.Body("Nobody has heard of the band yet. A few friends have promised to come to the first shows.");
            stack.Space(12f);
            stack.Fact("Songs", _songs.Count + " of " + MaxSongs);
            stack.Fact("Playing time", CareerApp.Length(PlayingTime));
            stack.Fact("A first gig", CareerText.FirstSetMinutes + " minutes");
            stack.Fact("Cash", CareerApp.Money(CareerApp.World.Tuning.Start.Funds));
            stack.Space(12f);
            if (_songs.Count < MinSongs) stack.Small("A band starts with " + MinSongs + " to " + MaxSongs + " songs. Any other song can join later.");
        }
    }
}
