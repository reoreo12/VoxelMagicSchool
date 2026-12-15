// 미니게임 물고기 속도 배율 (QUEST_TIMER 3-3). 주문 "느려져라"(SlowSpellFishModifier)가 FishingSession.SpeedModifier에 들어간다. 미니게임이 매 틱 읽는다.
namespace VoxelMagic.Core
{
    public interface IFishSpeedModifier
    {
        /// <summary>이 물고기의 이동 속도에 곱할 값 (1 = 그대로, 0.5 = 절반).</summary>
        float SpeedMultiplier(FishDefinition fish);
    }
}
