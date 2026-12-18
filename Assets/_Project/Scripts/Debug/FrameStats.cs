// 프레임 시간 모음 (치트 fps 표시·성능 측정 공용): 최근 몇 초의 프레임 ms 평균·최악, 그리고 가능하면 CPU/GPU ms를 들고 있다.
#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using UnityEngine;

namespace VoxelMagic.DebugTools
{
    public sealed class FrameStats
    {
        private readonly Queue<float> _window = new Queue<float>();
        private readonly FrameTiming[] _timing = new FrameTiming[1];
        private float _windowSum;

        public float AverageMs { get; private set; }
        public float WorstMs { get; private set; }
        public float Fps => AverageMs > 0f ? 1000f / AverageMs : 0f;
        /// <summary>FrameTimingManager가 값을 줄 때만 0보다 크다.</summary>
        public double CpuMs { get; private set; }
        public double GpuMs { get; private set; }

        /// <summary>한 프레임을 넣는다. windowSeconds만큼의 최근 프레임으로 평균·최악을 다시 구한다.</summary>
        public void Sample(float deltaSeconds, float windowSeconds)
        {
            float ms = deltaSeconds * 1000f;
            _window.Enqueue(ms);
            _windowSum += ms;
            while (_window.Count > 1 && _windowSum - _window.Peek() >= windowSeconds * 1000f) _windowSum -= _window.Dequeue();

            AverageMs = _windowSum / _window.Count;
            float worst = 0f;
            foreach (float value in _window) worst = Mathf.Max(worst, value);
            WorstMs = worst;

            FrameTimingManager.CaptureFrameTimings();
            if (FrameTimingManager.GetLatestTimings(1, _timing) > 0)
            {
                CpuMs = _timing[0].cpuFrameTime;
                GpuMs = _timing[0].gpuFrameTime;
            }
        }

        public static string Ms(double value) => value > 0.0 ? value.ToString("0.00") : "—";
    }
}
#endif
