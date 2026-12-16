// 마법진 그리기 화면을 여는 입구. 플레이어의 DrawingSpellInput이 구현하고 GameContext.SpellDrawingCommands로 연결된다 (과외는 C 없이 이걸 부름).
using System;

namespace VoxelMagic.Core
{
    public interface ISpellDrawingCommands
    {
        bool IsOpen { get; }
        /// <summary>그리기를 연다. 막히면 false. done은 판정이 끝날 때(취소 포함) 한 번.</summary>
        bool Open(SpellDrawingRequest request, Action<SpellAttempt> done = null);
        void RequestFinish();
        void RequestCancel();
    }
}
