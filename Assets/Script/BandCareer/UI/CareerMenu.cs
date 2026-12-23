using System;
using System.Collections.Generic;
using System.Linq;
using BandCareer.Save;
using BandCareer.Sim;
using UnityEngine;
using UnityEngine.UI;
using YARG.Core.Input;
using YARG.Core.Logging;
using YARG.Menu;
using YARG.Menu.Navigation;
using YARG.Menu.Persistent;

namespace BandCareer.Game.UI
{
    /// <summary>
    /// Band Career's one YARG menu. It draws the header and whichever career screen is on top, and turns YARG's
    /// navigation into calls on that screen. The screens themselves are kept between scenes, so after a song
    /// YARG opens this menu again and it carries on where it was.
    /// </summary>
    public sealed class CareerMenu : MonoBehaviour
    {
        private const string LabelPrefix = "Menu.BandCareer.";

        private static readonly List<CareerScreen> _route = new List<CareerScreen>();
        private static readonly Dictionary<CareerTab, CareerScreen> _tabs = new Dictionary<CareerTab, CareerScreen>();

        public static CareerMenu Instance { get; private set; }

        private RectTransform _root;
        private CareerScreen _shown;
        private string _schemeSignature;
        private bool _schemePushed;
        private bool _needsDraw;

        public static CareerScreen Current => _route.Count > 0 ? _route[_route.Count - 1] : null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _route.Clear();
            _tabs.Clear();
            Instance = null;
        }

        /// <summary>Adds the career menu beside YARG's own. Called by MenuManager before it collects its menus.</summary>
        public static void Register(MenuManager manager)
        {
            var go = new GameObject("BandCareerMenu", typeof(RectTransform)) { layer = LayerMask.NameToLayer("UI") };
            go.SetActive(false);
            go.transform.SetParent(manager.transform, false);

            // The same canvas settings as YARG's own menus.
            go.AddComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(CareerTheme.Width, 1080f);
            scaler.matchWidthOrHeight = 0f;
            go.AddComponent<GraphicRaycaster>();
            go.AddComponent<MenuObject>().Initialize(MenuManager.Menu.BandCareer);
            go.AddComponent<CareerMenu>();
        }

        public static void Open() => MenuManager.Instance.PushMenu(MenuManager.Menu.BandCareer);

        // ---- Moving between screens ----

        public void Go(CareerScreen screen)
        {
            _route.Add(screen);
            Redraw();
        }

        /// <summary>Opens a page, or goes back to it if it's one of those already open, so links between pages don't pile up behind Back.</summary>
        public void Visit<T>(T screen, Predicate<T> isSame) where T : CareerScreen
        {
            int at = _route.FindLastIndex(s => s is T open && isSame(open));
            if (at < 0)
            {
                Go(screen);
                return;
            }

            _route.RemoveRange(at + 1, _route.Count - at - 1);
            Redraw();
        }

        /// <summary>Swaps the screen on top for another, so Back skips the old one.</summary>
        public void Replace(CareerScreen screen)
        {
            if (_route.Count > 0) _route.RemoveAt(_route.Count - 1);
            Go(screen);
        }

        public void Back()
        {
            if (_route.Count <= 1)
            {
                _route.Clear();
                MenuManager.Instance.PopMenu();
                return;
            }

            _route.RemoveAt(_route.Count - 1);
            Redraw();
        }

        /// <summary>Opens one of the band's sections, closing anything that was open on top of the sections.</summary>
        public void GoTab(CareerTab tab)
        {
            if (!_tabs.TryGetValue(tab, out var screen)) _tabs[tab] = screen = NewTab(tab);
            int first = _route.FindIndex(s => s.Tab != CareerTab.None);
            if (first >= 0) _route.RemoveRange(first, _route.Count - first);
            Go(screen);
        }

        private static CareerScreen NewTab(CareerTab tab)
        {
            switch (tab)
            {
                case CareerTab.Repertoire: return new RepertoireScreen();
                case CareerTab.Live: return new LiveScreen();
                case CareerTab.Records: return new RecordsScreen();
                case CareerTab.Fans: return new BandSoundScreen();
                case CareerTab.Management: return new ManagementScreen();
                case CareerTab.World: return new WorldScreen();
                default: return new HomeScreen();
            }
        }

        /// <summary>The open band is ready: its sections start fresh, at Home.</summary>
        public void EnterBand()
        {
            _tabs.Clear();
            GoTab(CareerTab.Home);
        }

        private void StepTab(int step)
        {
            var current = Current;
            if (current == null || current.Tab == CareerTab.None) return;
            int count = Enum.GetValues(typeof(CareerTab)).Length - 1;
            GoTab((CareerTab) (((int) current.Tab - 1 + step + count) % count + 1));
        }

