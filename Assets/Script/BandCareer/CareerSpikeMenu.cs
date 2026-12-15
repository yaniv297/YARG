using System.Collections.Generic;
using System.Linq;
using System.Text;
using BandCareer.Sim;
using Cysharp.Threading.Tasks;
using YARG.Core.Song;
using YARG.Menu.Persistent;

namespace BandCareer.Game
{
    /// <summary>
    /// Throwaway spike UI, built only from YARG's existing list and message dialogs.
    /// Opened with Yellow on the Game Modes menu.
    /// </summary>
    public static class CareerSpikeMenu
    {
        private const int GIG_SIZE = 3;

        private static readonly List<SongEntry> _picked = new();

        public static void Open()
        {
            if (DialogManager.Instance.IsDialogShowing)
            {
                return;
            }

            CareerSession.FinalizeStaleGigs();

            var dialog = DialogManager.Instance.ShowList("Band Career (spike)");

            foreach (var song in _picked.ToList())
            {
                dialog.AddListButton($"Remove: {song.Artist.Original} - {song.Name.Original}", () =>
                {
                    _picked.Remove(song);
                    Reopen();
                }, closeOnClick: false);
            }

            if (_picked.Count < GIG_SIZE)
            {
                dialog.AddListButton($"Add a song ({_picked.Count}/{GIG_SIZE})", () =>
                {
                    DialogManager.Instance.ClearDialog();
                    PickSong();
                }, closeOnClick: false);
            }

            if (_picked.Count > 0)
            {
                dialog.AddListButton("Start gig", () =>
                {
                    DialogManager.Instance.ClearDialog();
                    if (CareerSession.StartGig(_picked.ToList()))
                    {
                        _picked.Clear();
                    }
                }, closeOnClick: false);
            }

            dialog.AddListButton("Mastery so far", () =>
            {
                DialogManager.Instance.ClearDialog();
                ShowMastery();
            }, closeOnClick: false);

            dialog.AddListButton("Last gig report", () =>
            {
                DialogManager.Instance.ClearDialog();
                var gig = CareerSession.Db.GetLastProcessedGig();
                DialogManager.Instance.ShowMessage("Last gig report", gig?.Report ?? "No gigs yet.");
            }, closeOnClick: false);
        }

        private static void Reopen()
        {
            DialogManager.Instance.ClearDialog();
            Open();
        }

        private static void PickSong()
        {
            DialogManager.Instance.ShowLibrarySearchDialog("Add a song to the gig", song =>
            {
                if (song != null && !_picked.Contains(song))
                {
                    _picked.Add(song);
                }
            });

            // Back to the spike menu however the search closes: a pick (it clears itself right after calling us)
            // or Cancel (which never calls us).
            ReopenWhenClear().Forget();
        }

        private static async UniTaskVoid ReopenWhenClear()
        {
            await UniTask.WaitUntil(() => DialogManager.Instance == null || !DialogManager.Instance.IsDialogShowing);
            if (DialogManager.Instance == null)
            {
                return;
            }

            Open();
        }

        private static void ShowMastery()
        {
            var rows = CareerSession.Db.GetAllMastery();
            var text = new StringBuilder();
            foreach (var row in rows)
            {
                text.AppendFormat("{0} - {1}: {2}/{3}{4} ({5} performances)\n",
                    row.Artist, row.Title, System.Math.Min(row.Points, Mastery.MasteredAt), Mastery.MasteredAt,
                    row.MasteredAt.HasValue ? " MASTERED" : "", row.Performances);
            }

            DialogManager.Instance.ShowMessage("Mastery", rows.Count == 0 ? "No songs played yet." : text.ToString().TrimEnd());
        }
    }
}
