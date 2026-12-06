using System;
using Runebound.Net;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Runebound.Editor
{
    public static class Day1NetworkSceneBuilder
    {
        public const string ScenePath = "Assets/_Runebound/Scenes/Day1NetworkLab.unity";

        [MenuItem("Runebound/Day 1/Create Network Lab")]
        public static void Create()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath)) throw new InvalidOperationException("Network scene exists; refusing overwrite.");
            for (var i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
                if (UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("Save the edited scene before creating the network lab.");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var arena = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Runebound/Prefabs/ArenaMinimal.prefab"));
            arena.name = "NetworkArena";
            var camera = new GameObject("Network Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
            camera.tag = "MainCamera"; camera.transform.position = new Vector3(0, 1.25f, -.95f); camera.transform.LookAt(Vector3.zero);
            camera.backgroundColor = new Color(.025f, .05f, .1f); camera.clearFlags = CameraClearFlags.SolidColor; camera.fieldOfView = 45;
            var lab = new GameObject("Network Lab", typeof(Day1NetworkLab), typeof(Day1NetworkProbe)).GetComponent<Day1NetworkLab>();
            lab.arenaRoot = arena.transform; lab.GetComponent<Day1NetworkProbe>().lab = lab;
            const string materialPath = "Assets/_Runebound/Art/NetworkMarker.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                material.SetColor("_BaseColor", new Color(.91f, .65f, .85f)); AssetDatabase.CreateAsset(material, materialPath);
            }
            lab.markerMaterial = material;
            var canvas = new GameObject("Network Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720); scaler.matchWidthOrHeight = .5f;
            Label(canvas.transform, "Title", "RUNEBOUND • Day 1 Network Lab", 16, -12, 1248, 36, 26);
            Label(canvas.transform, "Description", "Kiểm chứng phòng và đồng bộ dữ liệu; chưa phải bản gameplay hoàn chỉnh.", 16, -48, 1248, 26, 18);
            lab.serverInput = Input(canvas.transform, "Server", "ws://127.0.0.1:8000", 16, -84, 450);
            lab.roomInput = Input(canvas.transform, "Room", "IUH01", 480, -84, 180); lab.roomInput.characterLimit = 12;
            lab.roleInput = Select(canvas.transform, "Role", new[] { "Người chống quái (def)", "Người thả quái (att)" }, 676, -84, 300);
            Button(canvas.transform, "Kết nối", 16, -140, 165, lab.ConnectRoom);
            Button(canvas.transform, "Rời phòng", 196, -140, 145, lab.LeaveButton);
            Button(canvas.transform, "Thả mẫu", 356, -140, 150, lab.SpawnButton);
            lab.tierInput = Select(canvas.transform, "Tier", new[] { "Bé Bông (0)", "Bí Ngô (2)", "Mèo Bóng (3)", "Tinh Linh (6)", "Vua Kẹo (9)" }, 520, -140, 180);
            Button(canvas.transform, "Đổi snapshot", 712, -140, 165, lab.SnapshotButton);
            Button(canvas.transform, "Bắn mẫu", 888, -140, 145, lab.ShotButton);
            Button(canvas.transform, "Kết thúc (def)", 1048, -140, 200, lab.EndButton);
            lab.connectionText = Label(canvas.transform, "Connection", "Chưa kết nối.", 16, -198, 1248, 48, 20);
            lab.snapshotText = Label(canvas.transform, "Snapshot", "Chờ snapshot.", 16, -606, 1248, 60, 20);
            lab.traceText = Label(canvas.transform, "Trace", "", 16, -676, 1248, 28, 16);
            var system = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            system.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new InvalidOperationException("Could not save network lab scene.");
            AssetDatabase.SaveAssets();
            Debug.Log("[Runebound.NetBuild] network_lab_created");
        }

        static RectTransform Rect(GameObject go, Transform parent, float x, float y, float w, float h)
        {
            go.transform.SetParent(parent, false); var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1); rect.anchoredPosition = new Vector2(x, y); rect.sizeDelta = new Vector2(w, h); return rect;
        }
        static Text Label(Transform parent, string name, string text, float x, float y, float w, float h, int size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text)); Rect(go, parent, x, y, w, h);
            var label = go.GetComponent<Text>(); label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); label.fontSize = size; label.text = text;
            label.color = Color.white; label.raycastTarget = false; return label;
        }
        static InputField Input(Transform parent, string name, string initial, float x, float y, float w)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(InputField)); Rect(go, parent, x, y, w, 42);
            go.GetComponent<Image>().color = new Color(.08f, .17f, .23f);
            var label = Label(go.transform, "Value", initial, 8, -4, w - 16, 34, 20);
            var field = go.GetComponent<InputField>(); field.textComponent = label; field.text = initial; return field;
        }
        static Dropdown Select(Transform parent, string name, string[] options, float x, float y, float w)
        {
            // Use the standard uGUI default dropdown so template, scroll and touch behaviour stay intact.
            var resources = new DefaultControls.Resources();
            var go = DefaultControls.CreateDropdown(resources); go.name = name; Rect(go, parent, x, y, w, 42);
            var dropdown = go.GetComponent<Dropdown>(); dropdown.ClearOptions(); dropdown.AddOptions(new System.Collections.Generic.List<string>(options));
            foreach (var text in go.GetComponentsInChildren<Text>(true)) { text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); text.fontSize = 18; }
            return dropdown;
        }
        static void Button(Transform parent, string label, float x, float y, float w, UnityEngine.Events.UnityAction action)
        {
            var go = new GameObject(label, typeof(RectTransform), typeof(Image), typeof(UnityEngine.UI.Button)); Rect(go, parent, x, y, w, 42);
            go.GetComponent<Image>().color = new Color(.12f, .38f, .45f);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(go.GetComponent<UnityEngine.UI.Button>().onClick, action);
            var text = Label(go.transform, "Label", label, 0, 0, w, 42, 18); text.alignment = TextAnchor.MiddleCenter;
        }
    }
}