        /// <summary>Start, and the header's button.</summary>
        public void ContinueTime()
        {
            var before = CareerApp.State;
            var result = CareerApp.Save.Run("continue", state => CareerApp.Career.Continue(state)).Value;
            if (result.Reason != StopReason.WeekPassed)
            {
                // Time has stopped for a gig, or was already standing at one: that's what Home shows first.
                GoTab(CareerTab.Home);
                ((HomeScreen) Current).ShowNextGig();
            }

            // The days that went by are shown going by, with what happened on them.
            if (result.DaysAdvanced > 0)
            {
                var passed = new TimePassedScreen(before, result);
                if (Current is TimePassedScreen) Replace(passed);
                else Go(passed);
            }
            else if (CareerBigNews.Since(before) is BigStory story) Go(new BigNewsScreen(story));
        }

        /// <summary>A gig has just been worked out: its report, with Home under it.</summary>
        public void ShowGig(GigResolution gig, bool recovered = false)
        {
            GoTab(CareerTab.Home);
            Go(new GigReportScreen(gig.Result, true, recovered));
            if (CareerBigNews.Of(gig.Result) is BigStory story) Go(new BigNewsScreen(story));
        }

        /// <summary>Live, at one venue.</summary>
        public void ShowVenue(string venueId)
        {
            GoTab(CareerTab.Live);
            ((LiveScreen) Current).Select(venueId);
        }

        /// <summary>Records, at one recording, closing whatever led there.</summary>
        public void ShowRecords(int recordingId)
        {
            GoTab(CareerTab.Records);
            ((RecordsScreen) Current).Select(recordingId);
        }

        /// <summary>The page of an EP or album, with Records under it, closing whatever led there.</summary>
        public void ShowAlbum(int releaseId)
        {
            GoTab(CareerTab.Records);
            ((RecordsScreen) Current).SelectAlbum(releaseId);
            Go(new AlbumPageScreen(releaseId));
        }

        // ---- Drawing ----

        private void Awake()
        {
            _root = (RectTransform) transform;
        }

        private void OnEnable()
        {
            Instance = this;
            CareerRehearsal.End();
            CareerStudio.End();
            CareerGig.Finish();
            if (CareerGig.Take() is GigResolution gig) ShowGig(gig);
            if (_route.Count == 0) _route.Add(new BandsScreen());
            Draw();
        }

        private void OnDisable()
        {
            CareerPlans.Keep();
            ShowPlayer(true);
            Leave();
            PopScheme();
            if (Instance == this) Instance = null;
        }

        private void Leave()
        {
            _shown?.Detach();
            _shown = null;
        }

        /// <summary>Draws the current screen again, at the end of whatever is happening now.</summary>
        public void Redraw() => _needsDraw = true;

        private void Draw()
        {
            _needsDraw = false;
            Leave();
            Ui.Clear(_root);
            CareerBackdrop.Draw(_root, Current.Mood);

            var screen = Current;
            try
            {
                float header = CareerHeader.HeightFor(screen);
                var top = Ui.Rect(_root, "Header");
                top.Across(0f, 0f, 0f, header);
                if (!screen.OwnsTop) CareerHeader.Build(top, screen, this);
                var body = Ui.Rect(_root, "Body");
                body.Fill(CareerTheme.Margin, screen.OwnsTop ? 0f : header + CareerTheme.BodyTop, CareerTheme.Margin, CareerTheme.HelpBarHeight);
                _shown = screen;
                screen.Attach(this, body);
            }
            catch (Exception e)
            {
                YargLogger.LogException(e, "Band Career: a screen failed to draw");
            }

            UpdateScheme();
            CareerPlans.Keep();
        }

        private void Update()
        {
            if (_needsDraw) Draw();
            _shown?.Tick();
            UpdateScheme();
            // Space is Continue (12-21, as in Football Manager): wherever the Continue button is offered, never while typing.
            if (UnityEngine.InputSystem.Keyboard.current?.spaceKey.wasPressedThisFrame == true && Current != null && Current.Tab != CareerTab.None && !Typing())
                ContinueTime();
#if UNITY_EDITOR || YARG_DEV_BUILD
            // Dev key: draw the open screen again, for trying out layout numbers.
            if (UnityEngine.InputSystem.Keyboard.current?.f5Key.wasPressedThisFrame == true) Redraw();
            if (UnityEngine.InputSystem.Keyboard.current?.f6Key.wasPressedThisFrame == true) ToggleNumbers();
#endif
        }

#if UNITY_EDITOR || YARG_DEV_BUILD
        /// <summary>Dev key: the designer view of the open screen, or back out of it.</summary>
        public void ToggleNumbers()
        {
            if (Current is DesignerScreen) Back();
            else if (Current?.Numbers() is Breakdown numbers) Go(new DesignerScreen(numbers));
        }
#endif

        private static bool Typing() =>
            UnityEngine.EventSystems.EventSystem.current?.currentSelectedGameObject?.GetComponent<TMPro.TMP_InputField>() is TMPro.TMP_InputField f && f.isFocused;

