// 텃밭에서 뽑은 작물 결과물. 뽑을 때 크기 범위 안에서 크기가 정해진다. 획득 창에 보일 3D 모양을 데이터로 정한다.
using UnityEngine;

namespace VoxelMagic.Core
{
    [CreateAssetMenu(menuName = "VoxelMagic/Items/Produce", fileName = "Produce_")]
    public sealed class ProduceDefinition : ItemDefinition, ISizedItem, IHasItemModel
    {
        [SerializeField] private FloatRange _sizeRangeCm = new FloatRange(15f, 30f);
        [Tooltip("획득 창·아이콘에 보일 모양 (아이템 1개 모양)")]
        [SerializeField] private ItemModel _model = new ItemModel();

        public FloatRange SizeRangeCm => _sizeRangeCm;
        public ItemModel DisplayModel => _model;
        public GameObject DisplayPrefab => null;
    }
}
