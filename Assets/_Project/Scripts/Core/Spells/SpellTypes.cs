// 주문 공통 열거형 모음: 효과 종류, 입력 종류, 판정 결과, 시전 차단 이유, 시전 상태, 효과 대상 규칙.
// 음성·마법진·과외·임시 키가 모두 같은 이름표를 쓴다 (DESIGN_VOICE_SPELL 9-3).
using System;

namespace VoxelMagic.Core
{
    public enum SpellEffectKind
    {
        Glow,
        Slow,
        Hide,
        /// <summary>찾아라 (마법진 작업에서 효과를 만든다)</summary>
        Reveal,
        /// <summary>불꽃 (마법진 작업에서 효과를 만든다)</summary>
        Firework
    }

    public enum SpellInputKind
    {
        Voice,
        MagicCircle,
        /// <summary>음성을 껐을 때의 임시 키 (F1~F3), 나중엔 스킬 HUD</summary>
        Hotkey,
        /// <summary>치트 강제 시전 (배움·허용 검사 없음)</summary>
        Cheat
    }

    public enum SpellCastOutcome
    {
        Success,
        /// <summary>가장 가까운 주문도 기준값 미만</summary>
        LowSimilarity,
        /// <summary>1등과 2등 점수 차가 너무 작음 (마법진 분류용, 기본 꺼짐)</summary>
        Ambiguous,
        NotLearned,
        /// <summary>이벤트 허용 목록에 없음</summary>
        NotAllowed,
        /// <summary>무음·너무 짧은 녹음, 빈 그림</summary>
        NoInput,
        Timeout,
        EngineError,
        /// <summary>취소 (실패 표시 없음)</summary>
        Cancelled
    }

    /// <summary>지금 시전을 시작할 수 없는 이유 (디버그 표시용).</summary>
    public enum SpellCastBlock
    {
        None,
        /// <summary>다른 시전이 진행 중</summary>
        Busy,
        SceneTravel,
        ScreenOpen,
        Dialogue,
        ClockPaused,
        /// <summary>낚시 중 (마법진만 막음)</summary>
        Fishing
    }

    /// <summary>장면이 시전 차단 조건을 건너뛰게 하는 범위 (과외·시험·보스전).</summary>
    [Flags]
    public enum SpellGateBypass
    {
        None = 0,
        ClockPause = 1,
        Screens = 2,
        Dialogue = 4,
        All = ClockPause | Screens | Dialogue
    }

    public enum SpellCastState
    {
        Idle,
        /// <summary>V를 누르고 말하는 중</summary>
        Listening,
        /// <summary>받아쓰는 중</summary>
        Recognizing,
        /// <summary>마법진 그리는 중</summary>
        Drawing,
        Succeeded,
        Failed
    }

    /// <summary>시전과 별개로 HUD에 잠깐 띄우는 안내.</summary>
    public enum SpellNotice
    {
        None,
        VoiceDisabled,
        NoMicrophone,
        EngineLoading,
        /// <summary>C를 눌렀지만 배운 마법진이 없음</summary>
        NoCircleLearned
    }

    public enum SpellTargetRule
    {
        Self,
        Environment,
        /// <summary>낚시 물고기·마법 대결 상대처럼 느려질 수 있는 대상만</summary>
        SlowableOnly
    }

    public enum PushToTalkMode
    {
        /// <summary>누르고 있는 동안 녹음</summary>
        Hold,
        /// <summary>한 번 눌러 시작, 다시 눌러 끝</summary>
        Toggle
    }
}