        // ---- Buttons ----

        private List<CareerButton> CurrentButtons()
        {
            var screen = Current;
            if (screen == null) return new List<CareerButton>();
            var buttons = screen.Buttons().ToList();
            if (buttons.All(b => b.Action != MenuAction.Red)) buttons.Add(new CareerButton(MenuAction.Red, "Back", screen.Back));
            if (screen.Tab != CareerTab.None)
            {
                buttons.Add(new CareerButton(MenuAction.Start, "Continue", ContinueTime));
                if (buttons.All(b => b.Action != MenuAction.Left && b.Action != MenuAction.Right))
                {
                    buttons.Add(new CareerButton(MenuAction.Left, "Sections", () => StepTab(-1)));
                    buttons.Add(new CareerButton(MenuAction.Right, "Sections", () => StepTab(1)));
                }
                buttons.Add(new CareerButton(MenuAction.Select, "NextSection", () => StepTab(1)));
            }

            return buttons;
        }

        /// <summary>
        /// Keeps YARG's help bar and input in step with the screen. Waits while a dialog is open, because the dialog's own
        /// scheme is on top of ours until then.
        /// </summary>
        private void UpdateScheme()
        {
            if (DialogManager.Instance.IsDialogShowing) return;
            var buttons = CurrentButtons();
            // YARG's menu music plays on, except while a song preview is actually playing.
            // (Stopping it wherever a preview is merely offered restarted it on every move.)
            bool music = buttons.All(b => b.Label != "StopPreview");
            string signature = string.Join("|", buttons.Select(b => b.Action + ":" + b.Label)) + music;
            if (_schemePushed && signature == _schemeSignature) return;

            PopScheme();
            // Left and right share a button, and Select has none.
            ShowPlayer(buttons.Count(b => b.Action != MenuAction.Select && b.Action != MenuAction.Left) <= 4);
            var entries = buttons.OrderBy(b => Order(b.Action)).Select(b =>
            {
                var action = b.Action;
                return new NavigationScheme.Entry(action, LabelPrefix + b.Label, c => Press(action, c.IsRepeat),
                    hide: action == MenuAction.Select);
            }).ToList();
            entries.Add(new NavigationScheme.Entry(MenuAction.Up, "Menu.Common.Up", c => _shown?.Move(-1, c.IsRepeat)));
            entries.Add(new NavigationScheme.Entry(MenuAction.Down, "Menu.Common.Down", c => _shown?.Move(1, c.IsRepeat)));
            Navigator.Instance.PushSchemeImmediate(new NavigationScheme(entries, music));
            _schemePushed = true;
            _schemeSignature = signature;
        }

        /// <summary>
        /// YARG's music player (what's playing, with skip) is always shown. On its own in the help bar when there's room;
        /// when a long row of buttons would run into it, it sits just above the bar, in the bottom right corner.
        /// </summary>
        private static Vector2? _playerHome;
        private static void ShowPlayer(bool roomInBar)
        {
            if (HelpBar.Instance == null) return;
            var player = HelpBar.Instance.MusicPlayer.gameObject;
            if (!player.TryGetComponent<CanvasGroup>(out var group)) group = player.AddComponent<CanvasGroup>();
            group.alpha = 1f;
            group.blocksRaycasts = true;
            var rect = (RectTransform) player.transform;
            _playerHome ??= rect.anchoredPosition;
            rect.anchoredPosition = _playerHome.Value + (roomInBar ? Vector2.zero : new Vector2(0f, RaisedBy));
        }

        /// <summary>How far above its place in the help bar the player sits when the bar is full.</summary>
        private const float RaisedBy = 62f;

        private static int Order(MenuAction action)
        {
            switch (action)
            {
                case MenuAction.Green: return 0;
                case MenuAction.Red: return 1;
                case MenuAction.Yellow: return 2;
                case MenuAction.Blue: return 3;
                case MenuAction.Orange: return 4;
                case MenuAction.Start: return 5;
                default: return 6;
            }
        }

        /// <summary>Whether the button being dealt with now is one that's held, after its first press.</summary>
        public bool Repeating { get; private set; }

        private void Press(MenuAction action, bool repeat)
        {
            Repeating = repeat;
            // One press is one section, however long it's held or the next one takes to draw.
            if (repeat && Current?.Tab != CareerTab.None) return;
            if (_needsDraw) return; // the screen is about to change; a second press belongs to the next one
            try
            {
                CurrentButtons().FirstOrDefault(b => b.Action == action).Run?.Invoke();
            }
            catch (Exception e)
            {
                YargLogger.LogException(e, "Band Career: a button failed");
                ToastManager.ToastError("Something went wrong there. Nothing was changed.");
            }
        }

        private void PopScheme()
        {
            if (_schemePushed && Navigator.Instance != null) Navigator.Instance.PopScheme();
            _schemePushed = false;
            _schemeSignature = null;
        }
    }
}
