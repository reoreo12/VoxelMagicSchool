// 주문 키(V) 누름·뗌을 알리는 입력 리더 공통 모양. 3D(GameInputReader)와 복도(SideScrollInputReader)가 구현하고 VoiceSpellInput이 듣는다.
using System;

namespace VoxelMagic.Gameplay
{
    public interface ISpellCastInput
    {
        event Action CastSpellPressed;
        event Action CastSpellReleased;
    }
}
