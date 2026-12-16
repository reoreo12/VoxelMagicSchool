// 찾아라에 걸리는 표식 (대상에 붙이는 부품): 켜져 있는 동안 스스로 목록에 등록되고, 찾아라가 "드러남"·"끝나 감"을 정해 준다.
// 보이는 효과(모든 것 위에 그려지는 외곽선·실루엣)는 셰이더 단계에서 이 값을 읽는 부품을 붙여 만든다 (지금은 규칙만).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace VoxelMagic.Gameplay
{
    public sealed class RevealTarget : MonoBehaviour
    {
        private static readonly List<RevealTarget> _all = new List<RevealTarget>();

        /// <summary>지금 켜져 있는 모든 표식.</summary>
        public static IReadOnlyList<RevealTarget> All => _all;

        /// <summary>지금 드러난 표식 수 (치트 표시용).</summary>
        public static int RevealedCount
        {
            get
            {
                int n = 0;
                foreach (var t in _all) if (t.IsRevealed) n++;
                return n;
            }
        }

        public bool IsRevealed { get; private set; }
        /// <summary>찾아라가 곧 끝남 (나중에 느리게 깜빡이다 사라지는 연출이 읽음).</summary>
        public bool IsEndingSoon { get; private set; }
        public event Action<RevealTarget> Changed;

        private void OnEnable() => _all.Add(this);

        private void OnDisable()
        {
            _all.Remove(this);
            Set(false, false);
        }

        public void Set(bool revealed, bool endingSoon)
        {
            endingSoon &= revealed;
            if (revealed == IsRevealed && endingSoon == IsEndingSoon) return;
            IsRevealed = revealed;
            IsEndingSoon = endingSoon;
            Changed?.Invoke(this);
        }
    }
}
