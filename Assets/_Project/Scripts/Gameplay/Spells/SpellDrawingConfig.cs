// 게임에서 마법진을 그리고 판정하는 값: 모듈 설정(그리기 시간·판정)·도안 목록, 공유 바깥 원 모양, 원·안쪽 나눠 채점(원 비중) 규칙.
// 성공 연출 대기 시간, 바닥 마법진·불꽃·찾아라 연출 값도 이 에셋에 둔다 (DESIGN_SPELL_DRAWING 9-6).
using System.Collections.Generic;
using UnityEngine;
using VoxelMagic.Core;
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
        [Tooltip("불꽃 손 뻗기 동작(약 2.3초)일 때의 같은 안전장치 (초)")]
        [SerializeField, Min(0.5f)] private float _fireworkMotionMaxWaitSeconds = 4f;

        [Header("빛 재질 (바닥 마법진·불꽃 공용, 정점 색 × 더하기)")]
        [SerializeField] private Material _glowMaterial;

        [Header("바닥 마법진 (C4, 그린 선 그대로 발밑에)")]
        [Tooltip("판의 공유 원이 바닥에서 이 반지름(m)이 되게 키운다")]
        [SerializeField, Min(0.1f)] private float _floorRadius = 1.2f;
        [Tooltip("발 높이에서 이만큼 띄움 (m, 바닥에 묻히지 않게)")]
        [SerializeField, Min(0f)] private float _floorLift = 0.04f;
        [Tooltip("바닥 선을 이루는 픽셀 한 칸 크기 (m). 선은 이 칸들로 채워진 각진 픽셀 선")]
        [SerializeField, Min(0.01f)] private float _floorPixelSize = 0.07f;
        [Tooltip("선 두께 (칸 수)")]
        [SerializeField, Min(1)] private int _floorBrushPixels = 3;
        [Tooltip("바닥 픽셀 색 (왼쪽 = 붓 가운데·밝은 흰색 → 오른쪽 = 붓 가장자리·하늘색). 칸마다 이 사이에서 고름")]
        [SerializeField] private Gradient _floorGradient = WhiteToSky();
        [Tooltip("붓 가장자리일수록 그라데이션 오른쪽(하늘색)으로 가는 정도")]
        [SerializeField, Range(0f, 1f)] private float _floorEdgeWeight = 0.55f;
        [Tooltip("그린 순서(처음 → 끝)에 따라 오른쪽으로 가는 정도")]
        [SerializeField, Range(0f, 1f)] private float _floorAlongWeight = 0.2f;
        [Tooltip("칸마다 무작위로 흔드는 정도")]
        [SerializeField, Range(0f, 1f)] private float _floorRandomWeight = 0.35f;
        [Tooltip("선이 처음부터 끝까지 그려지는 시간 (초)")]
        [SerializeField, Min(0.01f)] private float _floorDrawSeconds = 0.6f;
        [Tooltip("다 그려진 뒤 빛이 솟고 선이 그대로 있는 시간 (초)")]
        [SerializeField, Min(0f)] private float _floorHoldSeconds = 0.8f;
        [SerializeField, Min(0.01f)] private float _floorFadeSeconds = 0.8f;
        [Header("바닥 마법진 — 위로 솟는 복셀 빛")]
        [Tooltip("선을 따라 이 간격(m)마다 복셀 하나")]
        [SerializeField, Min(0.02f)] private float _riseSpacing = 0.12f;
        [Tooltip("솟는 복셀 크기 (m, 바닥 픽셀과 맞추면 자연스러움)")]
        [SerializeField, Min(0.01f)] private float _riseVoxelSize = 0.07f;
        [SerializeField, Min(0f)] private float _riseSpeed = 2.2f;
        [SerializeField, Min(0.05f)] private float _riseLifetime = 0.9f;
        [Tooltip("솟는 복셀 색 (알갱이마다 이 그라데이션에서 무작위로)")]
        [SerializeField] private Gradient _riseGradient = WhiteToSky();

        [Header("불꽃 (C4, 머리 위로 쏘아 올려 그린 모양대로 터짐)")]
        [Tooltip("발에서 이 높이(m)에서 출발")]
        [SerializeField, Min(0f)] private float _fireworkStartHeight = 1.6f;
        [Tooltip("켜면 손 뻗기 동작에서 손이 꼭대기에 닿은 순간의 오른손 위치에서 출발 (손 뼈가 없으면 위 높이)")]
        [SerializeField] private bool _fireworkFromHand = true;
        [Tooltip("출발점에서 터지는 곳까지 최대 높이 (m). 일상은 화면에 다 들어오는 데까지만 올라감")]
        [SerializeField, Min(0.5f)] private float _fireworkLaunchHeight = 7f;
        [Header("불꽃 — 일상은 화면 안에서 터짐 (사용자 결정 2026-12-16)")]
        [Tooltip("켜면 쏠 때마다 카메라 화면 안에 터질 모양이 다 들어오는 가장 높은 곳에서 터짐")]
        [SerializeField] private bool _fireworkFitToView = true;
        [Tooltip("화면 맞춤일 때 이보다 낮게는 터지지 않음 (출발점 기준 m)")]
        [SerializeField, Min(0f)] private float _fireworkMinHeight = 0.3f;
        [Tooltip("화면 가장자리에서 띄울 여유 (화면 비율 0~0.4)")]
        [SerializeField, Range(0f, 0.4f)] private float _fireworkViewMargin = 0.08f;
        [Tooltip("화면에 안 들어가면 모양을 이 크기(m)까지 줄여 봄")]
        [SerializeField, Min(0.3f)] private float _fireworkMinSize = 0.8f;
        [SerializeField, Min(0.1f)] private float _fireworkLaunchSeconds = 1f;
        [SerializeField, Min(0.01f)] private float _fireworkTrailSize = 0.12f;
        [Tooltip("판 전체(0~1)가 하늘에서 이 폭(m)이 된다")]
        [SerializeField, Min(0.5f)] private float _fireworkSize = 5f;
        [Tooltip("선을 따라 이 간격(m)마다 불꽃 알갱이 하나")]
        [SerializeField, Min(0.02f)] private float _fireworkSpacing = 0.15f;
        [Tooltip("첫 점부터 마지막 점까지 순서대로 터지는 데 걸리는 시간 (초)")]
        [SerializeField, Min(0f)] private float _fireworkBurstSeconds = 0.5f;
        [SerializeField, Min(0.01f)] private float _fireworkParticleSize = 0.16f;
        [SerializeField, Min(0.1f)] private float _fireworkLifetime = 1.6f;
        [Tooltip("알갱이가 바깥으로 퍼지는 속도 (m/초)")]
        [SerializeField, Min(0f)] private float _fireworkSpread = 0.35f;
        [Tooltip("떨어지는 정도 (중력 배율)")]
        [SerializeField, Min(0f)] private float _fireworkGravity = 0.15f;
        [Tooltip("획마다 차례로 쓰는 색")]
        [SerializeField] private Color[] _fireworkColors =
        {
            new Color(1f, 0.55f, 0.75f, 1f), new Color(1f, 0.85f, 0.35f, 1f), new Color(0.55f, 0.9f, 1f, 1f)
        };
        [Tooltip("높이 맞춤을 찾는 간격 (m)")]
        [SerializeField, Min(0.05f)] private float _fireworkFitStep = 0.2f;
        [Tooltip("안 맞으면 크기를 한 번에 이 비율로 줄임")]
        [SerializeField, Range(0.5f, 0.95f)] private float _fireworkFitShrink = 0.85f;
        [Tooltip("그린 획이 없을 때(치트 강제 시전) 쓸 도안 id")]
        [SerializeField] private string _fireworkFallbackTemplateId = "firework_heart_demo";

        [Header("찾아라 (C4)")]
        [Tooltip("범위 안 대상을 다시 찾는 간격 (초)")]
        [SerializeField, Min(0.05f)] private float _revealRefreshSeconds = 0.25f;

        public Material GlowMaterial => _glowMaterial;
        public float CircleRadius => _circleRadius;
        public Vector2 CircleCenter => _circleCenter;
        public float FloorRadius => _floorRadius;
        public float FloorLift => _floorLift;
        public float FloorPixelSize => _floorPixelSize;
        public int FloorBrushPixels => _floorBrushPixels;
        public float FloorEdgeWeight => _floorEdgeWeight;
        public float FloorAlongWeight => _floorAlongWeight;
        public float FloorRandomWeight => _floorRandomWeight;

        /// <summary>바닥 픽셀 색: 붓 가장자리 정도(0~1)·그린 순서(0~1)·무작위(0~1)를 섞어 그라데이션에서 고른다.</summary>
        public Color FloorColorAt(float edge, float along, float random)
        {
            float sum = _floorEdgeWeight + _floorAlongWeight + _floorRandomWeight;
            float t = sum <= 0f ? 0f : (edge * _floorEdgeWeight + along * _floorAlongWeight + random * _floorRandomWeight) / sum;
            return _floorGradient != null ? _floorGradient.Evaluate(t) : Color.white;
        }

        public Color RiseColorAt(float t) => _riseGradient != null ? _riseGradient.Evaluate(t) : Color.white;

        // 기본 그라데이션: 흰색 → 옅은 하늘 → 하늘색
        private static Gradient WhiteToSky()
        {
            var g = new Gradient();
            g.SetKeys(new[]
                {
                    new GradientColorKey(new Color(1f, 1f, 1f), 0f),
                    new GradientColorKey(new Color(0.7f, 0.92f, 1f), 0.4f),
                    new GradientColorKey(new Color(0.2f, 0.55f, 1f), 1f)
                },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            return g;
        }
        public float FloorDrawSeconds => _floorDrawSeconds;
        public float FloorHoldSeconds => _floorHoldSeconds;
        public float FloorFadeSeconds => _floorFadeSeconds;
        public float RiseSpacing => _riseSpacing;
        public float RiseVoxelSize => _riseVoxelSize;
        public float RiseSpeed => _riseSpeed;
        public float RiseLifetime => _riseLifetime;
        public float FireworkStartHeight => _fireworkStartHeight;
        public bool FireworkFromHand => _fireworkFromHand;
        public float FireworkLaunchHeight => _fireworkLaunchHeight;
        public bool FireworkFitToView => _fireworkFitToView;
        public float FireworkMinHeight => _fireworkMinHeight;
        public float FireworkViewMargin => _fireworkViewMargin;
        public float FireworkMinSize => _fireworkMinSize;
        public float FireworkFitStep => _fireworkFitStep;
        public float FireworkFitShrink => _fireworkFitShrink;
        public float FireworkLaunchSeconds => _fireworkLaunchSeconds;
        public float FireworkTrailSize => _fireworkTrailSize;
        public float FireworkSize => _fireworkSize;
        public float FireworkSpacing => _fireworkSpacing;
        public float FireworkBurstSeconds => _fireworkBurstSeconds;
        public float FireworkParticleSize => _fireworkParticleSize;
        public float FireworkLifetime => _fireworkLifetime;
        public float FireworkSpread => _fireworkSpread;
        public float FireworkGravity => _fireworkGravity;
        public IReadOnlyList<Color> FireworkColors => _fireworkColors;
        public string FireworkFallbackTemplateId => _fireworkFallbackTemplateId;
        public float RevealRefreshSeconds => _revealRefreshSeconds;

        public DrawingSessionSettings Session => _session;
        public bool EverydayShowsInnerGuide => _everydayShowsInnerGuide;
        public float NoMotionDelaySeconds => _noMotionDelaySeconds;
        public float MotionMaxWaitSeconds => _motionMaxWaitSeconds;
        /// <summary>그 주문의 성공 동작을 기다리는 최대 시간 (불꽃 손 뻗기는 짧음).</summary>
        public float MotionMaxWaitFor(SpellDefinition spell) =>
            spell != null && spell.CircleAction == CharacterActionId.FireworkCast ? _fireworkMotionMaxWaitSeconds : _motionMaxWaitSeconds;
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
