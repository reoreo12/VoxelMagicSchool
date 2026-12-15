# 음성 주문 적용 설계

> 상태: A단계(설치 + 테스트 화면 씬) **완료**(2026-12-11 승인·제작). **게임 적용(B단계) 설계 = 9장 (2026-12-15 "제작 시작" 승인). 진행: B1·B2·B3 완료(커밋 70de913·312711e·309f422) → 다음 B4(연출). **이어서 할 때는 9-11 "제작 현황과 다음 대화 인수인계"를 먼저 읽기.**** 9장이 2~6장과 다르면 **9장이 우선**이다 (공통 기반을 마법진·과외와 함께 쓰도록 고침)
> 진행 순서(사용자 결정): **① 테스트 화면 씬만 먼저** 만들고 확인 → ② 그 뒤 실제 플레이 씬에 적용. 과외는 그 다음 Creature_Cave 씬에서
> 근거: `Docs/VOICE_SPELL_SPEC.md`, STT_Prototype `Assets/VoiceSTT/`(FEATURE_BRIEF · DESIGN · SETUP · TESTING · CHANGELOG)
> 브랜치: `feature/voice-spell`
> 표시: **[질문]** 제작 전에 사용자 답이 필요한 것 · **[미정→기본]** 기획서의 미정 항목을 기본 동작으로 둔 것

---

## 0. 한눈에 보기

```
[입력]   V 누름/뗌 (GameControls: Gameplay·SideScroll 맵의 CastSpell 액션)
           │  InputActionPushToTalk : IPushToTalkSource          (Gameplay)
           ▼
[음성]   VoiceSpellInputSource ──► WhisperStt (small-q5_1, GPU)   (VoiceSTT 모듈, 프로토타입에서 복사)
           │  TranscriptionCompleted(SttResult)
           ▼
[시전]   SpellCaster (Gameplay)  ── 문 지기: SpellCastGate (Core) — 시간 멈춤·패널·대화면 V 무시 (과외 예외)
           │  SpellJudge.Judge(받아쓴 글자) → SpellJudgement   (Core, 3개 음성 주문 중 가장 가까운 것)
           │     성공: 배움 ✔ + 유사도 ≥ 0.75 + 이벤트 허용 ✔
           ▼
[효과]   ActiveSpellEffects (Core, 게임 시계 기준 남은 시간)
           ├─ GlowSpellEffect   빛나라  — 3D: 머리 위 점광원 / 2D 복도: 가산 후광 스프라이트
           ├─ SlowSpellEffect   느려져라 — IFishSpeedModifier(낚시), ISlowable(대결, 나중)
           └─ HideSpellEffect   숨어라  — 몸 흐림 + 하얀 외곽선, 끝나 갈 때 깜빡임
[연출]   CharacterActionView: SpellRaise(손 올려 멈춤) → SpellRelease(성공) / SpellLower(실패), 지팡이 끝 빛
[UI]     SpellCastHudView (UI) ··► SpellCastChannel (Core): 음량 막대, "듣는 중", 결과/받아쓴 글자
```

- 음성 인식 코드는 **프로토타입 모듈을 그대로 가져와** `Assets/VoiceSTT/`에 둔다 (규칙상 비워 둔 자리).
- 게임 규칙(주문 데이터, 판정, 효과 시간, 사용 가능 판정)은 **Core의 일반 C# 클래스**로 만들어 음성·HUD·마법진 어느 입력에서도 다시 쓴다.
- Core는 VoiceSTT를 모른다. 자모 유사도 계산은 Core의 작은 인터페이스(`IPhraseSimilarity`)로 받고, Gameplay가 VoiceSTT의 `JamoSimilarityMatcher`를 끼워 넣는다.

---

## 1. 현재 구조 요약 (설계에 쓰는 부분만)

### 1-1. STT 프로토타입 (`C:\Unity_Project\NCAI\STT_Prototype\Assets\VoiceSTT`)

| 항목 | 내용 |
|---|---|
| 어셈블리 | `VoxelMagic.Voice`(Runtime, 참조: InputSystem · UGUI · `com.whisper.unity`, 패키지 있을 때만 `VOICESTT_WHISPER` 정의), `.Debug`(테스트 화면·기록), `.Editor`(유사도 확인 창), `.Tests`(EditMode 41개) |
| 엔진 | `ISpeechToText` → `SpeechToTextEngineBase`(상태 전이·시간 제한·이벤트) → `WhisperStt` / `WindowsDictationStt`(이 PC에서 한국어 불가). 일반 C# 클래스, `Tick()`을 호스트가 호출 |
| 녹음 | `MicrophoneRecorder` 상시 녹음(링 버퍼). 누르기 0.3초 전 ~ 뗀 뒤 0.3초. 음량(`InputLevel`) 제공 |
| 무음 거르기 | 이미 구현: 녹음이 `minAudioSeconds`(0.3초)보다 짧거나 최대 음량이 `minSpeechLevel`(0.25)보다 작으면 **변환하지 않고 실패** ("음성이 감지되지 않음") |
| 판정 | `ISpellMatcher` / `JamoSimilarityMatcher` — 한글 자모 레벤슈타인 유사도 0~1. **주문 하나와만 비교**(가장 가까운 주문 고르기는 없음) |
| 입력 연결 | `IPushToTalkSource`(Pressed/Released/IsHeld), `ISpellInputSource`, `VoiceSpellInputSource`(`TranscriptionCompleted` 성공·실패 전부, `SpellInputReceived` 성공만, `AvailabilityChanged`, `SetMicDevice`) |
| 설정 | `SttSettings`(SO): 엔진, 모델 목록, GPU, 초기 프롬프트, 키, 마이크, pre/post roll, 최대 녹음 10초, 변환 제한 8초, 무음 기준, 기준값 0.75, 목표 주문 목록, 기록 |
| 현재 기본값 | Whisper **small-q5_1 + GPU(Vulkan)**, 초기 프롬프트 켬 |
| 성능 | 헤드셋 16회 중 14회 성공, 변환 0.43~0.57초. 약점: 뜻 없는 말, 모음 하나 차이(먹어라→막아라). 내장 마이크는 매우 나쁨 |
| 알려진 문제 | **첫 변환 8초 초과**(GPU 첫 실행 준비) — 예열 미구현. 거의 무음 녹음은 2~5초 |
| 외부 의존 | 패키지 `com.whisper.unity` 1.4.0 (Git 태그, MIT, 약 80MB — `Library/PackageCache`에 깔리므로 저장소에는 안 들어감). 모델 `ggml-small-q5_1.bin` 190MB → `Assets/StreamingAssets/VoiceSTT/` (gitignore 필요) |
| 한글 폰트 | 테스트 화면은 OS 폰트(맑은 고딕) 레거시 Text — 게임 UI에는 쓰지 않음 |
| SETUP 7·8장 | "이식 절차", "게임에 붙이는 방법"은 작성 예정으로 비어 있음 → 이번 작업에서 게임 쪽 SETUP에 채운다 |

### 1-2. 게임 프로젝트

| 영역 | 현재 상태 | 음성 주문에 쓰는 지점 |
|---|---|---|
| 어셈블리 | `Core`(참조 없음) · `Gameplay`(Core, InputSystem, TMP) · `UI`(Core, TMP, UGUI — Gameplay 모름) · `DebugTools` · `Tools` · `Editor` · `Tests`(Core, UI) | Gameplay에 `VoxelMagic.Voice` 참조 추가 |
| 입력 | `Input/GameControls.inputactions`. Gameplay 맵: 이동 WASD, 달리기 LShift, E 상호작용, 1~5 퀵슬롯, 휠, Q 추적, Esc, Space. SideScroll 맵: A/D, LShift, P, **V = ToggleCharacterView**, C, E, N | **복도에서 V가 이미 쓰임** → 7장 #1 |
| 입력 막기 | `GameContext.Screens.BlocksGameplay`(책·가방·게시판·대화 등), `SceneTravel.IsTraveling`, `Fishing.IsBusy` | 시전 가능 판정에 그대로 사용 |
| 게임 시간 | `GameClock`(Day, Minute, `IsHeld`, `SpeedMultiplier`, `TimeChanged`, `PeriodChanged`), `DayFlow.DayStarted/DayEnded`, `TimePause`(원인별 Acquire/Release, `IsClockPaused`, `IsFullyPaused`), 치트 배속 `TimeScaleDriver` | 지속 효과를 **게임 분 단위**로 계산. 낮 240분=210초, 밤 240분=150초 |
| 캐릭터 | 3D `PlayerMover` / 2D `SideScrollCharacter`(+`CharacterStateMachine`, 주석에 "CastSpell" 자리). 공용 `CharacterActionId`(FishCast… Water) → `CharacterActionView` → Animator. **주문 시전 애니메이션 클립 없음** | 시전 동작 3개 추가 → 7장 #2 |
| 지팡이 | `CharacterEquipment`(`ICastOrigin`), `WandAttachment`(`ITipProvider.Tip`), `Wand_Temp.prefab`. 지팡이는 **퀵슬롯에서 골랐을 때만** 보임 | 지팡이 끝 빛. 안 들고 있으면? → 3-6 |
| 스탯 | 없음(`IPlayerVitals` 구현 없음) | 마력 연결 안 함(기획대로) |
| 마법진 | `IMagicCircleDrawer`, `MagicCircleStub`(동물 포획용만). 책 `BookTab.Spells`·`MagicCircles`는 "대기" | 이번 범위 밖. 시전 흐름만 재사용 가능하게 |
| 주문 데이터 | **없음** (SO, 배운 목록, 시전 코드 모두 없음) | 새로 만든다 |
| 낚시 | `FishingSession.SpeedModifier : IFishSpeedModifier` — 주석에 "주문 '느려져라' 자리". 단, **배율을 미니게임 시작 때 한 번만 읽음**(`FishingMinigame` 생성자 → `FishMotion`) | 시전 시점에 바로 느려지도록 배율을 매 프레임 읽게 고쳐야 함 → 3-5 |
| UI | HUD: 시간, 퀵슬롯, 상태 막대, 토스트(`GameMessages.ShowToast`), 획득 팝업, 조작 안내 등. 폰트: 도트 TMP(Galmuri 등 `Fonts/Pixel`), `Data/UI/Texts_ko.asset`. **설정 화면 없음**(책 `BookTab.Settings` 내용 미구현) | 시전 HUD, 임시 음성 설정 → 7장 #5 |
| 외곽선 셰이더 | `Shaders/UIPixelOutline.shader`(`VoxelMagic/UI/PixelOutline`) — **UI RawImage(렌더 텍스처)용**이라 3D 몸체에 바로 못 씀. 3D 외곽선·투명 셰이더 없음 | → 7장 #3 |
| 조명 | 3D 씬에 시계 연동 밤낮 조명 없음. 복도는 `CorridorLighting`(전역 셰이더 밝기, N키, 시계와 미연동), 스프라이트 셰이더 `SpriteLit3D`·`SpriteAdditive` | 빛나라 연출 방식 분리 |
| 세이브 | `SaveData` v2(JsonUtility), `SaveMapper`, `GameSession`(static, 씬 사이 유지), `GameSaveSystem` | `learnedSpells` 추가 → v3 |
| 대화·이벤트 | `DialogueChannel`, `CreatureNpc`의 "과외 받기"는 "과외는 다음에 하자."만 출력. **과외·대결·컷씬 시스템 없음** | 최소한의 과외 따라 말하기 → 7장 #6 |
| 패키지 | Input System 1.13.0, Input 처리 Both. **Whisper 없음** | 패키지 추가 → 7장 #4 |
| `.gitignore` | StreamingAssets/모델 규칙 **없음** | 규칙 추가 → 7장 #4 |

---

## 2. 클래스 목록

### 2-1. VoiceSTT 모듈 (`Assets/VoiceSTT/`, 프로토타입에서 복사)

| 가져올 것 | 처리 |
|---|---|
| `Runtime/` 전체 | 그대로 복사. 네임스페이스 `VoxelMagic.Voice`, asmdef 이름 유지 |
| `Editor/`(유사도 확인 창) | 복사 (주문 이름 점검용) |
| `Tests/` | 복사. 단 Debug 어셈블리를 참조하는 테스트(CSV 기록)는 Debug를 안 가져오면 제외 |
| `Debug/`(테스트 화면·CSV 기록·프리팹) | **가져옴** (사용자 결정). 별도 씬 `Assets/_Project/Scenes/Tools/VoiceSttTest.unity`에 테스트 화면을 둔다 (다른 도구 씬과 같은 폴더). 게임 플레이 씬에는 넣지 않는다. 기록(CSV·JSONL·WAV)은 이 씬에서만 남고, 실제 테스트 보고(기획서 12장)는 이 기록을 쓴다 |
| `Scenes/STTTest.unity` | 복사하지 않고 위 씬을 새로 만든다 (Camera · Light · EventSystem(InputSystemUIInputModule) · `SttTestPanel` 프리팹). 테스트 화면의 누르고 말하기 키는 **V**로 바꿔 게임과 맞춤 |
| `Settings/SttSettings.asset` | 복사하지 않고 게임용 에셋을 `Assets/_Project/Data/Spells/VoiceSttSettings.asset`으로 새로 만듦 (small-q5_1, GPU 켬, 초기 프롬프트 켬, 목표 주문 = 빛나라·느려져라·숨어라) |
| 문서(DESIGN/SETUP/CHANGELOG/FEATURE_BRIEF/TESTING) | 복사 (모듈 이력 보존). 게임 쪽 변경은 모듈 `CHANGELOG.md`에 이어 적음 |

