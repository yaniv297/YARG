using System.Collections.Generic;
using UnityEngine;

namespace BandCareer.Game.UI
{
    public sealed class RepertoireScreen : CareerScreen
    {
        public override CareerTab Tab => CareerTab.Repertoire;
        public override string Eyebrow => "Repertoire";

        protected override void Build(RectTransform body)
        {
            Ui.Panel(body, "Panel").Fill();
        }

        public override IEnumerable<CareerButton> Buttons()
        {
            yield break;
        }
    }
}
