// 공용 Animator Controller의 레이어 이름 (에디터 빌더와 게임 코드가 같은 이름을 쓰게).
namespace VoxelMagic.Core
{
    public static class CharacterLayers
    {
        /// <summary>상체 레이어(아바타 마스크): 앉아 있을 때 주문 동작을 상체에만 튼다. 평소 무게 0.</summary>
        public const string UpperBody = "UpperBody";
        /// <summary>상체 레이어의 빈 상태 (무게를 0으로 내린 뒤 여기로 돌려 둔다)</summary>
        public const string UpperBodyEmpty = "None";
    }
}
