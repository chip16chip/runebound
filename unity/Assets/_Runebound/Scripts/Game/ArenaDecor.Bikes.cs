using UnityEngine;

namespace Runebound.Game
{
    /// <summary>
    /// The school's motorbike park behind the stage: two rows of parked bikes the gate is protecting.
    /// Low-poly bikes made of boxes and cylinders in a few common shapes (SH, Air Blade, Vision scooters;
    /// Wave, Dream underbones; Exciter sport). Merged into one mesh per colour like the greenery. Display only.
    /// </summary>
    public sealed partial class ArenaDecor
    {
        enum BikeShape { Scooter, Underbone, Sport }

        struct BikeModel
        {
            public BikeShape Shape; public string Body, Trim, Seat; public float Wheel;
            public BikeModel(BikeShape shape, string body, string trim, string seat, float wheel)
            { Shape = shape; Body = body; Trim = trim; Seat = seat; Wheel = wheel; }
        }

        static readonly BikeModel[] Bikes =
        {
            new BikeModel(BikeShape.Scooter, "#f1f1ee", "#2b2d33", "#4a3428", 0.3f),   // SH trắng
            new BikeModel(BikeShape.Scooter, "#c8202e", "#1d1f24", "#1d1f24", 0.27f),  // Air Blade đỏ đen
            new BikeModel(BikeShape.Scooter, "#e7d6a8", "#8b7a5a", "#5a4030", 0.25f),  // Vision kem
            new BikeModel(BikeShape.Underbone, "#1e3fa8", "#e9ecf2", "#1d1f24", 0.3f), // Wave xanh
            new BikeModel(BikeShape.Underbone, "#6e2430", "#c9b48a", "#2a1f1c", 0.31f), // Dream nâu
            new BikeModel(BikeShape.Sport, "#1b4fd8", "#f2f4f8", "#1d1f24", 0.3f),     // Exciter xanh GP
            new BikeModel(BikeShape.Scooter, "#2b2d33", "#a6abb5", "#2b2d33", 0.3f),   // SH đen
            new BikeModel(BikeShape.Sport, "#e2e4e8", "#d02a35", "#1d1f24", 0.3f),     // Exciter trắng đỏ
        };

        /// <summary>Arena metres per real metre for the bikes: a 1.9 m bike is about 4 cm, a little over student scale so it reads.</summary>
        const float BikeScale = 0.021f;

        void BuildBikes(ArenaView view)
        {
            var rng = new System.Random(23);
            var stageBack = view.gateZ - 0.07f;
            var rowsZ = new[] { stageBack - 0.05f, stageBack - 0.118f };
            const int perRow = 12; const float spanX = 0.494f;
            var line = Solid("#f2efe6");
            foreach (var z in rowsZ)
            {
                // Painted bay line behind each row.
                Part(PrimitiveType.Cube, line, new Vector3(0, BoardTop + 0.0009f, z + 0.024f), Quaternion.identity, new Vector3(spanX + 0.03f, 0.0004f, 0.0016f));
                for (var i = 0; i < perRow; i++)
                {
                    if (rng.NextDouble() < 0.12) continue; // a few empty bays
                    var x = -spanX / 2 + i * spanX / (perRow - 1) + ((float)rng.NextDouble() - 0.5f) * 0.006f;
                    var yaw = 180f + ((float)rng.NextDouble() - 0.5f) * 14f; // nose out toward the player
                    var lean = 4f + (float)rng.NextDouble() * 3f;           // resting on the side stand
                    var frame = Matrix4x4.TRS(new Vector3(x, BoardTop, z), Quaternion.Euler(0, yaw, lean), Vector3.one * BikeScale);
                    Bike(frame, Bikes[rng.Next(Bikes.Length)]);
                }
            }
            Flush("Motorbikes");
        }

