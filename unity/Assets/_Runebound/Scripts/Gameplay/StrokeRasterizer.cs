using System;
using System.Collections.Generic;

namespace Runebound.Gameplay
{
    /// <summary>
    /// Renders player strokes into the 28x28 Quick, Draw! bitmap layout the CNN was trained on:
    /// white antialiased lines on black, aspect kept, longer side spanning about 24 px, centered.
    /// Each stroke is drawn separately so pen lifts never create connecting lines.
    /// Tuned against the real probe bitmaps (bounding box 1..26, ~0.2-0.35 lit pixels).
    /// </summary>
    public static class StrokeRasterizer
    {
        public const int Size = 28;
        public const float Span = 23.5f;
        public const float HalfWidth = 0.9f;

        /// <summary>Returns 784 values in [0,1], row 0 at the top. Input Y grows downward.</summary>
        public static float[] Rasterize(IReadOnlyList<IReadOnlyList<Vec2>> strokes)
        {
            var image = new float[Size * Size];
            if (strokes == null) return image;
            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            var any = false;
            foreach (var s in strokes) foreach (var p in s)
            { any = true; minX = Math.Min(minX, p.X); maxX = Math.Max(maxX, p.X); minY = Math.Min(minY, p.Y); maxY = Math.Max(maxY, p.Y); }
            if (!any) return image;
            var size = Math.Max(Math.Max(maxX - minX, maxY - minY), 1e-6f);
            var k = Span / size;
            float cx = (minX + maxX) / 2, cy = (minY + maxY) / 2, center = Size / 2f;
            var reach = HalfWidth + 0.5f;
            foreach (var stroke in strokes)
            {
                if (stroke.Count == 0) continue;
                for (var i = 0; i < Math.Max(1, stroke.Count - 1); i++)
                {
                    var a = stroke[i];
                    var b = stroke.Count > 1 ? stroke[i + 1] : a;
                    float ax = (a.X - cx) * k + center, ay = (a.Y - cy) * k + center;
                    float bx = (b.X - cx) * k + center, by = (b.Y - cy) * k + center;
                    var x0 = Math.Max(0, (int)Math.Floor(Math.Min(ax, bx) - reach));
                    var x1 = Math.Min(Size - 1, (int)Math.Ceiling(Math.Max(ax, bx) + reach));
                    var y0 = Math.Max(0, (int)Math.Floor(Math.Min(ay, by) - reach));
                    var y1 = Math.Min(Size - 1, (int)Math.Ceiling(Math.Max(ay, by) + reach));
                    float dx = bx - ax, dy = by - ay, len = dx * dx + dy * dy;
                    for (var y = y0; y <= y1; y++)
                        for (var x = x0; x <= x1; x++)
                        {
                            float px = x + 0.5f, py = y + 0.5f;
                            var t = len == 0 ? 0 : Math.Max(0, Math.Min(1, ((px - ax) * dx + (py - ay) * dy) / len));
                            float ex = px - ax - t * dx, ey = py - ay - t * dy;
                            var d = (float)Math.Sqrt(ex * ex + ey * ey);
                            var value = Math.Min(1, Math.Max(0, reach - d));
                            var index = y * Size + x;
                            if (value > image[index]) image[index] = value;
                        }
                }
            }
            return image;
        }
    }
}
