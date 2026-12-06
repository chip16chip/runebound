using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using Unity.XR.CoreUtils;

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
            StopAllCoroutines();
            StartCoroutine(StartAR());
        }

        IEnumerator StartAR()
        {
            generation++;
            placing = false;
            IsPlaced = false;
            IsAR = false;
            arena.gameObject.SetActive(false);
            SetStatus("Đang kiểm tra ARCore...");
            yield return ARSession.CheckAvailability();
            if (ARSession.state == ARSessionState.NeedsInstall)
            {
                SetStatus("Cần Google Play Services for AR; hãy hoàn tất trên điện thoại.");
                yield return ARSession.Install();
            }
            if (ARSession.state == ARSessionState.Unsupported || ARSession.state == ARSessionState.None)
            {
                UseFallback();
                SetStatus("AR không khả dụng. Đã chuyển sang sân 3D.");
                yield break;
            }
            fallbackCamera.gameObject.SetActive(false);
            origin.gameObject.SetActive(true);
            inputManager.enabled = true;
            raycasts.enabled = anchors.enabled = planes.enabled = true;
            foreach (var plane in planes.trackables) plane.gameObject.SetActive(true);
            session.enabled = true;
            IsAR = true;
            SetStatus("Quét mặt phẳng ngang, rồi chạm ngoài UI để đặt sân.");
            yield return new WaitForSecondsRealtime(12);
            if (IsAR && !arCamera.permissionGranted)
            {
                UseFallback();
                SetStatus("Chưa có quyền camera. Đã chuyển sang sân 3D.");
            }
        }

        public void UseFallback()
        {
            StopAllCoroutines();
            generation++;
            IsAR = false;
            placing = false;
            arena.SetParent(null, true);
            if (currentAnchor) Destroy(currentAnchor.gameObject);
            currentAnchor = null;
            session.enabled = inputManager.enabled = false;
            planes.enabled = raycasts.enabled = anchors.enabled = false;
            origin.gameObject.SetActive(false);
            fallbackCamera.gameObject.SetActive(true);
            arena.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            arena.gameObject.SetActive(true);
            IsPlaced = true;
            SetStatus("Sân 3D sẵn sàng. Nút AR dùng trên điện thoại hỗ trợ.");
            Debug.Log("[Runebound.AR] fallback_3d_ready");
        }

        public void ResetPlacement()
        {
            if (!IsAR) { UseFallback(); return; }
            arena.SetParent(null, true);
            if (currentAnchor) Destroy(currentAnchor.gameObject);
            currentAnchor = null;
            generation++;
            placing = false;
            IsPlaced = false;
            arena.gameObject.SetActive(false);
            planes.enabled = true;
            foreach (var plane in planes.trackables) plane.gameObject.SetActive(true);
            SetStatus("Quét mặt phẳng và chạm để đặt lại sân.");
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
    }
}
