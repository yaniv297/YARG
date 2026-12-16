using System.Collections.Generic;
using UnityEngine;

namespace BandCareer.Game.UI
{
    public sealed class HomeScreen : CareerScreen
    {
        public override CareerTab Tab => CareerTab.Home;
        public override string Eyebrow => "Home";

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
