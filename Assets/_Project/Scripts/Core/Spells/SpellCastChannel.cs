// HUD가 구독하는 시전 상태 창구 (씬마다, GameContext 소속): 듣는 중·인식 중·그리는 중·성공·실패, 음량, 마지막 판정, 잠깐 띄울 안내.
using System;

namespace VoxelMagic.Core
{
    public sealed class SpellCastChannel
    {
        public SpellCastState State { get; private set; } = SpellCastState.Idle;
        public SpellInputKind Input { get; private set; }
        /// <summary>마이크 음량 0~1 (듣는 중에만 의미 있음).</summary>
        public float InputLevel { get; private set; }
        public SpellAttempt LastAttempt { get; private set; }
        public SpellNotice Notice { get; private set; }

        public event Action StateChanged;
        public event Action<float> LevelChanged;
        /// <summary>판정이 끝날 때마다 (성공·실패 모두, 취소 제외).</summary>
        public event Action<SpellAttempt> Judged;
        public event Action<SpellNotice> NoticeShown;

        public void SetState(SpellCastState state, SpellInputKind input)
        {
            Input = input;
            if (state != SpellCastState.Listening) InputLevel = 0f;
            if (State == state) return;
            State = state;
            StateChanged?.Invoke();
        }

        public void SetLevel(float level)
        {
            InputLevel = level < 0f ? 0f : (level > 1f ? 1f : level);
            LevelChanged?.Invoke(InputLevel);
        }

        /// <summary>판정 결과를 알린다. 취소는 표시 없이 Idle로.</summary>
        public void Report(SpellAttempt attempt)
        {
            if (attempt == null) return;
            if (attempt.Outcome == SpellCastOutcome.Cancelled)
            {
                SetState(SpellCastState.Idle, attempt.Input);
                return;
            }
            LastAttempt = attempt;
            SetState(attempt.Succeeded ? SpellCastState.Succeeded : SpellCastState.Failed, attempt.Input);
            Judged?.Invoke(attempt);
        }

        public void ShowNotice(SpellNotice notice)
        {
            Notice = notice;
            NoticeShown?.Invoke(notice);
        }

        /// <summary>결과 표시를 거두고 대기로.</summary>
        public void ClearResult()
        {
            if (State == SpellCastState.Succeeded || State == SpellCastState.Failed) SetState(SpellCastState.Idle, Input);
        }
    }
}
