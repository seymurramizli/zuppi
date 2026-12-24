using UnityEngine;

namespace Zuppi.Exploration
{
    // Android runs at 30 FPS unless a game asks for more. Development builds also report frame times.
    public sealed class FramePacing : MonoBehaviour
    {
        [SerializeField, Range(30, 120)] int target = 60;

        void OnEnable() => Application.targetFrameRate = target;

#if DEVELOPMENT_BUILD && !UNITY_EDITOR
        const float Window = 5;
        readonly System.Collections.Generic.List<float> frames = new System.Collections.Generic.List<float>(1024);
        readonly FrameTiming[] timing = new FrameTiming[1];
        double cpu, gpu;
        int timed;
        float elapsed;

        void Update()
        {
            var step = Time.unscaledDeltaTime;
            frames.Add(step * 1000);
            elapsed += step;
            FrameTimingManager.CaptureFrameTimings();
            if (FrameTimingManager.GetLatestTimings(1, timing) > 0)
            {
                cpu += timing[0].cpuFrameTime;
                gpu += timing[0].gpuFrameTime;
                timed++;
            }
            if (elapsed < Window) return;
            frames.Sort();
            var counted = Mathf.Max(1, timed);
            Debug.Log($"ZUPPI frames {frames.Count} median {frames[frames.Count / 2]:F1} ms " +
                $"p95 {frames[(int)(frames.Count * 0.95f)]:F1} ms max {frames[frames.Count - 1]:F1} ms " +
                $"cpu {cpu / counted:F1} ms gpu {gpu / counted:F1} ms " +
                $"memory {UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / 1048576} MB " +
                $"{Screen.width}x{Screen.height} {SystemInfo.graphicsDeviceType}");
            frames.Clear();
            cpu = gpu = 0;
            timed = 0;
            elapsed = 0;
        }
#endif
    }
}
