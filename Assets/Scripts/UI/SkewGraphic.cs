using UnityEngine;
using UnityEngine.UI;

namespace Jhatpat
{
    /// <summary>
    /// Applies CSS-equivalent skewX(angleDeg) to any uGUI Graphic (Image / RawImage).
    /// </summary>
    [DisallowMultipleComponent]
    public class SkewGraphic : BaseMeshEffect
    {
        [SerializeField] public float skewXDegrees = -7f;

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive()) return;
            float tan = Mathf.Tan(-skewXDegrees * Mathf.Deg2Rad);
            UIVertex v = new UIVertex();
            for (int i = 0; i < vh.currentVertCount; i++)
            {
                vh.PopulateUIVertex(ref v, i);
                v.position.x += v.position.y * tan;
                vh.SetUIVertex(v, i);
            }
        }
    }
}
