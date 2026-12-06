using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.Profiling;
using UnityEngine.Rendering;

namespace Runebound.Core
{
    public sealed class Day1DeviceDiagnostics : MonoBehaviour
    {
        void OnEnable() { Application.lowMemory += OnLowMemory; }
        void OnDisable() { Application.lowMemory -= OnLowMemory; }
        void Start()
        {
            Debug.Log($"[Runebound.Device] unity={Application.unityVersion} graphics={SystemInfo.graphicsDeviceType} pipeline={GraphicsSettings.currentRenderPipeline?.name ?? "BuiltIn"} input={InputSystem.settings.updateMode} enhanced_touch={EnhancedTouchSupport.enabled}");
            foreach (var renderer in placementRenderers())
                foreach (var material in renderer.sharedMaterials)
                    Debug.Log($"[Runebound.Rendering] renderer={renderer.name} shader={material?.shader?.name ?? "missing"} supported={material != null && material.shader != null && material.shader.isSupported}");
        }

        static Renderer[] placementRenderers()
        {
            var placement = FindAnyObjectByType<Runebound.AR.ArenaPlacementController>();
            return placement == null ? new Renderer[0] : placement.arena.GetComponentsInChildren<Renderer>(true);
        }

        void OnLowMemory()
        {
            Debug.LogWarning($"[Runebound.Device] low_memory allocated_bytes={Profiler.GetTotalAllocatedMemoryLong()} reserved_bytes={Profiler.GetTotalReservedMemoryLong()} mono_bytes={Profiler.GetMonoUsedSizeLong()}");
        }
    }
}
