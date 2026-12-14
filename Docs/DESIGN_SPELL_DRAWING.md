# 마법진 적용 설계

> 상태: **A단계(이식) 제작 완료 (2026-12-14 "제작 시작" 승인) — 사용자 손 그리기 확인 대기.** B단계(게임 연결)는 A 확인 뒤 이 문서에 이어 적는다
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
