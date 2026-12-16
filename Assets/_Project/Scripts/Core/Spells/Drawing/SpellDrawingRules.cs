// 장면이 거는 마법진 그리기 규칙 (씬마다 하나, GameContext.DrawingRules): 원인 이름으로 얹고 내리며, 가장 최근에 얹은 규칙 하나가 적용된다 (허용 목록과 같은 방식).
// 보스전 = 그리는 동안 게임 시계 정지, 축제 = 불꽃을 골라 두고 목록 잠금 + 불꽃 높이·크기. 이번엔 자리만 만들고 치트로만 켠다.
using System;
using System.Collections.Generic;

namespace VoxelMagic.Core
{
    public sealed class SpellDrawingRule
    {
        /// <summary>그리는 동안(카운트다운부터 동작 끝까지) 게임 시계를 멈춘다.</summary>
        public bool PauseClockWhileDrawing { get; set; }
        /// <summary>C로 열 때 이 주문만 골라 두고 목록을 잠근다 (배우지 않았어도 씀). null이면 평소처럼.</summary>
        public SpellDefinition LockedSpell { get; set; }
        /// <summary>불꽃을 이 높이(출발점 기준 m)로 쏜다 (화면 맞춤 없음). null이면 평소처럼 화면 안.</summary>
        public float? FireworkHeight { get; set; }
        /// <summary>불꽃 크기(m). FireworkHeight와 같이 쓴다. null이면 설정 값.</summary>
        public float? FireworkSize { get; set; }
    }

    public sealed class SpellDrawingRules
    {
        private readonly List<KeyValuePair<string, SpellDrawingRule>> _stack = new List<KeyValuePair<string, SpellDrawingRule>>();

        /// <summary>지금 적용되는 규칙 (없으면 null).</summary>
        public SpellDrawingRule Current => _stack.Count > 0 ? _stack[_stack.Count - 1].Value : null;
        public string CurrentCause => _stack.Count > 0 ? _stack[_stack.Count - 1].Key : null;
        public event Action Changed;

        /// <summary>규칙을 얹는다. 같은 원인이 이미 있으면 바꿔서 맨 위로.</summary>
        public void Push(string cause, SpellDrawingRule rule)
        {
            if (string.IsNullOrEmpty(cause) || rule == null) return;
            Remove(cause);
            _stack.Add(new KeyValuePair<string, SpellDrawingRule>(cause, rule));
            Changed?.Invoke();
        }

        public void Pop(string cause)
        {
            if (Remove(cause)) Changed?.Invoke();
        }

        private bool Remove(string cause)
        {
            int i = _stack.FindIndex(e => e.Key == cause);
            if (i < 0) return false;
            _stack.RemoveAt(i);
            return true;
        }
    }
}
