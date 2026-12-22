// 씨앗 정의. 어떤 작물이 되는지, 텃밭에서 몇 칸을 차지하는지, 물 준 뒤 게임 시간 몇 시간 만에 자라는지(0 = 다음 날 아침),
// 단계별 모양(심은 씨앗 → 물 준 씨앗 → 다 자람, 뽑는 순간)을 정한다. FBX 모양 칸이 비어 있으면 옛 새싹/다 자란 프리팹을 쓴다.
using UnityEngine;

namespace VoxelMagic.Core
{
    [CreateAssetMenu(menuName = "VoxelMagic/Items/Seed", fileName = "Seed_")]
    public sealed class SeedDefinition : ItemDefinition, IHasItemModel
    {
        [SerializeField] private ProduceDefinition _produce;
        [Tooltip("차지하는 칸 수 (x: 가로, y: 세로)")]
        [SerializeField] private Vector2Int _footprint = Vector2Int.one;
        [Tooltip("물을 준 뒤 게임 시간으로 몇 시간 뒤 다 자라는지. 0이면 다음 날 하루 시작에 자란다 (희귀 작물)")]
        [SerializeField, Min(0f)] private float _growHours = 3f;

        [Header("FBX 모양 (비우면 아래 프리팹)")]
        [Tooltip("심은 직후·물 안 줌. 인벤토리·획득 창에도 이 모양")]
        [SerializeField] private ItemModel _plantedModel = new ItemModel();
        [Tooltip("물 준 뒤 (비우면 심은 모양 그대로)")]
        [SerializeField] private ItemModel _wateredModel = new ItemModel();
        [SerializeField] private ItemModel _grownModel = new ItemModel();
        [Tooltip("뽑는 순간 잠깐 보이는 모양 (괴물 고구마처럼 흙 속에서 자라는 작물만)")]
        [SerializeField] private ItemModel _revealModel = new ItemModel();

        [Header("옛 모양 프리팹 (FBX 모양이 없을 때)")]
        [SerializeField] private GameObject _sproutPrefab;
        [SerializeField] private GameObject _grownPrefab;

        public ProduceDefinition Produce => _produce;
        public Vector2Int Footprint => _footprint;
        public float GrowHours => Mathf.Max(0f, _growHours);
        /// <summary>다음 날 하루 시작에 자라는 작물인지 (GrowHours = 0).</summary>
        public bool GrowsNextDay => _growHours <= 0f;
        public ItemModel PlantedModel => _plantedModel;
        public ItemModel WateredModel => _wateredModel;
        public ItemModel GrownModel => _grownModel;
        public ItemModel RevealModel => _revealModel;
        public GameObject SproutPrefab => _sproutPrefab;
        public GameObject GrownPrefab => _grownPrefab;

        public ItemModel DisplayModel => _plantedModel;
        public GameObject DisplayPrefab => null;

        private void OnValidate()
        {
            _footprint = Vector2Int.Max(_footprint, Vector2Int.one);
        }
    }
}
