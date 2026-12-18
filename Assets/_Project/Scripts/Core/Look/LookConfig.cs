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

    /// <summary>초점 흐림 품질: 높음 = Bokeh(초점 앞뒤 모두), 낮음 = Gaussian(먼 배경만), 끔.</summary>
    public enum DofMode
    {
        Off,
        Gaussian,
        Bokeh
    }

    /// <summary>플레이어가 가려질 때: 끔 / A = 가리는 물체를 도트로 비움 / B = 가려진 플레이어만 도트 실루엣(5단계).</summary>
    public enum OcclusionMode
    {
        Off,
        DitherOccluder,
        Silhouette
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

        [Header("높이 안개 (윗면 높이는 씬의 LookRig, 진하기 배율은 SkyProfile 곡선)")]
        [SerializeField, Min(0.01f), Tooltip("윗면에서 이만큼 내려가면 가장 진해짐(m)")] private float _heightFogThickness = 2f;
        [SerializeField, Min(0f), Tooltip("카메라에서 멀수록 진해지는 정도")] private float _heightFogDensity = 0.06f;
        [SerializeField, Range(0f, 1f), Tooltip("가장 진할 때의 불투명도")] private float _heightFogOpacity = 0.45f;

        [Header("초점 흐림 (2D 복도는 항상 끔)")]
        [SerializeField] private DofMode _dofMode = DofMode.Bokeh;
        [SerializeField, Min(0f), Tooltip("초점이 새 거리로 옮겨 가는 시간(초)")] private float _focusSmoothTime = 0.35f;
        [SerializeField, Range(0f, 1f), Tooltip("대화·과외 초점: 0 = 플레이어, 1 = 크리처, 0.5 = 둘 사이")] private float _focusSubjectBlend = 0.5f;
        [SerializeField, Min(0.1f), Tooltip("아래 렌즈 값이 맞춰진 카메라 거리(m). 줌하면 초점 거리(mm)를 거리에 비례해 바꿔 흐림 정도를 비슷하게 둔다")] private float _dofReferenceDistance = 10f;
        [SerializeField, Range(1f, 300f), Tooltip("Bokeh 렌즈 초점 거리(mm). 클수록 많이 흐림")] private float _dofFocalLength = 60f;
        [SerializeField, Range(1f, 32f), Tooltip("Bokeh 조리개(f값). 작을수록 많이 흐림")] private float _dofAperture = 4f;
        [SerializeField, Range(0f, 1f), Tooltip("플레이어가 가려진 동안 Bokeh 초점 거리(mm)에 곱하는 값. 낮을수록 덜 흐려 가림 도트가 잘 보임")] private float _dofOccludedScale = 0.45f;
        [SerializeField, Min(0f), Tooltip("Gaussian: 초점 뒤 이만큼(m)부터 흐려지기 시작")] private float _gaussianStartOffset = 2f;
        [SerializeField, Min(0f), Tooltip("Gaussian: 초점 뒤 이만큼(m)에서 가장 흐림")] private float _gaussianEndOffset = 10f;
        [SerializeField, Range(0.5f, 1.5f)] private float _gaussianMaxRadius = 1f;

        [Header("물 반사 (연못)")]
        [SerializeField, Range(45, 720), Tooltip("반사 화면 세로 픽셀 수. 낮을수록 픽셀이 크고 싸다 (가로는 화면 비율대로)")] private int _waterReflectionHeight = 180;
        [SerializeField, Range(1, 60), Tooltip("카메라가 멈춰 있을 때 반사를 1초에 몇 번 새로 그릴지")] private int _waterReflectionFps = 30;
        [SerializeField, Tooltip("카메라가 움직이는 동안은 매 프레임 그리기 (끄면 반사가 늦게 따라와 떨려 보임)")] private bool _waterReflectionEveryFrameWhileMoving = true;
        [SerializeField, Tooltip("반사 화면에도 그림자를 그릴지 (끄면 싸다)")] private bool _waterReflectionShadows = false;
        [SerializeField, Min(0f), Tooltip("수면보다 이만큼(m) 아래는 반사에 안 그림 (물속 바닥이 비치지 않게)")] private float _waterClipOffset = 0.05f;

        [Header("연못 찌 물결·물방울 (DESIGN_LOOKDEV 5-6)")]
        [SerializeField, Min(0.1f), Tooltip("찌가 물에 닿을 때 큰 물결 최대 반지름(m)")] private float _landRippleRadius = 0.85f;
        [SerializeField, Min(0.1f), Tooltip("큰 물결 수명(초)")] private float _landRippleSeconds = 1.1f;
        [SerializeField, Min(0.1f), Tooltip("큰 물결 굵기 배율")] private float _landRippleWidth = 1.3f;
        [SerializeField, Min(0f), Tooltip("큰 물결 뒤 작은 물결이 하나 더 생기기까지(초)")] private float _landFollowDelay = 0.25f;
        [SerializeField, Min(0.1f), Tooltip("작은 물결 최대 반지름(m)")] private float _smallRippleRadius = 0.5f;
        [SerializeField, Min(0.1f), Tooltip("작은 물결 수명(초)")] private float _smallRippleSeconds = 1.2f;
        [SerializeField, Range(0f, 1f), Tooltip("작은 물결 진하기 (큰 물결 1 기준)")] private float _smallRippleStrength = 0.6f;
        [SerializeField, Min(0.1f), Tooltip("기다리는 동안 작은 물결 간격(초)")] private float _waitRippleInterval = 1.6f;
        [SerializeField, Min(0.05f), Tooltip("입질 동안 작은 물결 간격(초)")] private float _biteRippleInterval = 0.4f;
        [SerializeField, Tooltip("물방울 입자 (Prefabs/Look/WaterSplash)")] private GameObject _splashPrefab;
        [SerializeField, Min(0)] private int _landSplashCount = 12;
        [SerializeField, Min(0)] private int _biteSplashCount = 4;

        [Header("풀 흔들림 (풀·화초만, 나무는 안 함)")]
        [SerializeField, Tooltip("이 이름으로 시작하는 물체(또는 그 부모)를 흔든다")] private string[] _grassSwayPrefixes = { "SM_Grass", "SM_Flowers" };
        [SerializeField, Min(0f), Tooltip("꼭대기가 밀리는 최대 거리(m)")] private float _grassSwayAmount = 0.08f;
        [SerializeField, Min(0.001f), Tooltip("이동량을 이 칸(m)으로 반올림 (복셀 한 칸쯤)")] private float _grassSwayStep = 0.04f;
        [SerializeField, Min(0.1f), Tooltip("이 높이(m)에서 흔들림 최대, 뿌리는 고정")] private float _grassSwayHeight = 0.4f;
        [SerializeField, Range(1, 30), Tooltip("흔들림을 1초에 몇 번 바꿀지 (끊어서 톡톡)")] private int _grassSwayFps = 6;
        [SerializeField, Min(0f), Tooltip("흔들림 빠르기 (위상/초)")] private float _grassSwaySpeed = 1.6f;
        [SerializeField, Min(0.1f), Tooltip("바람 물결 길이(m): 가까운 풀끼리 비슷하게 흔들림")] private float _grassSwayWaveLength = 4f;

        [Header("가려짐 처리 (2D 복도는 끔)")]
        [SerializeField] private OcclusionMode _occlusionMode = OcclusionMode.DitherOccluder;
        [SerializeField, Tooltip("가려짐 A가 가리는 동안 렌더러를 바꿔 끼울 셰이더 (VoxelMagic/LitDither)")] private Shader _litDitherShader;
        [SerializeField, Tooltip("DitherOccluder를 안 붙여도 가림 대상으로 볼 씬 물체 이름 앞부분 (프리팹 인스턴스 맨 위 이름)")]
        private string[] _occluderNamePrefixes = { "Mountain_Pine", "Mountain_Oak", "SM_Oak", "SM_AppleTree", "Spire_" };
        [SerializeField, Tooltip("이름 목록 밖의 물체도 이 높이(m) 이상이면 가림 대상으로 (움직이는 것·플레이어·크리처 제외)")] private bool _autoOccluders = true;
        [SerializeField, Min(0f)] private float _autoOccluderMinHeight = 0.9f;
        [SerializeField, Min(0.1f), Tooltip("자동 대상 중 가로·세로가 이보다 넓은 것은 땅으로 보고 뺀다(m)")] private float _autoOccluderMaxWidth = 6f;
        [SerializeField, Tooltip("자동 대상에서 뺄 이름 앞부분 (땅 조각 등)")]
        private string[] _occluderExcludePrefixes = { "Mountain_Floor", "MountainFloor", "AP1", "AP2", "AP3", "FarmFishing_Floor", "Pond_", "Blocker", "Habitat_", "[Prototype]", "Floor", "Plot_" };
        [SerializeField, Tooltip("카메라에서 선을 그을 플레이어 높이들(m, 발 위로)")] private float[] _occlusionProbeHeights = { 0.2f, 0.9f, 1.6f };
        [SerializeField, Min(1), Tooltip("가림 판정을 몇 프레임에 한 번 할지")] private int _occlusionCheckInterval = 3;
        [SerializeField, Range(0f, 1f), Tooltip("가릴 때 도트로 비우는 정도 (1이면 다 비움)")] private float _occlusionDitherAmount = 0.55f;
        [SerializeField, Min(0.01f), Tooltip("도트가 차오르고 빠지는 시간(초)")] private float _occlusionFadeSeconds = 0.2f;
        [SerializeField, Min(1f), Tooltip("도트 칸 크기(px, 1080p 기준. 해상도에 비례)")] private float _ditherCellPixels = 6f;
        [SerializeField, Range(0f, 90f), Tooltip("도트 격자 회전(도)")] private float _ditherRotation = 45f;
        [SerializeField, Tooltip("가려짐 B: 가려진 부분에 표시만 하는 셰이더 (VoxelMagic/Look/Silhouette Mark)")] private Shader _silhouetteMarkShader;
        [SerializeField, Tooltip("가려짐 B: 가려진 부분에 도트를 그리는 셰이더 (VoxelMagic/Look/Silhouette Dots)")] private Shader _silhouetteDotsShader;
        [SerializeField, Tooltip("가려짐 B 도트 색 (알파 = 진하기)")] private Color _silhouetteColor = new Color(1f, 0.93f, 0.78f, 0.9f);
        [SerializeField, Range(0.1f, 1.4f), Tooltip("가려짐 B 도트 크기 (칸 대비, 1.4면 칸을 꽉 채움)")] private float _silhouetteDotSize = 0.75f;
        [SerializeField, Tooltip("가려짐 B에서 뺄 플레이어 자식 렌더러 이름")] private string[] _silhouetteExcludeNames = { "Bar", "Dot" };

        [Header("빛 번짐 (세기는 SkyProfile 곡선)")]
        [SerializeField, Min(0f), Tooltip("이 밝기(HDR)를 넘는 곳만 번진다. 1이면 마법 효과처럼 1을 넘긴 색만")] private float _bloomThreshold = 1f;
        [SerializeField, Range(0f, 1f), Tooltip("번짐이 퍼지는 정도")] private float _bloomScatter = 0.7f;

        [Header("비네트")]
        [SerializeField, Range(0f, 1f)] private float _vignetteIntensity = 0.15f;
        [SerializeField, Range(0.01f, 1f)] private float _vignetteSmoothness = 0.4f;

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

        public float HeightFogThickness => _heightFogThickness;
        public float HeightFogDensity => _heightFogDensity;
        public float HeightFogOpacity => _heightFogOpacity;
        public DofMode DofMode => _dofMode;
        public float FocusSmoothTime => _focusSmoothTime;
        public float FocusSubjectBlend => _focusSubjectBlend;
        public float DofReferenceDistance => _dofReferenceDistance;
        public float DofFocalLength => _dofFocalLength;
        public float DofAperture => _dofAperture;
        public float DofOccludedScale => _dofOccludedScale;
        public float GaussianStartOffset => _gaussianStartOffset;
        public float GaussianEndOffset => _gaussianEndOffset;
        public float GaussianMaxRadius => _gaussianMaxRadius;
        public OcclusionMode OcclusionMode => _occlusionMode;
        public int WaterReflectionHeight => _waterReflectionHeight;
        public int WaterReflectionFps => _waterReflectionFps;
        public bool WaterReflectionEveryFrameWhileMoving => _waterReflectionEveryFrameWhileMoving;
        public bool WaterReflectionShadows => _waterReflectionShadows;
        public float WaterClipOffset => _waterClipOffset;
        public float LandRippleRadius => _landRippleRadius;
        public float LandRippleSeconds => _landRippleSeconds;
        public float LandRippleWidth => _landRippleWidth;
        public float LandFollowDelay => _landFollowDelay;
        public float SmallRippleRadius => _smallRippleRadius;
        public float SmallRippleSeconds => _smallRippleSeconds;
        public float SmallRippleStrength => _smallRippleStrength;
        public float WaitRippleInterval => _waitRippleInterval;
        public float BiteRippleInterval => _biteRippleInterval;
        public GameObject SplashPrefab => _splashPrefab;
        public int LandSplashCount => _landSplashCount;
        public int BiteSplashCount => _biteSplashCount;
        public string[] GrassSwayPrefixes => _grassSwayPrefixes;
        public float GrassSwayAmount => _grassSwayAmount;
        public float GrassSwayStep => _grassSwayStep;
        public float GrassSwayHeight => _grassSwayHeight;
        public int GrassSwayFps => _grassSwayFps;
        public float GrassSwaySpeed => _grassSwaySpeed;
        public float GrassSwayWaveLength => _grassSwayWaveLength;
        public bool AutoOccluders => _autoOccluders;
        public float AutoOccluderMinHeight => _autoOccluderMinHeight;
        public float AutoOccluderMaxWidth => _autoOccluderMaxWidth;
        public string[] OccluderExcludePrefixes => _occluderExcludePrefixes;
        public Shader SilhouetteMarkShader => _silhouetteMarkShader;
        public Shader SilhouetteDotsShader => _silhouetteDotsShader;
        public Color SilhouetteColor => _silhouetteColor;
        public float SilhouetteDotSize => _silhouetteDotSize;
        public string[] SilhouetteExcludeNames => _silhouetteExcludeNames;
        public Shader LitDitherShader => _litDitherShader;
        public string[] OccluderNamePrefixes => _occluderNamePrefixes;
        public float[] OcclusionProbeHeights => _occlusionProbeHeights;
        public int OcclusionCheckInterval => _occlusionCheckInterval;
        public float OcclusionDitherAmount => _occlusionDitherAmount;
        public float OcclusionFadeSeconds => _occlusionFadeSeconds;
        public float DitherCellPixels => _ditherCellPixels;
        public float DitherRotation => _ditherRotation;
        public float BloomThreshold => _bloomThreshold;
        public float BloomScatter => _bloomScatter;
        public float VignetteIntensity => _vignetteIntensity;
        public float VignetteSmoothness => _vignetteSmoothness;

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
