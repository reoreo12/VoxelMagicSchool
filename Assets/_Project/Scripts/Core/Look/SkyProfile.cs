// 시간대 곡선 데이터 (16:00~24:00을 가로축 0~1로): 해·달의 각도·색·세기, 주변광 3색, 안개, 색 보정, 밤 광원 세기.
// 코드 수정 없이 인스펙터에서 분위기를 고친다. 해 각도는 SunStepMinutes마다 끊어 바꿔 그림자가 떨리지 않게 한다.
using UnityEngine;

namespace VoxelMagic.Core
{
    [CreateAssetMenu(menuName = "VoxelMagic/Look/Sky Profile", fileName = "SkyProfile")]
    public sealed class SkyProfile : ScriptableObject
    {
        [Header("시간 범위 (가로축 0 = 시작, 1 = 끝)")]
        [SerializeField] private ClockTime _start = new ClockTime(16);
        [SerializeField] private ClockTime _end = new ClockTime(24);
        [SerializeField, Tooltip("이 시각부터 방향광이 달 방향·색으로 바뀐다 (이때 해·달 세기가 모두 0 근처여야 자연스러움)")]
        private ClockTime _moonSwitch = new ClockTime(20);
        [SerializeField, Min(0f), Tooltip("해·달 각도를 끊어 바꾸는 간격(게임 분). 0이면 매 프레임")]
        private float _sunStepMinutes = 10f;

        [Header("해")]
        [SerializeField, Tooltip("높이각(도)")] private AnimationCurve _sunPitch = AnimationCurve.Linear(0f, 35f, 0.5f, -5f);
        [SerializeField, Tooltip("방위각(도)")] private AnimationCurve _sunYaw = AnimationCurve.Linear(0f, 200f, 0.5f, 240f);
        [SerializeField] private Gradient _sunColor = new Gradient();
        [SerializeField] private AnimationCurve _sunIntensity = AnimationCurve.Linear(0f, 1.2f, 0.5f, 0f);

        [Header("달")]
        [SerializeField] private AnimationCurve _moonPitch = AnimationCurve.Linear(0.5f, 30f, 1f, 50f);
        [SerializeField] private AnimationCurve _moonYaw = AnimationCurve.Linear(0.5f, 150f, 1f, 170f);
        [SerializeField] private Gradient _moonColor = new Gradient();
        [SerializeField] private AnimationCurve _moonIntensity = AnimationCurve.Linear(0.5f, 0f, 1f, 0.35f);

        [Header("그림자 진하기 (0~1)")]
        [SerializeField] private AnimationCurve _shadowStrength = AnimationCurve.Constant(0f, 1f, 1f);

        [Header("주변광 (3색)")]
        [SerializeField] private Gradient _ambientSky = new Gradient();
        [SerializeField] private Gradient _ambientEquator = new Gradient();
        [SerializeField] private Gradient _ambientGround = new Gradient();
        [SerializeField, Tooltip("하늘 반사 세기 (밤에 낮 하늘이 비치지 않게)")] private AnimationCurve _reflectionIntensity = AnimationCurve.Linear(0f, 1f, 1f, 0.2f);

        [Header("안개 (지수 제곱)")]
        [SerializeField] private Gradient _fogColor = new Gradient();
        [SerializeField] private AnimationCurve _fogDensity = AnimationCurve.Constant(0f, 1f, 0.015f);

        [SerializeField, Tooltip("높이 안개 진하기 배율 0~1 (해 질 녘·밤에 조금 더)")] private AnimationCurve _heightFogAmount = AnimationCurve.Linear(0f, 0.6f, 1f, 1f);

        [Header("색 보정")]
        [SerializeField, Tooltip("화이트 밸런스 온도 (-100~100, +가 따뜻함)")] private AnimationCurve _temperature = AnimationCurve.Constant(0f, 1f, 0f);
        [SerializeField, Tooltip("화이트 밸런스 색조 (-100~100, +가 자홍)")] private AnimationCurve _tint = AnimationCurve.Constant(0f, 1f, 0f);
        [SerializeField, Tooltip("채도 (-100~100)")] private AnimationCurve _saturation = AnimationCurve.Constant(0f, 1f, 0f);
        [SerializeField, Tooltip("대비 (-100~100)")] private AnimationCurve _contrast = AnimationCurve.Constant(0f, 1f, 0f);
        [SerializeField, Tooltip("노출 (EV)")] private AnimationCurve _postExposure = AnimationCurve.Constant(0f, 1f, 0f);

        [Header("빛 번짐")]
        [SerializeField, Tooltip("Bloom 세기 (밤에 조금 세게)")] private AnimationCurve _bloomIntensity = AnimationCurve.Linear(0f, 0.35f, 1f, 0.6f);

        [Header("밤 광원")]
        [SerializeField, Tooltip("등불·반딧불 세기 0~1")] private AnimationCurve _nightLights = AnimationCurve.Constant(0f, 1f, 0f);

        public int StartMinute => _start.TotalMinutes;
        public int EndMinute => _end.TotalMinutes;
        public int MoonSwitchMinute => _moonSwitch.TotalMinutes;
        public float SunStepMinutes => _sunStepMinutes;

        /// <summary>시각(분) → 가로축 0~1.</summary>
        public float Normalize(float minute) => Mathf.InverseLerp(StartMinute, EndMinute, minute);

        public AnimationCurve SunPitch => _sunPitch;
        public AnimationCurve SunYaw => _sunYaw;
        public Gradient SunColor => _sunColor;
        public AnimationCurve SunIntensity => _sunIntensity;
        public AnimationCurve MoonPitch => _moonPitch;
        public AnimationCurve MoonYaw => _moonYaw;
        public Gradient MoonColor => _moonColor;
        public AnimationCurve MoonIntensity => _moonIntensity;
        public AnimationCurve ShadowStrength => _shadowStrength;
        public Gradient AmbientSky => _ambientSky;
        public Gradient AmbientEquator => _ambientEquator;
        public Gradient AmbientGround => _ambientGround;
        public AnimationCurve ReflectionIntensity => _reflectionIntensity;
        public Gradient FogColor => _fogColor;
        public AnimationCurve FogDensity => _fogDensity;
        public AnimationCurve HeightFogAmount => _heightFogAmount;
        public AnimationCurve Temperature => _temperature;
        public AnimationCurve Tint => _tint;
        public AnimationCurve Saturation => _saturation;
        public AnimationCurve Contrast => _contrast;
        public AnimationCurve PostExposure => _postExposure;
        public AnimationCurve BloomIntensity => _bloomIntensity;
        public AnimationCurve NightLights => _nightLights;
    }
}
