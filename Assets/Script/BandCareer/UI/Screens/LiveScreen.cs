using System.Collections.Generic;
using UnityEngine;

namespace BandCareer.Game.UI
{
    public sealed class LiveScreen : CareerScreen
    {
        public override CareerTab Tab => CareerTab.Live;
        public override string Eyebrow => "Live";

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
