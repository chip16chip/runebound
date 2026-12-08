using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using UnityEngine.XR.Management;
using Unity.XR.CoreUtils;
#if UNITY_ANDROID
using UnityEngine.Android;
#endif

namespace Runebound.AR
{
    public sealed class ArenaPlacementController : MonoBehaviour
    {
        public ARSession session;
        public ARInputManager inputManager;
        public XROrigin origin;
        public ARPlaneManager planes;
        public ARRaycastManager raycasts;
        public ARAnchorManager anchors;
        public ARCameraManager arCamera;
        public Camera fallbackCamera;
        public Transform arena;
        public Text statusText;
        public bool IsAR { get; private set; }
        public bool IsPlaced { get; private set; }

        readonly List<ARRaycastHit> hits = new List<ARRaycastHit>();
        readonly List<RaycastResult> uiHits = new List<RaycastResult>();
        ARAnchor currentAnchor;
        bool placing;
        int generation;
        float statusClock;
        bool starting;
        bool ownsLoader;

        void OnEnable() { ARSession.stateChanged += OnSessionStateChanged; }
        void OnDisable() { ARSession.stateChanged -= OnSessionStateChanged; }

        void OnSessionStateChanged(ARSessionStateChangedEventArgs args)
        {
            Debug.Log($"[Runebound.AR] state={args.state} reason={ARSession.notTrackingReason} starting={starting} permission={arCamera.permissionGranted}");
            if (IsAR && !starting && args.state == ARSessionState.Unsupported)
                Fallback("session_unsupported", "AR không còn khả dụng. Đã chuyển sang sân 3D.");
        }

        void Start()
        {
            if (Application.platform == RuntimePlatform.Android) UseAR();
            else UseFallback();
        }

        public void UseAR()
        {
            if (Application.platform != RuntimePlatform.Android)
            {
                UseFallback();
                SetStatus("AR cần Android thật. PC đang dùng sân 3D.");
                return;
            }
            if (starting) return;
            StopAllCoroutines();
            StartCoroutine(StartAR());
        }

        IEnumerator StartAR()
        {
            starting = true;
            generation++;
            placing = false;
            IsPlaced = false;
            IsAR = false;
            arena.gameObject.SetActive(false);
            // Manual XR loading must run after graphics and runtime registration,
            // before ARSession.CheckAvailability tries to find a session subsystem.
            yield return null;
            var manager = XRGeneralSettings.Instance != null ? XRGeneralSettings.Instance.Manager : null;
            var descriptors = new List<XRSessionSubsystemDescriptor>();
            SubsystemManager.GetSubsystemDescriptors(descriptors);
            Debug.Log($"[Runebound.AR] xr_before_init session_descriptors={string.Join(",", descriptors.ConvertAll(item => item.id))} configured_loaders={manager?.activeLoaders.Count ?? 0}");
            if (manager == null || descriptors.Count == 0)
            {
                Fallback("xr_registration_missing", "Thiếu đăng ký XR Session; xem log build. Đã chuyển sang sân 3D.");
                yield break;
            }
            if (manager.activeLoader == null)
            {
                yield return manager.InitializeLoader();
                ownsLoader = manager.activeLoader != null;
            }
            var loadedSession = manager.activeLoader?.GetLoadedSubsystem<XRSessionSubsystem>();
            Debug.Log($"[Runebound.AR] xr_initialized loader={manager.activeLoader?.name ?? "none"} session={loadedSession?.subsystemDescriptor.id ?? "none"}");
            if (loadedSession == null)
            {
                Fallback("xr_loader_failed", "Không khởi tạo được XR Session. Đã chuyển sang sân 3D.");
                yield break;
            }
            manager.StartSubsystems();
            SetStatus("Đang kiểm tra ARCore...");
            yield return ARSession.CheckAvailability();
            if (ARSession.state == ARSessionState.NeedsInstall)
            {
                SetStatus("Cần Google Play Services for AR; hãy hoàn tất trên điện thoại.");
                yield return ARSession.Install();
            }
            // Availability/install may take time or wait for user interaction.
            // None, CheckingAvailability and Installing are not proof of failure.
            while (ARSession.state == ARSessionState.None || ARSession.state == ARSessionState.CheckingAvailability || ARSession.state == ARSessionState.Installing)
            {
                SetStatus($"Đang chờ ARCore: {ARSession.state}. Có thể chọn Sân 3D.");
                yield return null;
            }
            if (ARSession.state != ARSessionState.Ready && ARSession.state != ARSessionState.SessionInitializing && ARSession.state != ARSessionState.SessionTracking)
            {
                Fallback("availability_" + ARSession.state, "ARCore chưa khả dụng. Đã chuyển sang sân 3D.");
                yield break;
            }
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!Permission.HasUserAuthorizedPermission(Permission.Camera))
            {
                bool answered = false;
                var callbacks = new PermissionCallbacks();
                callbacks.PermissionGranted += _ => answered = true;
                callbacks.PermissionDenied += _ => answered = true;
                SetStatus("Cho phép camera để dùng AR. Có thể chọn Sân 3D.");
                Debug.Log("[Runebound.AR] camera_permission_requested");
                Permission.RequestUserPermission(Permission.Camera, callbacks);
                while (!answered && !Permission.HasUserAuthorizedPermission(Permission.Camera)) yield return null;
                if (!Permission.HasUserAuthorizedPermission(Permission.Camera))
                {
                    Fallback("camera_permission_denied", "Quyền camera bị từ chối. Đã chuyển sang sân 3D.");
                    yield break;
                }
            }
#endif
            fallbackCamera.gameObject.SetActive(false);
            origin.gameObject.SetActive(true);
            inputManager.enabled = true;
            raycasts.enabled = anchors.enabled = planes.enabled = true;
            foreach (var plane in planes.trackables) plane.gameObject.SetActive(true);
            session.enabled = true;
            IsAR = true;
            starting = false;
            SetStatus("Đang khởi tạo AR; quét mặt phẳng ngang rồi chạm để đặt sân.");
            Debug.Log("[Runebound.AR] session_enabled state=" + ARSession.state);
        }

