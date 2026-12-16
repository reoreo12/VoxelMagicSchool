// 씬을 넘어 유지되는 주문 상태 묶음 (PlayerProgress 소속): 배운 주문 + 걸린 효과 + 마지막으로 고른 마법진. 효과는 게임 시계가 생긴 뒤에 만든다.
namespace VoxelMagic.Core
{
    public sealed class SpellBook
    {
        public LearnedSpells Learned { get; } = new LearnedSpells();
        /// <summary>걸린 지속 효과. 시계가 연결되기 전에는 null.</summary>
        public ActiveSpellEffects Effects { get; private set; }
        /// <summary>마법진 그리기에서 마지막으로 고른 주문 id (다음에 열 때 먼저 골라 둠). 없으면 null.</summary>
        public string LastCircleSpellId { get; set; }

        /// <summary>시계·하루 흐름에 연결해 효과 목록을 만든다 (한 번만).</summary>
        public void ConnectClock(GameClock clock, DayFlow days)
        {
            if (Effects != null || clock == null) return;
            Effects = new ActiveSpellEffects(clock, days);
        }
    }
}
