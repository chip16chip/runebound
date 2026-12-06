using System;
using System.IO;
using System.Linq;
using Runebound.AI;
using Runebound.AR;
using Runebound.Core;
using Unity.InferenceEngine;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEditor.XR.ARCore;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.InputSystem.XR;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using UnityEngine.XR.Management;

namespace Runebound.Editor
{
    public static class Day1SceneBuilder
    {
        public const string Root = "Assets/_Runebound";
        public const string ScenePath = Root + "/Scenes/Day1Lab.unity";

        [MenuItem("Runebound/Day 1/Create AR Lab Scene")]
        public static void CreateLabScene()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
                throw new InvalidOperationException("Day1Lab already exists; refusing to overwrite the scene.");
            for (var index = 0; index < UnityEngine.SceneManagement.SceneManager.sceneCount; index++)
                if (UnityEngine.SceneManagement.SceneManager.GetSceneAt(index).isDirty)
                    throw new InvalidOperationException("Save the currently edited scene before creating the AR lab.");
            EnsureFolders();
            ConfigureProject();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var boardMaterial = MaterialAsset("Arena", new Color(0.04f,0.2f,0.26f));
            var gateMaterial = MaterialAsset("Gate", new Color(0.95f,0.72f,0.3f));
            var planeMaterial = MaterialAsset("DetectedPlane", new Color(0.15f,0.55f,0.4f));
            var arena = new GameObject("ArenaRoot").transform;
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "ArenaBoard";
            floor.transform.SetParent(arena, false);
            floor.transform.localScale = new Vector3(0.6f,0.015f,0.9f);
            floor.GetComponent<Renderer>().sharedMaterial = boardMaterial;
            var gate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            gate.name = "Gate";
            gate.transform.SetParent(arena, false);
            gate.transform.localPosition = new Vector3(0,0.055f,-0.216f);
            gate.transform.localScale = new Vector3(0.16f,0.1f,0.025f);
            gate.GetComponent<Renderer>().sharedMaterial = gateMaterial;
            PrefabUtility.SaveAsPrefabAsset(arena.gameObject,Root+"/Prefabs/ArenaMinimal.prefab");