        void Fallback(string reason, string message)
        {
            Debug.LogWarning("[Runebound.AR] fallback_reason=" + reason);
            UseFallback();
            SetStatus(message);
        }

        public void UseFallback()
        {
            StopAllCoroutines();
            starting = false;
            generation++;
            IsAR = false;
            placing = false;
            arena.SetParent(null, true);
            RemoveAnchors(all: true);
            session.enabled = inputManager.enabled = false;
            planes.enabled = raycasts.enabled = anchors.enabled = false;
            origin.gameObject.SetActive(false);
            var manager = XRGeneralSettings.Instance != null ? XRGeneralSettings.Instance.Manager : null;
            if (manager != null && manager.activeLoader != null) manager.StopSubsystems();
            fallbackCamera.gameObject.SetActive(true);
            arena.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            arena.gameObject.SetActive(true);
            IsPlaced = true;
            SetStatus("Sân 3D sẵn sàng. Nút AR dùng trên điện thoại hỗ trợ.");
            Debug.Log("[Runebound.AR] fallback_3d_ready");
        }

        /// <summary>
        /// ARAnchor.OnDisable calls ARAnchorManager.TryRemoveAnchor, which throws once the manager is disabled. UseFallback
        /// used to disable the manager and then the XR origin, so the anchor under it threw "Cannot remove an anchor from
        /// a disabled anchor manager" on the POCO X4 GT (08/12/2026). Destroy anchors now, while the manager is enabled.
        /// </summary>
        void RemoveAnchors(bool all)
        {
            var doomed = new List<ARAnchor>();
            if (currentAnchor) doomed.Add(currentAnchor);
            currentAnchor = null;
            if (all && anchors != null)
                foreach (var anchor in anchors.trackables)
                    if (anchor && !doomed.Contains(anchor)) doomed.Add(anchor);
            foreach (var anchor in doomed)
            {
                if (anchors != null && anchors.enabled) DestroyImmediate(anchor.gameObject);
                else Destroy(anchor.gameObject); // manager already off: the origin, and so the anchor, is already inactive
            }
        }

        public void ResetPlacement()
        {
            if (!IsAR) { UseFallback(); return; }
            arena.SetParent(null, true);
            RemoveAnchors(all: false);
            generation++;
            placing = false;
            IsPlaced = false;
            arena.gameObject.SetActive(false);
            planes.enabled = true;
            foreach (var plane in planes.trackables) plane.gameObject.SetActive(true);
            SetStatus("Quét mặt phẳng và chạm để đặt lại sân.");
            Debug.Log("[Runebound.AR] placement_reset");
        }

        void Update()
        {
            if (!IsAR || IsPlaced || placing) return;
            statusClock -= Time.unscaledDeltaTime;
            if (statusClock <= 0)
            {
                statusClock = 0.5f;
                SetStatus($"AR: {ARSession.state}; mặt phẳng: {planes.trackables.count}. Chạm ngoài UI để đặt sân.");
            }
            if (ARSession.state != ARSessionState.SessionTracking) return;
            Vector2 point;
            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
                point = Touchscreen.current.primaryTouch.position.ReadValue();
            else if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                point = Mouse.current.position.ReadValue();
            else return;
            if (EventSystem.current != null)
            {
                uiHits.Clear();
                EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = point }, uiHits);
                if (uiHits.Count > 0) return;
            }
            if (raycasts.Raycast(point, hits, TrackableType.PlaneWithinPolygon)) Place(hits[0].pose);
        }

        async void Place(Pose pose)
        {
            placing = true;
            var attempt = generation;
            try
            {
                var result = await anchors.TryAddAnchorAsync(pose);
                if (attempt != generation || !IsAR)
                {
                    if (result.status.IsSuccess() && result.value) Destroy(result.value.gameObject);
                    return;
                }
                if (!result.status.IsSuccess())
                {
                    SetStatus("Chưa tạo được anchor; hãy quét và thử lại.");
                    Debug.LogWarning("[Runebound.AR] anchor_failed: " + result.status);
                    return;
                }
                currentAnchor = result.value;
                arena.SetParent(currentAnchor.transform, false);
                arena.localPosition = Vector3.zero;
                arena.localRotation = Quaternion.identity;
                arena.gameObject.SetActive(true);
                IsPlaced = true;
                foreach (var plane in planes.trackables) plane.gameObject.SetActive(false);
                planes.enabled = false;
                SetStatus("Đã neo sân. Di chuyển camera để kiểm tra; dùng Đặt lại nếu cần.");
                Debug.Log("[Runebound.AR] anchor_placed tracking=" + currentAnchor.trackingState);
            }
            catch (System.Exception error)
            {
                SetStatus("Không đặt được sân: " + error.Message);
                Debug.LogWarning("[Runebound.AR] placement_error: " + error.Message);
            }
            finally { placing = false; }
        }

        void SetStatus(string message)
        {
            if (statusText != null) statusText.text = message;
        }

        void OnDestroy()
        {
            if (!ownsLoader) return;
            var manager = XRGeneralSettings.Instance != null ? XRGeneralSettings.Instance.Manager : null;
            if (manager == null || manager.activeLoader == null) return;
            manager.StopSubsystems();
            manager.DeinitializeLoader();
        }
    }
}
