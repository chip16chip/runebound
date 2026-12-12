using System.Collections.Generic;
using UnityEngine;

namespace Runebound.Game
{
    /// <summary>
    /// Boss aura, display only: a dashed gold ring and a thin violet ring with small points, flat on the board under the
    /// boss's feet. Animate turns them opposite ways. Both meshes are built once and shared by every boss.
    /// </summary>
    public sealed partial class ArenaView
    {
        static Mesh auraOuterMesh, auraInnerMesh;

        Transform BuildAura(Transform monster, float radius, bool outer)
        {
            if (outer && auraOuterMesh == null) auraOuterMesh = DashedRing(12, 0.6f, 1.32f, 1.58f);
            if (!outer && auraInnerMesh == null) auraInnerMesh = PointedRing(6, 1.06f, 1.15f, 1.3f);
            var go = new GameObject(outer ? "Aura outer" : "Aura inner", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(monster, false);
            go.transform.localPosition = new Vector3(0, -radius + 0.002f, 0); // on the board, just above it
            go.transform.localScale = Vector3.one * radius;
            go.GetComponent<MeshFilter>().sharedMesh = outer ? auraOuterMesh : auraInnerMesh;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = Mat(outer ? "#ffd68a" : "#c8a6ff");
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go.transform;
        }

        /// <summary>Flat ring (normal +y) of <paramref name="count"/> dashes; <paramref name="fill"/> is the dash share of each step.</summary>
        static Mesh DashedRing(int count, float fill, float inner, float outer)
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            var step = 2 * Mathf.PI / count;
            for (var i = 0; i < count; i++) Arc(vertices, triangles, i * step, i * step + step * fill, inner, outer, 5);
            return Build("Aura dashes", vertices, triangles);
        }

        /// <summary>Thin full ring with small triangular points sticking out, like rune marks.</summary>
        static Mesh PointedRing(int points, float inner, float outer, float tip)
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            Arc(vertices, triangles, 0, 2 * Mathf.PI, inner, outer, 48);
            for (var i = 0; i < points; i++)
            {
                var a = (i + 0.5f) * 2 * Mathf.PI / points;
                const float half = 0.09f;
                var o = vertices.Count;
                vertices.Add(Polar(a - half, outer));
                vertices.Add(Polar(a, tip));
                vertices.Add(Polar(a + half, outer));
                triangles.AddRange(new[] { o, o + 2, o + 1 }); // faces up
            }
            return Build("Aura points", vertices, triangles);
        }

        static Vector3 Polar(float angle, float radius) => new Vector3(Mathf.Cos(angle) * radius, 0, Mathf.Sin(angle) * radius);

        /// <summary>Flat arc band from angle a0 to a1, wound so it faces up (+y).</summary>
        static void Arc(List<Vector3> vertices, List<int> triangles, float a0, float a1, float inner, float outer, int segments)
        {
            var o = vertices.Count;
            for (var s = 0; s <= segments; s++)
            {
                var a = Mathf.Lerp(a0, a1, s / (float)segments);
                vertices.Add(Polar(a, inner));
                vertices.Add(Polar(a, outer));
            }
            for (var s = 0; s < segments; s++)
            {
                int i0 = o + 2 * s, o0 = i0 + 1, i1 = i0 + 2, o1 = i0 + 3;
                triangles.AddRange(new[] { i0, o1, o0, i0, i1, o1 });
            }
        }
    }
}
