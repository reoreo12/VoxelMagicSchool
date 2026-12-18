// 렌더링 룩 설정 묶음 (DESIGN_LOOKDEV): 시간대 방식·곡선, 씬 종류별 세기, 성능 측정 값. 효과 품질·도트 크기 등은 단계마다 여기에 붙인다.
using UnityEngine;

namespace VoxelMagic.Core
{
    /// <summary>시간대 값을 만드는 방식. 지금은 실제 해만 있고, 중간·고정은 필요할 때 ISkySource로 더한다.</summary>
    public enum SkySourceKind
    {
        RealSun
    }

    /// <summary>씬 종류 (LookRig에서 고름): 바깥은 해를 따라가고, 굴·2D 복도는 색 보정만 약하게 따라간다.</summary>
    public enum LookSceneKind
    {
        Outdoor,
        Cave,
        Corridor2D
    }

    [CreateAssetMenu(menuName = "VoxelMagic/Look/Look Config", fileName = "LookConfig")]
    public sealed class LookConfig : ScriptableObject
    {
        [Header("시간대")]
        [SerializeField] private SkySourceKind _skySource = SkySourceKind.RealSun;
        [SerializeField] private SkyProfile _skyProfile;
        [SerializeField, Tooltip("게임 시계가 없는 씬에서 쓸 시각")] private ClockTime _fallbackTime = new ClockTime(16);
        [SerializeField, Min(0f), Tooltip("해·달 각도가 끊어 바뀔 때 새 각도로 돌아가는 시간(초). 0이면 툭 바뀜")]
        private float _lightTurnSeconds = 1f;
        [SerializeField, Tooltip("카메라 배경(하늘)을 안개 색으로 칠한다. 쿼터뷰라 하늘이 거의 안 보이고, 맵 밖이 안개에 묻힌다")]
        private bool _backgroundFromFog = true;

        [Header("씬 종류별 색 보정 세기 (0~1)")]
        [SerializeField, Range(0f, 1f)] private float _caveGradingWeight = 0.3f;
        [SerializeField, Range(0f, 1f)] private float _corridorGradingWeight = 0.5f;

        [Header("성능 측정")]
        [SerializeField, Min(0), Tooltip("기준 컷으로 옮긴 뒤 버리는 프레임 수")] private int _benchmarkWarmupFrames = 60;
        [SerializeField, Min(10), Tooltip("기준 컷마다 재는 프레임 수")] private int _benchmarkFrames = 300;
        [SerializeField, Tooltip("기준 컷마다 재는 보이는 시각들 (비우면 지금 시각 한 번)")]
        private ClockTime[] _benchmarkTimes = { new ClockTime(16), new ClockTime(22) };
        [SerializeField, Tooltip("측정할 때 기대하는 화면 크기 (다르면 경고)")] private Vector2Int _benchmarkResolution = new Vector2Int(1920, 1080);
        [SerializeField, Min(0.1f), Tooltip("fps 표시를 평균 내는 시간(초)")] private float _fpsWindowSeconds = 1f;

        public SkySourceKind SkySource => _skySource;
        public SkyProfile SkyProfile => _skyProfile;
        public float FallbackMinute => _fallbackTime.TotalMinutes;
        public float LightTurnSeconds => _lightTurnSeconds;
        public bool BackgroundFromFog => _backgroundFromFog;

        public float GradingWeight(LookSceneKind kind) => kind switch
        {
            LookSceneKind.Cave => _caveGradingWeight,
            LookSceneKind.Corridor2D => _corridorGradingWeight,
            _ => 1f
        };

        /// <summary>설정된 방식의 시간대 공급자를 만든다. 곡선이 비어 있으면 null.</summary>
        public ISkySource CreateSkySource() => _skyProfile == null ? null : _skySource switch
        {
            _ => new RealSunSkySource(_skyProfile)
        };

        public int BenchmarkWarmupFrames => _benchmarkWarmupFrames;
        public int BenchmarkFrames => _benchmarkFrames;
        public ClockTime[] BenchmarkTimes => _benchmarkTimes;
        public Vector2Int BenchmarkResolution => _benchmarkResolution;
        public float FpsWindowSeconds => _fpsWindowSeconds;
    }
}
