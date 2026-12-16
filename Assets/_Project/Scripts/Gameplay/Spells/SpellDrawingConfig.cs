// 게임에서 마법진을 그리고 판정하는 값: 모듈 설정(그리기 시간·판정)·도안 목록, 공유 바깥 원 모양, 원·안쪽 나눠 채점(원 비중) 규칙.
// 성공 연출 대기 시간, 바닥 마법진·효과 연출 값(다음 단계)도 이 에셋에 둔다 (DESIGN_SPELL_DRAWING 9-6).
using System.Collections.Generic;
using UnityEngine;
using VoxelMagic.SpellDrawing;

namespace VoxelMagic.Gameplay
{
    [CreateAssetMenu(menuName = "VoxelMagic/Spells/Spell Drawing Config", fileName = "SpellDrawingConfig")]
    public sealed class SpellDrawingConfig : ScriptableObject
    {
        [Header("모듈 설정 (SpellDrawing 기본 에셋을 같이 씀)")]
        [Tooltip("제한 시간 15초·카운트다운 3초·가이드 투명도·점 간격")]
        [SerializeField] private DrawingSessionSettings _session;
        [Tooltip("리샘플링 점 수·허용 거리")]
        [SerializeField] private JudgeSettings _judge;
        [Tooltip("도안 목록. 주문 데이터의 TemplateId로 찾는다")]
        [SerializeField] private SpellTemplateLibrary _templates;

        [Header("공유 바깥 원 (모든 도안이 같은 원)")]
        [SerializeField] private Vector2 _circleCenter = new Vector2(0.5f, 0.5f);
        [SerializeField, Range(0.05f, 0.5f)] private float _circleRadius = 0.4f;
        [Tooltip("가이드로 그릴 원의 분할 수")]
        [SerializeField, Min(8)] private int _circleSegments = 72;

        [Header("원·안쪽 나눠 채점 (9-4-1 A안)")]
        [Tooltip("끄면 원·안쪽을 나누지 않고 그림 전체를 한 번에 비교 (프로토타입 방식)")]
        [SerializeField] private bool _scoreCircleSeparately = true;
        [Tooltip("점수 = 원 점수 × 이 비중 + 안쪽 점수 × (1 - 비중)")]
        [SerializeField, Range(0f, 1f)] private float _circleWeight = 0.2f;
        [Tooltip("원 띠 두께의 절반: 반지름 ± 이 값 안의 점을 원 위로 본다")]
        [SerializeField, Range(0.005f, 0.2f)] private float _ringBand = 0.05f;
        [Tooltip("획의 점 중 이 비율 이상이 원 띠 안이면 그 획 전체를 원으로 본다")]
        [SerializeField, Range(0.5f, 1f)] private float _ringStrokeRatio = 0.8f;
        [Tooltip("원과 안쪽을 한 획으로 이어 그렸을 때, 원 띠를 이 각도 이상 따라간 구간만 원으로 떼어 낸다")]
        [SerializeField, Range(10f, 360f)] private float _ringMinArcDegrees = 90f;

        [Header("일상 가이드")]
        [Tooltip("켜면 일상(바깥 원) 가이드에 배운 마법진의 안쪽 모양도 옅게 보여 준다 (사용자 결정 2026-12-16). 끄면 기획서대로 바깥 원만")]
        [SerializeField] private bool _everydayShowsInnerGuide = true;

        [Header("성공 연출 대기 (C3)")]
        [Tooltip("캐릭터에 마법진 동작 클립이 없을 때, 판정 뒤 효과까지 기다리는 시간 (초)")]
        [SerializeField, Min(0f)] private float _noMotionDelaySeconds = 0f;
        [Tooltip("마법진 동작이 끝났다는 걸 이만큼 못 알아채면 그냥 효과를 적용한다 (초, 안전장치)")]
        [SerializeField, Min(0.5f)] private float _motionMaxWaitSeconds = 8f;

        public DrawingSessionSettings Session => _session;
        public bool EverydayShowsInnerGuide => _everydayShowsInnerGuide;
        public float NoMotionDelaySeconds => _noMotionDelaySeconds;
        public float MotionMaxWaitSeconds => _motionMaxWaitSeconds;
        public JudgeSettings Judge => _judge;
        public SpellTemplateLibrary Templates => _templates;
        public bool ScoreCircleSeparately => _scoreCircleSeparately;
        public float CircleWeight => _circleWeight;

        public SpellTemplate FindTemplate(string id) => _templates != null && !string.IsNullOrEmpty(id) ? _templates.FindById(id) : null;

        public SharedCircleSplitter CreateSplitter()
            => new SharedCircleSplitter(_circleCenter, _circleRadius, _ringBand, _ringStrokeRatio, _ringMinArcDegrees);

        public SpellCircleClassifier CreateClassifier()
        {
            var judge = new SpellJudge(new ChamferSimilarityMetric(_judge != null ? _judge.DistanceScoring : DistanceScoring.MeanThenScale));
            return new SpellCircleClassifier(judge, _scoreCircleSeparately ? CreateSplitter() : null, _circleWeight,
                _judge != null ? _judge.ResampleCount : 64, _judge != null ? _judge.Tolerance : 0.08f);
        }

        /// <summary>바깥 원만 보이는 가이드의 원 획 (0~1, 맨 위에서 시작해 닫힘).</summary>
        public Vector2[] SharedCircle()
        {
            var points = new Vector2[_circleSegments + 1];
            for (int i = 0; i <= _circleSegments; i++)
            {
                float angle = Mathf.PI * 0.5f + i * Mathf.PI * 2f / _circleSegments;
                points[i] = _circleCenter + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * _circleRadius;
            }
            return points;
        }

        /// <summary>도안 획을 점 배열 목록으로 (가이드 표시용).</summary>
        public static List<Vector2[]> ToArrays(StrokeSet strokes)
        {
            var list = new List<Vector2[]>();
            if (strokes == null) return list;
            for (int s = 0; s < strokes.StrokeCount; s++) list.Add(new List<Vector2>(strokes.GetStroke(s)).ToArray());
            return list;
        }
    }
}
