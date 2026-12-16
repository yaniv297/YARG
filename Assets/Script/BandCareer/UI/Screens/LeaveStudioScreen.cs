using System.Collections.Generic;
using UnityEngine;
using YARG.Core.Input;

namespace BandCareer.Game.UI
{
    /// <summary>Asks before the band walks out of the studio with nothing recorded.</summary>
    public sealed class LeaveStudioScreen : CareerScreen
    {
        private readonly StudioSession _session;

        public override string Title => "Leave the studio?";
        public override string Eyebrow => "Record a single";

        public LeaveStudioScreen(StudioSession session) => _session = session;

        protected override void Build(RectTransform body)
        {
            var panel = Ui.Panel(body, "Panel");
            panel.Place(0f, 0f, 1100f, 330f);
            new CareerStack(panel, CareerTheme.PanelPadding, 36f, 1100f - 2f * CareerTheme.PanelPadding)
                .Eyebrow(CareerApp.Count(_session.Takes.Count, "take") + " so far").Title("Nothing gets recorded")
                .Body("Nothing's paid either. The takes count as rehearsal.");
        }

        public override IEnumerable<CareerButton> Buttons()
        {
            yield return new CareerButton(MenuAction.Green, "LeaveStudio", () =>
            {
                CareerStudio.Leave(_session);
                Host.GoTab(CareerTab.Records);
            });
        }
    }
}
