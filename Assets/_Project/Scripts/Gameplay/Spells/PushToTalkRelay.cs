// VoiceSTT의 누르고 말하기 입력(IPushToTalkSource)을 코드로 누르고 떼는 중계기. 시전 가능 판단은 VoiceSpellInput이 먼저 하고 통과할 때만 누른다.
using System;
using VoxelMagic.Voice;

namespace VoxelMagic.Gameplay
{
    public sealed class PushToTalkRelay : IPushToTalkSource
    {
        public bool IsHeld { get; private set; }

        public event Action Pressed;
        public event Action Released;

        public void Press()
        {
            if (IsHeld) return;
            IsHeld = true;
            Pressed?.Invoke();
        }

        public void Release()
        {
            if (!IsHeld) return;
            IsHeld = false;
            Released?.Invoke();
        }
    }
}
