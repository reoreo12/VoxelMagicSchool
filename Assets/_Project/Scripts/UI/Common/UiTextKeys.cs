// UI 문구 표(TextTable)의 키 이름 모음. 화면 코드는 문자열 대신 이 키로 문구를 가져온다(UI_SPEC 4-A-3).
namespace VoxelMagic.UI
{
    public static class UiTextKeys
    {
        /// <summary>"수락한 의뢰({0})" — {0}은 의뢰 개수 (10-1). "의뢰"와 괄호 사이 띄어쓰기 없음.</summary>
        public const string QuestBarTitle = "ui.quest.bar.title";
        /// <summary>"필기 예상 점수" (9-1)</summary>
        public const string ScoreWritten = "ui.score.written";
        /// <summary>"실기 예상 점수" (9-1)</summary>
        public const string ScorePractical = "ui.score.practical";
        /// <summary>"방과후" (8-1)</summary>
        public const string TimeAfterSchool = "ui.time.afterSchool";
        /// <summary>"밤" (8-1)</summary>
        public const string TimeNight = "ui.time.night";
        /// <summary>"{0} {1}:00" — {0} 시간대 이름, {1} 두 자리 시 (8-1 툴팁, 분은 표시하지 않음)</summary>
        public const string TimeTooltip = "ui.time.tooltip";
        /// <summary>"D-{0}" — 날짜 패널, {0} 남은 날 (8-1, 사용자 결정: 8일 플레이)</summary>
        public const string TimeDay = "ui.time.day";
        /// <summary>시험 날 (D-0) 날짜 판 문구.</summary>
        public const string TimeExamDay = "ui.time.examDay";
        /// <summary>"멈춰 있음" — 개발 빌드에서만 (8-2)</summary>
        public const string TimePaused = "ui.time.paused";
        /// <summary>"의뢰 완료: {0}" — {0} 의뢰 제목 (10-6 완료 알림, 임시)</summary>
        public const string QuestToast = "ui.quest.toast";
        /// <summary>"{0} {1}/{2}" — 아이템 이름, 지금 개수, 필요 개수 (10-2 목록 항목 한 줄)</summary>
        public const string QuestRequirement = "ui.quest.requirement";
        /// <summary>"· {0}" — 목록 항목의 의뢰 제목 앞 항목 기호 (사용자 요청)</summary>
        public const string QuestItemTitle = "ui.quest.itemTitle";
        /// <summary>"화면에 의뢰 목록 표시" — 책 의뢰 탭의 토글 (10-1)</summary>
        public const string BookQuestShowHud = "ui.book.quest.showHud";
        /// <summary>"필요한 재료" — 책 의뢰 탭 본문</summary>
        public const string BookQuestNeeds = "ui.book.quest.needs";
        /// <summary>"보상"</summary>
        public const string BookQuestReward = "ui.book.quest.reward";
        /// <summary>"필기 점수 +{0}"</summary>
        public const string BookQuestRewardValue = "ui.book.quest.rewardValue";
        /// <summary>"메뉴" — 책 메뉴 탭 제목</summary>
        public const string BookMenuTitle = "ui.book.menu.title";
        /// <summary>"잠시 책을 덮고 쉬어 가요." — 메뉴 탭 장 표지의 한 줄 문구 (임시)</summary>
        public const string BookMenuCaption = "ui.book.menu.caption";
        /// <summary>"나가기" — 메뉴 탭 오른쪽 페이지 제목 (임시)</summary>
        public const string BookMenuHeader = "ui.book.menu.header";
        /// <summary>"메인 화면으로"</summary>
        public const string BookMenuMainMenu = "ui.book.menu.mainMenu";
        /// <summary>"게임 종료"</summary>
        public const string BookMenuQuit = "ui.book.menu.quit";
        /// <summary>"책 닫기" (사용자 요청)</summary>
        public const string BookMenuClose = "ui.book.menu.close";

        // ── 책 환경 설정 탭 ──
        /// <summary>"환경 설정" — 장 표지 이름</summary>
        public const string BookSettingsTitle = "ui.book.settings.title";
        /// <summary>장 표지 한 줄</summary>
        public const string BookSettingsCaption = "ui.book.settings.caption";
        /// <summary>오른쪽 페이지 제목</summary>
        public const string BookSettingsHeader = "ui.book.settings.header";
        /// <summary>"음성 주문 마이크" 소제목</summary>
        public const string BookSettingsMic = "ui.book.settings.mic";
        /// <summary>"기본 장치" — 장치를 고르지 않음</summary>
        public const string BookSettingsMicDefault = "ui.book.settings.micDefault";
        /// <summary>"▼ {0}" — 닫힌 드롭다운, {0} 지금 장치</summary>
        public const string BookSettingsMicClosed = "ui.book.settings.micClosed";
        /// <summary>"▲ {0}" — 펼친 드롭다운</summary>
        public const string BookSettingsMicOpen = "ui.book.settings.micOpen";
        /// <summary>음성 엔진이 없는 씬</summary>
        public const string BookSettingsNoVoice = "ui.book.settings.noVoice";
        /// <summary>연결된 마이크 없음</summary>
        public const string BookSettingsNoMic = "ui.book.settings.noMic";
        /// <summary>"주문 입력" 소제목 (음성 / 스킬)</summary>
        public const string BookSettingsInput = "ui.book.settings.input";
        public const string BookSettingsInputVoice = "ui.book.settings.inputVoice";
        public const string BookSettingsInputSkill = "ui.book.settings.inputSkill";
        /// <summary>스킬 방식일 때 안내 한 줄</summary>
        public const string BookSettingsSkillNote = "ui.book.settings.skillNote";
        /// <summary>"누르기 방식" 소제목 (꾹 누르기 / 눌러서 전환)</summary>
        public const string BookSettingsPush = "ui.book.settings.push";
        public const string BookSettingsPushHold = "ui.book.settings.pushHold";
        public const string BookSettingsPushToggle = "ui.book.settings.pushToggle";
        /// <summary>"“{0}”" — 크리처 대사 따옴표</summary>
        public const string BookQuestLine = "ui.book.quest.line";

