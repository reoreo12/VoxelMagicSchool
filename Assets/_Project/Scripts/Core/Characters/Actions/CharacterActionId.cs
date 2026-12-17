// 캐릭터 동작 이름표. 공용 Animator Controller의 상태 이름과 같고, AvatarSetup이 아바타별 클립을 연결한다.
// 새 동작: 여기에 값을 추가 → AvatarSetup 칸 → 메뉴 VoxelMagic/아바타/공용 Controller 다시 만들기.
namespace VoxelMagic.Core
{
    public enum CharacterActionId
    {
        /// <summary>낚시 던지기 (끝나면 Controller가 FishWait로)</summary>
        FishCast,
        /// <summary>입질 기다리기 (반복)</summary>
        FishWait,
        /// <summary>입질 후 올리기 (FishReelBack과 왕복 반복)</summary>
        FishReel,
        /// <summary>올리기 왕복의 돌아오는 쪽 (FishReel을 뒤집은 클립)</summary>
        FishReelBack,
        /// <summary>낚아채기 (던지기를 뒤집은 클립, 끝나면 Idle)</summary>
        FishHook,
        /// <summary>지팡이로 물 주기 (끝나면 Idle)</summary>
        Water,
        /// <summary>주문: 손을 뒤로 당기기 (끝나면 Controller가 SpellHold로)</summary>
        SpellRaise,
        /// <summary>주문: 당긴 자세 유지 (반복, 듣기·받아쓰기 동안)</summary>
        SpellHold,
        /// <summary>주문 성공: 손을 앞으로 뻗고 돌아옴 (이벤트 SpellRelease, 끝나면 Idle)</summary>
        SpellRelease,
        /// <summary>주문 실패·취소: 당긴 손 되돌리기 (올리기를 뒤집은 클립, 끝나면 Idle)</summary>
        SpellLower,
        /// <summary>마법진 성공: 손을 들었다가 바닥에 내리찍기 (이벤트 CircleImpact, 끝나면 Controller가 CircleRise로)</summary>
        CircleCast,
        /// <summary>마법진: 바닥에서 일어나기 (내리찍기 구간을 뒤집은 클립, 끝나면 Idle)</summary>
        CircleRise,
        /// <summary>불꽃 마법진 성공: 오른손을 머리 위로 곧게 뻗었다 내리기 (이벤트 CircleRelease = 손이 꼭대기, 끝나면 Idle)</summary>
        FireworkCast,
        /// <summary>바닥(방석)에 앉기 (끝나면 Controller가 SitIdle로)</summary>
        SitDown,
        /// <summary>앉아 있기 (반복)</summary>
        SitIdle,
        /// <summary>앉았다 일어나기 (끝나면 Idle)</summary>
        StandUp
    }
}
