# 마법진 적용 설계

> 상태: A단계(이식) 완료 (커밋 `36b706b`). **B단계(게임 연결) 설계안 작성 (2026-12-15, 9장) — 질문 1·2·4·5 답 받음, 질문 3 = A안, 질문 6 = 클립만 커밋. "제작 시작" 승인(2026-12-15) — C1 완료, C2 전 확인 대기**
> 제작 중 바뀐 점: ① `IsAllowed` 단위 테스트는 만들지 않음 (모듈 Tests 어셈블리가 Debug를 참조하지 않아서. `#if` 코드로 확인) ② 프로토타입 세션 테스트 1개가 제한 시간 15초와 맞지 않아 실패 → 남은 시간만큼 흘리도록 고침 ③ 복사 후 비어 있던 `Assets/SpellDrawing/Scenes/` 폴더(+.meta)는 지움 (사용자 결정)
> 근거: `Docs/SPELLDRAWING_SPEC.md`, Mahojin_Prototype `Assets/SpellDrawing/`(SPELLDRAWING_BRIEF · DESIGN · SETUP · TESTING · CHANGELOG), 음성 주문 A단계(`Docs/DESIGN_VOICE_SPELL.md`, `Assets/VoiceSTT/`)
> 브랜치: `feature/voice-spell` (새 브랜치 없음)
> 표시: **[질문]** 제작 전에 사용자 답이 필요한 것 · **[제안]** 기본안으로 진행할 것

---

## 0. 한눈에 보기 (A단계)

```
Mahojin_Prototype/Assets/SpellDrawing/  ──(.meta째 통째 복사, GUID 유지)──►  VoxelMagicSchool/Assets/SpellDrawing/
Docs/SpellDrawingTemplates/FindSpell.asset·FireworkHeartDemo.asset (+.meta) ──►  Assets/SpellDrawing/Data/Templates/

바꾸는 것 (모듈 안에서만, 작게)
  1. 테스트 화면에 도안 고르기 (◀ ▶ 버튼 + Tab)       → 찾아라 · 하트 · 자리표시 3개 중 선택
  2. 파일 기록은 에디터·개발 빌드에서만               → #if UNITY_EDITOR || DEVELOPMENT_BUILD
  3. 테스트 씬 위치를 게임 도구 씬 폴더로 [질문 1]     → Assets/_Project/Scenes/Tools/SpellDrawingTest.unity

바꾸지 않는 것
  계산 로직(Runtime) · 어셈블리·네임스페이스 이름 · 메뉴 이름 · 맑은 고딕 · 설정 값 · 게임 코드·입력 에셋 전부
```

- 게임 코드(`Assets/_Project/Scripts`)와 `GameControls.inputactions`는 **이번에 하나도 건드리지 않는다.** C키·분류·가이드 모드·과외 연결은 B단계.
- 추가 패키지·프로젝트 설정 변경 **없음** (두 프로젝트의 Unity·패키지 버전이 같다).

---

## 1. 현재 구조 요약

### 1-1. 프로토타입 (`Mahojin_Prototype/Assets/SpellDrawing`, 1단계 완료)

| 항목 | 내용 |
|---|---|
| 기능 | 반투명 가이드 위에 15초 동안 마우스로 그림 → 도안과 비교해 0~1 유사도(양방향 챔퍼 거리, 점→선분, 조화 평균) → 결과 패널(겹쳐 보기 빨강=빠뜨림·주황=삐져나옴) → 기록 리스트(토글) → 파일 기록 |
| 주 점수 | **비정규화 + 평균거리** (가이드 좌표 그대로 비교 → 위치·크기도 맞아야 함). 정규화 점수는 함께 기록 |
| 어셈블리 4개 | `VoxelMagic.SpellDrawing`(Runtime, 참조: InputSystem) · `.Debug`(테스트 화면·기록, 네임스페이스 `…DebugUI`) · `.Editor`(메뉴·도안 미리보기 인스펙터, 네임스페이스 `…EditorTools`) · `.Tests`(EditMode 34개) |
| 데이터 | `SpellTemplate`(id, 이름, 획별 점 0~1, 가이드 색) · `SpellTemplateLibrary`(목록, `Default`=첫 번째) · `DrawingSessionSettings`(15초, 카운트다운 3초, 가이드 0.35, 점 간격 4px) · `JudgeSettings`(64점, 허용 거리 0.08) · `RecordSettings`(Debug) |
| 상태 기계 | `DrawingSession`: 대기 → 카운트다운 → 그리기 → 판정 → 결과. `Tick(dt)`를 호스트가 호출. `AttemptCompleted` 이벤트, `IAttemptResultHandler`로 결과 처리를 붙임. **`SetTemplate()`이 이미 있음**(대기·결과 상태에서만) |
| 입력 | `MouseStrokeInput`이 `Mouse.current`를 직접 읽음. 테스트 화면 Space(시작)·Esc(취소)도 `Keyboard.current` 직접. **입력 액션 에셋 없음** |
| 기록 | `{persistentDataPath}/DrawingLogs/{세션 시각}/` — `attempts.csv`·`attempts.jsonl`·`points/*.json`·`images/*.png`. **지금은 빌드 종류와 상관없이 항상 켜짐** (`RecordSettings.recordEnabled`만 봄) |
| 메뉴 | `Tools/SpellDrawing/Create Default Assets`(없을 때만 만듦) · `Build Test Scene`(씬·프리팹 매번 다시 만듦, 설정 에셋은 있으면 둠) · `Export Package`(프로젝트 루트에 `.unitypackage`) |
| 개발 도구 | "방금 그린 것을 도안으로 저장"(에디터 전용) → `Assets/SpellDrawing/Data/Templates/`에 새 도안 + 라이브러리에 추가 |
| 한글 | 레거시 `Text` + 실행 시 OS 맑은 고딕(`KoreanFontApplier`). 에디터 정지 상태에선 네모로 보일 수 있음 |
| 도안 고르기 | **없음** — 부트스트랩이 라이브러리의 첫 도안만 씀 → A단계에서 추가 (3-2) |
| 사람 테스트 | 4회, 성실히 그리면 0.84~0.86. 등급·분류는 아직 없음 |

### 1-2. 게임 프로젝트 (A단계와 닿는 부분만)

| 영역 | 현재 상태 | A단계 영향 |
|---|---|---|
| 버전 | Unity 6000.0.38f1, URP 17.0.3, Input System 1.13.0, uGUI 2.0.0, Test Framework 1.4.6 — **프로토타입과 같음** | 설치 없음 |
| 어셈블리 | `VoxelMagic.Core·Gameplay·UI·DebugTools·Tools·Tools.Editor·Editor·Tests`, `VoxelMagic.Voice(.Debug/.Editor/.Tests)` | 이름 겹침 없음 (2장) |
| 입력 | `GameControls.inputactions` — Gameplay 맵(Move·Run·Interact·Scroll·ToggleTracker·Cancel·Submit 등), SideScroll 맵(… `ToggleCharacterView`(V)·**`ToggleCameraFollow`(C)**·ToggleNight). 음성 B단계의 `CastSpell`(V)은 아직 안 들어감 | A단계는 입력 에셋을 안 씀. C키 정리는 B단계 |
| 게임 시간 | `GameClock`·`TimePause`·`DayFlow` (음성 설계 1-2) | B단계 (일상 루프는 흐름, 보스전 멈춤, 24시 즉시 끊기) |
| 캐릭터 | 3D `PlayerMover`·2D `SideScrollCharacter`, `CharacterActionId` → `CharacterActionView`. 시전 클립은 음성 B단계에서 Lite Magic Pack으로 만들 예정 | B단계 (같은 시전 동작 공유) |
| UI | 도트 TMP(Galmuri), `Texts_ko.asset`, 책 `BookTab.MagicCircles` 탭 자리만 있음 | B단계 (그리기 화면은 Galmuri) |
| 기존 마법진 자리 | Core `IMagicCircleDrawer`·`MagicCircleRequest`(뒷산 포획용), Gameplay `MagicCircleStub` | 건드리지 않음. 포획 마법진은 보류(기획서 1장) |
| 음성 주문 | **A단계 완료**: `Assets/VoiceSTT/` 복사, 테스트 씬 `Assets/_Project/Scenes/Tools/VoiceSttTest.unity`, 메뉴 `Tools/VoiceSTT/…` 유지, 기록은 Debug 어셈블리. B단계(Core `Spells/`·`SpellJudge`·`SpellCastGate` 등)는 **아직 코드 없음** | 같은 방식으로 옮김 |
| 디버그 코드 규칙 | 치트·디버그 표시는 `#if UNITY_EDITOR \|\| DEVELOPMENT_BUILD` | 기록 제한에 같은 규칙 사용 |
| 빌드 씬 목록 | 플레이 씬 5개 + SampleScene. 도구 씬(VoiceSttTest 등)은 **넣지 않음** | 테스트 씬도 넣지 않음 |
| `.gitignore` | `*.unitypackage` 제외 있음, Whisper 모델 제외 있음 | 추가할 것 없음 (5장) |

---

## 2. 충돌 확인 (조사 결과)

