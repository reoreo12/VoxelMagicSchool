// 렌더링 룩 설정 묶음 (DESIGN_LOOKDEV). 지금은 성능 측정 값만 있고, 효과 품질·도트 크기 등은 단계마다 여기에 붙인다.
using UnityEngine;

namespace VoxelMagic.Core
{
    [CreateAssetMenu(menuName = "VoxelMagic/Look/Look Config", fileName = "LookConfig")]
    public sealed class LookConfig : ScriptableObject
    {
        [Header("성능 측정")]
        [SerializeField, Min(0), Tooltip("기준 컷으로 옮긴 뒤 버리는 프레임 수")] private int _benchmarkWarmupFrames = 60;
        [SerializeField, Min(10), Tooltip("기준 컷마다 재는 프레임 수")] private int _benchmarkFrames = 300;
        [SerializeField, Tooltip("측정할 때 기대하는 화면 크기 (다르면 경고)")] private Vector2Int _benchmarkResolution = new Vector2Int(1920, 1080);
        [SerializeField, Min(0.1f), Tooltip("fps 표시를 평균 내는 시간(초)")] private float _fpsWindowSeconds = 1f;

        public int BenchmarkWarmupFrames => _benchmarkWarmupFrames;
        public int BenchmarkFrames => _benchmarkFrames;
        public Vector2Int BenchmarkResolution => _benchmarkResolution;
        public float FpsWindowSeconds => _fpsWindowSeconds;
    }
}
