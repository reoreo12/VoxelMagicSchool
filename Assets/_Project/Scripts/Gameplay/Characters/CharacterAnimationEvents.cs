// 애니메이션 클립의 Animation Event를 받아 C# 이벤트로 바꾸는 부품. Animator는 같은 오브젝트(모델)의 함수만 부를 수 있어서 모델에 붙인다.
// 클립 이벤트 함수 이름은 OnActionEvent, 문자열 값이 이벤트 이름 (CastRelease, WaterApply, SpellRelease). ClipImportPlan에서 넣는다.
using System;
using UnityEngine;

namespace VoxelMagic.Gameplay
{
    public sealed class CharacterAnimationEvents : MonoBehaviour
    {
        public const string FunctionName = nameof(OnActionEvent);
        public const string CastRelease = "CastRelease";
        public const string WaterApply = "WaterApply";
        /// <summary>주문 성공 동작에서 손을 다 뻗은 순간 (지팡이 번쩍, B5 효과 시작점).</summary>
        public const string SpellRelease = "SpellRelease";
        /// <summary>마법진 내리찍기에서 손이 바닥에 닿는 순간 (바닥 마법진이 그려지기 시작).</summary>
        public const string CircleImpact = "CircleImpact";
        /// <summary>불꽃 시전 동작에서 손이 머리 위 꼭대기에 닿는 순간 (불꽃이 손에서 올라감).</summary>
        public const string CircleRelease = "CircleRelease";

        /// <summary>이벤트 이름 (예: CastRelease).</summary>
        public event Action<string> Fired;

        // Animator가 클립 이벤트로 부른다 (이름을 바꾸면 클립 이벤트도 바꿔야 함).
        public void OnActionEvent(string id) => Fired?.Invoke(id);
    }
}
