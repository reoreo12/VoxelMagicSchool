// 주문 판정·표시의 게임 규칙 값: 입력별 기준값, 마법진 1·2등 최소 점수 차, 결과 표시 시간, 시전 응답 제한, 기록 켜기.
using UnityEngine;
using UnityEngine.Serialization;

namespace VoxelMagic.Core
{
    [CreateAssetMenu(menuName = "VoxelMagic/Spells/Spell Config", fileName = "SpellConfig")]
    public sealed class SpellConfig : ScriptableObject
    {
        [Tooltip("음성 판정 기준 유사도 (이상이면 통과)")]
        [SerializeField, Range(0f, 1f)] private float _voiceThreshold = 0.75f;
        [Tooltip("마법진 판정 기준 유사도")]
        [SerializeField, Range(0f, 1f)] private float _circleThreshold = 0.75f;
        [Tooltip("마법진: 1등과 2등 도안의 점수 차가 이보다 작으면 실패(Ambiguous). 0이면 검사하지 않음. 음성은 검사하지 않음")]
        [FormerlySerializedAs("_minMargin")]
        [SerializeField, Range(0f, 1f)] private float _circleMinMargin = 0.1f;
        [Tooltip("성공·실패 표시를 띄워 두는 시간 (초, 현실 시간)")]
        [SerializeField, Min(0f)] private float _resultSeconds = 2.5f;
        [Tooltip("시전 결과를 기다리는 최대 시간 (초). 넘으면 Timeout")]
        [SerializeField, Min(0.5f)] private float _castTimeoutSeconds = 8f;
        [Tooltip("에디터·개발 빌드에서 시도마다 기록을 남길지")]
        [SerializeField] private bool _loggingEnabled = true;

        public float VoiceThreshold => _voiceThreshold;
        public float CircleThreshold => _circleThreshold;
        public float CircleMinMargin => _circleMinMargin;

        /// <summary>입력 종류별 1·2등 최소 점수 차 (마법진만, 나머지는 0 = 검사 안 함).</summary>
        public float MarginFor(SpellInputKind kind) => kind == SpellInputKind.MagicCircle ? _circleMinMargin : 0f;
        public float ResultSeconds => _resultSeconds;
        public float CastTimeoutSeconds => _castTimeoutSeconds;
        public bool LoggingEnabled => _loggingEnabled;

        /// <summary>입력 종류별 기준값. 임시 키·치트는 0 (후보 유사도가 1이라 항상 통과).</summary>
        public float ThresholdFor(SpellInputKind kind)
        {
            switch (kind)
            {
                case SpellInputKind.Voice: return _voiceThreshold;
                case SpellInputKind.MagicCircle: return _circleThreshold;
                default: return 0f;
            }
        }
    }
}