모듈에 **추가하는 것** (게임에 필요한 최소한):

| 이름 | 종류 | 역할 |
|---|---|---|
| 예열 (구현됨) | `WhisperStt` 내부 | 인터페이스는 바꾸지 않고, `WhisperStt`가 모델을 불러온 직후 **목소리 비슷한 합성 신호 2초**를 한 번 변환하고 결과는 버림(끝날 때까지 "불러오는 중"). 무음·약한 잡음은 whisper가 건너뛰어 효과가 없었음. 측정: 첫 실제 변환 2886 ms → 240 ms. `WarmUpMs` 공개 |
| `SttSettings.warmUpOnLoad`·`warmUpSeconds` | 설정 | 예열 켜기(true), 길이(2초) |

> 초기 프롬프트에는 **음성 주문 3개 전체**를 넣는다 (기획서 4-1: 안 배운 주문도 제대로 받아써야 "안 배운 주문"으로 실패시킬 수 있음).

### 2-2. Core — `VoxelMagic.Core` (새 폴더 `Core/Spells/`)

| 이름 | 종류 | 역할 |
|---|---|---|
| `SpellDefinition` | ScriptableObject | 주문 하나: `Id`, `DisplayName`(표시), `Phrase`(인식 목표 문자열), `InputKind`(Voice/MagicCircle), `EffectKind`, `DurationMinutes`(게임 분), `Magnitude`(예: 느려지는 배율 0.5), `EndingSoonMinutes`(끝나 감 알림), `LearnDay`, `TargetRule`(Self/Environment/SlowableOnly) |
| `SpellEffectKind` | enum | `Glow`, `Slow`, `Hide` (나중에 `Reveal`, `Firework`) |
| `SpellCatalog` | ScriptableObject | 전체 주문 목록. `VoiceSpells`(음성 주문만) 제공 |
| `SpellConfig` | ScriptableObject | 판정 기준값 0.75, 결과 표시 시간(초), 이벤트 없는 날의 기본 허용 목록 등 게임 규칙 값 |
| `SpellAllowList` | ScriptableObject | 이벤트별 허용 주문 목록 (예: `Allow_Duel` = 느려져라, `Allow_Race` = 없음) |
| `IPhraseSimilarity` | 인터페이스 | `float Similarity(string recognized, string target)`. Core가 VoiceSTT를 몰라도 판정할 수 있게 하는 다리 |
| `SpellJudge` | 클래스 | `Judge(text, learned, allow) → SpellJudgement`. 음성 주문 **전체**와 비교해 가장 비슷한 주문 하나를 고르고, 기준값 → 배움 → 허용 순서로 검사 |
| `SpellJudgement` | 불변 클래스 | `Transcript`, `BestSpell`, `Similarity`(0~1, 시험에서 읽음), `Outcome` |
| `SpellCastOutcome` | enum | `Success`, `LowSimilarity`, `NotLearned`, `NotAllowed`, `NoSpeech`, `Timeout`, `EngineError` |
| `LearnedSpells` | 클래스 | 배운 주문 Id 집합. `Learn(id)`, `Has(id)`, `event Learned`. 세이브 대상 |
| `SpellCastGate` | 클래스 | "지금 V를 받을까?" 판정. `CanBeginCast` = 시계가 돌고(`!Clock.IsHeld && !Pause.IsClockPaused`) + `!Screens.HasAny` + `!Dialogue.IsPlaying` + 씬 이동 아님. **예외 토큰** `AllowDuringLesson(cause)`/`Release`로 과외 순간만 통과. 이벤트 허용 목록 `SetAllowList(list, cause)`도 여기서 관리 |
| `SpellCastChannel` | 클래스 | UI가 구독하는 상태 창구. `State`(Idle/Listening/Recognizing/Succeeded/Failed), `InputLevel`(0~1), `LastJudgement`, `Notice`(마이크 없음·음성 꺼짐 안내), `event StateChanged`, `event Judged` |
| `ActiveSpellEffects` | 클래스 | 걸려 있는 효과들. 끝나는 시각을 **게임 절대 분**(Day×1440+Minute)으로 저장하고 `Clock.TimeChanged`에서 검사 → 시계가 멈추면 같이 멈추고 배속이면 같이 빨라짐. 같은 주문 재시전 = **끝 시각만 새로**(`Refreshed`). `DayStarted`에서 모두 종료. 이벤트 `Started/Refreshed/EndingSoon/Ended`, 조회 `IsActive(kind)`, `Remaining(kind)` |
| `ISlowable` | 인터페이스 | 느려져라 대상(마법 대결 상대 등). `SetSpeedMultiplier(float)` |
| `SlowSpellFishModifier` | 클래스 | `IFishSpeedModifier` 구현. `ActiveSpellEffects`에 Slow가 걸려 있으면 `Magnitude`, 아니면 1 |
| `SpellState` | 클래스 | 위 객체들을 묶어 `PlayerProgress`(씬 이동해도 유지)에 둠: `Learned`, `Effects`, `Gate`, `Channel` |

`GameContext`에 `Spells`(SpellState) 속성 하나를 추가한다.

### 2-3. Gameplay — `VoxelMagic.Gameplay` (새 폴더 `Gameplay/Spells/`, 참조에 `VoxelMagic.Voice` 추가)

| 이름 | 종류 | 역할 |
|---|---|---|
| `VoiceSpellService` | MonoBehaviour (씬 사이 유지, 중복이면 자기 삭제) | 음성 엔진 호스트. `SttEngineFactory`로 Whisper 엔진 생성, `VoiceSpellInputSource` 조립, **모델 로드 직후 예열**, 매 프레임 `Tick()`, 음성 켬/끔·마이크 장치 적용. 음성 끔이면 마이크를 닫음(Windows 마이크 표시 꺼짐) |
| `InputActionPushToTalk` | 클래스 (`IPushToTalkSource`) | `GameControls`의 `CastSpell` 액션으로 누름/뗌을 만든다. **꾹 누르기 / 한 번 눌러 시작·다시 눌러 끝** 두 방식(설정 `PushToTalkMode`). 누를 때 `SpellCastGate`가 막으면 무시 |
| `SpellCaster` | MonoBehaviour (`IGameContextBinder`) | 시전 흐름의 중심. 누름 → 채널 Listening + 손 올리기, 뗌 → Recognizing, `TranscriptionCompleted` → `SpellJudge` → 성공이면 효과 적용·뒷동작·지팡이 빛 / 실패면 손 내림. 음량을 채널로 전달. 음성 외 입력(임시 단축키)도 같은 `Cast(SpellDefinition, kind)`로 들어옴 |
| `ISpellEffect` | 인터페이스 | `Kind`, `Apply(SpellDefinition)`, `Refresh()`, `EndingSoon()`, `End()` — 효과마다 다형성 |
| `GlowSpellEffect` | MonoBehaviour (`ISpellEffect`) | 빛나라. **3D**: 머리 소켓에 점광원(범위·세기·색은 데이터), 머리 위 작은 빛 구슬. **2D 복도**: 캐릭터 뒤 큰 원형 후광 스프라이트(`SpriteAdditive`) + 주변 바닥 밝힘 스프라이트. 실제 조명을 안 받는 장면이라 가산 스프라이트로 밝게 보이게 함. 재시전 시 밝기 그대로 |
| `SlowSpellEffect` | MonoBehaviour (`ISpellEffect`) | 느려져라. 낚시 중이면 `SlowSpellFishModifier`가 바로 반영, 등록된 `ISlowable`에 배율 전달. 대상 없음 → 시전 연출과 파동 효과만 |
| `HideSpellEffect` | MonoBehaviour (`ISpellEffect`) | 숨어라. 캐릭터 렌더러에 "숨은 모습" 머티리얼을 덧씌움(원래 머티리얼 보관), 그림자 끄기. `EndingSoon`부터 숨은 모습↔원래 모습을 깜빡이다 `End`에서 되돌림. 깜빡임 간격은 데이터 |
| `SpellEffectSet` | MonoBehaviour | 플레이어 프리팹에 붙어 `SpellEffectKind → ISpellEffect`를 찾아 줌. `ActiveSpellEffects` 이벤트를 받아 해당 효과 호출 (맵 이동 후 새 플레이어도 남은 효과를 다시 켬) |
| `WandGlow` | MonoBehaviour | 성공 시 지팡이 끝(`ITipProvider.Tip`)에 빛·파티클. 지팡이를 안 들었으면 손 소켓 → 3-6 |
| `SpellCheats` | DebugTools (치트 패널 묶음) | **이번에 배우는 방법은 이것만** (사용자 결정): 음성 주문 모두 배우기 / 하나씩 배우기 / 배운 주문 지우기, 이벤트 허용 목록 켜고 끄기, 남은 효과 시간 표시 |
| `SpellLessonRunner` | 클래스/MonoBehaviour | **이번엔 만들지 않음 — 다음 작업(Creature_Cave 씬)**. 예정 내용: 최소 과외: `CreatureNpc` "과외 받기" → 오늘 밤 배울 음성 주문이 있으면 대사 "따라 말해 봐: ○○" → `Gate.AllowDuringLesson` → 그 주문으로 성공하면 `Learned.Learn` → 대사 마무리. 실패하면 받아쓴 글자 보여 주고 다시 → 7장 #6 |
| `SpellFallbackKeys` | MonoBehaviour | 음성을 껐을 때의 임시 시전 → 7장 #5 |
| `VoiceSpellPrefs` | 클래스 | 음성 켬/끔, 마이크 장치 이름, 누르기 방식을 `PlayerPrefs`에 저장 (세이브 슬롯과 무관한 기기 설정) |

### 2-4. UI — `VoxelMagic.UI`

| 이름 | 역할 |
|---|---|
| `SpellCastHudView` | 화면 아래 가운데(퀵슬롯 위) 임시 위치. Listening: 음량 막대 + "듣는 중…". Recognizing: 점 세 개 대기 표시. 성공: 주문 이름 잠깐. 실패: **"「받아쓴 글자」"** + "실패 · V로 다시 말하기". 마이크 없음: "마이크를 찾을 수 없어요 · 설정에서 음성을 끌 수 있어요". 도트 TMP 폰트, 문구는 `Texts_ko.asset` |
| `VoiceSettingsView` | 임시 음성 설정: 음성 켬/끔 토글, 마이크 드롭다운, 누르기 방식, 끈 상태 안내 문구, 작은 음량 막대(말해 보기). 위치: 답이 없어 **기본안 (b) 치트 패널처럼 별도 작은 창**(Esc 메뉴 없이 HUD 왼쪽 위 메뉴에서 열기). UI 브랜치의 책 작업과 겹치지 않음. 정식 위치는 책 설정 탭으로 나중에 옮김 |

UI는 Core의 `SpellCastChannel`만 구독한다. 마이크 목록·음성 켬/끔 같은 명령은 Core에 `IVoiceSettingsPort`(목록 제공, `SetEnabled`, `SetDevice`) 인터페이스를 두고 Gameplay의 `VoiceSpellService`가 구현한다 (UI → Core 방향 유지).

### 2-5. 데이터 에셋 (`Assets/_Project/Data/Spells/`)

| 에셋 | 기본값 (제안) |
|---|---|
| `Spell_Glow.asset` 빛나라 | Phrase "빛나라", 60게임분 (밤 약 37초·낮 약 53초), 끝나 감 10분, 3D 점광원 범위 6m·세기 2, LearnDay 1 |
| `Spell_Slow.asset` 느려져라 | Phrase "느려져라", 10게임분 (밤 약 6초·낮 약 9초), 배율 0.5, SlowableOnly, LearnDay 2 |
| `Spell_Hide.asset` 숨어라 | Phrase "숨어라", 30게임분 (밤 약 19초·낮 약 26초), 끝나 감 6분(깜빡임), 몸 투명도 0.15, LearnDay 4 |
| `Spell_Reveal.asset` 찾아라 / `Spell_Fire.asset` 불꽃 | InputKind = MagicCircle, 이번엔 데이터 자리만 (음성 후보에서 빠짐) |
| `SpellCatalog.asset`, `SpellConfig.asset` | 기준값 0.75, 결과 표시 2.5초 |
| `Allow_Duel.asset` 등 | 대결 = 느려져라, 레이스·보스전·축제 = 비어 있음 |
| `VoiceSttSettings.asset` | small-q5_1, GPU 켬, 초기 프롬프트 켬, 변환 제한 8초, 최대 녹음 6초, 무음 기준 0.25 / 0.3초 |

> 느려져라 10분은 실제 6~9초라 짧다. 낚시 미니게임 길이를 보고 플레이 확인 때 조정한다 (데이터에서만 바꿈).

---

## 3. 동작 설계

### 3-1. 시전 흐름 (V 꾹 누르기 기준)