| 확인 항목 | 결과 | 처리 |
|---|---|---|
| 어셈블리(asmdef) 이름 | 모듈 `VoxelMagic.SpellDrawing(.Debug/.Editor/.Tests)` vs 게임 `VoxelMagic.Core/Gameplay/UI/DebugTools/Tools/Editor/Tests`, `VoxelMagic.Voice…` | **겹침 없음.** 그대로 |
| 네임스페이스 | 모듈 `VoxelMagic.SpellDrawing`, `.DebugUI`, `.EditorTools`, `.Tests` vs 게임 `VoxelMagic.Core/Gameplay/UI/DebugTools/EditorTools/Tools/Tests`, `VoxelMagic.Voice(.Debug/.Editor/.Tests)` | 전체 이름이 같은 것 없음. 게임에 `VoxelMagic.EditorTools`가 있지만 모듈 것은 `VoxelMagic.SpellDrawing.EditorTools`이고 모듈 어셈블리가 게임 어셈블리를 참조하지 않아 섞이지 않음. 그대로 |
| 클래스 이름 | 모듈 `SpellJudge`·`SpellTemplate`·`AttemptRecord` 등. 게임에는 아직 같은 이름 없음 | A단계 문제 없음. **B단계 주의**: 음성 설계의 Core `SpellJudge`와 이름이 같아, 두 네임스페이스를 함께 `using`하는 파일에선 별칭(`using DrawJudge = VoxelMagic.SpellDrawing.SpellJudge;`)을 쓴다 |
| GUID | 프로토타입 폴더 .meta 87개 vs 게임 `Assets`·`Packages` 전체 .meta | **겹침 0개.** 새 도안 2개의 GUID도 겹치지 않음 |
| 도안 스크립트 GUID | `FindSpell.asset`·`FireworkHeartDemo.asset`의 `m_Script` = `4f3166f4daf90d941b660bed14e175b6` = 프로토타입 `SpellTemplate.cs.meta` | **일치.** .meta째 복사하면 바로 읽힘. `.json`으로 다시 만들 필요 없을 것으로 봄 (3-3에 대비책) |
| 입력 액션 이름 | 모듈은 입력 액션 에셋을 쓰지 않음(`Mouse.current`·`Keyboard.current` 직접) | 겹칠 것 없음. 테스트 씬에는 게임 입력이 없음. 게임 쪽 연결은 B단계에서 `GameControls`에 액션 추가 |
| 메뉴 `Tools/SpellDrawing/...` | 쓰는 경로가 모두 `Assets/SpellDrawing/` 안 (설정·도안·프리팹·씬) + `Export Package`는 프로젝트 루트의 `.unitypackage`(gitignore 됨). 게임 메뉴는 `VoxelMagic/…`, 음성은 `Tools/VoiceSTT/…` | **게임 에셋을 덮어쓰지 않음.** `Create Default Assets`는 없을 때만 만들고, `Build Test Scene`은 테스트 씬·`HistoryEntry` 프리팹만 다시 만든다. 테스트 씬을 `_Project/Scenes/Tools/`로 옮기면 [질문 1] 덮어쓰는 대상은 그 씬 하나뿐 |
| 기록 파일 위치 | `persistentDataPath` = `C:\Users\reo36\AppData\LocalLow\DefaultCompany\VoxelMagicSchool\DrawingLogs\` | **저장소 밖.** 확인 방법 6장 |
| 저장소 안에 생기는 것 | "도안으로 저장"으로 만든 도안(`Assets/SpellDrawing/Data/Templates/`) — 의도된 개발 도구 결과. `Export Package`의 `.unitypackage`는 gitignore | `.gitignore` 추가 불필요 |
| 한글 글꼴 | 테스트 씬은 OS 맑은 고딕 (파일을 프로젝트에 넣지 않음 → 라이선스 문제 없음) | 그대로 (사용자 허락). 게임 화면은 B단계에서 Galmuri |
| 폴더 규칙 | CLAUDE.md: "작업 파일은 `Assets/_Project/`와 `Docs/` 안에만". `Assets/SpellDrawing/`은 그 밖 | 기획서·이번 요청이 `Assets/SpellDrawing/`을 지정 → 이 폴더를 마법진 모듈 자리로 쓴다. CLAUDE.md에 한 줄 추가할지 [질문 2] |

---

## 3. 복사 범위와 바꿀 점

### 3-1. 복사 범위 (프로토타입은 읽기만)

| 가져올 것 | 처리 |
|---|---|
| `Runtime/`, `Editor/`, `Tests/` | 그대로 (.meta 포함) |
| `Debug/` (부트스트랩·뷰·기록·씬 빌더·도안 저장·`Prefabs/HistoryEntry.prefab`) | 복사 후 3-2의 두 곳만 고침 |
| `Data/Settings/*.asset`, `Data/Templates/CapturePlaceholder.asset`·`SpellTemplateLibrary.asset` | 그대로 (자리표시 도안은 테스트 씬용으로 남김, 기획서 2-3) |
| `Scenes/DrawingTest.unity` | 복사 후 [질문 1]에 따라 처리 (기본안: 게임 도구 씬 폴더로 옮김) |
| 문서 5개 (`SPELLDRAWING_BRIEF`·`DESIGN`·`SETUP`·`TESTING`·`CHANGELOG`) | 복사 (모듈 이력 보존). 게임에서 바꾼 점은 모듈 `CHANGELOG.md`에 이어 적음 |
| 프로토타입 루트의 `DRAWING_PROTOTYPE_SPEC.md` | 가져오지 않음 (모듈 밖, 처음 요청서) |
| `Docs/SpellDrawingTemplates/FindSpell.asset(.meta)`, `FireworkHeartDemo.asset(.meta)` | `Assets/SpellDrawing/Data/Templates/`로 **복사**. `Docs/`의 원본(`.json`·미리보기 PNG 포함)은 기록으로 그대로 둠 (Unity는 `Docs/`를 읽지 않으므로 GUID가 둘이어도 문제없음) |

복사 방법: 파일 탐색 수준으로 폴더째 복사(.meta 포함) → Unity 새로고침. 음성 모듈과 같은 방식.

### 3-2. 바꿀 점 (모듈 `Debug/` 안에서만)

**① 도안 고르기 (테스트 화면)**
- 상단 바 도안 이름 옆에 **[◀] [▶] 버튼**, 키보드 **Tab**(다음 도안). 표시: `도안: 찾아라 (원 안의 똥)  2/3`.
- 대기·결과 상태에서만 바뀜(`DrawingSession.SetTemplate`이 이미 이 규칙). 바꾸면 가이드를 바로 다시 그림(`DrawingAreaView.ShowTemplate`), 안내 문구 갱신.
- 라이브러리 순서: `CapturePlaceholder`(첫 번째, 프로토타입과 같은 기본) → `FindSpell` → `FireworkHeartDemo`. 순서·추가는 라이브러리 에셋에서만 바꾼다.
- 기록 리스트·CSV에는 이미 도안 id가 남으므로(`AttemptRecord.TemplateId`) 도안을 바꿔 가며 테스트해도 구분된다. 결과 패널의 겹쳐 보기도 그 시도의 도안으로 그림 (확인 항목).
- 고칠 곳: `SpellDrawingBootstrap`(선택 인덱스, 버튼·Tab 처리), `DrawingTestSceneBuilder`(버튼 2개 생성·연결, 조작 안내 문구에 "Tab / ◀ ▶ : 도안 바꾸기" 추가). 조작 키는 테스트 씬 전용이라 `Docs/DEBUG_KEYS.md`에는 VoiceSttTest와 같은 방식으로 한 줄만 적는다.
- 드롭다운 대신 버튼으로 하는 이유: 씬 빌더가 uGUI 드롭다운의 펼침 목록까지 코드로 만들어야 해서 복잡하고, 도안이 3~5개라 넘기기로 충분.

**② 파일 기록은 에디터·개발 빌드에서만**
- `AttemptFileLogger`에 `public static bool IsAllowed` — `#if UNITY_EDITOR || DEVELOPMENT_BUILD`면 true, 아니면 false (게임 치트와 같은 규칙).
- `AttemptFileLogger.Handle`은 `IsAllowed`가 false면 아무것도 쓰지 않음 → B단계에서 게임 쪽이 이 로거를 다시 써도 출시 빌드에선 안전.
- `SpellDrawingBootstrap`: 허용 안 되면 로거를 만들지 않고, 안내 문구 "기록 꺼짐 (출시 빌드)", [로그 폴더 열기] 버튼 숨김. 썸네일·기록 리스트(메모리)는 그대로 동작.
- `RecordSettings.recordEnabled`(에디터에서도 끌 수 있는 스위치)는 그대로 둔다 → 기록 = `IsAllowed && recordEnabled`.

**③ 테스트 씬 위치 [질문 1]**
- 기본안: `Assets/_Project/Scenes/Tools/SpellDrawingTest.unity` (음성의 `VoiceSttTest`와 같은 폴더). 복사한 `DrawingTest.unity`를 Unity 안에서 이 경로로 옮겨(GUID 유지) `DrawingTestSceneBuilder.ScenePath`만 바꾸고, ①을 반영하려고 메뉴로 한 번 다시 만든다. 모듈의 빈 `Scenes/` 폴더는 지운다.
- 대안: 모듈 안 `Assets/SpellDrawing/Scenes/DrawingTest.unity`에 그대로 둠 (빌더 경로 수정 없음, 프로토타입과 완전히 같음). 단점: 도구 씬이 두 곳에 나뉨.

### 3-3. 도안 GUID가 맞지 않을 때 (대비책)
복사 후 두 도안이 인스펙터에서 "스크립트 없음"으로 보이면: 에디터에서 한 번만 쓰는 짧은 코드로 같은 폴더의 `.json` 점 목록을 읽어 `SpellTemplate`을 새로 만들고(`SetData(id, 이름, 획, 가이드 색)`), 라이브러리에 넣는다. 스크립트 파일로 남기지 않는다. 조사상 GUID가 일치하므로 쓰지 않을 가능성이 크다.

### 3-4. 바꾸지 않는 것
- Runtime 계산 로직·테스트, 설정 값(15초·3초·0.35·64점·0.08), 어셈블리·네임스페이스·메뉴 이름, 맑은 고딕, 상속 구조(깊이 2 이하 그대로).
- 게임 코드·씬·`GameControls`·빌드 씬 목록·프로젝트 설정·패키지.

---

## 4. 테스트 씬 구성

```
SpellDrawingTest  (Assets/_Project/Scenes/Tools/, 빌드 목록에 넣지 않음)
├─ Main Camera            단색 배경, UI만
├─ EventSystem            InputSystemUIInputModule
├─ SpellDrawingSystem     SpellDrawingBootstrap, MouseStrokeInput
└─ Canvas                 Screen Space Overlay, CanvasScaler 1920×1080 Expand, KoreanFontApplier(맑은 고딕)
   ├─ TopBar              [◀] 도안: 찾아라 (원 안의 똥) 2/3 [▶] · [시작 (Space)] · [방금 그린 것을 도안으로 저장](에디터 전용) · 안내 문구
   ├─ LeftColumn          타이머 · 결과 패널(유사도·세부·겹쳐 보기·세션 요약·슬라이더 3개·다시 하기·로그 폴더 열기·리스트 지우기)
   ├─ DrawingArea         가운데 640×640, 가이드(반투명 도안) + 그린 선 + 카운트다운
   ├─ HistoryPanel        기록 리스트 (토글, 최신이 위)
   └─ ControlsHint        Space 시작 · 마우스 왼쪽 그리기 · Esc 취소 · Tab/◀▶ 도안 바꾸기
```
- 프로토타입 씬과 같은 배치. 게임 오브젝트·게임 입력·게임 UI는 넣지 않는다.

---

## 5. 저장소 (공개)
- 모듈 코드·에셋·문서, 도안 2개는 커밋해도 된다 (추가 패키지 없음, 용량 작음).
- 기록 파일은 `persistentDataPath`(저장소 밖)에만 생긴다. 제작 후 플레이 → `git status`로 `Assets/`·프로젝트 루트에 기록이 안 생겼는지 확인. 혹시 생기면 그때 `.gitignore`에 추가하고 SETUP·CHANGELOG에 적는다.
- 커밋은 확인 뒤 따로 묻는다.

---

## 6. 제작 순서와 확인 방법 ("제작 시작" 뒤, 단계마다 보고)

| 단계 | 내용 | 확인 |
|---|---|---|
| 1. 복사 | 모듈 폴더 + 도안 2개 복사 (복사 직전에 한 번 더 확인 받음) → Unity 새로고침 | 콘솔 컴파일 에러 0. 도안 2개가 인스펙터 미리보기로 보임(스크립트 연결 확인) |
| 2. 테스트 | EditMode 전체 실행 | 기존 게임 테스트 + 모듈 34개 모두 통과 |
| 3. 수정 | 3-2 ①②③ | 컴파일 에러 0 |
| 4. 테스트 씬 | `Tools/SpellDrawing/Build Test Scene` → 새 경로에 생성, 라이브러리에 도안 3개 | `git status`로 게임 에셋이 바뀌지 않았는지(새 파일과 모듈 폴더만) |
| 5. 플레이 | 도안 3개 각각 모의 시도(코드로 그린 점 넣기) + 마우스로 한 번 → 카운트다운·그리기·유사도·겹쳐 보기·리스트·도안 바꾸기 확인, 스크린샷 | 프로토타입과 같은 점수 (예: 자리표시 원본 그대로 1.00, 원만 0.47). 한글 표시 정상. 콘솔 에러 0 |
| 6. 기록 | 기록 폴더 열기 | CSV·JSONL·점·PNG가 `LocalLow\DefaultCompany\VoxelMagicSchool\DrawingLogs\`에만 생김, `git status` 깨끗. 출시 빌드 제한은 `#if` 코드 확인 + `IsAllowed`가 에디터에서 true인 단위 테스트 1개 (출시 빌드를 실제로 뽑아 보는 건 원하면 추가) |
| 7. 기록 문서 | 모듈 `CHANGELOG.md`, `Docs/CHANGELOG.md`, `Docs/SETUP.md`(어셈블리 표·폴더 규칙·기록 위치), `Docs/DEBUG_KEYS.md`(테스트 씬 키) | 기획서 12장 A 기준 1~4 보고 |

사람이 직접 그려 보는 확인(똥·하트를 마우스로)은 사용자에게 부탁한다.

---

## 7. 질문

| # | 질문 | 결정 (2026-12-14) |
|---|---|---|
| 1 | 테스트 씬 위치 | **`Assets/_Project/Scenes/Tools/SpellDrawingTest.unity`** (사용자 결정) |
| 2 | CLAUDE.md 폴더 규칙에 "`Assets/SpellDrawing/`은 마법진 모듈 자리" 한 줄 추가 | **추가함** (`Assets/VoiceSTT/` 문장 옆). 폴더 자체는 1단계 복사 때 새로 생긴다 |
| 3 | 도안 고르기 방식 | **◀ ▶ 버튼 + Tab** (사용자 결정) |

## 8. B단계로 넘기는 것 (이번에 안 함)
C키 시전·`GameControls` 액션 추가, 복도 `ToggleCameraFollow`(C) 삭제(`SideScrollInputReader.cs:34` 포함), 여러 도안 분류(1·2등 점수 차 처리, 바깥 원 비중), 바깥 원만 보이는 가이드 모드, Galmuri 그리기 화면, 바닥 마법진 연출, 과외·축제·시험, 시간 규칙, `SpellJudge` 이름 별칭.

---

## 9. B단계 설계: 게임 연결 (2026-12-15)

> 근거: `SPELLDRAWING_SPEC.md` 1·2·3·5·6·8·9·12장 B, `VOICE_SPELL_REPORT.md` 8장, `DESIGN_VOICE_SPELL.md` 9-3~9-6(공통 기반·남겨 둔 입구)
> 범위: C키 시전, 여러 도안 분류, 바깥 원만 보이는 그리기 화면(Galmuri), 바닥 마법진, 찾아라·불꽃 효과, 복도 C 정리, **과외가 부를 입구와 장면이 지정할 자리만**. 과외·축제·시험·보스전 본편은 만들지 않는다.
> 원칙: 음성 주문의 공통 기반(`SpellCatalog`·`SpellCastJudge`·`SpellCastGate`·`SpellCastChannel`·`SpellCaster`·`SpellCastPresenter`·`ActiveSpellEffects`·허용 목록·치트·기록기)을 **고치지 않고 이어 붙인다.** 고치는 곳은 9-3 표에 모두 적었다.

### 9-1. 지금 상태 (코드 확인 결과)

| 항목 | 상태 | B단계에 주는 영향 |
|---|---|---|
| 공통 판정 | `SpellCastJudge`: 1등 → 기준값(`CircleThreshold` 0.75 이미 있음) → 1·2등 점수 차(`MinMargin`, **모든 입력에 적용**, 0 = 끔) → 배움 → 허용 | 점수 차를 마법진에만 걸도록 입력별 값으로 (9-3) |
| 차단 | `SpellCastGate`: 마법진은 낚시 중도 막음(이미 있음), `IsCasting` 동안 이동·E·퀵슬롯·V가 막힘, `Allow(원인, 범위)`·`PushAllowList` | 그대로 씀. 시전 중 시계가 멈추면 `CheckOngoing`이 시전을 끊음 → 보스전 시간 정지 때 주의 (9-6) |
| 시전 지휘 | `SpellCaster.TryBegin(kind, state)` → `Resolve(request)` / `Cancel()`. **응답 제한 8초**(`CastTimeoutSeconds`)가 모든 시전에 걸림 | 그리기는 카운트다운 3 + 15초라 8초에 끊긴다 → 그리는 동안은 제한을 세지 않게 (9-3) |
| 판정과 결과 적용 | `Resolve` 안에서 판정과 효과 적용이 한 번에 일어남 | 기획은 "바닥 마법진이 먼저 그려지고 효과" → 판정과 적용을 둘로 나눔 (9-3) |
| 연출 | `SpellCastPresenter`: `Began` → 손 당기기·유지, 성공 → 뻗기+지팡이 빛, 실패 → 되돌리기. 시작 없이 성공하면 바로 뻗기 | 마법진은 그리는 동안 **가만히 서 있어야** 함 → 마법진 시작 때는 손을 올리지 않게 (그 외는 그대로) |
| 효과 | `ActiveSpellEffects`(지속, 게임 분, 재시전 = 시간만 새로), `SpellCaster.OneShotCast` 이벤트(일회성) | 찾아라 = 지속, 불꽃 = 일회성으로 그대로 들어감 |
| 주문 데이터 | `SpellDefinition`에 `TemplateId`·`FreeDraw`·`EverydayCastable`, `SpellEffectKind.Reveal/Firework` 자리 있음. 카탈로그에는 음성 3개만 | 찾아라·불꽃 에셋 추가. 스킬 HUD는 음성 주문만 읽으므로 **자동으로 마법진 칸이 안 생김**(기획 확정과 같음) |
| HUD | `SpellCastHudView`: 음성이 아닌 입력의 실패는 `SpellFailKey`/`SpellNotAllowed` 문구 | 마법진 실패 문구 "실패 / 다시 그리기"만 새 키로 |
| 기록 | `SpellAttemptLogger`가 `Resolved`를 받아 jsonl (입력 종류 칸 있음) | 마법진 시도도 자동으로 남음. 도안별 점수·획 수만 덧붙임 |
| 입력 | Gameplay 맵에 C 없음. SideScroll 맵 C = `ToggleCameraFollow` (`SideScrollInputReader.cs:40`). 게임에서 마우스 왼쪽을 쓰는 곳 없음(디버그 제외) | C 액션 추가, 복도 C 삭제 |
| Esc | `GameplayKeyRouter.OnCancel`: 화면 닫기 → 낚시 취소 → 책 열기 | 그리기 화면이 열려 있으면 **먼저** 마법진 취소 |
| 24시 | `GameClock.DayEndReached` → `DayFlow.EndDay` | 그리는 중이면 즉시 끊기(판정·효과 없음) |
| 모듈 `DrawingSession` | 도안 **하나**와만 비교, 끝내기는 제한 시간뿐(일찍 끝내기 없음), 도안이 없으면 시작 못 함 | 모듈에 작게 추가 (9-4) |
| 모듈 화면 | `DrawingAreaView`·`UIPolylineGraphic`은 **Debug 어셈블리**, 레거시 Text·맑은 고딕 | 게임 화면은 UI 어셈블리에 새로 (Galmuri TMP), 모듈 Debug는 테스트 씬 전용으로 둠 |
| 숨은 대상 | 게임에 "숨은 재료·대상" 개념이 아직 없음 | 찾아라가 찾을 표식 부품을 새로 둠 (9-7) |

### 9-2. 한눈에 보기

```
 C 키 (Gameplay·SideScroll 맵 새 액션 DrawSpell)        과외·장면 (나중)
        │ ISpellCastInput.DrawSpellPressed                    │ GameContext.SpellDrawing.Open(SpellDrawingRequest)
        ▼                                                     ▼
[Gameplay] DrawingSpellInput ── 그리기 한 번을 지휘 (플레이어에 붙음, 3D·복도 공용)
        │  ① SpellCaster.TryBegin(MagicCircle, Drawing)   ← 차단·허용은 공통 SpellCastGate
        │  ② 모듈 DrawingSession: 카운트다운 3초 → 그리기 15초 (C = 일찍 끝내기, Esc = 취소)
        │  ③ 모듈 SpellCircleClassifier: 배운 마법진 도안 전부와 점수 → SpellCandidate 목록
        │  ④ SpellCaster.Judge(request)  ← 공통 SpellCastJudge (0.75, 점수 차, 배움, 허용)
        │  ⑤ 성공: FloorCircleView 바닥 마법진 그리기 → SpellCaster.Complete(attempt) → 효과 + 뻗기 동작
        │     실패: SpellCaster.Complete(attempt) → HUD "실패 / 다시 그리기"
        ▼
[Core]  SpellDrawingPad ── 화면이 읽는 상태 (열림·단계·남은 시간·가이드 획·그린 획) + 화면이 넣는 획 입력
        SpellDrawingRequest / SpellDrawingRules ── 과외·장면이 바꾸는 값 (가이드·판정 방식, 시간 정지, 자유 그리기 주문)
[UI]    SpellDrawingPadView ── 그리기 화면 (Galmuri, 바깥 원 0.35, 남은 시간, "C: 끝내기 / Esc: 취소", 3·2·1)
[Gameplay 효과] RevealSpellEffect(찾아라, 지속) · FireworkSpellEffect(불꽃, 일회성, 그린 선 모양)
```

- **입력 방식 설정과 상관없이** C는 항상 동작한다 (음성/스킬 어느 쪽이든). 스킬 HUD에는 마법진 칸을 만들지 않는다.
- 화면(책·대화 등)이 아니라 **HUD 위 오버레이**로 띄운다: 화면 스택에 올리면 시계가 멈추고 시전 차단에 걸리기 때문 (일상 루프는 그리는 동안 시간이 흘러야 함).

### 9-3. 공통 기반에서 고치는 곳 (작게, 음성 동작은 그대로)

| 파일 | 고칠 점 | 이유 |
|---|---|---|
| `Core/Spells/SpellConfig` | `_minMargin` → **마법진 전용 값** `CircleMinMargin`(기본 **0.10**, 9-5), `MarginFor(input)` (음성·스킬 = 0) | 지금은 모든 입력에 걸림. 문서상 "마법진 분류용"이므로 의미만 맞춤 |
| `Core/Spells/SpellCastJudge` | 점수 차 검사에 `MarginFor(request.Input)` 사용 | 위와 같음 |
| `Core/Spells/SpellCastRequest` | 그린 획 요약을 담을 `Payload`(object, 마법진 = 그린 획·도안별 점수) 추가 | 불꽃이 그린 선을, 시험·기록이 도안별 점수를 읽음 |
| `Core/Spells/SpellAttempt` | `Payload` 그대로 전달 | 위와 같음 |
| `Gameplay/Spells/SpellCaster` | `Resolve` = `Complete(Judge(request))`로 둘로 나눔(공개). 응답 제한은 채널 상태가 `Drawing`이면 세지 않음 | 바닥 마법진 연출을 판정과 효과 사이에 끼움. 그리기는 자체 제한 시간(15초)이 있음 |
| `Gameplay/Spells/SpellCastPresenter` | 마법진(`MagicCircle`)은 음성 동작(당기기·뻗기)을 **쓰지 않음**: 시작 때 손을 올리지 않고, 성공 때 **마법진 전용 동작** `CircleCast`→`CircleRise`(바닥에 손을 내리찍고 일어남)를 튼다. 실패·취소는 아무 동작 없음 | 기획 6-3 + 사용자 결정(2026-12-15): 사용자가 넣은 내리찍기 클립을 씀 (9-6 "마법진 시전 동작") |
| `Gameplay/Spells/ISpellCastInput` | `event Action DrawSpellPressed` 추가 → `GameInputReader`·`SideScrollInputReader`가 `DrawSpell` 액션에 연결 | V·F1~F3과 같은 방식 |
| `Gameplay/Input/GameplayKeyRouter.OnCancel` | 맨 앞에 `if (c.SpellDrawing.IsOpen) { c.SpellDrawing.RequestCancel(); return; }` | Esc는 마법진 취소가 먼저 (기획 5-1) |
| `Gameplay/Spells/SpellAttemptLogger` | 마법진 시도면 `Payload`에서 도안별 점수·획 수·그린 시간 칸 추가 | 기준값·점수 차 조정 자료 |
| `UI/HUD/SpellCastHudView` | 마법진 실패 문구 = 새 키 `ui.spell.circleFail` "실패 / 다시 그리기" (허용 목록 밖도 같은 문구, 기획 6-1). 채널 `Drawing`이면 숨김(이미 계획) | |
| `Core/Common/GameContext` | `SpellDrawingPad SpellDrawing`(씬마다), `SpellDrawingRules DrawingRules`(씬마다) | 화면·과외·장면이 쓰는 창구 |

### 9-4. 마법진 모듈에 추가하는 것 (`Assets/SpellDrawing/Runtime`, 모듈 `CHANGELOG.md`에 기록)

| 이름 | 종류 | 내용 |
|---|---|---|
| `DrawingSession.FinishNow()` | 메서드 추가 | 그리기 중 C → 바로 끝냄(지금 private `Finish`를 공개 진입점으로). 카운트다운 중에는 무시 |
| `DrawingSession` 판정 없이 끝내기 | 옵션 추가 | 도안이 null이어도 시작 가능, 끝나면 새 이벤트 `StrokesFinished(StrokeSet drawn, float drawSec)`만 냄. **도안이 있으면 지금과 완전히 같음**(테스트 씬·기존 테스트 영향 없음) |
| `SpellCircleClassifier` | 일반 클래스 | 그린 획 + 도안 목록 → 도안마다 `JudgeResult`(기존 `SpellJudge` 그대로), 점수 높은 순. 아래 원 빼기 옵션 |
| `SharedCircleFilter` | 일반 클래스 | "공유 바깥 원 빼기": 점의 80% 이상이 원 띠(중심 (0.5,0.5), 반지름 0.4 ± 0.04) 안에 있는 획을 뺀다. **도안과 그린 그림 양쪽에 같은 규칙** → 도안의 원 획은 저절로 빠지고, 플레이어가 원을 따라 그려도 빠짐. 값은 설정 |
| 테스트 | EditMode | 분류 1등, 원 빼기(도안·그림), 일찍 끝내기, 판정 없이 끝내기, 기존 34개 통과 |

**원 빼기를 기본으로 제안하는 이유 (기획 5-2 질문에 대한 답)** — 지금 계산을 그대로 흉내 내 찾아라 도안과 비교해 봤다 (64점, 허용 0.08, 조화 평균):

| 그린 것 | 원 포함 비교 | 원 뺀 비교 |
|---|---|---|
| 똥 도안 그대로 | 1.00 | 1.00 |
| 바깥 원만 | 0.33 | 0.00 |
| 바깥 원 + 삼각형 | **0.70** | 0.00 |
| 바깥 원 + 하트 | **0.68** | 0.01 |

- 원 포함이면 엉뚱한 모양도 원 덕분에 0.7 근처까지 올라와 기준값 0.75와 거의 붙는다. 사람이 성실히 그린 그림이 0.84~0.86(A단계)이었으니 **여유가 0.1~0.15밖에 없다.** 원을 빼면 점수 차가 안쪽 모양에서만 나서 맞는 그림과 틀린 그림이 크게 벌어진다.
- 단점: 원을 뺀 점수는 안쪽 모양만 보므로 사람 점수가 원 포함 때보다 낮게 나올 수 있다 → 기준값은 그대로 0.75로 두고 **점수표(9-10) 후 조정**. 설정에서 원 빼기를 끄면 지금 방식으로 돌아간다 (비교용).
- 찾아라 똥 모양의 가장 바깥 점은 중심에서 0.371 → 원 띠(0.36~0.44)와 살짝 겹치지만 "획의 80% 이상" 조건이라 똥 획이 빠지지 않는다 (테스트로 확인).

#### 9-4-1. 원을 포함하고 변별력을 높이는 방법 (사용자 요청 2026-12-15)

사용자 방향: **원도 채점에 넣는다.** 그 위에서 엉뚱한 그림과 맞는 그림의 점수가 벌어지게 한다.

계산 흉내 (지금 계산식 그대로, 손떨림·크기 어긋남은 코드로 만든 것. 사람 그림이 아니므로 참고용):

| 그린 것 | 지금 (전체 한 번에) | 안쪽만 | 원만 | **A. 원 20% + 안쪽 80%** | B. 지금 ≥ 0.75 그리고 안쪽 ≥ 0.6 |
|---|---|---|---|---|---|
| 똥 정확 | 1.00 | 1.00 | 1.00 | **1.00** | 통과 |
| 똥 성실히 (손떨림) | 0.85 | 0.86 | 0.84 | **0.86** | 통과 |
| 똥 조금 서툼 | 0.72 | 0.67 | 0.76 | **0.69** | 실패 |
| 똥 대충 | 0.62 | 0.53 | 0.66 | **0.56** | 실패 |
| 원 + 삼각형 | 0.65 | 0.00 | 0.86 | **0.17** | 실패 |
| 원 + 하트 | 0.61 | 0.00 | 0.86 | **0.17** | 실패 |
| 원 + 낙서 | 0.44 | 0.27 | 0.84 | **0.38** | 실패 |
| 원만 | 0.32 | 0.00 | 0.84 | **0.17** | 실패 |

- **지금 방식의 문제**: "대충 그린 똥"(0.62)과 "원 + 하트"(0.61)가 같은 점수다. 기준값을 어디에 두어도 둘을 가를 수 없다.
- **A. 부분별 채점 + 가중치 (기본안)**: 원과 안쪽 모양을 **따로** 채점해 원 20%, 안쪽 80%로 합친다. 원도 점수에 들어가지만, 원만 잘 그려서는 0.2 근처밖에 못 받는다. 엉뚱한 그림은 0.4 아래로, 맞는 그림은 0.55 이상으로 크게 벌어진다 → 기준값을 **0.6 근처로 내려** 서툰 정답에도 너그럽게 할 수 있다 (사람 점수표 뒤 결정). 비율(20:80)·기준값은 설정.
- B. 두 조건: 지금 점수 기준 0.75는 그대로 두고 "안쪽 점수 0.6 이상"을 하나 더 건다. 엉뚱한 그림은 확실히 막지만 사람에게는 더 엄격해진다 (조금 서툰 똥도 실패).
- 참고로 덜 효과적인 것: 비교 점을 원·안쪽에 반씩 나누기(원 비중이 여전히 50%), 허용 거리 좁히기(사람 점수도 같이 떨어짐), 1·2등 점수 차(도안이 여럿일 때만 도움 — 그대로 0.10 유지).

**A를 만드는 방법**
- 도안 쪽: 공유 바깥 원 = 도안의 원 획(설정의 원 모양과 같은 것), 나머지 획 = 안쪽 모양.
- 그린 쪽: 획마다 "점의 80% 이상이 원 띠(반지름 0.4 ± 0.06) 안"이면 원 획, 아니면 안쪽 획. 원과 안쪽을 **한 획으로 이어 그린 경우**는 점 단위로 나눈다 (띠 안 = 원). 찾아라 똥의 가장 바깥 점(0.371)이 띠에 걸칠 수 있어, 이 경우가 맞게 나뉘는지 테스트로 확인한다.
- 원을 안 그리면 원 점수 0 → 최대 0.8. 원은 화면에 보이니 따라 그리면 된다 (조작 안내에 "바깥 원부터 그리세요" 한 줄).
- 판정 결과에 **전체·원·안쪽 점수를 모두** 남긴다 (시험·기록·치트 표시).
- 모듈: 9-4의 `SharedCircleFilter`를 "빼기"가 아니라 **"나누기"**(`SharedCircleSplitter`)로, `SpellCircleClassifier`가 원·안쪽 점수와 가중 합을 낸다. 기존 `SpellJudge`는 그대로 두 번 부른다.

### 9-5. Core 새 클래스 (`Core/Spells/`)

| 이름 | 종류 | 역할 |
|---|---|---|
| `SpellDrawingGuide` | enum | `Full`(도안 전체), `OuterCircle`(바깥 원만), `None` |
| `SpellDrawingJudgeMode` | enum | `Classify`(배운 마법진 전부 중 1등), `Template`(지정한 주문 하나와만), `None`(판정 없음: 무엇을 그려도 통과, 빈 그림만 `NoInput`) |
| `SpellDrawingRequest` | 클래스 | **과외·장면이 부르는 입구.** `Guide`, `JudgeMode`, `Spell`(Template·None일 때), `RequireLearned`(기본 true, 과외 false), `CheckAllowList`, `ThresholdOverride`, `TimeLimitOverride`, `UseCountdown`(null = 설정), `PauseClock`, `Cause`(기록용). 기본값 `SpellDrawingRequest.Everyday` = 바깥 원만 + Classify |
| `ISpellDrawingCommands` | 인터페이스 | `bool Open(SpellDrawingRequest, Action<SpellAttempt> done = null)`, `bool IsOpen`, `RequestFinish()`, `RequestCancel()`. `DrawingSpellInput`이 구현, `GameContext.SpellDrawingCommands`로 연결 (스킬 HUD의 `ISpellSkillCommands`와 같은 방식). **과외는 C 없이 이걸 불러 화면을 연다** |
| `SpellDrawingPad` | 클래스 (씬마다) | 화면이 읽고 쓰는 창구: `IsOpen`, `Phase`(Countdown/Drawing/Finishing), `CountdownRemaining`, `TimeRemaining`, `GuideStrokes`(0~1 점 배열들), `GuideAlpha`, `Strokes`(그리는 중인 획), 이벤트 `Opened/Closed/Changed/StrokesChanged`. 화면 → `BeginStroke/AddPoint/EndStroke(0~1 좌표)`, Esc·C → `RequestCancel/RequestFinish` |
| `SpellDrawingRules` | 클래스 (씬마다) | **장면이 지정하는 자리.** `Push(cause, rule)` / `Pop(cause)` (허용 목록과 같은 방식, 가장 최근 것). 규칙: `PauseClockWhileDrawing`(보스전), `FreeDrawSpell`(장면이 불꽃 모드를 켤 때 C로 여는 그리기가 이 주문의 자유 그리기가 됨: 가이드 없음 + 판정 없음), `Guide` 덮어쓰기 |

- 장면 예: 보스전 = `SpellGate.PushAllowList("보스전", Allow_Boss)` + `DrawingRules.Push("보스전", 시간 정지)`. 축제 = `DrawingRules.Push("축제", FreeDrawSpell = 불꽃)` + `SpellGate.Allow("축제", …)`. **이번엔 규칙만 만들고 치트로만 켠다.**
- 불꽃을 못 배웠을 때 무 모양 불꽃(축제)·첫 수업의 무: 무 모양 획 데이터와 `FireworkSpellEffect.Play(획)`까지만 준비. 언제 무로 바꿀지는 축제·첫 수업 작업이 정한다.

### 9-6. Gameplay (`Gameplay/Spells/`)

| 이름 | 역할 |
|---|---|
| `DrawingSpellInput` (플레이어에, `IGameContextBinder`, `ISpellDrawingCommands`) | C: 닫혀 있으면 `Open(장면 규칙 반영한 Everyday 요청)`, 열려 있으면 `RequestFinish`. `Open`: `SpellCaster.TryBegin(MagicCircle, Drawing)`(막히면 무반응) → 가이드 획 만들기 → 모듈 `DrawingSession`(판정 없이 끝내기 모드) 시작 → 매 프레임 `Tick(unscaled dt)`, 패드 획 입력을 세션으로 → 끝나면 후보 만들기 → `SpellCaster.Judge` → 성공이면 바닥 마법진 다음 `Complete`, 아니면 바로 `Complete`. 시간 정지 요청이면 `TimePause.Push("마법진")` + `SpellGate.Allow("마법진", ClockPause)`(정지가 시전을 끊지 않게), 닫을 때 풀기. 24시(`Clock.DayEndReached`)·씬 이동·화면 열림이면 `Cancel` |
| 후보 만들기 | `Classify`: 카탈로그의 마법진 주문 중 **배운 것 + `EverydayCastable` + 도안 있음** (기획 5-1: 안 배운 도안은 목록에 없음 → `RequireLearned`가 없어도 실패하지만, 판정 결과는 `LowSimilarity`). 후보 0개면 `NoInput`이 아니라 `LowSimilarity`로 실패. `Template`: 그 주문 하나. `None`: 그 주문을 유사도 1로(빈 그림이면 `NoInput`) |
| `SpellDrawingConfig` (SO, `Data/Spells/`) | 모듈 `DrawingSessionSettings`·`JudgeSettings`·`SpellTemplateLibrary` 참조(모듈 기본 에셋 재사용), 공유 원(중심·반지름·72분할), 원 빼기(켬, 띠 0.04, 80%), 가이드 투명도 0.35, 바닥 마법진·불꽃·찾아라 표시 값, 무 모양 획. 제한 시간·카운트다운·기준값은 각각 모듈 설정·`SpellConfig`에 이미 있으므로 겹쳐 두지 않음 |
| `FloorCircleView` (플레이어에) | 그린 획(0~1)을 **모든 맵에서 발밑 바닥에** 빛나는 선으로: `LineRenderer` 획마다, 가산 재질(기존 `VoxelMagic/Sprite Additive`), 0.6초 동안 선이 그려지고 → **선을 따라 복셀 빛이 위로 쫙 솟음** → 사라짐. 크기 반지름 1.2m. **도안이 아니라 그린 선 그대로** |
| `RevealSpellEffect` (`ISpellEffect`, Reveal) | 켜진 동안 범위 안 `RevealTarget`을 "드러남"으로, 끝나 가면 "끝나 감", 꺼지면 끔 (**보이는 효과는 셰이더 단계**). 시계가 멈추면 지속 시간도 멈춤(`ActiveSpellEffects` 그대로) |
| `RevealTarget` (대상에 붙이는 부품) | 찾아라에 걸리는 표식. 스스로 등록, `IsRevealed`·`IsEndingSoon`, 바뀌면 이벤트. 이번엔 **뒷산 채집물**과 치트로 놓는 시험 표적에 붙임 |
| `FireworkSpellEffect` (`ISpellEffect`, Firework, 일회성) | `OneShotCast`를 받아 `Payload`의 그린 획을 하늘에 그 모양 그대로 불꽃(파티클을 획 점마다 순서대로 터뜨림). 치트 강제 시전처럼 획이 없으면 하트 시범 도안으로 |
| `SpellDrawingTemplates` (어댑터) | `SpellDefinition.TemplateId` → 모듈 `SpellTemplateLibrary.FindById`. 책 "마법진 종류" 탭이 쓸 **도안 그림 꺼내기**(`GameContext` 포트 `ISpellCircleGuides.TryGetGuide(spell, out 획)`)도 여기서. 탭 UI는 만들지 않음 |

**바닥 마법진 (기획 6-2, 11장 6번) — 사용자 결정 2026-12-15**
- **복도를 포함한 모든 맵에서 발밑 바닥(XZ 평면, 살짝 띄움)에 그린다.** 복도 전용 모양(타원·공중)은 만들지 않는다.
- 연출 순서: 바닥에 그린 선이 그려짐(0.6초) → **선 위 점들에서 작은 복셀(정육면체) 빛 조각이 위로 쫙 솟구침**(1초 안팎, 위로 갈수록 작아지며 사라짐) → 바닥 선이 옅어지며 사라짐. 마법진 전용 동작의 **손이 바닥에 닿는 순간(`CircleImpact` 이벤트)**에 바닥 선이 그려지기 시작한다 (클립이 없으면 설정한 지연 뒤).
- 복셀 빛: 파티클 시스템(메시 = 정육면체, 가산·발광 재질), 그린 선을 따라 점마다 뿜음. 색·높이·개수·시간은 `SpellDrawingConfig`. 새 셰이더 없이 기존 가산 셰이더로.
- 복도는 옆에서 보는 카메라라 바닥 선 자체는 얇게 보일 수 있다 → 솟는 복셀 빛이 주로 보이게 된다. 플레이로 보고 선 굵기·빛 높이만 조정.

**마법진 시전 동작 — 사용자 결정 2026-12-15**
- 음성 주문의 시전 동작(손 당기기·유지·뻗기)과 **다른, 마법진 전용 동작**: 바닥에 손을 내리찍는 동작.
- 클립: 사용자가 넣은 `Assets/_Project/Animations/Magic/3D Student Character-7dfb50e90ee30e5b9ebab224ca025e0f.fbx` (2026-12-15 확인).

| 확인 항목 | 결과 | 처리 |
|---|---|---|
| 리깅 | **Generic**, 아바타 없음. 뼈 이름은 표준 이름(`Hips·Spine·Spine1·Spine2·Neck·Head·LeftShoulder/Arm/ForeArm/Hand·LeftUpLeg/Leg/Foot/ToeBase`, 오른쪽도 같음) + 손가락 `HandLoRA_Bip01_*` | 게임 캐릭터는 **Humanoid**로 동작을 공유한다 → 이 파일을 **Humanoid(이 모델로 아바타 만들기)**로 바꿔 게임 캐릭터(Chibi_v2·Male_v05)에 옮겨 씀. 몸 뼈 이름이 표준이라 자동 연결로 될 것으로 봄. 손가락은 이름이 달라 자동 연결이 안 되면 **손가락은 빼고**(Humanoid에서 손가락은 선택) 몸만 연결 |
| 클립 | `Take 001`, 228프레임(0~227), 30fps, 7.6초. 제자리 동작(골반 수평 위치 고정) | 루트 모션 없음 그대로 |
| 동작 구간 (오른손·골반 높이 측정) | 0~54 가만히 서 있음 · **55~70 오른손을 머리 위로 들어 올림** · 70~113 머리 위에 든 채 유지 · **114~135 쪼그려 앉으며 내리찍음** · **136 오른손이 바닥에 닿음** · 136~216 바닥을 짚고 앉아 있음 · 217~227 손을 조금 들기 시작하다 **앉은 채로 끝남(일어나는 부분 없음)** | 아래 구간 표 |
| 크기 | 모델 키 약 0.7m(머리 높이 0.68), 메시 정점 29만 개, **파일 62MB** | Humanoid로 옮기면 키 차이는 자동으로 맞춰짐. 파일 크기는 [질문 6] |

구간 (모두 `ClipImportPlan` 에셋 값이라 플레이 보고 조정. 기존 시전 클립과 같은 방식: 메뉴로 Humanoid 임포트·자르기·뒤집은 클립 생성)

| 동작 Id | 프레임 | 내용 |
|---|---|---|
| `CircleCast` | 56 ~ 170 (약 3.8초) | 손 들어 올림 → 머리 위 유지 → 내리찍기 → 바닥 짚고 잠깐. **클립 이벤트 `CircleImpact` = 136프레임**(손이 바닥에 닿는 순간) |
| `CircleRise` | 114 ~ 136을 **뒤집은 클립** (약 0.7초) | 일어나기. 원본에 일어나는 부분이 없어서 쪼그려 앉는 구간을 거꾸로 재생 (음성의 `SpellLower`와 같은 방법). 끝나면 Idle |

- 머리 위 유지(70~113, 1.4초)가 길게 느껴지면 시작 프레임을 늦추거나 두 클립으로 나눠 유지 부분을 줄인다 (플레이 보고 결정).
- 흐름: 그리는 동안 Idle로 가만히 → 성공 → `CircleCast` → `CircleImpact`(136) 순간에 바닥 마법진 선이 그려지기 시작 → 복셀 빛이 솟고 효과 시작 → `CircleRise` → Idle. 실패·취소는 동작 없음.
- 동작 도중에는 시전 중(`IsCasting`)으로 두어 이동·E·퀵슬롯을 막는다. 끝까지 약 4.5초.
- 만드는 자리: `CharacterActionId.CircleCast`·`CircleRise`, `AvatarSetup` 동작 칸 2개, 공용 Controller 상태(CircleCast → CircleRise → Idle 자동), 클립 이벤트 이름 `CircleImpact`(`CharacterAnimationEvents`). 3D·복도 캐릭터가 같은 Controller라 둘 다 된다.
- 클립 칸이 비어 있으면(다른 캐릭터 등) 동작 없이 `SpellDrawingConfig`의 지연(기본 0초) 뒤 바닥 마법진 시작.
- 지팡이: 기본은 **꺼내지 않음**(맨손으로 바닥을 짚는 동작). 설정으로 켜고 끔.

**찾아라 표시 — 사용자 결정 2026-12-15**
- 최종 모습은 **모든 것 위에 그려지는 외곽선이나 실루엣**이고, **셰이더 단계(음성 B5 숨어라 외곽선과 같은 때)에 만든다.** 이번에는 보이는 효과를 만들지 않는다.
- 이번에 만드는 것: 규칙만. 효과가 켜지면 범위 안 `RevealTarget`이 `IsRevealed = true`, 꺼지면 false. 끝나 가는 구간이면 `IsEndingSoon = true`(나중에 **느리게 깜빡이다 사라지는** 연출이 이 값을 읽음). 셰이더 단계는 `RevealTarget`에 보이는 부품만 붙이면 된다.
- 확인은 치트 "주문" 탭에 "찾아라 걸린 대상 n개" 표시로. 지금 게임에 "숨은" 대상이 없어서 뒷산 채집물과 치트 시험 표적에 붙인다.

### 9-7. UI (`UI/Spells/`, UI → Core만)

| 이름 | 내용 |
|---|---|
| `SpellDrawingPadView` | `SpellDrawingPad`만 읽음. 화면 가운데 정사각 그리기 판(테마 크기, 기본 560), 배경 반투명 종이, 가이드 획(투명도 0.35), 그린 획(진한 잉크), 위에 남은 시간, 아래 "C: 끝내기 / Esc: 취소", 카운트다운 3·2·1 크게. 전체 화면 클릭 막기(퀵슬롯·스킬 HUD 클릭 방지). 마우스 왼쪽은 판 안에서만 그려지고, 판 밖으로 나가면 가장자리에 붙임 (uGUI 포인터 이벤트 → 0~1 좌표) |
| `UiPolylineGraphic` | 선 그리기 그래픽 (모듈 Debug의 `UIPolylineGraphic`을 UI 쪽에 같은 방식으로 새로. UI가 모듈 Debug를 참조하지 않게) |
| 글꼴·문구 | 도트 TMP Galmuri, 문구는 `Texts_ko.asset` 새 키 (`ui.circle.hint`·`ui.circle.time` 등) |
| 빌더 | 메뉴 `VoxelMagic/UI/HUD 만들기/마법진 그리기`(다른 HUD 빌더와 같은 방식, `UI_Root`에 넣음) |
| 점수 | 일상 화면에는 숫자 없음. 개발 빌드의 치트 "주문" 탭 마지막 판정 칸에 도안별 점수 (이미 후보별 점수를 보여 줌) |

- 정식 아트·위치는 UI 작업(`UI_SPEC.md`)과 맞출 때 바꾼다. UI가 바뀌므로 `UI_INTEGRATION_GUIDE.md`에 "마법진 그리기 화면" 항목을 함께 적는다.

### 9-8. 입력과 복도 C 정리

- `GameControls.inputactions`: Gameplay·SideScroll 맵에 `DrawSpell`(C) 추가. SideScroll 맵 `ToggleCameraFollow` 액션·바인딩 **삭제**, `SideScrollInputReader.cs:40` 연결 삭제.
- 카메라는 지금처럼 고정 따라가기가 기본(`CorridorConfig._cameraLockedAtStart = true`). 치트 "복도" 탭의 카메라 토글은 남김(상태를 직접 바꿈). `CameraFollowState.Toggle()`은 단위 테스트가 쓰므로 **남기고** 주석의 "C 키"만 고친다.
- 문구: 복도 `SideScrollTexts.ControlsHint`(+ 복도 씬 값) "P 도트 · C 카메라 · N 밤" → "C 마법진 그리기" 줄 추가, "P 도트 · N 밤". 3D `GameTexts` 조작 안내에 "C 마법진 그리기". `DEBUG_KEYS.md` 복도 C 줄 삭제. `CORRIDOR_SIDESCROLL_SPEC.md`·`DESIGN_CORRIDOR.md`의 C 카메라 설명에 "삭제됨(마법진 키)" 한 줄.
- 그리는 동안: 이동·달리기·E·퀵슬롯·V·F1~F3은 `SpellGate.IsCasting`으로 이미 막힘. 낚시 중·화면·대화·컷씬·시계 멈춤이면 C 무반응(공통 차단, 과외·시험은 `Allow`로 예외).

### 9-9. 데이터 에셋 (`Assets/_Project/Data/Spells/`)

| 에셋 | 값 (임시, 모두 데이터에서 조절) |
|---|---|
| `Spell_Find` | id `find`, 이름 찾아라, 마법진, 도안 `spell_find`, 효과 Reveal, **지속 20게임분, 범위 15m**, 끝나 감 3분(**알림 없음** — 나중에 외곽선이 느리게 깜빡이다 사라지는 구간으로만 씀), 배우는 날 3 |
| `Spell_Firework` | id `firework`, 이름 불꽃, 마법진, `FreeDraw` 켬, `EverydayCastable` 끔, 효과 Firework, 지속 0(일회성), 배우는 날 5 |
| `SpellCatalog` | 위 두 개 추가 (치트 배우기·잊기·강제 시전 목록에 자동으로 나옴) |
| `Allow_Boss` | 찾아라만 (보스전용, 치트로 켬) |
| `SpellConfig` | `CircleThreshold 0.75`, `CircleMinMargin 0.10` |
| `SpellDrawingConfig` | 9-6 값 |
| `SpellDefinition` 칸 추가 | `_drawTimeLimit`(0 = 기본 15초): 도안마다 다른 제한 시간 자리 (`Template` 모드·과외에서 씀. 분류 모드는 기본값) |

### 9-10. 치트 (DebugTools, "주문" 탭에 줄 추가)

- 이미 있음: 마법진 주문 배우기·잊기·강제 시전(카탈로그에서 자동), 허용 목록.
- 추가: **장면 흉내** [없음 / 보스전(찾아라만 + 그리는 동안 시간 정지) / 축제(불꽃 자유 그리기)], **과외 입구 시험** 버튼 2개(전체 가이드 + 찾아라 하나 판정 + 안 배워도 됨 / 가이드 없음 + 판정 없음), **찾아라 시험 표적 놓기**(플레이어 앞 몇 m), 마지막 마법진 판정의 도안별 점수(원 포함·원 뺀 점수 둘 다).
- 에디터 메뉴 `VoxelMagic/주문/마법진 점수표`: 똥·삼각형·하트·낙서·원만 그림(코드로 만든 모양)을 찾아라 도안과 비교해 원 포함/원 뺀 점수를 콘솔 표로 → 최종 보고 "분류 점수표"의 기계 부분. 사람 손 그림 점수는 개발 빌드 기록(jsonl)에서.

### 9-11. 제작 순서 (단계마다 플레이 확인 · 보고 · 확인 받기)

| 단계 | 내용 | 확인 |
|---|---|---|
| C1. 모듈·판정 | 9-4 모듈 추가 + 9-3 Core 고침(점수 차·Payload) + 점수표 메뉴 | EditMode 전체(지금 293개 + 새 테스트), 점수표 출력 |
| C2. C키·복도 정리 | 입력 액션, 리더, Esc 순서, 복도 C 삭제, 조작 문구·문서 | 복도에서 C로 카메라 안 바뀜, 콘솔 에러 0 (완료 기준 0) |
| C3. 그리기 화면 | Core 패드·요청·규칙, `DrawingSpellInput`, `SpellDrawingPadView`(빌더로 UI_Root), `SpellCaster` 판정/적용 분리·응답 제한, 연출(가만히 → 성공 시 `CircleCast` 자리, 클립 없으면 Idle) | 3D·복도: C → 바깥 원 화면, 3·2·1, 그리기, C 끝내기·Esc 취소·15초 자동, 실패 문구, 그리는 동안 시계 흐름·이동 막힘, 책·낚시 중 C 무반응 (완료 기준 1 일부, 2, 3, 5, 8) |
| C4. 바닥 마법진·효과 | `FloorCircleView`(모든 맵 발밑 + 솟는 복셀 빛), 찾아라 규칙(`RevealSpellEffect`·`RevealTarget`, 보이는 효과는 셰이더 단계), 불꽃(`FireworkSpellEffect`) | 완료 기준 1(실루엣 대신 치트의 "걸린 대상" 표시로), 7 |
| C5. 입구·장면 자리·치트 | `ISpellDrawingCommands`·`SpellDrawingRules`, 치트 장면 흉내·과외 입구 시험, 24시 끊기, 기록기 칸 | 완료 기준 4, 6, 9 |
| C6. 점검·보고 | 완료 기준 B 0~9, `SETUP`·`CHANGELOG`·`DEBUG_KEYS`·`UI_INTEGRATION_GUIDE`, `QUEST_TIMER_SPEC.md` 시간 정지 규칙 옆에 "보스전 마법진 그리기 중 정지" 한 줄(기획 5-4), 최종 보고(기획 13장) | 사람 손 그림(똥·삼각형·하트·낙서·원만)은 사용자에게 부탁 |

- 확인은 지금처럼 MCP 프레임 넘기기 + 코드로 그린 점 넣기. 실제 마우스 그리기는 사용자 확인.
- 씬 연결은 `SpellSetupTools.Connect`(5개 플레이 씬)에 `DrawingSpellInput`·`FloorCircleView`·효과 부품을 추가해 한 번에.

#### 제작 결과 C1 (2026-12-15)
- 9-3의 Core 고침(점수 차·Payload), 9-4 모듈 추가, `SpellDrawingConfig`, 점수표 메뉴, `.gitignore`. 설계와 다른 점: 원 띠 기본 두께 ±0.04 → **±0.05**, 듬성한 도안 선(꼭짓점만 있는 삼각형 등)이 통째로 원으로 빠지는 문제가 있어 나누기 전에 0.01 간격으로 채움.
- 점수표 (메뉴 출력, 코드로 만든 그림): 똥 정확 1.00 · 성실히 0.83 · 조금 서툼 0.70 · 대충 0.59 · **원+똥 한 획 0.74**(원→똥으로 넘어가는 연결선이 안쪽 점수를 깎음) · 원+삼각형 0.17 · 원+하트 0.17 · 원+낙서 0.38 · 원만 0.17. 기준값은 0.75 그대로(사람 기록 뒤 조정).
- EditMode 303개 통과, 콘솔 에러 0.

#### 제작 결과 C2 일부 (2026-12-15) — 복도 C키 삭제
- 사용자 요청으로 C2 중 복도 C 정리를 먼저 함: 액션·연결 삭제, 카메라 고정은 치트 패널 "복도" 탭에서만. P·N 키도 사용자 요청으로 삭제 → 도트·카메라 고정·밤 모두 치트 패널 "복도" 탭에서만. `CameraFollowState.Toggle()`은 테스트가 써서 남김.
- C2의 나머지(`DrawSpell`(C) 액션 추가·입력 리더 이벤트·Esc 순서·3D 조작 안내)는 그리기 화면과 함께 C3에서 확인한다 (C를 받을 곳이 그때 생김).

#### 제작 결과 C3 (2026-12-16)
- C2 나머지(`DrawSpell` 액션·입력 리더·Esc 순서·조작 안내)와 C3를 함께 만듦. 9-2 흐름 그대로.
- 설계와 다른 점:
  - **효과 적용(`Complete`)은 손이 바닥에 닿는 순간이 아니라 내리찍기 → 일어나기 동작이 끝난 뒤.** 동작 중에도 시전 중(`IsCasting`)이라 이동·E·퀵슬롯이 막혀야 하는데, `Complete`가 시전을 끝내기 때문. 손이 닿는 순간은 `SpellCastPresenter.CircleImpacted` 이벤트로 남겨 C4 바닥 마법진이 씀. 성공 문구·효과는 그리기 끝에서 약 4.9초 뒤에 나옴 (플레이 보고 조정).
  - 동작 클립이 없는 캐릭터: `SpellDrawingConfig.NoMotionDelaySeconds`(0) 뒤 바로 적용. 동작 끝을 못 알아채면 `MotionMaxWaitSeconds`(8초) 뒤 적용 (안전장치).
  - 그리기 판 크기: 가상 px 기준 높이가 360이라 **240 가상 px**(설계의 560은 실제 화면 px 기준이었음).
  - 주문 id는 다른 주문과 맞춰 `spell_find`(설계 9-9의 `find` 대신).
  - `SpellDrawingRequest.PauseClock`·장면 규칙(`SpellDrawingRules`)·24시 끊기는 C5에서 (지금은 값만 있고 동작 안 함). 제한 시간은 요청 값 또는 모듈 설정 15초 (주문별 `_drawTimeLimit`은 C5).
- 공용 Controller 다시 만들기(`RebuildAll`)가 동굴 크리처 아바타 설정 2개에도 학생 동작 클립·새 Controller를 채워 넣어서 **되돌렸다**(크리처는 이 Controller를 쓰지 않음). 앞으로 `RebuildAll`을 돌리면 같은 일이 생기니 크리처 설정은 커밋 전에 확인.
- 확인: EditMode 307개 통과. FarmPond 플레이(코드로 점 넣기): 빈 그림 실패, Esc 취소, 찾아라 성공 → 동작 3.0초 손 닿음 · 4.9초 끝 → 효과 켜짐. **실제 마우스 그리기·3·2·1 화면 모양·복도 플레이는 사용자 확인 필요.**

#### 사용자 결정 (2026-12-16) — 일상 가이드·판 크기
- 직접 해 보니 바깥 원만 보고 외워 그리기가 어려움 → **일상 그리기도 배운 마법진의 안쪽 모양을 옅게 보여 준다** (기획서 "잠정" 항목 변경, 최종 보고에 기획 쪽 확인 필요로 올림). 설정 `_everydayShowsInnerGuide`로 되돌릴 수 있음. 배운 마법진이 여럿이면 안쪽 모양이 한 판에 겹쳐 보인다 (불꽃은 자유 그리기라 일상 분류 대상이 아님 → 지금은 찾아라 하나).
- 그리기 판 **300 가상 px**.

### 9-11-1. 설계 변경 (2026-12-16): 먼저 고르고 그리기 (A안) · 불꽃 평소 사용 — "제작 시작" 승인, C3-2 완료

**배경**: 직접 해 보니 가이드 없이 외워 그리기가 어려움 → 안쪽 가이드를 보여 주기로 함. 가이드는 한 번에 한 도안만 보여야 하므로, 그릴 마법진을 **먼저 고르는** 방식으로 바꾼다. 불꽃도 평소에 하늘로 쏘아 올릴 수 있게 한다. (기획서의 "분류"·"불꽃은 축제 전용"을 바꾸는 결정 → 최종 보고에 기획 확인 항목으로 올림)

**그리기 화면**
```
 ┌ 마법진 ┐   남은 시간 12초
 │▶1 찾아라│  ┌──────────────┐
 │ 2 불꽃  │  │   (바깥 원)    │
 └────────┘  │  고른 도안 안쪽 │  ← 옅게 (투명도 0.35)
              │     + 그린 선   │
              └──────────────┘
         1~5 고르기 · C 끝내기 · Esc 취소
```
- 판 왼쪽에 **배운 마법진 목록**(평소에 쓸 수 있는 것만): 작은 견본 그림(가이드와 같은 선, 불꽃은 하트 시범 도안) + 번호 + 이름. 고른 줄은 밝게.
- 고르기: **숫자 1~5**(퀵슬롯 키를 재사용 — 그리는 중엔 이미 퀵슬롯이 막혀 있음) 또는 **클릭**. 카운트다운·그리는 중 아무 때나 바꿀 수 있고, 이미 그린 선은 그대로 둔다.
- 처음 고른 것: **마지막으로 쓴 마법진**(씬을 넘어 기억), 없으면 목록 첫 번째. 하나만 배웠으면 목록은 보이지만 고를 필요 없음 (지금 찾아라만 있을 때 조작이 늘지 않음).
- 배운 마법진이 없으면 C 무반응 + HUD "배운 마법진이 없어요" (지금은 열리고 무조건 실패).

**판정**
- 고른 주문이 도안 주문(찾아라): 과외 입구와 같은 **지정 판정**(`Template`) — 그 도안 하나와 원 20% + 안쪽 80% 점수, 기준값 0.75(사람 기록 뒤 조정). 1·2등 점수 차 규칙은 비교 대상이 하나라 쓰지 않음.
- 고른 주문이 자유 그리기(불꽃): **판정 없음**(`None`) — 가이드는 바깥 원도 없이 빈 판, 빈 그림만 실패. 그린 모양이 그대로 불꽃 모양이 됨.
- 분류(`Classify`) 모드는 지우지 않음 (치트·시험이 쓸 수 있게 남김). 일상 C키는 더 이상 쓰지 않음.
- 설정 `_everydayShowsInnerGuide`는 그대로: 끄면 고른 마법진이어도 바깥 원만 (나중에 난이도·시험용).

**불꽃 (평소 사용, 사용자 결정)**
- `Spell_Firework`: `FreeDraw` 켬, **`EverydayCastable` 켬**(기획 9-9의 끔에서 바꿈), 효과 Firework, 일회성, 배우는 날 5.
- 연출(C4): 성공하면 플레이어 머리 위에서 **빛 덩어리가 위로 쏘아 올라가고**(약 1초, 꼬리 남김) 꼭대기에서 **그린 선 모양 그대로 터짐**(파티클을 획 점마다 순서대로). 높이·속도·색·크기는 `SpellDrawingConfig`. 3D·복도 모두.
- 축제 장면 규칙(`FreeDrawSpell`, C5)은 "불꽃을 미리 고르고 목록을 잠금"으로 바뀜. 허용 목록은 그대로.
- 불꽃 동작: 같은 내리찍기 동작을 쓸지는 [미정] — 기본은 같은 동작, 바닥 마법진 대신 쏘아 올리기.

**만드는 곳**
| 곳 | 내용 |
|---|---|
| Core `SpellDrawingPad` | `Choices`(고를 수 있는 주문 목록), `Selected`, `Select(index)`, 이벤트 `SelectionChanged`. 가이드 획은 고를 때마다 바뀜 |
| Core `SpellBook`(진행 상태) | `LastCircleSpellId` (씬을 넘어 기억, 저장 대상) |
| Gameplay `DrawingSpellInput` | 일상 요청 = 고른 주문으로 `Template`/`None`, 고르기 바뀌면 가이드 다시 만듦, 배운 게 없으면 열지 않음 + 안내 |
| Gameplay `GameplayKeyRouter` | 패드가 열려 있으면 Slot1~5 → `pad.Select` |
| UI `SpellDrawingPadView` | 왼쪽 목록(견본 `UiPolylineGraphic` + 글자, 클릭), 아래 안내 "1~5 고르기 · C 끝내기 · Esc 취소" |
| 데이터 | `Spell_Firework` 추가, 문구 키 `ui.circle.pick`·`ui.circle.noneLearned` |
| 테스트 | 패드 고르기·가이드 바뀜, 지정 판정·판정 없음 결과 |

**단계**: 지금 C3에 이어 **C3-2(고르기)**로 만들고 플레이 확인 → C4(바닥 마법진 + 찾아라 규칙 + 불꽃 쏘아 올리기).

**제작 결과 C3-2 (2026-12-16)**: 위 설계대로. 다른 점: 배운 마법진이 없을 때 안내는 시전 HUD의 잠깐 안내 줄을 씀. 목록 줄은 실행 중에 고를 수 있는 수만큼 원본 줄을 복제. 불꽃도 지금은 찾아라와 같은 내리찍기 동작(9-11-1 [미정] 기본안). 확인: EditMode 308개, FarmPond 코드 입력으로 고르기·판정 흐름. 실제 마우스·화면 모양은 사용자 확인.

**제작 결과 C4 (2026-12-16)**: 바닥 마법진·찾아라 규칙·불꽃 쏘아 올리기.
- `FloorCircleView`(플레이어): `DrawingSpellInput.CircleLanded`(손이 바닥에 닿는 `CircleImpact` 순간, 동작이 없으면 판정 직후, 이벤트가 빠진 클립이면 동작 끝)를 받아 그린 선을 발밑에 눕혀 그림. 판의 위쪽이 카메라에서 멀어지는 방향(카메라에서 보면 그린 그대로 읽힘), 공유 원이 반지름 1.2m. 0.6초 동안 그린 순서대로 선이 그려짐 → 선을 따라 복셀 빛이 위로 솟음 → 0.8초 유지 → 0.8초 흐려짐. 자유 그리기(불꽃)는 그리지 않음.
- `FireworkSpellEffect`(플레이어): `SpellCaster.OneShotCast`(불꽃)를 받아 머리 위(발 + 1.6m)에서 빛 덩어리가 1초 동안 7m 올라가고(꼬리 남김) 꼭대기에서 그린 선 모양대로(카메라를 보는 세로 면, 폭 5m) 0.5초 동안 획 순서대로 터짐. 획마다 색이 바뀜(분홍·노랑·하늘). 그린 획이 없으면(치트 강제) 하트 시범 도안. `Play(StrokeSet)` 공개(축제·첫 수업의 무 모양용).
- `RevealTarget`(대상 표식, 스스로 등록) + `RevealSpellEffect`(플레이어): 찾아라가 걸린 동안 0.25초마다 범위(주문 데이터 15m, 수평 거리) 안 표식을 "드러남", 끝나 가면 "끝나 감", 끝나면 모두 끔. 보이는 효과는 셰이더 단계. 뒷산 서식지 프리팹 4종의 줍기 대상 12개에 표식을 붙임(메뉴 `주문/찾아라 표식을 뒷산 채집물에 붙이기`).
- 공용: `SpellGlowParticles`(코드로 만든 파티클, 작은 정육면체 알갱이), 새 셰이더 `VoxelMagic/Additive Vertex Color`(기존 `Sprite Additive`는 스프라이트 전용 색 값을 써서 선·파티클에 못 씀) + 재질 `Art/Materials/SpellCircleGlow.mat`. 값은 모두 `SpellDrawingConfig`(바닥 마법진·솟는 복셀·불꽃·찾아라 칸).
- 치트 "주문" 탭: "찾아라 걸린 대상 n개 / 표식 m개", "찾아라 시험 표적 놓기"(플레이어 앞 4m 상자, 드러나면 하늘색·끝나 가면 주황·아니면 회색).
- 다른 점: 설계의 `ISpellEffect` 인터페이스는 프로젝트에 없어서 각자 이벤트(`ActiveSpellEffects`·`OneShotCast`)를 읽는 부품으로 만듦. 복도(옆에서 보는 카메라)에서는 바닥 마법진이 눕혀져 있어 거의 선으로 보일 수 있음 → 플레이 보고 정함.
- **사용자 피드백 (2026-12-16)**: 바닥 선을 더 두껍고 픽셀로 → `LineRenderer` 대신 **격자 칸(0.07m)으로 채운 픽셀 선, 두께 3칸**(`_floorPixelSize`·`_floorBrushPixels`). 격자는 카메라 기준 축에 맞춰 화면에서 네모로 보임. 칸이 그린 순서대로 채워지고, 솟는 복셀도 칸 위치에서. 찾아라 도안이 둥글다는 의견 → 각진 3단·계단 3단 후보를 보였으나 **지금 도안 그대로 두기로 함**. 이어서 "너무 단색" → 바닥 칸마다 **흰색 → 옅은 하늘 → 하늘색 그라데이션**에서 색을 고름(붓 가운데 = 흰색 쪽, 가장자리·뒤에 그린 곳 = 하늘색 쪽, 칸마다 조금 무작위; 비중은 `_floorEdgeWeight`·`_floorAlongWeight`·`_floorRandomWeight`), 솟는 복셀도 같은 그라데이션에서 무작위(`_floorGradient`·`_riseGradient`, 단색 `_floorColor`·`_riseColor`는 없앰). 방향: 카메라 기준 → **플레이어가 바라보는 방향이 판의 위쪽**(픽셀 격자도 플레이어 축).
- **불꽃 높이 — 사용자 결정 (2026-12-16)**: 7m는 화면 밖이라 안 보임(복도는 천장도 있음). 카메라가 따라가는 대신 **일상은 화면 안에서 터짐**: 쏠 때마다 지금 카메라로 그린 모양의 네 귀퉁이가 화면 여유(8%) 안에 들어오는 가장 높은 높이를 최대 7m부터 0.2m씩 내려가며 찾고, 안 되면 크기를 0.85배씩 줄임(최소 높이 0.3m·최소 크기 0.8m, `_fireworkFitToView` 끄면 예전처럼 최대 높이). 크기를 줄이면 알갱이 크기·간격·퍼짐도 같은 비율로 줄임. **축제처럼 높이 쏘는 장면은 `FireworkSpellEffect.PlayAt(획, 높이, 크기)`**(C5 장면 규칙이 씀, 카메라 연출은 축제 작업). 확인: FarmPond 높이 1.75m·크기 5m, 복도 높이 0.4m·크기 1.6m로 하트가 화면 안에 다 들어옴(밝은 벽 앞에서는 더하기 합성이라 색이 옅게 보임).
- 확인: EditMode 308개, FarmPond(코드 입력): 찾아라 그림 → 3.0초에 바닥에 닿음 → 바닥 선 2획·폭 2.46m·발 높이 → 성공·찾아라 걸림 → 4m 표적 드러남·40m 표적 안 드러남, 불꽃 → 머리 위 약 8.4m에서 알갱이 189개 폭 약 3m로 터짐. 콘솔 에러 0. 모양·색·속도는 사용자 확인.

**제작 결과 C5 (2026-12-16)**: 장면 규칙·과외 입구·치트·24시·기록기.
- Core `SpellDrawingRules`(`GameContext.DrawingRules`, 씬마다): `Push(원인, SpellDrawingRule)`/`Pop(원인)`, 가장 최근 것 적용. 규칙: `PauseClockWhileDrawing`(보스전), `LockedSpell`(축제: 이 주문만 골라 두고 목록 잠금, 안 배워도 씀), `FireworkHeight`·`FireworkSize`(있으면 화면 맞춤 없이 그 높이·크기로 `PlayAt`). 설계의 `FreeDrawSpell`·`Guide` 덮어쓰기는 9-11-1 고르기 방식으로 `LockedSpell` 하나로 바뀜.
- 시계 정지: 요청 `PauseClock` 또는 규칙이면 열 때부터 닫힐 때(성공 동작 끝 포함)까지 `TimePause`(게임 시계만, 원인 "마법진 그리기") + 그 정지로 시전이 끊기지 않게 `SpellGate.Allow(같은 원인, ClockPause)`.
- **제한 시간 — 사용자 결정 (2026-12-16)**: 불꽃은 제한 시간 없음(C로 끝낼 때까지). `SpellDefinition._noDrawTimeLimit`·`_drawTimeLimit`(0 = 기본 15초). 순서 = 요청 값 → 주문 "없음"(무한대) → 주문 값 → 설정 기본 (`SpellDrawingRequest.ResolveTimeLimit`). 제한이 없으면 "남은 시간" 표시를 숨김. 24시 끊기는 그대로.
- 24시: `GameClock.DayEndReached`에서 그리는 중·성공 동작 중이면 판정·효과 없이 닫음.
- 데이터: `Allow_Boss`(보스전, 찾아라만) 새로 만들어 카탈로그에, `Allow_Festival`에 불꽃 추가, 불꽃 제한 시간 없음 (`SpellDrawingSetup.EnsureCircleRules`, 기본값 만들기에 포함).
- 기록기: 마법진이면 `circleCause`·`drawSeconds`·`strokeCount`·`circleTemplate`·`circleScore`·`circleRingScore`·`circleInnerScore` 칸 추가. 판정 결과(도안별 점수)는 `SpellAttempt.Payload`(`SpellDrawingResult.Matches`)와 과외 입구 `Open(요청, 끝났을 때 콜백)`으로 읽음 (완료 기준 9).
- 치트 "주문" 탭: 장면 흉내 [없음 / 보스전(찾아라만·시간 정지) / 축제(불꽃 잠금·높이 12m·크기 8m)], 과외 시험 ①(전체 가이드·찾아라 판정·안 배워도 됨) ②(가이드 없음·판정 없음) + 결과 줄, 마지막 마법진 판정의 도안별 점수(원·안쪽·원 포함). 치트 어셈블리가 모듈(`VoxelMagic.SpellDrawing`)을 참조하게 함.
- 확인: EditMode 310개(새 2개), FarmPond(코드): 불꽃 열면 제한 없음, 축제 규칙 → 목록 1줄·잠김·안 배워도 불꽃, 보스전 규칙 → 5초 동안 게임 분 그대로·그리기 유지, 닫으면 정지·건너뛰기 풀림, 24시 → 바로 닫힘·시전 끝, 과외 ① 안 배운 찾아라 성공 1.00·결과 콜백·Payload, 기록기 줄에 마법진 칸. 콘솔 에러 0.

### 9-11-2. 설계 (2026-12-16): 불꽃 시전 동작 바꾸기 (기획 6-3 결정) — "제작 시작" 승인, 완료

**지금**: 불꽃도 찾아라와 같은 내리찍기 → 일어나기(약 4.9초)를 하고, 동작이 다 끝난 뒤 `Complete` → `OneShotCast`에서 불꽃이 올라간다.
**바꾼 뒤**: 오른손을 머리 위로 뻗는 동작(`Standing 1H Cast Spell 01`, 69프레임 ≈ 2.3초). **손이 꼭대기에 닿는 22프레임에 그 손에서 불꽃이 올라가고**, 동작이 끝나면 `Complete`(성공 문구·기록).

| 할 것 | 내용 |
|---|---|
| 파일 | `Downloads/Standing 1H Cast Spell 01.fbx` → `Assets/_Project/Animations/Magic/Lite Magic Pack/` (복사 전 확인). 같은 폴더 1H 시전 파일과 같은 Humanoid 임포트. 커밋함 |
| 동작 칸 | `CharacterActionId.FireworkCast` 추가, `AvatarSetup._fireworkCast`, `CharacterActionConfig._fireworkCastSpeed`. 공용 Controller: FireworkCast → Idle (일어나기 칸 없음) |
| 클립 자르기 | `ClipImportPlan`에 이 파일 줄 하나: 구간 "Firework Cast" 0~끝, 이벤트 `CircleRelease` 22/69 → **이벤트 위치는 표 에셋 값**(기획 "데이터로"). 메뉴 `VoxelMagic/주문/불꽃 동작 클립 준비 (+ 공용 Controller 다시 만들기)` |
| 어떤 동작을 할지 | 주문 데이터 `SpellDefinition._circleAction`(기본 `CircleCast` = 내리찍기, 불꽃 = `FireworkCast`). `SpellCastPresenter.PlayCircle(주문)`이 그 칸을 튼다. 클립이 없는 캐릭터는 지금처럼 지연으로 대신 |
| 순간 이벤트 | 내리찍기의 `CircleImpact`(손이 바닥)와 불꽃의 `CircleRelease`(손이 꼭대기)를 **같은 "순간" 이벤트**로 받음 → `DrawingSpellInput.Land()` → `CircleLanded`. 바닥 마법진은 지금처럼 자유 그리기 주문은 건너뜀 |
| 불꽃 쏘는 때 | `FireworkSpellEffect`가 `CircleLanded`(불꽃 주문)에서 쏨. 그 뒤 같은 시도의 `OneShotCast`는 건너뜀(같은 그림이면). 그리기 없이 성공한 시전(치트 강제)은 지금처럼 `OneShotCast`에서 바로 |
| 출발점 | 새 설정 `_fireworkFromHand`(켬): 쏘는 순간 **오른손 위치**에서 올라감 (`Animator` 오른손 뼈). 끄거나 뼈가 없으면 지금처럼 발밑 + 1.6m |
| 대기 값 | 불꽃 전용 `_fireworkMotionMaxWaitSeconds` 4초(동작 2.3초 + 여유, 끝을 못 알아챌 때 안전장치). 내리찍기는 8초 그대로. 동작 없는 캐릭터 지연 `NoMotionDelaySeconds` 0 그대로 |
| 화면 맞춤 | 출발점이 손(약 2m)으로 올라가므로 화면 맞춤 계산도 그 출발점 기준 (지금 코드가 출발점을 쓰므로 함께 바뀜) |

- 확인: FarmPond(3D)와 복도에서 불꽃을 그려(코드로 점 넣기) 성공 → 22프레임쯤 손 끝에서 불꽃이 올라가는지 캡처, 동작 끝 → 성공 문구, 그동안 이동 막힘, 콘솔 에러 0. 찾아라 내리찍기는 그대로인지. EditMode 전체.
- 주의: 공용 Controller 다시 만들기가 동굴 크리처 아바타 설정 2개에도 클립을 채우므로(C3) 커밋 전에 되돌린다. → 아래 결과에서 메뉴를 고침.

**제작 결과 (2026-12-16)**
- 위 표대로 만듦. 클립 "Firework Cast" 2.27초(30fps), 이벤트 0.72초. 불꽃 주문 데이터 `_circleAction = FireworkCast` (`EnsureCircleRules`가 설정).
- **공용 Controller 다시 만들기 고침**: Humanoid 아바타가 없는 모델(동굴 크리처 2개, 프리팹 모델)은 건너뜀("Humanoid 모델이 아니라 건너뜀" 줄). 이제 크리처 설정을 되돌릴 일 없음. 학생 설정 6개에는 `_fireworkCast` 칸만 채워짐.
- **설계와 다른 점**: 성공 동작 대기 시간(`_waitTimer`)을 실제 시간 → **게임 시간**으로. 동작(Animator)이 게임 시간으로 도는데 대기만 실제 시간이라, 게임이 느리게 돌면(확인용 0.1배속) 안전장치 4초가 동작보다 먼저 끝나 손을 뻗기 전에 쏘았음.
- 확인 (코드로 하트 그림 넣기): FarmPond — 그리기 끝 → 손 뻗기 동작, 0.72초에 손(0.94m, 머리 0.80m 위)에서 불꽃, 1.54초 뒤 동작 끝 → 성공·시전 끝, 불꽃 한 번만. 복도 — 0.1배속에서도 0.72초, 손 0.75m·머리 0.64m, 성공. 찾아라는 내리찍기(대기 8초) 그대로. EditMode 310개 통과, 콘솔 에러 0. **실제 마우스로 그려 보는 것과 1배속 눈 확인은 사용자 확인 필요.**
- 플레이 캐릭터가 치비(머리 0.8m)라 손이 머리보다 약 14cm 위다 (기획의 "45cm 위"는 원래 Mixamo 체형 기준).

### 9-12. 만들지 않는 것
찾아라의 보이는 외곽선·실루엣과 깜빡임(셰이더 단계), 과외 흐름(대화·성공 2회·진도), 축제·시험·보스전 본편, 첫 수업 무 연출, 책 "마법진 종류" 탭 UI, 포획 마법진, 등급, 펜·터치, 마력·재사용 대기, 정식 UI 아트, 음성 B5 효과.

### 9-13. 질문과 답

| # | 질문 | 답 (2026-12-15) |
|---|---|---|
| 1 | 찾아라 표시 | **모든 것 위에 그려지는 외곽선·실루엣, 셰이더 단계에서.** 이번엔 규칙(`RevealTarget` 드러남·끝나 감)만 |
| 2 | 바닥 마법진 | **모든 맵(복도 포함) 발밑 바닥에** 그리고, 그린 선에서 **복셀 빛이 위로 쫙 솟는** 연출 |
| 3 | 분류에서 공유 바깥 원을 빼고 비교할지 (9-4) | **원도 채점에 넣는다. 9-4-1 A안: 원·안쪽을 따로 채점해 원 20% + 안쪽 80%** (사용자 결정). 기준값은 사람 점수표 뒤 조정(0.6 근처 예상, 처음엔 0.75 그대로 두고 기록 보고 내림) |
| 4 | 찾아라 임시 값 | 지속 20게임분 · 범위 15m. **끝나 감 알림 없음** — 나중에 외곽선·실루엣이 느리게 깜빡이다 사라짐 |
| 5 | Esc 취소를 음성 시전에도 넣을지 | **넣지 않음.** 음성은 V로만 (꾹 누르기 = 떼기, 눌러서 전환 = 한 번 더 누르기, 지금 동작 그대로). Esc 취소는 UI가 뜨는 마법진만 |
| 6 | 내리찍기 FBX(62MB, 메시 정점 29만 개) 저장소 처리 | **기본안: 동작만 `.anim` 클립으로 뽑아 `Animations/Magic/Circle/`에 저장하고, FBX 원본은 커밋에서 뺀다**(`.gitignore`에 그 파일 한 줄 — 폴더 밖 파일 수정이라 승인 필요). 공개 저장소이고 GitHub는 50MB 넘는 파일에 경고. 대안: Lite Magic Pack 1H처럼 FBX를 그대로 커밋(62MB, 100MB 제한 안) |

### 9-14. [미정] 항목 기본 처리 (최종 보고에 다시 모음)
기획 11장: 1 기준값 0.75 유지(점수표 뒤 조정) · 2 찾아라 20분·15m · 3 원 포함 부분별 채점(9-4-1) + 점수 차 0.10 · 4 음성 끔 대체(음성 보고서 6-3과 같이 기획 결정 대기, 이번엔 손대지 않음) · 5 포획 보류 · 6 복도도 다른 맵처럼 발밑 바닥 + 솟는 복셀 빛(질문 2 답).
