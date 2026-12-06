using System;
using System.IO;
using System.Linq;
using Unity.InferenceEngine;
using UnityEngine;
using UnityEngine.UI;

namespace Runebound.AI
{
    public sealed class RuneModelProbe : MonoBehaviour
    {
        public ModelAsset modelAsset;
        public TextAsset[] bitmapSamples;
        public TextAsset probeManifest;
        public Text statusText;
        public RawImage inputPreview;
        public string LastStatus { get; private set; } = "Chưa chạy ONNX.";
        public int Passed { get; private set; }
        public int Attempted { get; private set; }
        Worker worker;
        ProbeManifest manifest;
        Texture2D preview;
        byte[] lastImage;
        int nextSample;

        [Serializable] public sealed class ProbeManifest { public ProbeSample[] samples; public string model_sha256; }
        [Serializable] public sealed class ProbeSample { public string ground_truth; public int source_row; public float[] logits; }

        public void RunNextSample() { RunSample(nextSample++ % 6); }

        public bool RunSample(int index)
        {
            try
            {
                if (modelAsset == null) throw new InvalidOperationException("Thiếu runes.onnx; chưa thể nhận diện.");
                if (bitmapSamples == null || bitmapSamples.Length != 6 || bitmapSamples[index] == null)
                    throw new InvalidOperationException("Thiếu ảnh test 28x28.");
                if (worker == null) worker = new Worker(ModelLoader.Load(modelAsset), BackendType.CPU);
                if (manifest == null && probeManifest != null) manifest = JsonUtility.FromJson<ProbeManifest>(probeManifest.text);
                lastImage = bitmapSamples[index].bytes;
                if (lastImage.Length != 784) throw new InvalidOperationException("Ảnh test không có đúng 784 pixel.");
                var pixels = new float[784];
                for (var i = 0; i < pixels.Length; i++) pixels[i] = lastImage[i] / 255f;
                using var input = new Tensor<float>(new TensorShape(1, 1, 28, 28), pixels);
                worker.Schedule(input);
                var output = worker.PeekOutput() as Tensor<float>;
                if (output == null) throw new InvalidOperationException("Model không trả Tensor<float>.");
                using var readable = output.ReadbackAndClone();
                var logits = readable.DownloadToArray();
                if (logits.Length != 6 || logits.Any(value => float.IsNaN(value) || float.IsInfinity(value)))
                    throw new InvalidOperationException("Logits không hợp lệ.");
                var maximum = logits.Max();
                var probabilities = logits.Select(value => Math.Exp(value - maximum)).ToArray();
                var total = probabilities.Sum();
                var label = Array.IndexOf(logits, maximum);
                var probability = probabilities[label] / total;
                var labels = new[] { "circle", "lightning", "star", "sword", "crown", "dragon" };
                var parity = manifest != null && manifest.samples != null && manifest.samples.Length == 6;
                var maxError = 0f;
                if (parity)
                    for (var i = 0; i < 6; i++) maxError = Mathf.Max(maxError, Mathf.Abs(logits[i] - manifest.samples[index].logits[i]));
                parity = parity && maxError < 0.001f;
                Attempted++;
                if (parity) Passed++;
                var truth = manifest?.samples?[index]?.ground_truth ?? labels[index];
                LastStatus = $"Mẫu {truth}: {labels[label]} {probability:P1}; {(probability >= 0.7 ? "nhận diện" : "tự do")}; parity {(parity ? "PASS" : "FAIL")}";
                if (statusText) statusText.text = LastStatus;
                Debug.Log($"[Runebound.AI] sample={truth} prediction={labels[label]} probability={probability:F6} parity={parity} max_logit_error={maxError:G9}");
                ShowInput();
                return parity;
            }
            catch (Exception error)
            {
                LastStatus = error.Message;
                if (statusText) statusText.text = LastStatus;
                Debug.LogError("[Runebound.AI] " + error.Message);
                return false;
            }
        }

        void ShowInput()
        {
            if (preview == null) { preview = new Texture2D(28, 28, TextureFormat.RGBA32, false); preview.filterMode = FilterMode.Point; }
            var colors = new Color32[784];
            for (var y = 0; y < 28; y++)
                for (var x = 0; x < 28; x++)
                {
                    var value = lastImage[y * 28 + x];
                    colors[(27 - y) * 28 + x] = new Color32(value, value, value, 255);
                }
            preview.SetPixels32(colors);
            preview.Apply();
            if (inputPreview) inputPreview.texture = preview;
        }

        public void SaveInputPreview()
        {
            if (preview == null) { if (statusText) statusText.text = "Chạy một mẫu ONNX trước khi lưu ảnh."; return; }
            var folder = Application.platform == RuntimePlatform.Android ? Application.persistentDataPath :
                Application.isEditor ? Path.GetFullPath(Path.Combine(Application.dataPath, "../../evidence/local")) :
                Path.Combine(Path.GetDirectoryName(Application.dataPath), "Evidence");
            Directory.CreateDirectory(folder);
            var path = Path.Combine(folder, "rune-input-" + DateTime.UtcNow.ToString("yyyyMMddTHHmmssfffZ") + ".png");
            File.WriteAllBytes(path, preview.EncodeToPNG());
            if (statusText) statusText.text = "Đã lưu ảnh 28x28: " + path;
            Debug.Log("[Runebound.AI] saved_input=" + path);
        }

        void OnDestroy()
        {
            worker?.Dispose();
            if (preview != null) Destroy(preview);
        }
    }
}
