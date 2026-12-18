// 씬의 룩 담당 뿌리 (씬마다 하나): 룩 설정·씬 종류를 들고, 지금 보이는 시각의 하늘 값(SkyState)을 매 프레임 한 번 계산해 담당들에게 나눈다.
// 자식에는 시간대 적용(SkyDriver)·후처리 볼륨(LookVolumeDriver)·성능 측정 기준 컷이 붙는다.
using System;
using System.Collections.Generic;
using UnityEngine;
using VoxelMagic.Core;

namespace VoxelMagic.Gameplay
{
    [DefaultExecutionOrder(-100)]
    public sealed class LookRig : MonoBehaviour
    {
        [SerializeField] private LookConfig _config;
        [SerializeField] private LookSceneKind _kind = LookSceneKind.Outdoor;
        [SerializeField, Tooltip("높이 안개 윗면 높이(월드 y). 씬마다 낮은 곳에 맞춘다")] private float _heightFogTop = 0.6f;

        private readonly List<LookBenchmarkCut> _cuts = new List<LookBenchmarkCut>();
        private ISkySource _source;

        public LookConfig Config => _config;
        public LookSceneKind Kind => _kind;
        public float HeightFogTop => _heightFogTop;
        public LookSettings Settings => LookSettings.Shared;
        /// <summary>이번 프레임의 하늘 값. 공급자가 없으면 HasSky가 false.</summary>
        public SkyState Sky { get; private set; }
        public bool HasSky { get; private set; }
        /// <summary>이번 프레임에 쓴 보이는 시각(분).</summary>
        public float Minute { get; private set; }

        /// <summary>하늘 값을 새로 계산한 뒤 (SkyDriver·LookVolumeDriver가 듣는다).</summary>
        public event Action SkyUpdated;

        /// <summary>자식에 둔 기준 컷 (계층 순서).</summary>
        public IReadOnlyList<LookBenchmarkCut> Cuts
        {
            get
            {
                _cuts.Clear();
                GetComponentsInChildren(true, _cuts);
                return _cuts;
            }
        }

        private void Awake()
        {
            _source = _config != null ? _config.CreateSkySource() : null;
            if (_source == null) Debug.LogWarning("[Look] LookConfig 또는 SkyProfile이 비어 있어 시간대가 동작하지 않습니다.", this);
        }

        private void Update()
        {
            if (_source == null) return;
            Minute = Settings.ResolveMinute(GameSession.Progress?.Clock, _config.FallbackMinute);
            Sky = _source.Evaluate(Minute);
            HasSky = true;
            SkyUpdated?.Invoke();
        }
    }
}
