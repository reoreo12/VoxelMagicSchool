// 마법진 그리기 한 번의 결과 자료 (SpellCastRequest.Payload → SpellAttempt.Payload): 그린 획·그린 시간·도안별 점수. 불꽃·기록기·치트가 읽는다.
using System.Collections.Generic;
using VoxelMagic.SpellDrawing;

namespace VoxelMagic.Gameplay
{
    public sealed class SpellDrawingResult
    {
        public SpellDrawingResult(StrokeSet drawn, float drawSeconds, IReadOnlyList<CircleMatch> matches, string cause)
        {
            Drawn = drawn ?? StrokeSet.Empty;
            DrawSeconds = drawSeconds;
            Matches = matches ?? new List<CircleMatch>();
            Cause = cause;
        }

        /// <summary>그린 획 (0~1 좌표).</summary>
        public StrokeSet Drawn { get; }
        /// <summary>처음 획부터 마지막 획까지 걸린 시간 (초).</summary>
        public float DrawSeconds { get; }
        /// <summary>도안별 점수 (높은 순, 판정 없음 모드면 빔).</summary>
        public IReadOnlyList<CircleMatch> Matches { get; }
        public string Cause { get; }
    }
}
