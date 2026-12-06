using UnityEngine;
using UnityEngine.UI;

namespace Runebound.UI
{
    /// <summary>Keep the existing lab controls inside the safe area in both orientations.</summary>
    [RequireComponent(typeof(CanvasScaler))]
    public sealed class Day1ResponsiveUI : MonoBehaviour
    {
        int width, height;
        Rect safe;

        void Start() { ApplyLayout(); }
        void Update()
        {
            if (width != Screen.width || height != Screen.height || safe != Screen.safeArea) ApplyLayout();
        }

        public void ApplyLayout()
        {
            width = Screen.width; height = Screen.height; safe = Screen.safeArea;
            if (width <= 0 || height <= 0) return;
            var scaler = GetComponent<CanvasScaler>();
            var landscape = width > height;
            scaler.referenceResolution = landscape ? new Vector2(1280, 720) : new Vector2(720, 1280);
            scaler.matchWidthOrHeight = landscape ? 1 : 0;
            Canvas.ForceUpdateCanvases();
            var canvasRect = ((RectTransform)transform).rect;
            var left = safe.xMin / width * canvasRect.width + 12;
            var right = (width - safe.xMax) / width * canvasRect.width + 12;
            var top = (height - safe.yMax) / height * canvasRect.height + 12;
            var bottom = safe.yMin / height * canvasRect.height + 12;
            var ar = transform.Find("AR Toolbar") as RectTransform;
            var ai = transform.Find("AI Toolbar") as RectTransform;
            ar.offsetMin = new Vector2(left, -top - 178);
            ar.offsetMax = new Vector2(-right, -top);
            ai.offsetMin = new Vector2(left, bottom);
            ai.offsetMax = new Vector2(-right, bottom + 208);
            Canvas.ForceUpdateCanvases();
            StretchText(ar.Find("Title") as RectTransform, 10);
            StretchText(ar.Find("AR Status") as RectTransform, 10);
            StretchText(ai.Find("AI Status") as RectTransform, 138);
            var preview = ai.Find("Input 28x28") as RectTransform;
            preview.anchorMin = preview.anchorMax = new Vector2(1, 1);
            preview.pivot = new Vector2(1, 1);
            preview.anchoredPosition = new Vector2(-12, -15);
            Debug.Log($"[Runebound.UI] layout={width}x{height} safe={safe} orientation={(landscape ? "landscape" : "portrait")}");
        }

        static void StretchText(RectTransform rect, float right)
        {
            rect.anchorMin = new Vector2(0, 1);
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(10, rect.offsetMin.y);
            rect.offsetMax = new Vector2(-right, rect.offsetMax.y);
        }
    }
}