            var originGo = new GameObject("XR Origin", typeof(XROrigin));
            var origin = originGo.GetComponent<XROrigin>();
            var offset = new GameObject("Camera Offset");
            offset.transform.SetParent(originGo.transform,false);
            var cameraGo = new GameObject("AR Camera", typeof(Camera),typeof(AudioListener),typeof(ARCameraManager),typeof(ARCameraBackground),typeof(TrackedPoseDriver));
            cameraGo.transform.SetParent(offset.transform,false);
            cameraGo.tag="MainCamera";
            var camera = cameraGo.GetComponent<Camera>();
            camera.clearFlags=CameraClearFlags.SolidColor;
            camera.backgroundColor=Color.black;
            camera.nearClipPlane=0.05f;
            camera.farClipPlane=30;
            origin.CameraFloorOffsetObject=offset;
            origin.Camera=camera;
            var driver=cameraGo.GetComponent<TrackedPoseDriver>();
            var position=new InputAction("Position",binding:"<XRHMD>/centerEyePosition",expectedControlType:"Vector3");
            position.AddBinding("<HandheldARInputDevice>/devicePosition");
            var rotation=new InputAction("Rotation",binding:"<XRHMD>/centerEyeRotation",expectedControlType:"Quaternion");
            rotation.AddBinding("<HandheldARInputDevice>/deviceRotation");
            driver.positionInput=new InputActionProperty(position);
            driver.rotationInput=new InputActionProperty(rotation);
            var planeManager=originGo.AddComponent<ARPlaneManager>();
            planeManager.requestedDetectionMode=PlaneDetectionMode.Horizontal;
            var planeGo=new GameObject("DetectedPlane",typeof(ARPlane),typeof(MeshFilter),typeof(MeshRenderer),typeof(ARPlaneMeshVisualizer));
            planeGo.GetComponent<MeshRenderer>().sharedMaterial=planeMaterial;
            var planePrefab=PrefabUtility.SaveAsPrefabAsset(planeGo,Root+"/Prefabs/DetectedPlane.prefab");
            UnityEngine.Object.DestroyImmediate(planeGo);
            planeManager.planePrefab=planePrefab;
            var raycasts=originGo.AddComponent<ARRaycastManager>();
            var anchors=originGo.AddComponent<ARAnchorManager>();
            var sessionGo=new GameObject("AR Session",typeof(ARSession),typeof(ARInputManager));
            sessionGo.GetComponent<ARSession>().enabled=false;
            sessionGo.GetComponent<ARInputManager>().enabled=false;
            originGo.SetActive(false);
            var fallbackGo=new GameObject("Fallback Camera",typeof(Camera),typeof(AudioListener));
            fallbackGo.transform.position=new Vector3(0,1.15f,-0.95f);
            fallbackGo.transform.LookAt(Vector3.zero);
            fallbackGo.GetComponent<Camera>().backgroundColor=new Color(0.025f,0.05f,0.1f);
            fallbackGo.GetComponent<Camera>().clearFlags=CameraClearFlags.SolidColor;
            var light=new GameObject("Main Light",typeof(Light)).GetComponent<Light>();
            light.type=LightType.Directional;
            light.intensity=1.1f;
            light.transform.rotation=Quaternion.Euler(45,-25,0);
            var controls=new GameObject("Day1 Controls");
            var placement=controls.AddComponent<ArenaPlacementController>();
            placement.session=sessionGo.GetComponent<ARSession>();
            placement.inputManager=sessionGo.GetComponent<ARInputManager>();
            placement.origin=origin;
            placement.planes=planeManager;
            placement.raycasts=raycasts;
            placement.anchors=anchors;
            placement.arCamera=cameraGo.GetComponent<ARCameraManager>();
            placement.fallbackCamera=fallbackGo.GetComponent<Camera>();
            placement.arena=arena;
            var probe=controls.AddComponent<RuneModelProbe>();
            probe.modelAsset=AssetDatabase.LoadAssetAtPath<ModelAsset>(Root+"/Models/runes.onnx");
            var classes=new[]{"circle","lightning","star","sword","crown","dragon"};
            probe.bitmapSamples=classes.Select(name=>AssetDatabase.LoadAssetAtPath<TextAsset>(Root+"/Models/probe_"+name+".bytes")).ToArray();
            probe.probeManifest=AssetDatabase.LoadAssetAtPath<TextAsset>(Root+"/Models/probe_manifest.json");
            controls.AddComponent<Day1LabRunner>().modelProbe=probe;
            var canvasGo=new GameObject("Day1 Canvas",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            canvasGo.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
            var scaler=canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(720,1280);
            scaler.matchWidthOrHeight=0.5f;
            var panel=Panel(canvasGo.transform,"AR Toolbar",new Vector2(0,1),new Vector2(1,1),new Vector2(12,-190),new Vector2(-12,-12));
            TextLabel(panel,"Title","RUNEBOUND • Day 1 AR / ONNX",new Vector2(10,-12),new Vector2(680,32),24);
            placement.statusText=TextLabel(panel,"AR Status","Đang khởi tạo...",new Vector2(10,-48),new Vector2(680,58),20);
            ButtonControl(panel,"AR",new Vector2(10,-122),new Vector2(150,48),placement.UseAR);
            ButtonControl(panel,"Đặt lại",new Vector2(174,-122),new Vector2(150,48),placement.ResetPlacement);
            ButtonControl(panel,"Sân 3D",new Vector2(338,-122),new Vector2(150,48),placement.UseFallback);
            var aiPanel=Panel(canvasGo.transform,"AI Toolbar",Vector2.zero,new Vector2(1,0),new Vector2(12,12),new Vector2(-12,220));
            probe.statusText=TextLabel(aiPanel,"AI Status","Model thật: chọn Thử ONNX để chạy một ảnh test 28×28.",new Vector2(10,-12),new Vector2(545,76),20);
            ButtonControl(aiPanel,"Thử ONNX",new Vector2(10,-120),new Vector2(220,52),probe.RunNextSample);
            ButtonControl(aiPanel,"Lưu ảnh 28×28",new Vector2(245,-120),new Vector2(230,52),probe.SaveInputPreview);
            var previewGo=new GameObject("Input 28x28",typeof(RectTransform),typeof(RawImage));
            previewGo.transform.SetParent(aiPanel,false);
            SetRect(previewGo.GetComponent<RectTransform>(),new Vector2(560,-15),new Vector2(112,112));
            probe.inputPreview=previewGo.GetComponent<RawImage>();
            probe.inputPreview.color=Color.white;
            probe.inputPreview.raycastTarget=false;
            var eventSystem=new GameObject("EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));
            eventSystem.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            if(!EditorSceneManager.SaveScene(scene,ScenePath)) throw new InvalidOperationException("Could not save Day1Lab scene.");
            var buildScenes=EditorBuildSettings.scenes.ToList();
            if(!buildScenes.Any(item=>item.path==ScenePath)) buildScenes.Add(new EditorBuildSettingsScene(ScenePath,true));
            EditorBuildSettings.scenes=buildScenes.ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("[Runebound.Build] AR lab scene created; Android ARCore Optional; HTTP development only.");
        }

        [MenuItem("Runebound/Day 1/Configure Android XR")]
        public static void ConfigureProject()
        {
            EnsureFolders();
            EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.settingsKey,out XRGeneralSettingsPerBuildTarget perTarget);
            if(perTarget==null)
            {
                var existing=AssetDatabase.FindAssets("t:XRGeneralSettingsPerBuildTarget");
                if(existing.Length>0) perTarget=AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>(AssetDatabase.GUIDToAssetPath(existing[0]));
                else
                {
                    perTarget=ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                    AssetDatabase.CreateAsset(perTarget,"Assets/Settings/Runebound_XRSettings.asset");
                }
                EditorBuildSettings.AddConfigObject(XRGeneralSettings.settingsKey,perTarget,true);
            }
            if(!perTarget.HasSettingsForBuildTarget(BuildTargetGroup.Android)) perTarget.CreateDefaultSettingsForBuildTarget(BuildTargetGroup.Android);
            if(!perTarget.HasManagerSettingsForBuildTarget(BuildTargetGroup.Android)) perTarget.CreateDefaultManagerSettingsForBuildTarget(BuildTargetGroup.Android);
            var settings=perTarget.SettingsForBuildTarget(BuildTargetGroup.Android);
            // ArenaPlacementController owns XR initialization, after registration
            // and graphics are ready, and before the availability check.
            settings.InitManagerOnStart=false;
            var manager=perTarget.ManagerSettingsForBuildTarget(BuildTargetGroup.Android);
            manager.automaticLoading=false;
            manager.automaticRunning=false;
            if(!XRPackageMetadataStore.AssignLoader(manager,"UnityEngine.XR.ARCore.ARCoreLoader",BuildTargetGroup.Android))
                throw new InvalidOperationException("ARCore loader could not be assigned.");
            var arcore=ARCoreSettings.GetOrCreateSettings();
            arcore.requirement=ARCoreSettings.Requirement.Optional;
            arcore.depth=ARCoreSettings.Requirement.Optional;
            if(!AssetDatabase.Contains(arcore)) AssetDatabase.CreateAsset(arcore,"Assets/Settings/Runebound_ARCore.asset");
            ARCoreSettings.currentSettings=arcore;
            EditorUtility.SetDirty(perTarget);
            EditorUtility.SetDirty(settings);
            EditorUtility.SetDirty(manager);
            EditorUtility.SetDirty(arcore);
            foreach(var path in new[]{"Assets/Settings/PC_Renderer.asset","Assets/Settings/Mobile_Renderer.asset"})
            {
                var renderer=AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(path);
                if(renderer==null) throw new InvalidOperationException("Missing URP renderer: "+path);
                if(renderer.rendererFeatures.Any(feature=>feature is ARBackgroundRendererFeature)) continue;
                var feature=ScriptableObject.CreateInstance<ARBackgroundRendererFeature>();
                feature.name="Runebound AR Background";
                AssetDatabase.AddObjectToAsset(feature,renderer);
                renderer.rendererFeatures.Add(feature);
                EditorUtility.SetDirty(renderer);
            }
            PlayerSettings.productName="Runebound Sketch Defense";
            PlayerSettings.companyName="Runebound";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android,"com.runebound.sketchdefense");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android,ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion=AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion=AndroidSdkVersions.AndroidApiLevel36;
            PlayerSettings.Android.forceInternetPermission=true;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android,false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android,new[]{GraphicsDeviceType.OpenGLES3});
            PlayerSettings.insecureHttpOption=InsecureHttpOption.DevelopmentOnly;
            var mobilePipeline=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/Mobile_RPAsset.asset");
            if(mobilePipeline==null) throw new InvalidOperationException("Missing Mobile URP asset.");
            GraphicsSettings.defaultRenderPipeline=mobilePipeline;
            foreach(var name in new[]{"Arena","Gate","DetectedPlane"})
            {
                var material=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Art/"+name+".mat");
                if(material==null) continue;
                var color=material.GetColor("_BaseColor");
                material.shader=Shader.Find("Universal Render Pipeline/Unlit");
                material.SetColor("_BaseColor",color);
                EditorUtility.SetDirty(material);
            }
            // Existing null quality overrides inherit this pipeline on Android/PC.
            var inputSettings=AssetDatabase.LoadAssetAtPath<InputSettings>("Assets/Settings/Runebound_InputSettings.asset");
            if(inputSettings==null)
            {
                inputSettings=ScriptableObject.CreateInstance<InputSettings>();
                AssetDatabase.CreateAsset(inputSettings,"Assets/Settings/Runebound_InputSettings.asset");
            }
            inputSettings.updateMode=InputSettings.UpdateMode.ProcessEventsInDynamicUpdate;
            InputSystem.settings=inputSettings;
            EditorBuildSettings.AddConfigObject("com.unity.input.settings",inputSettings,true);
            EditorUtility.SetDirty(inputSettings);
            // App UI is an Inference *Editor* dependency. The lab uses uGUI, not
            // App UI gestures. Its supported editorOnly option avoids its early
            // EnhancedTouch.Enable racing InputSystem's global touch reset.
            var appSettings=AssetDatabase.LoadAssetAtPath<Unity.AppUI.Core.AppUISettings>("Assets/Settings/Runebound_AppUISettings.asset");
            if(appSettings==null)
            {
                appSettings=ScriptableObject.CreateInstance<Unity.AppUI.Core.AppUISettings>();
                AssetDatabase.CreateAsset(appSettings,"Assets/Settings/Runebound_AppUISettings.asset");
            }
            appSettings.editorOnly=true;
            appSettings.autoOverrideAndroidManifest=false;
            appSettings.includeShadersInPlayerBuild=false;
            EditorUtility.SetDirty(appSettings);
            EditorBuildSettings.AddConfigObject("com.unity.dt.app-ui",appSettings,true);
            var symbols=PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.Android).Split(';').Where(value=>!string.IsNullOrEmpty(value)).ToList();
            if(!symbols.Contains("APP_UI_EDITOR_ONLY")) symbols.Add("APP_UI_EDITOR_ONLY");
            PlayerSettings.SetScriptingDefineSymbols(NamedBuildTarget.Android,string.Join(";",symbols));
            EditorUserBuildSettings.buildAppBundle=false;
            var playerSettings=new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            var handler=playerSettings.FindProperty("activeInputHandler");
            if(handler!=null) { handler.intValue=1; playerSettings.ApplyModifiedPropertiesWithoutUndo(); }
            var repo=Path.GetFullPath(Path.Combine(Application.dataPath,"../.."));
            Environment.SetEnvironmentVariable("GRADLE_USER_HOME",Path.Combine(repo,".cache/gradle"));
            Environment.SetEnvironmentVariable("ANDROID_USER_HOME",Path.Combine(repo,".cache/android"));
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Runebound/Day 1/Apply Device Fixes")]
        public static void ApplyDeviceFixes()
        {
            if(EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode before applying saved fixes.");
            var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if(scene.path!=ScenePath || scene.isDirty) throw new InvalidOperationException("Open the saved Day1Lab scene before applying fixes.");
            ConfigureProject();
            var canvas=UnityEngine.Object.FindAnyObjectByType<Canvas>();
            if(canvas==null) throw new InvalidOperationException("Day1 canvas missing.");
            var layout=canvas.GetComponent<Runebound.UI.Day1ResponsiveUI>();
            if(layout==null) layout=canvas.gameObject.AddComponent<Runebound.UI.Day1ResponsiveUI>();
            layout.ApplyLayout();
            var controls=UnityEngine.Object.FindAnyObjectByType<Day1LabRunner>();
            if(controls.GetComponent<Day1DeviceDiagnostics>()==null) controls.gameObject.AddComponent<Day1DeviceDiagnostics>();
            controls.modelProbe.statusText.text="Model thật: chọn Thử ONNX để chạy một ảnh test 28×28.";
            controls.modelProbe.inputPreview.texture=null;
            controls.GetComponent<ArenaPlacementController>().statusText.text="Đang khởi tạo...";
            EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save device fixes.");
            AssetDatabase.SaveAssets();
            Debug.Log("[Runebound.Build] device_fixes_configured URP=Mobile input=Dynamic AppUI=EditorOnly XR=Manual");
        }

        static void EnsureFolders()
        {
            foreach(var path in new[]{Root,Root+"/Scenes",Root+"/Prefabs",Root+"/Models",Root+"/Art",Root+"/Audio",Root+"/Scripts/Core",Root+"/Scripts/Gameplay",Root+"/Scripts/Drawing",Root+"/Scripts/AI",Root+"/Scripts/Net",Root+"/Scripts/AR",Root+"/Scripts/UI","Assets/Settings"})
            {
                var pieces=path.Split('/'); var current=pieces[0];
                foreach(var piece in pieces.Skip(1)) { var next=current+"/"+piece; if(!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current,piece); current=next; }
            }
        }

        static Material MaterialAsset(string name,Color color)
        {
            var path=Root+"/Art/"+name+".mat";
            var existing=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(existing!=null) return existing;
            var shader=Shader.Find("Universal Render Pipeline/Unlit");
            if(shader==null) throw new InvalidOperationException("URP Unlit shader not available.");
            var material=new Material(shader){name=name,color=color};
            AssetDatabase.CreateAsset(material,path);
            return material;
        }

        static RectTransform Panel(Transform parent,string name,Vector2 min,Vector2 max,Vector2 offsetMin,Vector2 offsetMax)
        {
            var item=new GameObject(name,typeof(RectTransform),typeof(Image));
            item.transform.SetParent(parent,false);
            var rect=item.GetComponent<RectTransform>();
            rect.anchorMin=min; rect.anchorMax=max; rect.offsetMin=offsetMin; rect.offsetMax=offsetMax;
            item.GetComponent<Image>().color=new Color(0.025f,0.05f,0.1f,0.94f);
            return rect;
        }

        static Text TextLabel(Transform parent,string name,string value,Vector2 position,Vector2 size,int fontSize)
        {
            var item=new GameObject(name,typeof(RectTransform),typeof(Text));
            item.transform.SetParent(parent,false);
            SetRect(item.GetComponent<RectTransform>(),position,size);
            var text=item.GetComponent<Text>();
            text.text=value; text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); text.fontSize=fontSize;
            text.color=Color.white; text.raycastTarget=false; text.horizontalOverflow=HorizontalWrapMode.Wrap; text.verticalOverflow=VerticalWrapMode.Truncate;
            return text;
        }

        static void ButtonControl(Transform parent,string label,Vector2 position,Vector2 size,UnityEngine.Events.UnityAction action)
        {
            var item=new GameObject(label,typeof(RectTransform),typeof(Image),typeof(Button));
            item.transform.SetParent(parent,false);
            SetRect(item.GetComponent<RectTransform>(),position,size);
            item.GetComponent<Image>().color=new Color(0.12f,0.38f,0.45f);
            var button=item.GetComponent<Button>();
            UnityEditor.Events.UnityEventTools.AddPersistentListener(button.onClick,action);
            var text=TextLabel(item.transform,"Label",label,Vector2.zero,size,20);
            text.alignment=TextAnchor.MiddleCenter;
        }

        static void SetRect(RectTransform rect,Vector2 position,Vector2 size)
        {
            rect.anchorMin=rect.anchorMax=new Vector2(0,1); rect.pivot=new Vector2(0,1);
            rect.anchoredPosition=position; rect.sizeDelta=size;
        }
    }
}