        // ── 주문 시전 HUD (VOICE_SPELL 5-1, 임시 문구) ──
        /// <summary>"듣는 중…" — V를 누르고 있는 동안</summary>
        public const string SpellListening = "ui.spell.listening";
        /// <summary>"알아듣는 중…"</summary>
        public const string SpellRecognizing = "ui.spell.recognizing";
        /// <summary>"{0}!" — {0} 주문 이름 (성공)</summary>
        public const string SpellSuccess = "ui.spell.success";
        /// <summary>"「{0}」" — {0} 받아쓴 글자 (실패 때 그대로 보여 줌)</summary>
        public const string SpellTranscript = "ui.spell.transcript";
        /// <summary>"실패 · V로 다시 말하기" — 비슷한 주문 없음</summary>
        public const string SpellFail = "ui.spell.fail";
        /// <summary>안 배운 주문 (기본은 실패와 같은 문구)</summary>
        public const string SpellNotLearned = "ui.spell.notLearned";
        /// <summary>"지금은 쓸 수 없는 주문 · V로 다시 말하기" — 이벤트 허용 목록 밖</summary>
        public const string SpellNotAllowed = "ui.spell.notAllowed";
        /// <summary>"목소리가 들리지 않았어요 · V로 다시 말하기" — 무음·너무 짧음</summary>
        public const string SpellNoSpeech = "ui.spell.noSpeech";
        /// <summary>"알아듣지 못했어요 · V로 다시 말하기" — 시간 초과·엔진 오류</summary>
        public const string SpellTimeout = "ui.spell.timeout";
        /// <summary>"실패" — 키로 시전했을 때 (V 안내 없음)</summary>
        public const string SpellFailKey = "ui.spell.failKey";
        /// <summary>"음성 주문이 꺼져 있어요 · F1 빛나라  F2 느려져라  F3 숨어라"</summary>
        public const string SpellVoiceOff = "ui.spell.voiceOff";

        // ── 스킬 HUD (B6) ──
        /// <summary>"F{0}" — 칸 단축키, {0} 1부터</summary>
        public const string SkillKey = "ui.skill.key";
        /// <summary>"{0} · “{1}”" — 자세히 패널 둘째 줄, {0} 단축키 {1} 주문 말</summary>
        public const string SkillKeyPhrase = "ui.skill.keyPhrase";
        /// <summary>"지속 {0}분"</summary>
        public const string SkillDuration = "ui.skill.duration";
        /// <summary>"남은 시간 {0}분" — 효과가 켜져 있을 때</summary>
        public const string SkillRemaining = "ui.skill.remaining";
        /// <summary>"마이크를 찾을 수 없어요 · 설정에서 음성을 끌 수 있어요"</summary>
        public const string SpellNoMic = "ui.spell.noMic";
        /// <summary>"음성 주문 준비 중…" — 모델 불러오기·예열 중</summary>
        public const string SpellLoading = "ui.spell.loading";
        /// <summary>"실패 · C로 다시 그리기" — 마법진 실패 (허용 목록 밖도 같은 문구, 기획 6-1)</summary>
        public const string SpellCircleFail = "ui.spell.circleFail";

        // ── 마법진 그리기 화면 (마법진 B단계 C3) ──
        /// <summary>"1~5 고르기 · C 끝내기 · Esc 취소"</summary>
        public const string CircleHint = "ui.circle.hint";
        /// <summary>"남은 시간 {0}초"</summary>
        public const string CircleTime = "ui.circle.time";
        /// <summary>"마법진" — 왼쪽 목록 제목</summary>
        public const string CirclePick = "ui.circle.pick";
        /// <summary>"배운 마법진이 없어요" — 시전 HUD 안내</summary>
        public const string SpellNoCircle = "ui.spell.noCircle";
        /// <summary>"{0} · 물 주고 {1}시간" — 퀵슬롯 씨앗 툴팁, {0} 씨앗 이름, {1} 자라는 시간(게임 시간)</summary>
        public const string SlotSeedHours = "ui.slot.seedHours";
        /// <summary>"{0} · 물 주고 다음 날 아침" — 다음 날 하루 시작에 자라는 씨앗 툴팁</summary>
        public const string SlotSeedNextDay = "ui.slot.seedNextDay";
        /// <summary>낚시 미니게임 안내판 두 줄 (15-4)</summary>
        public const string FishingHint = "ui.fishing.hint";
    }
}
