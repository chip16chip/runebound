using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Runebound.Game
{
    /// <summary>Draws the player's in-progress strokes as quads on the overlay canvas.</summary>
    public sealed class StrokeGraphic : MaskableGraphic
    {
        public float thickness = 7f;
        readonly List<List<Vector2>> strokes = new List<List<Vector2>>();

        public void SetStrokes(IEnumerable<List<Vector2>> source)
        {
            strokes.Clear();
            foreach (var s in source) strokes.Add(s);
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var half = thickness * 0.5f;
            foreach (var stroke in strokes)
            {
                if (stroke.Count == 1) AddQuad(vh, stroke[0] - Vector2.right * half, stroke[0] + Vector2.right * half, half);
                for (var i = 1; i < stroke.Count; i++) AddQuad(vh, stroke[i - 1], stroke[i], half);
            }
        }

        void AddQuad(VertexHelper vh, Vector2 a, Vector2 b, float half)
        {
            var dir = b - a;
            if (dir.sqrMagnitude < 1e-6f) dir = Vector2.right;
            var normal = new Vector2(-dir.y, dir.x).normalized * half;
            var extend = dir.normalized * half;
            a -= extend; b += extend;
            var start = vh.currentVertCount;
            vh.AddVert(a - normal, color, Vector4.zero);
            vh.AddVert(a + normal, color, Vector4.zero);
            vh.AddVert(b + normal, color, Vector4.zero);
            vh.AddVert(b - normal, color, Vector4.zero);
            vh.AddTriangle(start, start + 1, start + 2);
            vh.AddTriangle(start, start + 2, start + 3);
        }
    }
}
