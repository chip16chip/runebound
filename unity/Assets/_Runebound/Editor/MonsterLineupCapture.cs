using System;
using System.IO;
using Runebound.Game;
using Runebound.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Runebound.Editor
{
    /// <summary>
    /// Renders every monster kind (plus the two bosses) side by side to PNG files, so a change to the Looks table can be
    /// checked without playing. Display only. Run with graphics (no -nographics):
    /// Unity -batchmode -quit -projectPath unity -executeMethod Runebound.Editor.MonsterLineupCapture.CaptureFromCommandLine -lineupDir &lt;folder&gt;
    /// Writes lineup-front.png (seen from the gate, like the player) and lineup-side.png (three-quarter view), with a few
    /// sample hits (white flash, floating damage numbers).
    /// </summary>
    public static class MonsterLineupCapture
    {
        public static void CaptureFromCommandLine()
        {
            var args = Environment.GetCommandLineArgs();
            var index = Array.IndexOf(args, "-lineupDir");
            var folder = index >= 0 && index + 1 < args.Length ? args[index + 1] : "MonsterLineup";
            Capture(folder);
        }

        [MenuItem("Runebound/Capture monster lineup")]
        static void CaptureFromMenu() => Capture(Path.Combine(Application.dataPath, "../../evidence/local/monster-lineup"));

        public static void Capture(string folder)
        {
            Directory.CreateDirectory(folder);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var arena = new GameObject("Arena").transform;
            var view = arena.gameObject.AddComponent<ArenaView>();
            view.arena = arena;
            view.baseMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Runebound/Art/Arena.mat");

            const float spacing = 0.12f;
            var count = GameRules.Monsters.Length;
            var placed = new Transform[count];
            for (var tier = 0; tier < count; tier++)
            {
                var row = tier / 5;
                placed[tier] = view.PreviewMonster(tier, false, new Vector3((tier % 5 - 2) * spacing, 0, row * 0.16f));
            }
            view.PreviewMonster(8, true, new Vector3(-0.08f, 0, 0.36f));
            var boss = view.PreviewMonster(9, true, new Vector3(0.08f, 0, 0.36f));

            // Hit feedback samples: white flash just after impact, and numbers mid-flight (gold = recognized rune).
            view.PreviewHit(placed[3], 12, false, 0.03f);  // Mèo Bóng: flash + teal number popping in
            view.PreviewHit(placed[5], 24, true, 0.3f);    // Cáo Lửa: flash over, gold number rising
            view.PreviewHit(boss, 31, true, 0.04f);        // boss Vua Kẹo: flash + gold number
            // Effects: a Cáo Lửa burst 0.12 s in (rays, sparks, flash) and a glowing recognized shot in flight.
            view.PreviewEffects(new Vector3(-0.24f, 0.03f, -0.06f), GameRules.Monsters[5].Color, new Vector3(0.2f, 0.09f, -0.1f), true, 0.12f);

            var cam = new GameObject("Lineup camera").AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.03f, 0.055f, 0.114f);
            cam.nearClipPlane = 0.01f;
            cam.fieldOfView = 40;

            Shoot(cam, new Vector3(0, 0.22f, -0.62f), new Vector3(0, 0.06f, 0.15f), Path.Combine(folder, "lineup-front.png"));
            Shoot(cam, new Vector3(0.45f, 0.3f, -0.45f), new Vector3(0, 0.05f, 0.15f), Path.Combine(folder, "lineup-side.png"));
            Shoot(cam, new Vector3(0, 0.32f, 0.72f), new Vector3(0, 0, 0.36f), Path.Combine(folder, "lineup-boss.png")); // bosses from above and behind: crowns, auras
            Debug.Log("[Runebound.Lineup] wrote " + Path.GetFullPath(folder));
        }

        static void Shoot(Camera cam, Vector3 position, Vector3 target, string path)
        {
            cam.transform.position = position;
            cam.transform.LookAt(target);
            var texture = new RenderTexture(1600, 1000, 24);
            cam.targetTexture = texture;
            Canvas.ForceUpdateCanvases();
            cam.Render();
            RenderTexture.active = texture;
            var image = new Texture2D(texture.width, texture.height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, texture.width, texture.height), 0, 0);
            image.Apply();
            File.WriteAllBytes(path, image.EncodeToPNG());
            RenderTexture.active = null;
            cam.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(image);
            texture.Release();
            UnityEngine.Object.DestroyImmediate(texture);
        }
    }
}