1. **V 누름** → `InputActionPushToTalk` → `SpellCastGate.CanBeginCast` 확인. 막히면 아무 일도 없음.
   - 음성 끔이면 채널 `Notice`로 "음성 주문이 꺼져 있어요 · F1~F3으로 시전" 같은 짧은 안내만.
   - 마이크 없음(`IsAvailable=false`)이면 마이크 안내.
2. 통과 → `VoiceSpellInputSource`가 녹음 시작 (0.3초 전부터 포함). 채널 `Listening`, 캐릭터 **손 올리기**(앞부분 재생 후 멈춤). **이동 불가** (9-9 #1, 2026-12-15 결정).
3. **V 뗌** → 0.3초 더 녹음 후 변환. 채널 `Recognizing`.
4. 결과:
   - 무음·짧음 → 엔진이 변환 없이 실패 → `NoSpeech` (바로 실패, 기획서 4-4 제안을 모듈의 기존 기능으로 해결)
   - 시간 초과(8초) → `Timeout`
   - 텍스트 → `SpellJudge`: 3개 음성 주문 중 최고 유사도 하나 → 0.75 미만 `LowSimilarity` → 안 배움 `NotLearned` → 허용 안 됨 `NotAllowed` → `Success`
5. 성공 → `ActiveSpellEffects.Start/Refresh` → 효과, 캐릭터 **뒷부분 재생 + 지팡이 빛**, 채널 `Succeeded`(주문 이름).
6. 실패 → 캐릭터 **손 내림**, 채널 `Failed`(받아쓴 글자 + "V로 다시 말하기"). 손해 없음.
7. 녹음·인식 도중 시간이 멈추는 상황(책을 열거나 대화 시작)이 생기면 → 녹음을 **취소**하고 손을 내림. 이미 변환 중이면 결과를 버린다.

### 3-2. V가 동작하지 않는 순간
`SpellCastGate`가 한 곳에서 판단한다: 시계 멈춤(`Clock.IsHeld` — 이야기 날·이벤트, `Pause.IsClockPaused` — 대화·패널·튜토리얼), 열린 화면(`Screens.HasAny`), 대화 중, 씬 이동 중, 낚시 줄 던지는 중 등 다른 동작 중(`Fishing.IsBusy`는 **막지 않음** — 낚시 중 느려져라가 핵심), 물주기 중.
예외: `AllowDuringLesson(cause)` 토큰이 있으면 시계 멈춤·대화 조건을 무시 (과외 따라 말하기).

### 3-3. 이벤트 허용 주문
- `SpellCastGate.SetAllowList(SpellAllowList, cause)` / `ClearAllowList(cause)`. 대결·레이스 등 이벤트 코드가 시작·끝에 호출한다 (지금은 이벤트가 없으니 API + 치트 패널 토글로 확인).
- **[제안] 허용 안 된 주문은 "실패"로 처리**하고 문구를 "지금은 쓸 수 없는 주문"으로 다르게 보여 준다. 무반응이면 플레이어가 인식 실패로 오해해 계속 외치게 되기 때문.

### 3-4. 지속 시간과 시계
- 끝나는 시각 = 시전 시각(게임 절대 분) + `DurationMinutes`. `Clock.TimeChanged`마다 비교 → 시계가 멈추면 자동으로 안 줄고, 치트 배속이면 같이 빨라진다 (완료 기준 6).
- **[미정→기본]** 맵 이동: 효과 상태가 `PlayerProgress`에 있으므로 유지되고, 새 씬의 플레이어 `SpellEffectSet`이 시작할 때 남은 효과를 다시 켬. 하루 변경(`DayStarted`): 모두 종료.
- 세이브: 배운 주문만 저장(`SaveData` v3 `learnedSpells`). 걸려 있는 효과는 저장하지 않음(이어하기는 보통 날 시작 시점).

### 3-5. 느려져라와 낚시
- `FishingSession.SpeedModifier`에 `SlowSpellFishModifier`를 연결 (GameContext 만들 때 한 번).
- 지금은 미니게임이 **시작할 때 배율을 한 번만** 읽으므로, 미니게임 도중 시전해도 효과가 없다. → `FishMotion`이 배율을 매 틱 `IFishSpeedModifier`에서 읽도록 바꾼다 (Core 낚시 코드 소폭 수정, 기존 낚시 테스트 유지). 효과가 끝나면 원래 속도로 돌아온다.
- 마법 대결: 아직 없으므로 `ISlowable` 등록 자리만 만든다.

### 3-6. 캐릭터 연출
- `CharacterActionId`에 `SpellRaise`, `SpellRelease`, `SpellLower` 추가. `CharacterActionView` → Animator.
  - SpellRaise: 시전 클립 앞부분 재생 후 마지막 프레임에서 멈춤(별도 상태, 속도 0 대신 "hold" 클립 구간 반복).
  - SpellRelease: 뒷부분 재생 → 기본 상태. 애니메이션 이벤트 `SpellRelease`로 지팡이 빛 시점 맞춤.
  - SpellLower: 손 내림(짧은 블렌드로 기본 상태 복귀).
- 시전 중에는 제자리에 서므로 **전신 동작**으로 넣는다 (상체 레이어 없음, 9-9 #1). 2D 복도(`SideScrollCharacter.controller`, `CharacterStateMachine`)도 같은 액션 Id를 받는다.
- **시전 클립 (사용자 결정)**: `C:\Users\reo36\Downloads\Lite Magic Pack`(Mixamo FBX 14개, 6.5MB)에서 **80프레임쯤 오른손을 뻗는 동작**을 쓴다. 후보는 `Standing 1H Magic Attack 01.fbx`(한 손 — 오른손 뻗기일 가능성이 큼)와 `Standing 2H Magic Area Attack 02.fbx`. 파일을 `Assets/_Project/Art/Animations/Magic/`로 복사해 Animation Lab에서 열어 보고 정한다 (복사 전에 확인 받음).
  - 클립 하나를 프레임 기준으로 세 구간으로 나눈다: **올림**(시작 ~ 손 뻗기 직전) → **유지**(손을 뻗은 몇 프레임 반복) → **발사**(80프레임쯤 ~ 끝). 실패면 유지 상태에서 기본 자세로 섞어 돌아감. 구간 프레임 값은 코드가 아니라 데이터(`SpellAnimationConfig` SO 또는 임포트 설정의 클립 분할)로 둔다.
  - Mixamo 뼈 이름이라 기존 아바타 파이프라인(`AvatarPipeline`, 리타깃) 규칙에 맞춰 가져온다. 다른 클립(걷기·대기 등)은 이번에 가져오지 않는다.
- 지팡이: 지팡이 퀵슬롯을 안 골랐을 때 → **[제안] 시전 동안만 지팡이를 손에 꺼냈다가 끝나면 원래 들고 있던 것으로 돌림** (`CharacterEquipment`에 임시 표시 요청 추가). 지팡이 끝 빛은 `WandGlow`.

### 3-7. 숨어라 외곽선 (셰이더)
- 사용자가 만든 `UIPixelOutline`은 **UI RawImage에 그린 렌더 텍스처용 2D 외곽선**이라 3D 캐릭터 몸에 직접 씌울 수 없다.
- **결정(7장 #3)**: `Assets/_Project/Shaders/CharacterHiddenOutline.shader`(URP)를 새로 만든다. `UIPixelOutline`과 같은 이름의 속성(`_OutlineColor`, `_OutlineWidth`)과 같은 도트 느낌(두께를 화면 픽셀 단위로)으로 맞춘다.
  - 패스 1: 노멀 방향으로 부풀린 뒷면(inverted hull) → **하얀 외곽선**, 불투명.
  - 패스 2: 몸체 → 거의 투명(`_BodyAlpha` 0.15), 깊이는 안 씀.
  - 그림자 패스 없음 + `ShadowCastingMode.Off`.
  - 깜빡임: `HideSpellEffect`가 원래 머티리얼과 번갈아 끼운다.
- 그리는 순서: 외곽선은 `Transparent-1` 큐, 흐린 몸은 `Transparent` 큐. 복도 반투명 유리 스프라이트보다 앞뒤가 꼬이지 않는지 복도 씬에서 확인하고, 문제면 유리 쪽 sorting을 기준으로 큐를 조정한다.
- 대안: 플레이어만 렌더 텍스처로 찍어 `UIPixelOutline`을 그대로 쓰는 방식 — 셰이더는 재사용되지만 카메라 하나가 더 필요하고 3D 공간에 겹쳐 보이지 않아 비추천.

### 3-8. 음성을 껐을 때의 임시 시전 (기획서 6-1)
- **F1 빛나라, F2 느려져라, F3 숨어라** (사용자 결정).
- 충돌 해결: 뒷산 디버그 키(`MountainDebugInput`, F1·F3~F6)가 겹쳐서 **키와 안내 UI를 삭제함** (사용자 결정, 2026-12-11). 목록은 `Docs/DEBUG_KEYS.md`.
- 그 밖에 퀵슬롯 1~5, E, Q, P, N, C, 치트 `` ` ``·F8·F9와 겹치지 않음. 음성 끔 상태에서만 동작, 배운 주문·허용 목록·시전 가능 판정은 음성과 똑같이 적용(입력만 다름). 같은 `SpellCaster.Cast(spell, SpellInputKind.Hud)` 경로라 정식 스킬 HUD로 바꿀 때 입력 클래스만 교체.
- V를 누르면 "음성 주문이 꺼져 있어요 · F1 빛나라 F2 느려져라 F3 숨어라" 안내.

### 3-9. 예열과 기록
- `VoiceSpellService`가 게임 시작(첫 씬 로드) 때 모델을 비동기로 불러오고 바로 `WarmUpAsync()`. 끝나기 전에 V를 누르면 "준비 중…" 안내.
- 실제 테스트 보고(기획서 12장)를 위해 개발 빌드·에디터에서만 시도마다 한 줄 기록(받아쓴 글자, 고른 주문, 유사도, 결과, 변환 ms, 마이크 이름)을 `persistentDataPath/SpellLogs/*.jsonl`로 남긴다 (`SpellConfig.loggingEnabled`, 출시 빌드 끔). 녹음 WAV는 저장하지 않음.

### 3-10. 키 충돌
- `GameControls`의 Gameplay 맵·SideScroll 맵에 `CastSpell`(V) 액션 추가.
- 복도 SideScroll 맵의 **V = ToggleCharacterView(2D/3D 캐릭터 보기 전환)**는 테스트용이었으므로 **기능째 삭제**한다 (사용자 결정, 현재 캐릭터 표시 그대로 유지). 대상: 입력 액션 `ToggleCharacterView`, `SideScrollInputReader`의 연결, `CharacterViewState`·`SideScrollContext.CharacterView`, `CharacterViewSwitcher`와 이를 붙이는 `AvatarPipeline` 줄, 설정의 `StartIn2D`. 삭제 전에 복도 프리팹이 지금 어느 모드로 보이는지 확인하고, 그 모습만 남긴다. 다른 키를 원하면 알려 주세요.
- Gameplay 맵의 Submit(Space)과 V는 무관.

---

## 4. 의존 관계

```
UI ──► Core                         SpellCastHudView, VoiceSettingsView ··► SpellCastChannel, IVoiceSettingsPort
Gameplay ──► Core, VoxelMagic.Voice SpellCaster ──► SpellJudge, SpellCastGate, ActiveSpellEffects (Core)
                                    VoiceSpellService ──► VoiceSpellInputSource, SttEngineFactory (Voice)
                                    JamoSimilarityAdapter : IPhraseSimilarity ──► JamoSimilarityMatcher (Voice)
VoxelMagic.Voice ──► InputSystem, UGUI, com.whisper.unity   (게임 어셈블리를 모름)
Core ──► (없음)
```

- 상속 깊이: `ISpeechToText → SpeechToTextEngineBase → WhisperStt`(2단계, 모듈 그대로). 게임 쪽 새 클래스는 인터페이스 구현만(`ISpellEffect`, `IPushToTalkSource`, `IFishSpeedModifier`, `IPhraseSimilarity`) — 상속 없음.
- 싱글턴 대신 `VoiceSpellService` 하나만 씬 사이 유지(기존 치트 오브젝트와 같은 방식). 나머지는 `IGameContextBinder.Bind`로 연결.

---

## 5. 설치·저장소 (모두 승인 후)

| 작업 | 내용 | 기록 |
|---|---|---|
| 패키지 | `Packages/manifest.json`에 `com.whisper.unity` 1.4.0 (Git 태그 고정, 프로토타입과 같은 줄) | SETUP.md · CHANGELOG.md |
| 모듈 복사 | 프로토타입 `Assets/VoiceSTT/` → 게임 `Assets/VoiceSTT/` (2-1 표 범위) | 〃 |
| 모델 | `ggml-small-q5_1.bin`(190MB)을 **다운로드 없이 프로토타입 폴더에서 복사** → `Assets/StreamingAssets/VoiceSTT/`, SHA-256 확인 | 〃 + 받는 명령 |
| `.gitignore` | `/[Aa]ssets/[Ss]treaming[Aa]ssets/VoiceSTT/*.bin` 와 `.bin.meta` 두 줄 | 〃 |
| 실행 라이브러리(~80MB) | 패키지라 `Library/PackageCache`에만 생기고 저장소에 안 들어감 → 따로 제외할 필요 없음 | 〃 |
| 프로젝트 설정 | 바꾸지 않음 (Input 처리 Both 그대로, unsafe 코드는 패키지 asmdef 자체 설정) | — |
| 입력 에셋 | `GameControls.inputactions`에 액션 추가, 복도 V 이동 (Assets/_Project 안이라 설정 변경 아님) | CHANGELOG |

---

## 6. 제작 순서 (단계마다 플레이 확인 · 보고 · 확인 받기)

**A. 테스트 화면 씬 (먼저, 여기까지 하고 확인 받기)**
1. **설치**: 패키지 · 모듈 복사(Runtime·Debug·Editor·Tests) · 모델 복사 · gitignore → 컴파일 에러 0, 모듈 테스트 통과, `git status`에 모델 없음 확인
2. **테스트 씬**: `Scenes/Tools/VoiceSttTest.unity` 생성, 게임용 설정 에셋(주문 3개, V 키) 연결, 예열 추가 → 플레이 모드에서 V로 세 주문을 말해 결과·시간·GPU 표시 확인, 첫 시도 속도 확인

**B. 실제 플레이 씬 적용 (A 확인 뒤)**

3. **Core 규칙**: 주문 데이터 · 판정 · 배운 목록 · 게이트 · 효과 시간 · 세이브 v3 + EditMode 테스트(가장 가까운 주문, 0.75 경계, 안 배움, 허용 안 됨, 시계 멈춤 시 시간 안 줄기, 재시전 갱신, 하루 변경 종료)
4. **음성 연결**: VoiceSpellService · V 입력 · 예열 · 시전 HUD(임시) · 복도 V 보기 전환 삭제 → 플레이: 말하면 판정 결과가 HUD에 뜸 (효과 없이)
5. **연출**: Lite Magic Pack 클립 가져오기 · 시전 동작 3구간 · 지팡이 빛
6. **효과**: 빛나라(3D/복도) → 느려져라(낚시 배율 수정 포함) → 숨어라(새 3D 외곽선 셰이더)
7. **설정·대체 입력**: 음성 켬/끔, 마이크 선택 저장, F1~F3 임시 시전, 마이크 없음 안내, 치트(주문 배우기·허용 목록)
8. **완료 기준 점검**(과외 항목 제외)과 실제 음성 테스트 → 최종 보고(기획서 12장 양식)

**C. 다음 작업**: Creature_Cave 씬에서 과외 따라 말하기 (`SpellLessonRunner`)

---

## 7. 결정 사항 (2026-12-11 사용자 답)

| # | 질문 | 결정 |
|---|---|---|
| 1 | 복도 V 충돌 | 캐릭터 보기 전환(테스트용)은 **기능째 삭제**. 현재 캐릭터 표시 유지 (3-10) |
| 2 | 시전 애니메이션 | Downloads `Lite Magic Pack`에서 **80프레임쯤 오른손을 뻗는 클립** 사용 (3-6) |
| 3 | 숨어라 외곽선 | 같은 속성·느낌의 **3D용 셰이더 새로 만들기** (3-7) |
| 4 | 설치·테스트 화면 | 설치 진행. **테스트 화면도 가져와 별도 씬**으로. 플레이 씬에는 테스트 화면을 뺀 기능만. **테스트 씬을 먼저** 만들고, 플레이 씬 적용은 그 뒤 (6장 A → B) |
| 5 | 임시 시전 키 | **F1~F3**. 디버그 키는 `Docs/DEBUG_KEYS.md`에 정리함. 뒷산 F1·F3 충돌 처리는 결정 필요 (3-8) |
| 6 | 과외 | 이번엔 **치트로 배우기만**. 과외는 다음에 Creature_Cave 씬에서 |

뒷산 디버그 키 F1·F3 충돌 → **뒷산 디버그 키와 안내 UI 삭제** (사용자 결정, 3-8).

## 8. [미정] 항목의 기본 처리 (최종 보고에 다시 모음)

| 기획서 [미정] | 이번 기본 동작 |
|---|---|
| 꾹 누르기 / 한 번 눌러 전환 | 둘 다 구현, 기본 꾹 누르기, 설정에서 선택 |
| 지속 효과의 맵 이동·하루 변경 | 맵 이동 유지, 하루 바뀌면 종료 |
| 안 배운 주문 별도 문구 | 실패와 같은 표시 (문구 키만 따로 둬서 나중에 바꾸기 쉽게) |
| 이벤트 비허용 처리 | 실패 + "지금은 쓸 수 없는 주문" (3-3 제안) |
| 추가 시각 효과 | 지팡이 빛 + 느려져라 파동 정도만. 단계별 효과는 넣지 않음 |
| 저사양 PC | 자동 전환 없음. GPU를 못 찾으면 whisper가 CPU로 동작(small은 1~2초) — 보고에 기록 |
| 숨어라 쓰임, 마력, NPC 반응 | 만들지 않음 |

---

## 9. 게임 적용 설계 (B단계, 2026-12-15)

> 근거: `VOICE_SPELL_SPEC.md` 0장 "작업 단계와 범위"(4~8장 적용), `SPELLDRAWING_SPEC.md`(B단계가 같은 기반을 씀), `TUTORING_SPEC.md`(과외는 이번 범위 밖, 쓸 입구만)
> 2~6장의 B단계 계획을 바탕으로, **음성 전용이던 부분을 주문 공통으로** 고쳤다. 이미 정한 것(7장: 복도 V 삭제, Lite Magic Pack 클립, 새 3D 외곽선 셰이더, F1~F3, 치트로만 배우기)은 그대로다.

### 9-1. 현재 상태 다시 확인 (2026-12-15 코드 기준)

| 항목 | 상태 | 이번 설계에 주는 영향 |
|---|---|---|
| 음성 A단계 | `Assets/VoiceSTT/` 복사, 예열 구현(첫 변환 2886 → 240 ms), `Data/Spells/VoiceSttSettings.asset`, 테스트 씬 `Scenes/Tools/VoiceSttTest.unity`. EditMode 242개 통과 | 엔진·입력 연결은 그대로 쓴다. 실제 마이크 확인은 사용자 몫으로 남아 있음 |
| 마법진 A단계 | `Assets/SpellDrawing/` 이식 (`SpellJudge`·`DrawingSession`·`SpellTemplate`, 도안 `spell_find`·`firework_heart_demo`) | **모듈에도 `SpellJudge`가 있다** → Core 판정 클래스는 이름을 다르게 (`SpellCastJudge`) |
| 주문 관련 게임 코드 | 없음 (`Core/Spells/` 없음, `CharacterActionId`는 낚시·물주기 6개뿐) | 전부 새로 만든다 |
| 시간 정지 | `TimePause`(원인별), 화면 `ScreenStack`(대사창 = 시계 정지 + `BlocksGameplay`), `GameClock.IsHeld`·`AbsoluteMinute` | 차단 규칙·지속 시간 계산에 그대로 씀 |
| 씬 사이 유지 | `PlayerProgress`(인벤토리·점수·시계·하루) / 씬마다 새로: `GameContext`(화면·대사·낚시) | **배운 주문·걸린 효과는 Progress, 차단 판정·HUD 창구는 GameContext**로 나눈다 (2-2의 `SpellState` 한 덩어리안을 고침) |
| 크리처 | `CreatureNpc` 메뉴 "과외 받기" → "과외는 다음에 하자." 고정 | 이번엔 그대로. 과외 작업이 여기를 고친다 |
| 낚시 | `FishMotion`이 배율을 생성 때 한 번만 받음 | 3-5대로 매 틱 읽게 고침 |
| 입력 | Gameplay 맵에 V·F1~F3 없음, SideScroll 맵 V = `ToggleCharacterView`, C = `ToggleCameraFollow` | V 추가·복도 V 삭제는 이번, C 정리는 마법진 B단계 |
| 세이브 | `SaveData` v2 | v3: `LearnedSpellIds` |
| 시전 클립 | `Lite Magic Pack`이 아직 Downloads에만 있음 (`Standing 1H Magic Attack 01.fbx` 등 14개) | 복사 전에 확인 받음 |

### 9-2. 한눈에 보기

```
                 ┌──────────── 입력 (Gameplay, 입력마다 하나) ────────────┐
                 │ VoiceSpellInput (V, 이번)   DrawingSpellInput (C, 마법진 B)   F1~F3 임시 키 (음성 끔)   과외(나중) │
                 └───────┬───────────────────────────┬───────────────────────────┘
       후보 점수 목록 만들기 │ (음성: 자모 유사도 / 마법진: 도안 유사도)
                         ▼
[Core 공통]  SpellCastGate ── "지금 시작해도 되나?" (씬마다, GameContext)
             SpellCastJudge ─ 후보 중 1등 → 기준값 → 배움 → 이벤트 허용  → SpellAttempt
             SpellBook (씬 사이 유지, PlayerProgress)
               ├─ LearnedSpells      배운 주문 id (세이브 v3)
               └─ ActiveSpellEffects 지속 효과, 게임 절대 분 기준
             SpellCastChannel ── HUD가 읽는 상태 (듣는 중·인식 중·성공·실패·안내)
                         │
                         ▼
[Gameplay]   SpellCaster ── 흐름 지휘: 시작 → 판정 → 효과 → 연출 (입력 종류와 무관)
             SpellCastPresenter ─ 손 올리기·유지·발사·내리기, 지팡이 빛 (음성·마법진 공용)
             SpellEffectSet ─ ISpellEffect: Glow · Slow · Hide (이번) / Reveal · Firework (마법진 B)
[UI]         SpellCastHudView, VoiceSettingsView ──► Core 채널·포트만 앎
[DebugTools] SpellCheats ── 배우기·잊기·허용 목록·강제 시전·남은 시간
```

### 9-3. 공통 기반 (Core, `Core/Spells/`) — 음성·마법진·과외가 함께 씀

| 이름 | 종류 | 역할 | 마법진·과외가 쓰는 방식 |
|---|---|---|---|
| `SpellDefinition` | SO | `Id`, `DisplayName`, `InputKind`(Voice/MagicCircle), `Phrase`(음성 목표 글자), `TemplateId`(마법진 도안 id 문자열 — Core는 SpellDrawing을 모름), `FreeDraw`(불꽃처럼 판정 없는 자유 그리기), `EverydayCastable`(일상 루프에서 시전 가능, 불꽃 = false), `EffectKind`, `DurationMinutes`(0이면 일회성), `EndingSoonMinutes`, `Magnitude`, `Range`, `LearnDay`, `Icon` | 마법진 B는 `TemplateId`로 도안을 찾고, 과외는 `Phrase`·`TemplateId`를 가이드로 씀 |
| `SpellEffectKind` | enum | `Glow`, `Slow`, `Hide`, `Reveal`, `Firework` | Reveal·Firework는 마법진 B가 효과를 만든다 |
| `SpellInputKind` | enum (Core) | `Voice`, `MagicCircle`, `Hotkey`, `Cheat` | 기록·HUD 문구 구분. 모듈의 같은 이름 enum과는 어댑터에서 바꿈 |
| `SpellCatalog` | SO | 주문 전체 목록. `ByInput(kind)`, `Find(id)`. **이번엔 음성 주문 3개만 넣는다** | 마법진 작업이 자기 주문을 같은 목록에 추가 (기획서: "한 목록에서 다룸") |
| `SpellConfig` | SO | 기준값 0.75(입력별로 따로 둘 수 있게 `VoiceThreshold`·`CircleThreshold`), 1·2등 최소 점수 차(기본 0 = 끔, 마법진 분류용), 결과 표시 시간, 기본 허용 목록, 기록 켜기 | 마법진 B는 `CircleThreshold`·점수 차만 조정 |
| `SpellAllowList` | SO | 이벤트별 허용 주문 id 목록 (이번엔 `Allow_Duel` = 느려져라, `Allow_Race`·`Allow_Festival` = 비어 있음. 보스전 목록은 마법진 작업에서) | 음성·마법진이 **같은 에셋**을 씀 |
| `SpellCandidate` | 구조체 | `(SpellDefinition spell, float similarity)` | 입력마다 이 목록만 만들어 넘김 |
| `SpellCastRequest` | 구조체 | 후보 목록, 입력 종류, 받아쓴 글자(음성) 또는 요약(마법진), `RequireLearned`(기본 true), `ThresholdOverride` | **과외: 후보 = 그날 주문 하나, `RequireLearned = false`** |
| `SpellCastJudge` | 클래스 | 1등 고르기 → 기준값 → 1·2등 점수 차 → 배움 → 허용 순서로 검사 → `SpellAttempt` | 그대로 |
| `SpellAttempt` | 불변 클래스 | `InputKind`, `Transcript`, `Best`, `Similarity`(0~1, 시험이 읽음), `Candidates`(전체 점수), `Outcome` | 시험·디버그 표시가 읽음 |
| `SpellCastOutcome` | enum | `Success`, `LowSimilarity`, `Ambiguous`, `NotLearned`, `NotAllowed`, `NoInput`(무음·빈 그림), `Timeout`, `EngineError`, `Cancelled` | Esc 취소 = `Cancelled`(표시 없음) |
| `LearnedSpells` | 클래스 | id 집합. `Learn`·`Forget`·`Clear`·`Has`, `ToIds()`·`Restore(ids)`, 이벤트 `Learned`·`Forgotten` | 과외가 `Learn` 호출, "배웠다" 알림은 `Learned` 이벤트로 |
| `ActiveSpellEffects` | 클래스 | 끝나는 시각을 `Clock.AbsoluteMinute` 기준으로 저장, `TimeChanged`마다 검사 → 시계 멈추면 같이 멈추고 배속이면 같이 빨라짐. 같은 주문 재시전 = 끝 시각만 새로. `DayStarted`에 모두 종료. 이벤트 `Started/Refreshed/EndingSoon/Ended`, `IsActive`, `RemainingMinutes` | 찾아라가 그대로 씀. 일회성(`DurationMinutes = 0`)은 들어오지 않음 |
| `SpellBook` | 클래스 | `Learned` + `Effects` 묶음. `PlayerProgress.Spells`로 씬 사이 유지 | — |
| `SpellCastGate` | 클래스 (씬마다) | `CanBegin(SpellInputKind, out BlockReason)`. 막는 조건: 시계 멈춤(`Clock.IsHeld`·`Pause.IsClockPaused`), 열린 화면(`Screens.HasAny`), 대사 중, 씬 이동 중, **다른 시전이 진행 중**(`IsCasting`). 입력별 추가: 마법진은 낚시 중(`Fishing.IsBusy`)도 막음, 음성은 낚시 중 허용. 시전 시작·끝 `BeginCast(kind)`/`EndCast()`. **예외** `Allow(cause, GateBypass)` / `Release(cause)` — 과외·시험·보스전이 시계 멈춤·대사창 조건을 건너뛰게 함. **허용 목록** `PushAllowList(cause, list)` / `PopAllowList(cause)` (여러 원인 중 가장 최근 것) | 마법진 B: 그리기 화면 동안 `IsCasting` → V 자동 차단. 과외: 대사창 안에서 `Allow(Lesson)` |
| `SpellCastChannel` | 클래스 (씬마다) | `State`(Idle/Listening/Recognizing/Drawing/Succeeded/Failed), `InputLevel`, `LastAttempt`, `Notice`(마이크 없음·음성 꺼짐·준비 중·쓸 수 없는 주문), 이벤트 | 마법진 B는 `Drawing` 상태만 추가로 씀 |
| `IPhraseSimilarity` | 인터페이스 | 음성용 유사도 다리 (Gameplay가 VoiceSTT `JamoSimilarityMatcher`로 구현) | 마법진은 자기 어댑터가 점수를 계산해 후보만 넘김 |
| `ISlowable`, `SlowSpellFishModifier` | 인터페이스·클래스 | 3-5와 같음 | — |
| `IVoiceSettingsPort` | 인터페이스 | UI가 마이크 목록·켬/끔·장치 선택을 부르는 다리 (2-4와 같음) | 과외의 "음성 끔이면 설명만" 판단에 `IsVoiceEnabled` 사용 |

- `GameContext`에 `SpellGate`·`SpellChannel`(씬마다)과 `Spells => Progress.Spells`를 추가한다. `PlayerProgress`에 `SpellBook Spells`.
- 차단 판정의 이유(`BlockReason`)를 enum으로 돌려줘 디버그 표시에 띄운다 (왜 V가 안 먹는지 바로 보이게).
- 도구 씬처럼 시계가 없는 씬(`Clock == null`): **[제안] 시계 조건만 건너뛰고** 나머지는 그대로 검사한다.

### 9-4. Gameplay (`Gameplay/Spells/`)

| 이름 | 역할 | 2장과 달라진 점 |
|---|---|---|
| `SpellCaster` | 시전 지휘자 (`IGameContextBinder`). 입력과 무관한 공개 메서드: `TryBegin(kind)` → `Resolve(SpellCastRequest)` → 효과·연출 / `Cancel()`. 결과 처리 = `ActiveSpellEffects` 또는 일회성 효과 호출 + `SpellCastPresenter` + 채널 | 음성 흐름을 `VoiceSpellInput`으로 떼어 냄 |
| `VoiceSpellInput` | V 누름/뗌(`InputActionPushToTalk`) → `SpellCaster.TryBegin(Voice)` → 받아쓴 글자 → 음성 주문 3개 전체로 후보 목록 → `Resolve`. 듣기 도중 차단 조건이 생기면 취소 | 새로 나눔 |
| `VoiceSpellService` | 엔진 호스트 (2-3과 같음: 씬 사이 유지, 예열, 마이크·켬/끔, `IVoiceSettingsPort` 구현) | 같음 |
| `InputActionPushToTalk` | `CastSpell` 액션 → `IPushToTalkSource`. 꾹 누르기 / 한 번 눌러 전환 | 같음 |
| `HotkeySpellInput` | 음성 끔일 때 F1~F3 → 후보 = 그 주문 하나(유사도 1) → 같은 판정 (배움·허용 검사 그대로) | `SpellFallbackKeys`에서 이름만 바꿈 |
| `SpellCastPresenter` | 캐릭터 연출 공용: `Prepare(holdPose)`(음성 = 손 올려 유지, 마법진 = 그리기 자세 유지) → `Release(spell)`(뒷부분 + 지팡이 빛) / `Lower()`. 지팡이를 안 들었으면 시전 동안만 꺼냄 | 3-6을 한 클래스로 묶어 마법진이 그대로 씀 |
| `ISpellEffect` / `SpellEffectSet` | 2-3과 같음. `Kind`로 찾음, 새 씬 플레이어가 남은 효과를 다시 켬 | 일회성 효과용 `Play(spell, SpellAttempt)` 추가 (불꽃이 그린 선을 받음) |
| `GlowSpellEffect`·`SlowSpellEffect`·`HideSpellEffect` | 2-3·3-7과 같음 | 같음 |
| `WandGlow` | 지팡이 끝 빛 | 같음 |
| `JamoSimilarityAdapter` | `IPhraseSimilarity` 구현 | 같음 |
| `SpellAttemptLogger` | 개발 빌드·에디터에서만 시도마다 jsonl 한 줄 (3-9) | 입력 종류 칸 추가 (마법진도 씀) |
| `VoiceSpellPrefs` | 음성 켬/끔·마이크·누르기 방식 `PlayerPrefs` | 같음 |

### 9-5. UI · 치트

- `SpellCastHudView`(UI): 2-4와 같음. 채널 상태 `Drawing`이면 숨김(마법진 화면이 대신 보임). 문구는 `Texts_ko.asset`, 도트 TMP.
- `VoiceSettingsView`(UI): ~~2-4 기본안 (b) 별도 작은 창~~ → **책의 환경 설정 탭에 바로 넣는다** (사용자 결정 2026-12-15, VoiceSTT 테스트 화면처럼 입력 장치 선택). 마이크 선택은 `SettingsBookPage`로 먼저 만듦, 음성 켬/끔·누르기 방식은 B6에서 같은 페이지에.
- `SpellCheats`(DebugTools, `CheatHub`에 등록): **음성 주문 전부 배우기 / 하나씩 배우기·잊기 / 모두 잊기**, 허용 목록 켜기(대결·없음), **강제 시전**(마이크 없이 효과 확인, 배움·허용 검사 건너뜀), 남은 효과 시간·마지막 판정(후보별 점수) 표시. 치트 목록은 카탈로그에서 읽으므로, 마법진 작업이 주문을 추가하면 자동으로 함께 보인다.

### 9-6. 과외·마법진에 남겨 두는 입구 (이번엔 만들지 않음)

| 다음 작업 | 이번에 만드는 입구 | 다음 작업이 할 일 |
|---|---|---|
| 과외 — 음성 | `SpellCastGate.Allow(cause)`, `SpellCastRequest.RequireLearned=false` + 후보 하나, `LearnedSpells.Learn`·`Learned` 이벤트, 채널 상태·실패 문구 재사용, `IVoiceSettingsPort.IsVoiceEnabled` | V 없이 듣는 **음성 감지**(새로 만듦), 대화 흐름, 진도·성공 횟수, 점수 |
| 과외 — 마법진 | 위와 같음 | 가이드 방식·판정 방식을 바꿔 그리기 화면 열기 (마법진 B의 입구) |
| 마법진 B | 주문 데이터(`TemplateId`·`FreeDraw`·`EverydayCastable`), `SpellCastJudge`의 점수 차 규칙, 차단 규칙(낚시 중 막음, `IsCasting`), 허용 목록, `SpellCastPresenter`, `ISpellEffect.Play`, 로거 | `DrawingSpellInput`(C), 도안 분류 점수 계산, 바닥 마법진, 찾아라·불꽃 효과, 복도 C 정리 |
| 시험 | `SpellAttempt.Similarity`·`Candidates` 공개 | 시험 본편 |

### 9-7. 데이터 에셋 (`Assets/_Project/Data/Spells/`)

2-5와 같고 다음만 바뀐다.
- **마법진 주문(찾아라·불꽃) 에셋은 만들지 않는다** (사용자 결정 2026-12-15: 마법진은 별도 지침으로). `SpellDefinition`의 마법진용 칸(`TemplateId`·`FreeDraw`·`EverydayCastable`)과 `Reveal`·`Firework` 효과 이름만 자리로 둔다.
- `Allow_Race.asset`·`Allow_Festival.asset`(비어 있음)을 `Allow_Duel`과 함께 만든다.
- `SpellConfig.asset`: `VoiceThreshold 0.75`, `CircleThreshold 0.75`, 점수 차 0(끔), 결과 표시 2.5초, 시전 응답 제한 8초.

### 9-8. 제작 순서 (단계마다 플레이 확인 · 보고 · 확인 받기)

| 단계 | 내용 | 확인 |
|---|---|---|
| B1. Core 공통 기반 | 9-3 전부 + 세이브 v3 + `PlayerProgress`·`GameContext` 연결 + `FishMotion` 매 틱 배율 | EditMode: 1등 고르기, 0.75 경계, 점수 차, 안 배움, 허용 안 됨, 과외 요청(안 배워도 통과), 차단 이유별, 예외 토큰, 시계 멈춤 시 시간 안 줄기, 재시전 갱신, 하루 변경 종료, 세이브 v2→v3 읽기 |
| B2. 치트·HUD 뼈대 | `SpellCheats`, `SpellCaster`, `SpellCastHudView`(임시), 강제 시전 | 치트로 배우기·잊기, 강제 시전 → HUD 결과 표시 (효과 없이) |
| B3. 음성 연결 | `VoiceSpellService`·`VoiceSpellInput`·V 액션·복도 V(`ToggleCharacterView`) 기능 삭제·예열 | 플레이: V로 말하면 판정 결과가 HUD에 뜸. 책·게시판·대화 중 V 무반응 (사용자 마이크 확인) |
| B4. 연출 | Lite Magic Pack 클립 복사(먼저 확인) → 3구간 → `SpellCastPresenter`·지팡이 빛 | 3D·복도에서 올림·유지·발사·내리기 |
| B5. 효과 | 빛나라(3D·복도) → 느려져라(낚시) → 숨어라(새 셰이더, 유리와 그려지는 순서) | 완료 기준 1~3, 6 |
| B6. 설정·대체 입력 | 음성 켬/끔·마이크 저장·F1~F3·마이크 없음 안내·허용 목록 치트 | 완료 기준 7~9 |
| B7. 점검·보고 | 완료 기준 전체(과외 제외), 실제 음성 테스트, `SETUP`·`CHANGELOG`·`DEBUG_KEYS` 갱신 | 기획서 12장 양식 |

### 9-9. 질문과 답 (2026-12-15, 모두 답 받음)

| # | 질문 | 답 |
|---|---|---|
| 1 | **일상 플레이에서** V를 누르고 있는 동안(듣는 중·인식 중) 다른 행동을 막을지 | **모두 막음** (사용자 결정): 듣는 중·인식 중·발사 동작이 끝날 때까지 이동·달리기·E 상호작용·퀵슬롯 바꾸기·낚시 던지기 불가. 걷던 중에 V를 누르면 그 자리에 멈추고 시전 동작 시작. 구현: `SpellCastGate.IsCasting` 동안 `PlayerMover`·`SideScrollCharacter`·상호작용·퀵슬롯 입력을 무시 |
| 2 | 마법진 주문을 이번에 함께 넣을지 | **넣지 않음.** 마법진은 별도 지침으로 만든다. 공통 기반에는 칸·자리만 둔다 (9-3, 9-7) |
| 3 | 배운 주문을 저장 파일에 남길지 | **남김** (사용자 결정): `SaveData` v3에 배운 주문 id 목록, v2 파일은 빈 목록으로 읽음. 걸린 효과는 저장하지 않음 |
| 4 | 이벤트 허용 목록에 없는 주문 | **기본안 확정**: 실패 + "지금은 쓸 수 없는 주문" |

과외 작업에 넘길 메모 (사용자 설명, 2026-12-15): 과외를 시작하면 Creature_Cave의 **책상을 사이에 두고 크리처와 주인공이 방석에 앉는다.** 이동·퀵슬롯 조작은 모두 불가하고 과외 UI만 띄운다. → 과외 중 차단은 과외 장면이 직접 맡고, 음성 쪽은 9-6의 예외 입구만 제공한다.

### 9-10. [미정] 항목 기본 처리
8장 표 그대로. 추가: 시계가 없는 씬에서는 시계 조건만 건너뜀(9-3), 마법진 분류의 1·2등 점수 차 규칙은 자리만 두고 꺼 둠(마법진 B에서 점수표 보고 결정).

### 9-11. 제작 현황과 다음 대화 인수인계 (2026-12-15)

**된 것** (자세한 내용은 `CHANGELOG.md` 2026-12-15 항목들)
- B1 Core 공통 기반(`Core/Spells/`, 세이브 v3 배운 주문), B2 `SpellCaster`·임시 HUD `HUD_SpellCast`·치트 "주문" 탭·데이터 에셋, B3 V 누르고 말하기(`VoiceSpellService`·`VoiceSpellInput`), 시전 중 이동·E·퀵슬롯 막기, 복도 2D/3D 보기 전환 삭제.
- 계획에 없던 것: 책 **환경 설정 탭에 마이크 드롭다운**(`UI/Book/SettingsBookPage`, 사용자 요청 — `VoiceSettingsView`의 위치를 별도 창 → 책 환경 설정 탭으로 바꿈). 디버그 정보 표시는 처음엔 꺼짐. 창 크기가 바뀌면 책을 다시 가운데로.
- 원인이었던 것: 마이크를 지정하지 않으면 Unity 기본 장치(목록 첫 번째 = 노트북 내장 마이크)로 녹음돼 인식이 나빴다. 사용자 헤드셋 = `마이크 (HyperX Cloud III Wireless)`.

**지금 상태 (2026-12-15 끝)**: B1~B4·B6·B7 완료(9-12~9-15). 음성 주문에 남은 일은 **B5 효과(밤 조명·경비원 뒤)**와 B7 실제 음성 테스트 결과 채우기뿐.

**남은 단계** (9-8 순서 그대로, 단계마다 플레이 확인 · 보고 · 확인 받기) — 아래 표는 처음 계획 기록
| 단계 | 할 일 | 주의 |
|---|---|---|
| B4. 연출 | `C:\Users\reo36\Downloads\Lite Magic Pack`의 시전 클립을 `Assets/_Project/Art/Animations/Magic/`로 복사 (**복사 전에 사용자 확인**), 올림·유지·발사 3구간(프레임 값은 데이터), `CharacterActionId` SpellRaise/Release/Lower, `SpellCastPresenter`(시전 동안 지팡이 꺼냄), `WandGlow` | 3-6. 전신 동작, 복도 `CharacterStateMachine`도 같은 Id |
| B5. 효과 | `ISpellEffect`·`SpellEffectSet`, 빛나라(3D 머리 점광원 / 복도 가산 스프라이트), 느려져라(낚시는 이미 연결됨 — `SlowSpellFishModifier`, 연출·`ISlowable` 자리), 숨어라(새 셰이더 `Shaders/CharacterHiddenOutline.shader`, 끝나 감 깜빡임, 복도 유리와 그리는 순서 확인) | 3-5·3-7. 효과 상태는 이미 `ActiveSpellEffects`에서 돌고 있음(보이는 것만 없음) |
| B6. 설정·대체 입력 | 환경 설정 탭에 음성 켬/끔·누르기 방식(꾹/전환) 추가 (`IVoiceSettingsPort`는 이미 구현), F1~F3 `HotkeySpellInput`(음성 끔일 때만), 마이크 없음 안내 확인 | 3-8. 허용 목록 치트는 B2에서 이미 있음 |
| B7. 점검·보고 | 완료 기준 전체(과외 제외), 실제 음성 테스트, `SpellAttemptLogger`(개발 빌드·에디터만 시도마다 jsonl, 3-9 — 아직 안 만듦), `SETUP`·`CHANGELOG`·`DEBUG_KEYS` 갱신 | 기획서 12장 양식 |

**사용자 결정 (2026-12-15 추가)**
- **B5 효과(빛나라·느려져라 연출·숨어라)는 미룬다**: 밤 시간대의 보이는 차이(조명 등, 타이머에는 이미 있음)와 경비원이 생긴 뒤에 넣는다. 그 전에 B6·B7을 먼저.
- 복도에서도 모든 주문을 쓸 수 있게 한다 (효과가 닿을 대상이 없는 주문도 시전·성공은 된다). 연결 방법은 **(가) 복도에 기존 게임 시스템을 그대로** — 다른 씬처럼 치트도 (설계 9-12).
- 안 배운 주문은 지금처럼 일반 실패와 같은 문구.
- 시전 클립은 사용자가 `Assets/_Project/Animations/Magic/Lite Magic Pack/`에 직접 넣음 (Animations 폴더는 Art로 옮기지 않음 — 다른 브랜치와 충돌).

**정해야 할 것**
- **복도에서 주문을 쓰는 방법**: 복도 씬에는 `GameBootstrap`·`GameContext`가 없어 시전할 곳이 없다. (가) 복도에 기존 부트스트랩·UI 루트를 넣기 (나) 복도 전용 가벼운 시전 연결 (다) 이번엔 복도 빼기 — 사용자 답 대기. SideScroll 맵에 `CastSpell`(V) 액션만 있음. B5 빛나라 복도 효과 전에 정해야 함.
- 안 배운 주문 실패 문구: 지금은 일반 실패와 같은 "실패 · V로 다시 말하기"(`ui.spell.notLearned`). 따로 알릴지 사용자에게 제안해 둠.

**작업할 때 알아 둘 것**
- 에디터가 다른 창 뒤에 있으면 플레이 모드 프레임이 멈춘다(Run In Background 꺼짐). MCP로 확인할 때는 `EditorApplication.isPaused = true` + `Step()`으로 프레임을 넘긴다. 끝나면 `isPaused = false`.
- **사용자가 플레이 중일 때 컴파일하지 않는다** (플레이 중 다시 불러오기로 에러가 쌓임). 컴파일 전에 `EditorApplication.isPlaying` 확인.
- 주문을 성공시키려면 치트 "주문" 탭 → 전부 배우기(배운 주문 없으면 NotLearned), 2일째 이후(1일째는 시계 멈춤이라 V 무반응).
- 책 프리팹을 `VoxelMagic/UI/화면 만들기/책`으로 다시 만들면 UI 임포트 규칙이 아이콘 .meta를 바꾼다 → 이번 작업과 무관하면 되돌린다.

### 9-12. 복도에 게임 시스템 넣기 (2026-12-15 제작 완료 — 키 직접 누르기 확인은 사용자)

**지금 복도**: `CorridorBootstrap`(복도 전용 `SideScrollContext`: 픽셀·카메라·밤 토글, 안내)만 있고 `GameBootstrap`·`UI_Root`·`VoiceSpellService`가 없다. 씬 이동(`SceneTransition`, 포털 2개, 치트 스폰 지점)은 이미 있다. 치트 패널은 저절로 생기지만 `GameBootstrap`을 못 찾아 대상(인벤토리·주문 등)이 비어 있다.

**하는 일**
| 무엇 | 어떻게 |
|---|---|
| 게임 부트스트랩 | 복도 씬에 `_Bootstrap`에 `GameBootstrap`을 함께 붙임(다른 씬과 같은 설정 에셋). 3D 전용인 `_playerInteractor`는 **없어도 되게**(null이면 건너뜀). 두 부트스트랩은 서로 모름 |
| UI | `UI_Root` 프리팹을 넣음(HUD·책·퀵슬롯·시전 HUD·의뢰 목록 전부). 복도 자체 `HUD Canvas`(안내 문구·E 안내)는 그대로. 조작 안내는 `ControlsHintView`의 씬 문구 칸에 복도 조작을 넣고, 복도 자체 안내(`SideScrollHintView`)와 겹치면 하나로 합침 |
| 입력 | 새 일반 클래스 `GameplayKeyRouter`(Gameplay): 퀵슬롯 1~5·Q 의뢰 목록·Esc·Space·화면 위아래 이동을 한 액션 맵에 연결. `GameInputReader`는 이걸 쓰게 옮기고(동작 같음), `SideScrollInputReader`도 `IGameContextBinder`가 되어 같은 걸 씀. 입력 파일 SideScroll 맵에 Slot1~5·ToggleTracker(Q)·Cancel(Esc)·Submit(Space)·Navigate(W/S·↑/↓) 추가. 겹치는 키 없음(P·C·N·V·E·A/D는 그대로) |
| 이동 막기 | 화면이 열렸거나·시전 중·씬 이동 중이면 `SideScrollInputReader.Read()`가 움직임 없음을 돌려 줌(3D와 같은 규칙). E도 같은 조건에서 무시 |
| 주문 | 새 인터페이스 `ISpellCastInput`(V 누름·뗌 이벤트)을 두 입력 리더가 구현. `VoiceSpellInput._input` 타입을 `GameInputReader` → 이 인터페이스로(기존 씬 연결은 그대로 유지됨). 복도 캐릭터에 `SpellCaster`·`VoiceSpellInput`, 씬에 `VoiceSpellService`. `SpellSetupTools`의 "시전 연결" 메뉴가 복도 씬도 처리 |
| 상호작용 | `SideScrollInteractor`가 포털 등에 넘기는 상호작용 정보에 `GameContext`를 넣음(지금은 null) |
| 치트 | `GameBootstrap`이 생기므로 다른 씬과 같은 치트 패널이 그대로 동작(인벤토리·시계·주문·의뢰…). **복도 개발 패널(픽셀 P·카메라 따라가기 C·밤 N·캐릭터 상태 표시)은 화면에서 없애고 치트 패널 "복도" 탭으로 옮김** (사용자 결정). P·C·N 키는 그대로. 복도가 아닌 씬에서는 탭이 비어 있음 |

**바뀌는 것 (알아 둘 점)**
- 게임 시계 구동기가 `GameBootstrap`에 붙어 있으므로 **복도에서도 시간이 흐른다**(지금은 복도에서 멈춤). 책을 열면 다른 씬처럼 멈춤.
- 저장: 복도에서도 씬 이동·종료 때 진행 상태가 저장된다(다른 씬과 같음).

**제작 메모**: 부트스트랩 설정은 `FarmPond`의 것을 복사(Creature_Cave·BackMountain 부트스트랩은 정의 목록 `_catalog`가 비어 있음 — 이전부터, 저장 경고의 원인). 조작법은 `UI_Root`가 아니라 복도 `HUD Canvas`의 `ControlsHint`(다른 씬도 UI_Root 밖에 있음). 도구: 메뉴 `VoxelMagic/복도/게임 시스템 연결`(`CorridorGameSetup`), 복도 씬 다시 만들기도 끝에 이걸 부름.

**만들지 않는 것**: 시전 동작·지팡이(B4에서 복도 `CharacterStateMachine`에 같은 Id로), 주문 효과(B5), 복도에서의 아이템 사용.

**확인 방법**: 복도 플레이 → HUD·퀵슬롯·책·Esc·Q 동작, 치트 패널 대상 채워짐, V 시전(치트로 배운 뒤 성공 판정), 시전·책 열림 중 이동 막힘, 포털로 텃밭·뒷산 오가며 인벤토리·시각 유지, 다른 4개 씬 회귀 없음, EditMode 테스트.

### 9-13. B4 시전 연출 설계 (2026-12-15 제작 완료 — 실제 V 누르기 확인은 사용자)

**지금 구조 (확인한 것)**
- 3D 플레이어와 복도 캐릭터 둘 다 같은 `Student_Chibi_v2.overrideController`(공용 `CharacterBase.controller`)를 쓴다 → 시전 상태를 공용 Controller에 한 번 넣으면 두 곳 모두 된다.
- 동작 추가 방식이 이미 있다: `ClipImportPlan`(파일·프레임 구간·반복·뒤집기·Animation Event 표) → 메뉴 "동작 클립 준비"가 Humanoid로 임포트·자르기 → `CharacterControllerBuilder`가 `CharacterActionId` 상태를 만들고 `AvatarSetup`의 동작 칸을 이름 규칙으로 채움 → `CharacterActionView`가 재생. 낚시·물 주기와 똑같이 끼운다.
- 클립 후보 측정 (오른손 앞쪽 거리): `Standing 1H Magic Attack 01` 69프레임 — 0~20 손을 뒤로 당김, **25~40 오른손을 앞으로 쭉 뻗음**, 45~69 돌아옴. `Standing 2H Magic Area Attack 02` 98프레임 — 두 손을 함께 휘두르는 동작, 오른손만 뻗는 순간은 없음. → **1H로 결정** (사용자, 기획 "80프레임쯤 오른손 뻗기"에 가장 가까움, 실제 길이 69프레임).

**만드는 것**
| 무엇 | 어떻게 |
|---|---|
| 클립 | `ClipImportPlan`에 1H 파일 한 줄: `SpellRaise` 0~14(뒤로 당기기, 뒤집은 클립도) · `SpellHold` 14~17 반복(당긴 자세 유지) · `SpellRelease` 17~69(뻗고 돌아옴, Animation Event `SpellRelease` ≈ 손이 다 뻗은 27프레임). 프레임 값은 표(데이터)에서 조정 |
| 동작 Id | `CharacterActionId`에 `SpellRaise`·`SpellHold`·`SpellRelease`·`SpellLower`(= 올림을 뒤집은 클립) 추가, `AvatarSetup` 칸 4개, Controller 연결 Raise→Hold(자동), Release·Lower→Idle(자동). 속도는 `CharacterActionConfig` |
| `SpellCastPresenter` (Gameplay, 캐릭터에) | `SpellCaster` 상태를 보고 Animator를 튼다: 듣기 시작 → Raise→Hold, 받아쓰는 중 → Hold 유지, 성공 → Release, 실패·취소·시간 초과 → Lower. 3D·복도 공용(`CharacterActionView`는 낚시·물 주기 그대로). 필요하면 `SpellCaster`에 상태 바뀜 이벤트 추가 |
| 지팡이 꺼내기 | 시전하는 동안 오른손에 지팡이(`Tool_Wand`의 장착물)를 임시로 붙이고, 끝나면 원래 들고 있던 것으로 되돌림(`EquipmentState` Get/Equip/Unequip). 이미 지팡이를 들고 있으면 그대로 |
| `WandGlow` (지팡이 장착물 프리팹에) | 지팡이 끝(`WandAttachment.Tip`)에 작은 점광원 + 가산 스프라이트. 유지 중 은은하게 깜빡, `SpellRelease` 이벤트 순간 밝게 번쩍 후 사라짐. 색·밝기·시간은 새 `SpellPresentationConfig`(SO) |
| 복도 | 복도 캐릭터 프리팹(Chibi_v2·Male_v05)에 `SocketHost`·`CharacterEquipment`·`SpellCastPresenter`를 붙여 지팡이도 똑같이 (도구 메뉴로 붙임). 복도 이동 상태 복귀는 `CharacterAnimatorView`가 다시 이어받음 |
| 에셋 | `Animations/Magic/Lite Magic Pack/` 중 1H 파일만 Humanoid로 임포트 설정을 바꿔 씀. 나머지 13개는 폴더에 두되 **커밋에서 뺀다** (사용자 결정) |

**흐름**: V 누름 → Raise(0.4초쯤) → Hold 반복 + 지팡이 끝 은은한 빛 → 뗌(받아쓰기) Hold 유지 → 성공: Release, 27프레임에 번쩍(B5 효과도 이 순간에 시작할 수 있게 이벤트를 남김) → Idle / 실패: Lower(당긴 손 되돌리기) → Idle. 지팡이는 Idle로 돌아가면 원래대로.

**만들지 않는 것**: 주문 효과(B5), 상체 레이어(전신 동작으로 결정됨, 9-9 #1), 다른 Lite Magic Pack 클립.

**제작 결과 (설계와 다른 점)**
- 클립 구간 이름은 `Spell Raise`/`Spell Hold`/`Spell Release`(뒤집은 클립 `Spell Raise_Reverse` = SpellLower). 표에 넣는 일은 메뉴 `VoxelMagic/주문/시전 동작 클립 준비 (+ 공용 Controller 다시 만들기)`(`SpellClipSetup`)가 처음 한 번만 하고, 이후 구간 값은 `Data/Avatars/ClipImportPlan` 에셋에서 고친다. 이벤트 시점 10/52 ≈ 0.19 (27프레임).
- 상태 바뀜 이벤트 대신 `SpellCaster.Began`만 추가 (Resolved는 이미 있음). 듣기·받아쓰기 둘 다 Hold라 상태별 구분이 필요 없었다.
- 지팡이 되돌림: 주문 동작(Raise/Hold/Release/Lower)에서 빠져나오면 원래 든 것으로 (손에 아무것도 없었으면 비움).
- 빛 그림은 16×16 도트 원(`Art/Spells/wand_glow.png`, 4단계)·가산 재질 `Art/Materials/WandGlow.mat`(기존 셰이더 `VoxelMagic/Sprite Additive`), 카메라를 향함. 연출 값은 `Data/Spells/SpellPresentationConfig`.
- 복도는 프리팹 대신 씬의 캐릭터에 붙인다 (`SpellSetupTools.Connect` → `SpellPresentationSetup.Connect`, 5개 씬 연결함). 복도 캐릭터에는 인벤토리 연결 없이 소켓·장착 부품만.
- 확인(MCP 프레임 넘기기): Creature_Cave·복도 둘 다 시작 → SpellHold + 지팡이 꺼냄 + 빛, 성공 → SpellRelease, 빛 최대 6.9 (뻗는 순간), Idle 복귀 후 지팡이 되돌림. 실패 → SpellLower → Idle. 지팡이를 들고 있을 땐 그대로. 콘솔 에러 0, EditMode 291개 통과.

**확인 방법**: Animation Lab 또는 플레이에서 치트 "시전"·실제 V로 3D(Creature_Cave)·복도 각각 올림·유지·발사·내리기, 지팡이 꺼냄·되돌림(다른 도구를 든 상태 포함), 번쩍이는 시점, 낚시·물 주기 동작 회귀 없음, EditMode 테스트.


### 9-14. B6 설계: 주문 입력 방식 설정 · 스킬 HUD (2026-12-15 제작 완료 — F1~F3 실제 키 누르기 확인은 사용자)

**사용자 요청**: 환경 설정에서 주문 입력 방식(음성 / 스킬)을 고른다. 음성을 고르면 마이크·누르기 방식 같은 관련 설정이 보이고, 스킬을 고르면 숨긴다. 대체 입력(F1~F3)은 지금부터 정식 **스킬 HUD**로 만든다. 아이콘 그림이 아직 없으니 임시 글자 아이콘, 아이콘에 마우스를 올리면 주문 이름 등 자세한 내용이 패널로 뜬다.

**이미 있는 것**: 음성 켬/끔·마이크·누르기 방식(꾹/전환)의 저장(`VoiceSpellPrefs`, PlayerPrefs)과 동작(`VoiceSpellInput`), Core `IVoiceSettingsPort`(`SetVoiceEnabled`·`SetMode`), 스킬 시전 경로 `SpellCaster.CastDirect(spell, Hotkey)`(배움·허용·시전 가능 판정 그대로, B4 동작도 나옴), 음성 끔 상태에서 V 안내(`SpellNotice.VoiceDisabled`). → 새로 만드는 건 **화면(설정 페이지·HUD·자세히 패널)과 F1~F3 입력**.

| 무엇 | 어떻게 |
|---|---|
| 환경 설정 페이지 (`SettingsBookPage`) | 맨 위 "주문 입력" 소제목 + 버튼 두 개 나란히 **[음성] [스킬]** (고른 쪽 진한 바탕, 마이크 목록과 같은 `SetSelected`). 음성일 때만 아래에 "마이크"(지금 드롭다운) · "누르기 방식" **[꾹 누르기] [눌러서 전환]** 이 보인다. 스킬이면 이 둘을 숨기고 "F1~F3 또는 스킬 아이콘 클릭으로 시전" 안내 한 줄. 음성 = `SetVoiceEnabled(true)`, 스킬 = `false` (저장은 기존 그대로) |
| 스킬 HUD (`SpellSkillBarView`, UI) | 주문 칸 3개(빛나라·느려져라·숨어라, 주문 목록의 음성 주문 순서). 칸 아래(또는 위) 작은 글자로 키 `F1`~`F3`. **스킬 방식일 때만 보임**. 칸 클릭 = 시전. 상태 표시: 안 배운 주문은 어둡게, 시전할 수 없을 때(책·대화 등)는 반투명, 지속 효과가 켜져 있으면 칸 아래 남은 시간 막대 |
| 임시 글자 아이콘 | `SpellDefinition._icon`이 비어 있으면 칸 안에 주문 첫 글자(빛·느·숨)를 굵게, 주문마다 다른 바탕색(데이터 `SpellDefinition`에 임시 아이콘 색 칸 추가). 나중에 아이콘 그림을 넣으면 그림이 자동으로 대신 보인다 |
| 자세히 패널 (`UiDetailTooltipView`, Overlay) | 칸에 마우스를 올리면 칸 위에 종이 패널(지금 툴팁과 같은 바탕): **주문 이름**(굵게) / 단축키·주문 말 `F1 · "빛나라"` / 설명 / `지속 30분` (켜져 있으면 `남은 시간 12분`) / 안 배웠으면 `아직 배우지 않은 주문`. 지금 한 줄 툴팁(`UiTooltipView`)은 도트 정렬이 한 줄에 맞춰져 있어 건드리지 않고 여러 줄 패널을 따로 만든다. 문구 틀은 `Texts_ko` 키 |
| 데이터 | `SpellDefinition`에 `_description`(설명 글), `_placeholderColor`(임시 아이콘 바탕색). HUD 크기·간격·위치는 테마(`UiTheme`)에 새 묶음 `Skills` |
| 시전 다리 (Core) | UI는 Gameplay를 모르므로 Core에 `ISpellCastCommands`(`TryCast(spell)`) 를 두고 `SpellCaster`가 구현, `GameContext.SpellCommands`로 연결 (`VoiceSettings`와 같은 방식) |
| F1~F3 (`HotkeySpellInput`, Gameplay) | Gameplay·SideScroll 입력 맵에 `Skill1~3`(F1~F3) 추가. 스킬 방식일 때만 동작, 그 칸 주문을 `CastDirect`. 3D·복도 모두 (`SpellSetupTools.Connect`가 붙임) |
| 조작 안내 | 3D·복도 조작법 문구에 `F1-F3 스킬 (스킬 방식)` 추가 |
| 빌더 | 메뉴 `VoxelMagic/UI/HUD 만들기/스킬`(다른 HUD 빌더와 같은 방식, UI_Root에 넣음), 책 프리팹 다시 만들기 없이 설정 페이지에 버튼만 추가 |

**HUD 위치 (기본안, 크기·위치는 사용자 피드백으로 조정)**: 퀵슬롯 바로 오른쪽, 같은 바닥선, 칸 크기 = 퀵슬롯 칸, 퀵슬롯과 간격 8. 임시 시전 표시("듣는 중…")는 지금처럼 퀵슬롯 위 가운데.

**사용자 결정 (2026-12-15)**
- 스킬 HUD는 **스킬 방식일 때만** 보인다.
- **안 배운 주문 칸은 숨긴다.** 배운 주문만 왼쪽부터 붙여 보이고, 키는 주문마다 고정(F1 빛나라 · F2 느려져라 · F3 숨어라 — 칸 아래 글자도 그 주문의 키). 배운 주문이 없으면 HUD 전체를 숨긴다. 안 배운 주문의 F 키는 일반 실패 문구(지금 규칙 그대로). → 위 표의 "안 배운 주문은 어둡게"와 패널의 "아직 배우지 않은 주문" 줄은 쓰지 않는다.
- 위치는 **퀵슬롯 오른쪽** (기본안 그대로).

**만들지 않는 것**: 주문 효과(B5, 미룸), 정식 아이콘 그림, 재사용 대기시간(쿨다운 규칙 없음), 마법진 주문 칸(마법진 적용 때).

**제작 결과 (설계와 다른 점)**
- Core 다리 이름은 `ISpellSkillCommands`(`SkillSpells`·`CastSkill`), `GameContext.SpellSkills`. F1~F3은 `ISpellCastInput.SkillPressed`(입력 리더가 `Skill1~` 액션을 있는 만큼 연결) → `HotkeySpellInput`.
- 단축키 글자는 칸 안 오른쪽 아래에 두니 임시 아이콘과 겹쳐서 **바 바깥 칸 위 가운데**로 옮김 (밝은 글자, 테마 `Skills › Key Color/Gap`).
- 스킬 방식이면 V 안내를 "지금은 스킬 방식이에요 · F1~F3 또는 스킬 아이콘으로 시전"으로 바꿈 (예전 기본 문구일 때만).
- 조작 안내에 `F1-F3 스킬 (스킬 방식)` 한 줄 추가 (3D `GameTexts`, 복도 `SideScrollTexts` + 복도 씬 값).
- 확인(MCP 프레임 넘기기, 1920×1080): Creature_Cave — 스킬 방식에서 배운 주문 칸·F 글자·임시 아이콘, 스킬 시전 성공·남은 시간 막대, 자세히 패널 내용, 책이 열리면 칸 흐려짐, 설정에서 음성↔스킬 바꾸면 항목·HUD 나타남/사라짐. 복도 — 배운 주문 없으면 HUD 숨김, 느려져라만 배우면 칸 하나(F2), 시전 성공. 콘솔 에러 0, EditMode 291개 통과. 시험 후 음성 켬으로 되돌림.
- 남은 확인: 실제 F1~F3 키·마우스 클릭·마우스 올림 (시험 도구로 키 입력 흉내가 안 됨).

**확인 방법**: 설정에서 음성↔스킬 바꿀 때 항목이 나타나고 사라짐·다시 켜도 유지, 스킬 방식에서 F1~F3·클릭 시전(3D·복도), 음성 방식에서 HUD 숨김·F 키 무반응, 안 배운 주문 어둡게 + 클릭 시 실패 문구, 마우스 올림 패널 내용·화면 가장자리에서 안 잘림, 한글 깨짐 없음, EditMode 테스트.

### 9-15. B7 설계: 시전 기록 · 완료 기준 점검 · 최종 보고 (2026-12-15 제작 완료 — 실제 음성 테스트 대기)

**이미 되어 있는 것 (코드 확인)**
- 예열(3-9 앞부분): `VoiceSpellService`가 씬 사이에 유지되고(첫 씬에서 한 번), 음성 켬이면 바로 엔진을 만들고, 엔진이 불러온 직후 스스로 예열한다(`VoiceSttSettings`: `warmUpOnLoad` 켬, 2초). 준비 전 V는 "음성 주문 준비 중…" 안내. → **새로 만들 것 없음**, 첫 시전 속도만 기록으로 확인.
- 모델 파일 제외: `.gitignore`의 `Assets/StreamingAssets/VoiceSTT/*.bin`(+.meta)이 `ggml-small-q5_1.bin`을 실제로 걸러냄(`git check-ignore` 확인).

**새로 만들 것: 시전 기록 `SpellAttemptLogger` (3-9)**
| 무엇 | 어디 | 내용 |
|---|---|---|
| 기록 한 줄 데이터 | Core `Spells/SpellAttemptRecord` (일반 C# + `JsonUtility`용 필드) | 시각, 씬, 게임 날짜·시각, 입력 종류(음성·스킬·마법진), 받아쓴 글자, 고른 주문 id, 유사도, 결과, 후보 상위 3개(id·점수), 받아쓰기 ms·전체 지연 ms·녹음 길이 s, 마이크 이름, 세션 안 몇 번째 받아쓰기인지(첫 시전 = 예열 확인용). `From(attempt, stt)`로 만듦 → 테스트 가능 |
| 기록기 | Gameplay `Spells/SpellAttemptLogger` (플레이어에 붙음, `SpellSetupTools.Connect`가 연결) | `SpellCaster.Resolved`를 받아 한 줄 쓰기. 음성 시도는 직전 `VoiceSpellService.TranscriptionCompleted` 결과(ms·마이크)를 붙임. 녹음 WAV는 저장 안 함 |
| 켜는 조건 | `SpellConfig._loggingEnabled`(이미 있음) **그리고** (에디터 또는 개발 빌드) | 출시 빌드는 자동으로 꺼짐 |
| 파일 | `Application.persistentDataPath/SpellLogs/spell_YYYYMMDD_HHmmss.jsonl` | 게임 한 번 켤 때마다 파일 하나(BOM 없는 UTF-8), 씬을 넘어가도 같은 파일 |
| 요약 도구 | 에디터 메뉴 `VoxelMagic/주문/기록 요약 (가장 최근 파일)` | jsonl을 읽어 주문별 시도·성공·성공률, 실패 이유별 수, 받아쓰기 ms 평균·최대, 첫 시전 ms, 사용한 마이크를 콘솔에 출력. 최종 보고(12장) 숫자를 여기서 가져온다. 메뉴 `기록 폴더 열기`도 |

- 이유: 프로토타입의 `VoxelMagic.Voice.Debug`(`JsonlLogSink`)는 STT 한 번 단위라 주문 판정(고른 주문·배운 여부·허용 목록)을 모름 → 주문 단위 기록은 게임 쪽에 새로. 파일 쓰기 방식(BOM 없는 UTF-8, 한 줄 `JsonUtility`)은 같게.
- 마법진도 같은 `Resolved`를 지나므로 나중에 그대로 기록된다(입력 종류 칸).

**완료 기준 점검표 (기획서 11장, 과외 제외)**
| # | 기준 | 지금 | B7에서 할 확인 |
|---|---|---|---|
| 1 | 빛나라: 손 올림→성공 시 지팡이 빛 + 주변 밝아짐, 다시 외우면 시간만 새로 | 손·지팡이 빛 됨(B4), 시간 새로 시작은 `ActiveSpellEffects` 테스트. **주변 밝아짐은 B5(미룸)** | MCP: 두 번 시전해 남은 시간 재시작 확인 → "부분 통과(밝기는 B5)" |
| 2 | 낚시 중 느려져라 → 물고기 느려짐, 대상 없으면 동작만 | `SlowSpellFishModifier` 연결됨 | MCP: FarmPond 낚시 중 시전 → 물고기 속도 배율 확인 |
| 3 | 숨어라: 흐려지고 외곽선, 끝날 때 깜빡임 | **B5(미룸)**, 효과 시간만 돎 | "미룸"으로 보고 |
| 4 | 엉뚱한 말·안 배운 주문 실패 + 받아쓴 글자 + "V로 다시 말하기" | 됨(B2·B3) | 실제 음성(사용자) |
| 5 | 책·게시판·대화·컷씬 중 V 무반응, 장면 예외 자리 | `SpellCastGate` | MCP: 각 화면 열고 `CanBegin` 확인, 예외 허용 확인 |
| 5-1 | 치트로 배우기·잊기, 안 배운 주문 실패 | 됨 | MCP |
| 6 | 게시판 여는 동안 지속 시간 안 줄어듦 | 시간 정지 연동 | MCP: 게시판 열고 프레임 넘겨 남은 시간 비교 |
| 7 | 이벤트 허용 목록 밖 주문은 효과 없음 | 치트 허용 목록 | MCP: 허용 목록 "마법 대결"(느려져라만)에서 빛나라 → NotAllowed |
| 8 | 음성 끔 → V 막힘·안내, 다른 방법으로 세 주문 | 됨(B6) | 확인 완료(B6), 실제 키는 사용자 |
| 9 | 마이크 변경·저장 | 됨(B3) | 확인 완료 |
| 10 | 첫 시전이 예열 덕분에 비슷한 속도 | 예열 있음 | **기록으로 확인**: 첫 받아쓰기 ms vs 나머지 평균 |
| 11 | 모델 파일 커밋 안 됨, 콘솔 에러 없음 | `.gitignore` 확인됨 | 전체 씬 플레이 콘솔 확인 + EditMode 테스트 |

**사용자에게 부탁할 실제 음성 테스트 (기록이 자동으로 남음)**
- 헤드셋 마이크로, 아무 3D 씬(치트로 주문 전부 배우기, 2일째 이후)에서: 빛나라·느려져라·숨어라 각 10번, 엉뚱한 말 5번, 게임을 막 켠 뒤 첫 시전 1번. 약 5분.
- 끝나면 알려 주면 요약 도구로 성공률·받아쓰기 시간을 뽑아 최종 보고에 넣는다.

**문서**
- `SETUP.md`: 기록 위치·켜고 끄기(`SpellConfig`)·요약 메뉴. `DEBUG_KEYS.md`: 바뀐 키 없음 확인. `CHANGELOG.md`. 9-11 인수인계 갱신(음성 주문 남은 일 = B5만).
- 최종 보고(기획서 12장 양식): 만든 기능과 완료 기준 통과 여부 / 프로토타입에서 가져온 것·바꾼 것 / 조정 값과 위치 / [미정] 항목 임시 처리 / 실제 테스트 결과. 문서로는 이 절 아래 "최종 보고"에 남긴다.

**만들지 않는 것**: B5 효과, 음성 테스트 화면, 녹음 WAV 저장, 기록을 게임 안에서 보는 UI.

**제작 결과 (설계와 다른 점)**
- 기록기는 `Start`에서 `SpellCaster.Began`·`Resolved`와 씬 사이에 남는 `VoiceSpellService.TranscriptionCompleted`를 구독(시작할 때 지난 받아쓰기 결과를 비워 엉뚱한 시도에 붙지 않게). 게임 날짜·시각은 `GameClock`.
- 요약 메뉴는 `기록 요약 (가장 최근 파일)`·`(모든 파일)`·`기록 폴더 열기` 3개.
- 음성 시도에 받아쓰기 정보가 붙는지는 실제 말하기가 필요해 MCP로는 확인 못 함 → 사용자 테스트 기록으로 확인.

#### 최종 보고 (기획서 12장 양식, 2026-12-15 — 실제 테스트 칸은 사용자 테스트 뒤 채움)

**1. 만든 기능과 완료 기준**
| # | 기준 | 결과 |
|---|---|---|
| 1 | 빛나라 손 올림·지팡이 빛·다시 외우면 시간만 새로 | **부분 통과**: 손 동작·지팡이 빛(B4), 남은 시간 40→60분 재시작 확인. 주변 밝아짐은 B5(미룸) |
| 2 | 낚시 중 느려져라 → 물고기 느려짐, 대상 없으면 동작만 | 통과: 걸리면 낚시 속도 배율 1 → 0.5(주문 데이터 `Magnitude`), 대상 없어도 시전·성공 |
| 3 | 숨어라 흐려짐·외곽선·끝날 때 깜빡임 | **미룸(B5)**: 효과 시간만 돎, 보이는 효과 없음 |
| 4 | 엉뚱한 말·안 배운 주문 실패 + 받아쓴 글자 + 다시 말하기 | 통과(B2·B3, 실제 음성 확인은 사용자 테스트) |
| 5 | 책·게시판·대화·컷씬 중 V 무반응, 장면 예외 자리 | 통과: 책·인벤토리·대화·게시판 `ScreenOpen`으로 막힘, `SpellGate.Allow(cause)`로 풀림. 시간 정지(`TimePause`)도 막음 |
| 5-1 | 치트 배우기·잊기, 안 배운 주문 실패 | 통과(`NotLearned`) |
| 6 | 게시판 여는 동안 지속 시간 안 줄어듦 | 통과: 게시판 연 60프레임 동안 시계 +0분, 남은 시간 그대로 |
| 7 | 허용 목록 밖 주문은 이벤트 중 효과 없음 | 통과: "마법 대결"(느려져라만)에서 빛나라 `NotAllowed`, 느려져라 성공 |
| 8 | 음성 끔 → V 막힘·안내, 다른 방법으로 세 주문 | 통과(B6): 스킬 HUD·F1~F3 |
| 9 | 마이크 변경·저장 | 통과(B3) |
| 10 | 첫 시전이 예열 덕분에 비슷한 속도 | 사용자 테스트 기록으로 확인 (아래 5) |
| 11 | 모델 파일 커밋 안 됨, 콘솔 에러 없음 | 통과: `.gitignore` 확인, 콘솔 에러 0, EditMode 293개 통과 |

**2. 프로토타입(STT_Prototype)에서 가져온 것과 바꾼 것**
- 그대로: `Assets/VoiceSTT/`(Whisper 엔진·받아쓰기·자모 유사도·눌러서 말하기·예열), 모델 small-q5_1, 초기 프롬프트.
- 바꾼 것: 판정은 게임 Core `SpellCastJudge`(배운 주문·허용 목록·결과 종류)로, 녹음 키는 게임 입력 `CastSpell`(V)로, 엔진 호스트는 씬 사이 유지 `VoiceSpellService`로, 마이크·켬/끔·누르기 방식은 책 환경 설정으로, 기록은 STT 단위(`STTLogs`) 대신 주문 단위(`SpellLogs`)로.

**3. 조정 가능한 값과 위치**
- `Data/Spells/SpellConfig.asset`: 음성 기준값 0.75, 마법진 기준값, 1·2등 차, 결과 표시 2.5초, 응답 제한 8초, 기록 켬.
- `Data/Spells/Spell_*.asset`: 이름(인식 목표)·효과 종류·대상·지속 시간·끝나 감 알림·효과 크기(느려져라 0.5)·범위·배우는 날·설명·아이콘.
- `Data/Spells/Allow_*.asset`: 이벤트별 허용 주문. `Data/Spells/VoiceSttSettings.asset`: 모델·GPU·예열 2초·녹음 키.
- 시전 동작 구간·지팡이 빛: 플레이어 `SpellCastPresenter`·`WandGlow`(9-13). 스킬 HUD: 테마 `Skills`(9-14).

**4. [미정] 항목 임시 처리**
1. 숨어라 쓰임 → 경비원과 함께(B5 미룸). 2. 마력·재사용 대기 → 없음(실패해도 손해 없음). 3. 음성 끔 공정성 → 임시로 스킬 HUD(같은 배움·허용·차단 판정, 유사도 1로 성공), 정식 결정은 나중. 4. 한 번 누르기 → 환경 설정 `눌러서 전환`으로 고를 수 있게 함. 5. 지속 효과 → 맵 이동 유지, 하루가 시작되면 모두 끝. 6. 추가 시각 효과 → B5 이후. 7. 안 배운 주문 안내 → 일반 실패와 같은 문구. 8. 저사양 자동 전환 → 안 함(GPU 없으면 whisper가 CPU로). 9. NPC 반응 → 안 함.
- 7장 제안 항목: 허용 목록 밖 = 실패 표시(`NotAllowed`), 녹음이 짧거나 소리 없음 = 받아쓰기 결과로 바로 실패(`NoInput`).

**5. 실제 테스트 결과** — *사용자 테스트 뒤 `기록 요약` 결과로 채움*: 주문별 성공률, 받아쓰기 평균·최대 ms, 첫 시전 ms, 사용한 마이크.
