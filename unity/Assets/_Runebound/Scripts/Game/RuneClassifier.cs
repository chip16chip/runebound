using System;
using System.Linq;
using Unity.InferenceEngine;
using UnityEngine;

namespace Runebound.Game
{
    public readonly struct RunePrediction
    {
        public readonly int Index; public readonly float Probability; public readonly bool Available;
        public RunePrediction(int index, float probability, bool available) { Index = index; Probability = probability; Available = available; }
        public static RunePrediction Missing => new RunePrediction(-1, 0, false);
    }

    /// <summary>Runs runes.onnx on a 28x28 input and applies softmax to the six logits.</summary>
    public sealed class RuneClassifier : MonoBehaviour
    {
        public ModelAsset modelAsset;
        Worker worker;
        bool failed;

        public RunePrediction Classify(float[] pixels)
        {
            if (failed || modelAsset == null || pixels == null || pixels.Length != 784) return RunePrediction.Missing;
            try
            {
                if (worker == null) worker = new Worker(ModelLoader.Load(modelAsset), BackendType.CPU);
                using var input = new Tensor<float>(new TensorShape(1, 1, 28, 28), pixels);
                worker.Schedule(input);
                if (!(worker.PeekOutput() is Tensor<float> output)) throw new InvalidOperationException("Model không trả Tensor<float>.");
                using var readable = output.ReadbackAndClone();
                var logits = readable.DownloadToArray();
                if (logits.Length != 6 || logits.Any(v => float.IsNaN(v) || float.IsInfinity(v))) throw new InvalidOperationException("Logits không hợp lệ.");
                var max = logits.Max();
                var exp = logits.Select(v => Math.Exp(v - max)).ToArray();
                var best = Array.IndexOf(logits, max);
                return new RunePrediction(best, (float)(exp[best] / exp.Sum()), true);
            }
            catch (Exception error)
            {
                failed = true;
                Debug.LogError("[Runebound.Game] classifier_error " + error.Message);
                return RunePrediction.Missing;
            }
        }

        void OnDestroy() { worker?.Dispose(); }
    }
}
