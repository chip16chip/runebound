using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using UnityEngine.XR.Management;

namespace Runebound.Tests
{
    public class Day1DeviceFixTests
    {
        const string Scene = "Assets/_Runebound/Scenes/Day1Lab.unity";

        [Test]
        public void ArenaShadersHaveActiveUrpForEveryQuality()
        {
            Assert.That(GraphicsSettings.defaultRenderPipeline, Is.TypeOf<UniversalRenderPipelineAsset>());
            for (var i = 0; i < QualitySettings.names.Length; i++)
            {
                var pipeline = QualitySettings.GetRenderPipelineAssetAt(i) ?? GraphicsSettings.defaultRenderPipeline;
                Assert.That(pipeline, Is.TypeOf<UniversalRenderPipelineAsset>(), "Quality " + i);
            }
            foreach (var name in new[] { "Arena", "Gate", "DetectedPlane" })
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>($"Assets/_Runebound/Art/{name}.mat");
                Assert.That(material.shader.name, Is.EqualTo("Universal Render Pipeline/Unlit"));
                Assert.That(material.shader.isSupported, Is.True);
                Assert.That(material.FindPass("Unlit"), Is.GreaterThanOrEqualTo(0));
            }
        }

        [Test]
        public void AndroidHasOneArcoreLoaderAndManualLifecycle()
        {
            Assert.That(EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.settingsKey, out XRGeneralSettingsPerBuildTarget targets), Is.True);
            var settings = targets.SettingsForBuildTarget(BuildTargetGroup.Android);
            Assert.That(settings.InitManagerOnStart, Is.False);
            Assert.That(settings.Manager.activeLoaders.Count, Is.EqualTo(1));
            Assert.That(settings.Manager.activeLoaders[0].GetType().FullName, Is.EqualTo("UnityEngine.XR.ARCore.ARCoreLoader"));
            Assert.That(settings.Manager.automaticLoading, Is.False);
            Assert.That(settings.Manager.automaticRunning, Is.False);
        }

        [Test]
        public void MobileBuildUsesDynamicInputWithoutAppUiRuntime()
        {
            Assert.That(InputSystem.settings.updateMode, Is.EqualTo(InputSettings.UpdateMode.ProcessEventsInDynamicUpdate));
            Assert.That(AssetDatabase.GetAssetPath(InputSystem.settings), Is.EqualTo("Assets/Settings/Runebound_InputSettings.asset"));
            Assert.That(PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.Android).Split(';'), Does.Contain("APP_UI_EDITOR_ONLY"));
            var settings = AssetDatabase.LoadMainAssetAtPath("Assets/Settings/Runebound_AppUISettings.asset");
            Assert.That(new SerializedObject(settings).FindProperty("m_EditorOnly").boolValue, Is.True);
        }

        [Test]
        public void EnhancedTouchTracksHotplugAndSurvivesBalancedDisableEnable()
        {
            var touchscreen = InputSystem.AddDevice<Touchscreen>();
            try
            {
                for (var iteration = 0; iteration < 2; iteration++)
                {
                    EnhancedTouchSupport.Enable();
                    try
                    {
                        var id = iteration + 1;
                        InputSystem.QueueStateEvent(touchscreen, new TouchState { touchId = id, phase = UnityEngine.InputSystem.TouchPhase.Began, position = new Vector2(100, 200) });
                        InputSystem.Update();
                        Assert.That(UnityEngine.InputSystem.EnhancedTouch.Touch.activeTouches.Any(touch => touch.finger.screen == touchscreen && touch.touchId == id), Is.True);
                        InputSystem.QueueStateEvent(touchscreen, new TouchState { touchId = id, phase = UnityEngine.InputSystem.TouchPhase.Ended, position = new Vector2(100, 200) });
                        InputSystem.Update();
                    }
                    finally { EnhancedTouchSupport.Disable(); }
                }
            }
            finally { InputSystem.RemoveDevice(touchscreen); }
        }

        [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)] [TestCase(5)]
        public void OriginalOnnxSampleMatchesReferenceLogits(int index)
        {
            EditorSceneManager.OpenScene(Scene);
            var type = Type.GetType("Runebound.AI.RuneModelProbe, Assembly-CSharp", true);
            var source = UnityEngine.Object.FindAnyObjectByType(type);
            var temporary = new GameObject("ONNX regression probe");
            try
            {
                var probe = temporary.AddComponent(type);
                EditorJsonUtility.FromJsonOverwrite(EditorJsonUtility.ToJson(source), probe);
                // A test clone must not write results into the saved scene UI.
                type.GetField("statusText").SetValue(probe, null);
                type.GetField("inputPreview").SetValue(probe, null);
                Assert.That((bool)type.GetMethod("RunSample").Invoke(probe, new object[] { index }), Is.True);
            }
            finally { UnityEngine.Object.DestroyImmediate(temporary); }
        }

        [Test]
        public void SavedSceneKeepsAllFiveUiButtonActions()
        {
            EditorSceneManager.OpenScene(Scene);
            var buttons = UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None);
            Assert.That(buttons.Length, Is.EqualTo(5));
            foreach (var button in buttons)
            {
                Assert.That(button.onClick.GetPersistentEventCount(), Is.EqualTo(1), button.name);
                Assert.That(button.onClick.GetPersistentTarget(0), Is.Not.Null, button.name);
                Assert.That(button.onClick.GetPersistentMethodName(0), Is.Not.Empty, button.name);
            }
        }
    }
}
