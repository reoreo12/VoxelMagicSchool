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

        public float SoilSurfaceHeight => _soilSurfaceHeight;
        public int GridSize => _gridSize;
        public float CellSize => _cellSize;
        public Color PreviewValidColor => _previewValidColor;
        public Color PreviewInvalidColor => _previewInvalidColor;
        public float GrowAnimationSeconds => _growAnimationSeconds;
    }
}
