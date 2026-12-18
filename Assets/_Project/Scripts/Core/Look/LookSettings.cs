// 실행 중 룩 켜고 끄기 상태 (촬영 모드 치트가 바꾸고 효과 담당들이 Changed로 듣는다). 씬을 넘어 유지되고 저장하지 않는다.
// 보이는 시각 덮어쓰기는 룩만 바꾸고 게임 시계(의뢰·작물 등 규칙)는 건드리지 않는다.
using System;

namespace VoxelMagic.Core
{
    public sealed class LookSettings
    {
        private bool _followTime = true;
        private bool _fog = true;
        private bool _colorGrading = true;
        private bool _bloom = true;
        private bool _vignette = true;
        private bool _ssao = true;
        private bool _heightFog = true;
        private bool _tonemapping = true;
        private bool _tonemapAces;
        private bool _magicCover = true;
        private bool _waterReflection = true;
        private bool _grassSway = true;
        private bool _nightLights = true;
        private float? _timeOverride;
        private DofMode? _dofOverride;
        private OcclusionMode? _occlusionOverride;

        /// <summary>게임 전체에서 하나 (CheatHub처럼 씬을 넘어 유지).</summary>
        public static LookSettings Shared { get; } = new LookSettings();

        public event Action Changed;

        /// <summary>시간대가 빛·주변광을 바꿀지. 끄면 씬에 원래 있던 값으로 돌아간다 (비교용).</summary>
        public bool FollowTime { get => _followTime; set => Set(ref _followTime, value); }
        public bool Fog { get => _fog; set => Set(ref _fog, value); }
        public bool ColorGrading { get => _colorGrading; set => Set(ref _colorGrading, value); }
        public bool Bloom { get => _bloom; set => Set(ref _bloom, value); }
        public bool Vignette { get => _vignette; set => Set(ref _vignette, value); }
        /// <summary>주변 가림 그림자 (PC_Renderer의 SSAO 기능을 실행 중에만 끄고 켬).</summary>
        public bool Ssao { get => _ssao; set => Set(ref _ssao, value); }
        public bool HeightFog { get => _heightFog; set => Set(ref _heightFog, value); }
        /// <summary>톤매핑 Neutral (끄면 None).</summary>
        public bool Tonemapping { get => _tonemapping; set => Set(ref _tonemapping, value); }
        /// <summary>톤매핑을 ACES로 비교 (끄면 설정값 Neutral). 촬영 모드 비교용.</summary>
        public bool TonemapAces { get => _tonemapAces; set => Set(ref _tonemapAces, value); }
        /// <summary>마법 효과 밑 깔기 (끄면 예전처럼 순수 더하기).</summary>
        public bool MagicCover { get => _magicCover; set => Set(ref _magicCover, value); }
        /// <summary>연못 픽셀 반사 (끄면 반사 카메라를 쉬게 하고 물 본래 색만).</summary>
        public bool WaterReflection { get => _waterReflection; set => Set(ref _waterReflection, value); }
        /// <summary>풀·화초 흔들림.</summary>
        public bool GrassSway { get => _grassSway; set => Set(ref _grassSway, value); }
        /// <summary>밤 광원 (지금은 반딧불).</summary>
        public bool NightLights { get => _nightLights; set => Set(ref _nightLights, value); }

        /// <summary>시각 효과를 한꺼번에 켜거나 끈다 (보이는 시각 덮어쓰기는 그대로).</summary>
        public void SetAllEffects(bool on)
        {
            _followTime = _fog = _colorGrading = _bloom = _vignette = _ssao = _heightFog = _tonemapping = _magicCover = _waterReflection = _grassSway = _nightLights = on;
            _dofOverride = on ? (DofMode?)null : DofMode.Off;
            _occlusionOverride = on ? (OcclusionMode?)null : OcclusionMode.Off;
            Changed?.Invoke();
        }

        /// <summary>초점 흐림 품질 덮어쓰기. null이면 LookConfig 값.</summary>
        public DofMode? DofOverride
        {
            get => _dofOverride;
            set
            {
                if (_dofOverride == value) return;
                _dofOverride = value;
                Changed?.Invoke();
            }
        }

        /// <summary>가려짐 처리 덮어쓰기. null이면 LookConfig 값.</summary>
        public OcclusionMode? OcclusionOverride
        {
            get => _occlusionOverride;
            set
            {
                if (_occlusionOverride == value) return;
                _occlusionOverride = value;
                Changed?.Invoke();
            }
        }

        /// <summary>룩만 이 시각(분)으로 보이게 한다. null이면 게임 시계를 따른다.</summary>
        public float? TimeOverride
        {
            get => _timeOverride;
            set
            {
                if (_timeOverride == value) return;
                _timeOverride = value;
                Changed?.Invoke();
            }
        }

        /// <summary>룩이 쓸 시각: 덮어쓴 시각 → 게임 시계 → 기본 시각.</summary>
        public float ResolveMinute(GameClock clock, float fallbackMinute) =>
            _timeOverride ?? (clock != null ? clock.Minute : fallbackMinute);

        private void Set(ref bool field, bool value)
        {
            if (field == value) return;
            field = value;
            Changed?.Invoke();
        }
    }
}