        /// <summary>One bike in its own frame: metres, x right, y up, z forward (front wheel at +z).</summary>
        void Bike(Matrix4x4 frame, BikeModel m)
        {
            Material body = Solid(m.Body), trim = Solid(m.Trim), seat = Solid(m.Seat);
            Material tyre = Solid("#16171b"), metal = Solid("#b7bcc6"), lamp = Solid("#fff6d8"), tail = Solid("#e0313b");
            void P(PrimitiveType t, Material mat, float x, float y, float z, float sx, float sy, float sz, float pitch = 0)
                => PartM(t, mat, frame * Matrix4x4.TRS(new Vector3(x, y, z), Quaternion.Euler(pitch, 0, 0), new Vector3(sx, sy, sz)));
            void Wheel(float z, float r)
            {
                PartM(PrimitiveType.Cylinder, tyre, frame * Matrix4x4.TRS(new Vector3(0, r, z), Quaternion.Euler(0, 0, 90), new Vector3(2 * r, 0.06f, 2 * r)));
                PartM(PrimitiveType.Cylinder, metal, frame * Matrix4x4.TRS(new Vector3(0, r, z), Quaternion.Euler(0, 0, 90), new Vector3(1.1f * r, 0.065f, 1.1f * r)));
            }

            var wheel = m.Wheel;
            Wheel(-0.62f, wheel); Wheel(0.64f, wheel);
            P(PrimitiveType.Cube, metal, 0, 0.5f, 0.56f, 0.06f, 0.55f, 0.06f, -22);         // front fork
            P(PrimitiveType.Cube, trim, 0, 1.08f, 0.3f, 0.7f, 0.05f, 0.07f);               // handlebar
            P(PrimitiveType.Cube, metal, -0.27f, 1.22f, 0.26f, 0.08f, 0.05f, 0.02f);        // mirrors
            P(PrimitiveType.Cube, metal, 0.27f, 1.22f, 0.26f, 0.08f, 0.05f, 0.02f);
            P(PrimitiveType.Cube, metal, 0, 0.32f, -0.42f, 0.08f, 0.08f, 0.5f);            // swing arm / exhaust line
            P(PrimitiveType.Cube, tail, 0, 0.74f, -0.86f, 0.18f, 0.06f, 0.04f);             // tail light

            switch (m.Shape)
            {
                case BikeShape.Scooter:
                    P(PrimitiveType.Cube, body, 0, 0.6f, -0.45f, 0.36f, 0.34f, 0.78f);         // rear shell over the engine
                    P(PrimitiveType.Cube, seat, 0, 0.81f, -0.36f, 0.3f, 0.09f, 0.7f);          // seat
                    P(PrimitiveType.Cube, body, 0, 0.3f, 0.1f, 0.3f, 0.09f, 0.45f);            // flat floorboard
                    P(PrimitiveType.Cube, body, 0, 0.66f, 0.42f, 0.38f, 0.78f, 0.14f, -18);    // front apron
                    P(PrimitiveType.Cube, body, 0, 0.6f, 0.66f, 0.17f, 0.05f, 0.42f);          // front mudguard
                    P(PrimitiveType.Cube, trim, 0, 1.02f, 0.36f, 0.36f, 0.12f, 0.12f);         // handlebar cover
                    P(PrimitiveType.Cube, lamp, 0, 0.92f, 0.5f, 0.24f, 0.08f, 0.04f, -18);     // headlight
                    break;
                case BikeShape.Underbone:
                    P(PrimitiveType.Cube, body, 0, 0.62f, -0.44f, 0.3f, 0.26f, 0.66f);         // rear body
                    P(PrimitiveType.Cube, seat, 0, 0.82f, -0.3f, 0.28f, 0.1f, 0.82f);          // long seat
                    P(PrimitiveType.Cube, body, 0, 0.62f, 0.24f, 0.14f, 0.12f, 0.62f, -32);    // backbone frame
                    P(PrimitiveType.Cube, metal, 0, 0.36f, -0.04f, 0.26f, 0.24f, 0.34f);        // engine
                    P(PrimitiveType.Cube, body, 0, 0.6f, 0.4f, 0.42f, 0.46f, 0.05f, -15);      // leg shields
                    P(PrimitiveType.Cube, trim, 0, 0.64f, 0.66f, 0.15f, 0.05f, 0.5f);          // big front mudguard
                    P(PrimitiveType.Cube, trim, 0, 1.02f, 0.36f, 0.32f, 0.14f, 0.14f);         // headlight housing
                    P(PrimitiveType.Cube, lamp, 0, 1.02f, 0.44f, 0.18f, 0.09f, 0.03f);         // headlight
                    break;
                default: // Sport
                    P(PrimitiveType.Cube, body, 0, 0.72f, -0.5f, 0.26f, 0.2f, 0.62f, 12);      // raised tail
                    P(PrimitiveType.Cube, seat, 0, 0.86f, -0.28f, 0.26f, 0.08f, 0.5f, 8);      // sport seat
                    P(PrimitiveType.Cube, body, 0, 0.84f, 0.12f, 0.36f, 0.22f, 0.42f);         // tank hump
                    P(PrimitiveType.Cube, trim, 0, 0.97f, 0.12f, 0.08f, 0.02f, 0.42f);         // stripe
                    P(PrimitiveType.Cube, metal, 0, 0.4f, -0.02f, 0.26f, 0.28f, 0.36f);         // engine
                    P(PrimitiveType.Cube, body, 0, 0.9f, 0.48f, 0.38f, 0.36f, 0.16f, -25);     // front fairing
                    P(PrimitiveType.Cube, Solid("#3a4a63"), 0, 1.13f, 0.42f, 0.26f, 0.12f, 0.02f, -35); // windscreen
                    P(PrimitiveType.Cube, lamp, 0, 0.86f, 0.57f, 0.26f, 0.06f, 0.03f, -25);    // headlight
                    P(PrimitiveType.Cube, body, 0, 0.6f, 0.66f, 0.14f, 0.04f, 0.4f);           // short mudguard
                    break;
            }
        }

        void PartM(PrimitiveType type, Material material, Matrix4x4 transform)
        {
            if (!batch.TryGetValue(material, out var list)) batch[material] = list = new System.Collections.Generic.List<CombineInstance>();
            list.Add(new CombineInstance { mesh = PrimitiveMesh(type), transform = transform });
        }
    }
}
