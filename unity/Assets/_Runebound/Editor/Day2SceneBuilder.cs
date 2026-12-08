using System;
using System.Linq;
using Runebound.AI;
using Runebound.AR;
using Runebound.Core;
using Runebound.Game;
using Unity.InferenceEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Runebound.Editor
{
    /// <summary>
    /// Builds the Day 2 game scene from a copy of the accepted Day 1 AR lab. Day1Lab itself is not modified:
    /// the copy keeps XR Origin, AR Session, fallback camera, arena and placement controller, drops the lab UI
    /// and ONNX probe, and adds the runtime game controller.
    /// </summary>
    public static class Day2SceneBuilder
    {
        const string Root = "Assets/_Runebound";
        public const string ScenePath = Root + "/Scenes/Day2Game.unity";

        [MenuItem("Runebound/Day 2/Create Game Scene")]
        public static void CreateGameScene()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
                throw new InvalidOperationException("Day2Game already exists; refusing to overwrite it.");
            for (var i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
                if (UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("Save the open scene before building Day2Game.");
            if (!AssetDatabase.CopyAsset(Day1SceneBuilder.ScenePath, ScenePath))
                throw new InvalidOperationException("Could not copy Day1Lab.");
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var labCanvas = GameObject.Find("Day1 Canvas");
            if (labCanvas != null) UnityEngine.Object.DestroyImmediate(labCanvas);
            var placement = UnityEngine.Object.FindAnyObjectByType<ArenaPlacementController>();
            if (placement == null) throw new InvalidOperationException("Day1Lab copy has no ArenaPlacementController.");
            var controls = placement.gameObject;
            controls.name = "Game Controls";
            foreach (var probe in controls.GetComponents<RuneModelProbe>()) UnityEngine.Object.DestroyImmediate(probe);
            foreach (var runner in controls.GetComponents<Day1LabRunner>()) UnityEngine.Object.DestroyImmediate(runner);
            placement.statusText = null;
            if (controls.GetComponent<Day1DeviceDiagnostics>() == null) controls.AddComponent<Day1DeviceDiagnostics>();

            // Closer 3D fallback view so monsters and drawn shots read clearly on phones.
            placement.fallbackCamera.transform.position = new Vector3(0, 0.78f, -0.78f);
            placement.fallbackCamera.transform.LookAt(new Vector3(0, 0, 0.04f));

            var classifier = controls.AddComponent<RuneClassifier>();
            classifier.modelAsset = AssetDatabase.LoadAssetAtPath<ModelAsset>(Root + "/Models/runes.onnx")
                ?? throw new InvalidOperationException("runes.onnx is missing.");
            var view = controls.AddComponent<ArenaView>();
            view.arena = placement.arena;
            view.baseMaterial = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Art/Arena.mat")
                ?? throw new InvalidOperationException("Arena.mat is missing.");
            var game = controls.AddComponent<MatchController>();
            game.placement = placement;
            game.classifier = classifier;
            game.view = view;

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save Day2Game.");
            var scenes = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            Debug.Log("[Runebound.Build] Day2Game created from Day1Lab and set as the first build scene.");
        }
    }
}
