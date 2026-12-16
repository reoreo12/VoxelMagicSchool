// 주문 키(V) 누름·뗌, 스킬 키(F1~F3), 마법진 키(C)를 알리는 입력 리더 공통 모양. 3D(GameInputReader)와 복도(SideScrollInputReader)가 구현하고
// VoiceSpellInput(V)·HotkeySpellInput(F1~F3)·DrawingSpellInput(C)이 듣는다.
using System;

namespace VoxelMagic.Gameplay
{
    public interface ISpellCastInput
    {
        event Action CastSpellPressed;
        event Action CastSpellReleased;
        /// <summary>스킬 키를 눌렀을 때 (0 = F1).</summary>
        event Action<int> SkillPressed;
        /// <summary>마법진 키(C)를 눌렀을 때.</summary>
        event Action DrawSpellPressed;
    }
}
