// 텃밭 설정(격자 크기, 칸 크기, 미리보기 색, 성장 연출 시간, 작물 FBX 모양을 올릴 흙 윗면 높이).
using UnityEngine;

namespace VoxelMagic.Core
{
    [CreateAssetMenu(menuName = "VoxelMagic/Config/Farm", fileName = "FarmConfig")]
    public sealed class FarmConfig : ScriptableObject
    {
        [SerializeField, Min(1)] private int _gridSize = 6;
        [SerializeField, Min(0.1f)] private float _cellSize = 1f;
        [SerializeField] private Color _previewValidColor = new Color(0.2f, 1f, 0.3f, 0.5f);
        [SerializeField] private Color _previewInvalidColor = new Color(1f, 0.2f, 0.2f, 0.5f);
        [SerializeField, Min(0f)] private float _growAnimationSeconds = 0.4f;
        [Tooltip("밭 흙 칸 윗면 높이(m). 작물 FBX 모양을 이 높이에 올려 흙 속에 묻히지 않게 한다 (옛 프리팹은 그대로)")]
        [SerializeField, Min(0f)] private float _soilSurfaceHeight = 0.125f;
        [Header("흙 속 작물 뽑기 (괴물 고구마)")]
        [Tooltip("뽑힌 모양을 보여 주는 시간(실제 초). 끝나면 인벤토리에 들어가고 칸이 빈다")]
        [SerializeField, Min(0.1f)] private float _pullRevealSeconds = 1.2f;
        [Tooltip("뽑힌 모양이 나타날 때 이 크기에서 1로 살짝 튄다 (1이면 튀지 않음)")]
        [SerializeField, Range(0.1f, 1f)] private float _pullPopStartScale = 0.8f;
        [Tooltip("튀는 데 걸리는 시간(실제 초)")]
        [SerializeField, Min(0f)] private float _pullPopSeconds = 0.15f;
        [Header("작물 대상 찾기 (물 주기·수확)")]
        [Tooltip("플레이어가 바라보는 쪽으로 이 거리(m)까지 작물을 찾는다. 심기는 그대로 바로 앞 칸")]
        [SerializeField, Min(0.1f)] private float _cropReachDistance = 1.6f;
        [Tooltip("바라보는 선에서 옆으로 이 거리(m)까지 봐 준다 (조금 비스듬히 서도 잡히게)")]
        [SerializeField, Min(0f)] private float _cropReachSideTolerance = 0.3f;

        public float CropReachDistance => _cropReachDistance;
        public float CropReachSideTolerance => _cropReachSideTolerance;
        public float SoilSurfaceHeight => _soilSurfaceHeight;
        public float PullRevealSeconds => _pullRevealSeconds;
        public float PullPopStartScale => _pullPopStartScale;
        public float PullPopSeconds => _pullPopSeconds;
        public int GridSize => _gridSize;
        public float CellSize => _cellSize;
        public Color PreviewValidColor => _previewValidColor;
        public Color PreviewInvalidColor => _previewInvalidColor;
        public float GrowAnimationSeconds => _growAnimationSeconds;
    }
}
