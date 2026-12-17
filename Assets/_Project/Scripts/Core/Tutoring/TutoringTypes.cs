// 과외(DESIGN_TUTORING)에서 함께 쓰는 작은 타입: 과외를 받을 수 있는지, 과외 한 번의 단계, 차례 하나의 조건.
using System;
using UnityEngine;

namespace VoxelMagic.Core
{
    /// <summary>"과외 받기"를 골랐을 때의 판정 (4-2 순서).</summary>
    public enum TutoringAvailability
    {
        Ok,
        /// <summary>과외가 있는 날이 아님 (7일부터 등)</summary>
        NotTutoringDay,
        NotNight,
        /// <summary>오늘 밤 이미 한 주문을 배움</summary>
        DoneTonight,
        /// <summary>진도의 주문을 다 배움</summary>
        NothingToTeach
    }

    /// <summary>과외 한 번의 단계. Gameplay(대사창·입력)와 UI(과외 HUD)는 이 단계만 따라간다.</summary>
    public enum TutoringStep
    {
        Idle,
        /// <summary>설명·시범·칭찬처럼 크리처가 말하는 중</summary>
        Talking,
        /// <summary>시범 도안을 보여 주는 중 (마법진)</summary>
        Demo,
        /// <summary>플레이어 차례: 말하기·그리기</summary>
        Turn,
        /// <summary>차례 결과를 보여 주는 중 (실패 뒤 다시 하기 전)</summary>
        TurnResult
    }

    /// <summary>차례 하나: 가이드를 보여 줄지(음성 = 주문 글자, 마법진 = 도안 전체)와 차례 앞에 크리처가 할 말.</summary>
    [Serializable]
    public struct TutoringTurn
    {
        [Tooltip("켜면 가이드를 보여 준다 (음성: 주문 이름 글자, 마법진: 도안 전체를 옅게)")]
        [SerializeField] private bool _showGuide;
        [Tooltip("이 차례 앞에 크리처가 할 말 (비우면 없음). 첫 차례는 시범 대사 뒤에 이어진다")]
        [SerializeField] private string _beforeLine;

        public TutoringTurn(bool showGuide, string beforeLine = null)
        {
            _showGuide = showGuide;
            _beforeLine = beforeLine;
        }

        public bool ShowGuide => _showGuide;
        public string BeforeLine => _beforeLine;
    }
}
