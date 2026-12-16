// 마법진 그리기 화면의 가이드·판정 방식·단계 (과외·장면이 SpellDrawingRequest로 고른다).
namespace VoxelMagic.Core
{
    public enum SpellDrawingGuide
    {
        /// <summary>도안 전체를 옅게 보여 줌 (과외)</summary>
        Full,
        /// <summary>공유 바깥 원만 (일상)</summary>
        OuterCircle,
        None
    }

    public enum SpellDrawingJudgeMode
    {
        /// <summary>배운 마법진 도안 전부 중 1등</summary>
        Classify,
        /// <summary>지정한 주문 하나와만 비교</summary>
        Template,
        /// <summary>판정 없음: 무엇을 그려도 지정한 주문 성공 (빈 그림만 실패)</summary>
        None
    }

    public enum SpellDrawingPhase
    {
        Closed,
        Countdown,
        Drawing,
        /// <summary>그리기가 끝나 판정·연출을 기다리는 중 (화면은 닫힘)</summary>
        Finishing
    }
}
