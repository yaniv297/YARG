using UnityEngine;
using UnityEngine.UI;

namespace BandCareer.Game.UI
{
    /// <summary>A small solid triangle pointing right.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class CareerArrow : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            var r = GetPixelAdjustedRect();
            vh.Clear();
            vh.AddVert(new Vector3(r.xMin, r.yMin), color, Vector2.zero);
            vh.AddVert(new Vector3(r.xMin, r.yMax), color, Vector2.zero);
            vh.AddVert(new Vector3(r.xMax, r.center.y), color, Vector2.zero);
            vh.AddTriangle(0, 1, 2);
        }
    }
}
