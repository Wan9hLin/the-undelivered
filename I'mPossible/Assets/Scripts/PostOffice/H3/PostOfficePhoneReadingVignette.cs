using UnityEngine;
using UnityEngine.UI;

namespace ImPossible.PostOffice.H3
{
    /// <summary>Texture-free close-up vignette: the lifted phone stays bright while the room around it dims slightly.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class PostOfficePhoneReadingVignette : MaskableGraphic
    {
        // Alphas blend in linear colour space; 0.1 at the centre reads as about 5% darker.
        [Range(0f, 1f)] public float centreAlpha = .1f, edgeAlpha = .45f;
        [Min(0f)] public float innerRadius = .3f, outerRadius = 1.3f;
        [Range(.1f, 2f)] public float verticalWeight = .6f;
        [Range(4, 64)] public int columns = 32, rows = 18;

#if UNITY_EDITOR
        // A full-screen shade must never swallow clicks meant for the outside area or the scene.
        protected override void Reset()
        {
            base.Reset();
            raycastTarget = false;
        }
#endif

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var rect = GetPixelAdjustedRect();
            int across = Mathf.Max(1, columns), down = Mathf.Max(1, rows);
            float inner = Mathf.Min(innerRadius, outerRadius - .01f);
            for (int y = 0; y <= down; y++)
                for (int x = 0; x <= across; x++)
                {
                    float u = x / (float)across, v = y / (float)down, dx = u * 2f - 1f, dy = v * 2f - 1f;
                    float edge = Mathf.SmoothStep(0f, 1f,
                        Mathf.InverseLerp(inner, outerRadius, Mathf.Sqrt(dx * dx + verticalWeight * dy * dy)));
                    var tint = color;
                    tint.a *= Mathf.Lerp(centreAlpha, edgeAlpha, edge);
                    vh.AddVert(new Vector3(rect.xMin + u * rect.width, rect.yMin + v * rect.height), tint, Vector4.zero);
                }
            int stride = across + 1;
            for (int y = 0; y < down; y++)
                for (int x = 0; x < across; x++)
                {
                    int i = y * stride + x;
                    vh.AddTriangle(i, i + stride, i + stride + 1);
                    vh.AddTriangle(i, i + stride + 1, i + 1);
                }
        }
    }
}
