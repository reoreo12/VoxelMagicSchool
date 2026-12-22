# 설정 · 패키지 기록

프로젝트 설정이나 패키지를 바꿀 때마다 여기에 기록한다.

## 기본 환경 (2026-10-29 확인)
- Unity 6000.0.38f1, URP 17.0.3
- 입력 처리: Both (구 Input Manager + 새 Input System 1.13.0) — 변경하지 않음

## Git 브랜치 (2026-11-03 사용자 결정)

| 브랜치 | 올리는 작업 | 비고 |
|---|---|---|
| `feature/prototype-farm-fishing` | 프로토타입 1: 의뢰·농사·낚시 루프 (`Prototype_FarmFishing`) | 마지막 커밋 `4b9921f`. 이후 농장 맵 아바타·줌·그림자(`3c98754`)는 복도 브랜치에 들어가 있음 |
| `feature/prototype-corridor` | 프로토타입 2: 횡스크롤 복도 (`Corridor_SideScroll`), 복도 캐릭터 | 지금 작업 중 |
| `feature/tool-animation-lab` | 툴: 애니메이션 랩(`Scenes/Tools/AnimationLab`, `Scripts/Tools/`), 아바타 파이프라인 | `3c98754`에서 분기. **앞으로 랩 관련 변경은 여기에만** |

- 세 브랜치는 공용 코드(Core, 아바타 파이프라인, 폰트 등)를 함께 쓴다. 한 브랜치의 공용 변경이 다른 브랜치에 필요하면 그때 병합 여부를 사용자에게 묻는다.
- 커밋 전에 지금 브랜치가 작업 종류와 맞는지 확인하고, 다르면 브랜치를 바꿀지 먼저 묻는다.

## 패키지

| 날짜 | 패키지 | 버전 / 출처 | 이유 | 승인 |
|---|---|---|---|---|
| 2026-10-30 | MCP for Unity (`com.coplaydev.unity-mcp`) | `https://github.com/CoplayDev/unity-mcp.git?path=/MCPForUnity#v10.3.0` | Claude Code가 에디터를 조작(씬 구성, 플레이 모드, 콘솔 확인)하기 위함. STT_Prototype과 같은 버전으로 고정 | 사용자 승인 |
| 2026-11-05 | 2D Tilemap Editor (`com.unity.2d.tilemap`) | 1.0.0 (Unity 레지스트리, 6000.0.38f1에 맞는 유일한 버전) | 타일 에디터 테스트 씬: `Window > 2D > Tile Palette` 창으로 바닥 칠하기 (`DESIGN_TILEMAP.md`) | 사용자 승인 |
| 2026-11-05 | 2D Tilemap Extras (`com.unity.2d.tilemap.extras`) | 4.1.2 (Unity 레지스트리 추천 버전. 최신 10.0.1은 이 에디터와 맞지 않음) | Rule Tile로 풀↔흙 경계 자동 배치 (`DESIGN_TILEMAP.md` 6장) | 사용자 승인 |
| 2026-11-19 | 2D Sprite (`com.unity.2d.sprite`) | 1.0.0 (Unity 레지스트리) | UI 스프라이트 9-slice 경계 확인·수정(Sprite Editor), 시트 자르기 API(`ISpriteEditorDataProvider`). 브랜치 `feature/tool-UI-editor`, `UI_SPEC.md` | 사용자 승인 ("UI 제작에 필요하다면 설치") |
| 2026-12-11 | whisper.unity (`com.whisper.unity`) | `https://github.com/Macoron/whisper.unity.git?path=/Packages/com.whisper.unity#1.4.0` (커밋 e951e4a4, MIT). 네이티브 라이브러리 약 80MB는 `Library/PackageCache`에만 깔려 저장소에 들어가지 않음 | 음성 주문의 한국어 받아쓰기(Whisper, PC 안에서 실행). STT_Prototype과 같은 버전. 브랜치 `feature/voice-spell`, `DESIGN_VOICE_SPELL.md` | 사용자 승인 ("제작 시작") |

## 에셋 가져오기

| 날짜 | 내용 | 위치 | 이유 | 승인 |
|---|---|---|---|---|
| 2026-10-30 | Pretendard 폰트 v1.3.9 (Regular) | `Assets/_Project/Fonts/Pretendard/` (원본 otf, `OFL.txt`) | 한글 TMP 고정 폰트 에셋의 원본. GitHub `orioncactus/pretendard` 저장소에서 받음. SIL OFL 1.1이라 게임에 넣어 배포 가능 | 사용자 승인 |
| 2026-11-20 | 갈무리9·갈무리7 픽셀 폰트 (Regular, v2.40.4 배포본) + 라이선스 | `Assets/_Project/Art/Font/Galmuri9.ttf`, `Galmuri7.ttf`, `Galmuri_LICENSE.txt` | 의뢰 바 등 작은 글씨 시험 (갈무리11보다 작은 같은 가족). GitHub `quiple/galmuri` 저장소 `dist/`에서 받음. SIL OFL 1.1 (게임에 넣어 배포 가능, 폰트 단독 판매 금지) | 사용자 승인 |
| 2026-11-20 | Silver(`Silver.ttf`), 네오둥근모 Pro(`NeoDunggeunmoPro-Regular.ttf`) | `Assets/_Project/Art/Font/` | 작은 글씨 후보 비교. 사용자가 직접 넣음. **라이선스 파일 없음 → 확인 필요** | 사용자 제공 |
| 2026-10-30 | TMP Essential Resources | `Assets/TextMesh Pro/` (Fonts, Resources, Shaders, Sprites) | 한글 TMP 폰트 사용. uGUI 2.0에 포함된 리소스를 가져온 것이라 외부 다운로드 없음 | 사용자 승인 |
| 2026-12-11 | 음성 인식 모듈 VoiceSTT (Runtime·Debug·Editor·Tests + 문서) | `Assets/VoiceSTT/` → 2026-12-17 옮김: 코드 `Assets/_Project/Scripts/Voice`·`Scripts/Debug/Voice`·`Scripts/Editor/Voice`·`Tests/Voice`, 프리팹 `Prefabs/Voice`, 문서 `Docs/VoiceSTT/` (에디터 안에서 옮겨 GUID 유지, 어셈블리 이름·참조 그대로. 모델은 StreamingAssets에 그대로) | STT_Prototype의 `Assets/VoiceSTT/`를 복사 (.meta 포함, GUID 유지). 게임용으로 예열 기능 추가 (모듈 `CHANGELOG.md`) | 사용자 승인 |
| 2026-12-16 | Mixamo 동작 `Standing 1H Cast Spell 01.fbx` (518,176 B, 69프레임) | `Assets/_Project/Animations/Magic/Lite Magic Pack/` | 불꽃 마법진 손 뻗기 동작 (기획 6-3). 사용자 PC `Downloads/`에서 복사, 다운로드 없음. 커밋함 | 사용자 승인 ("제작 시작") |
| 2026-12-11 | Whisper 모델 `ggml-small-q5_1.bin` (190,085,487 B, SHA-256 `ae85e4a935d7a567bd102fe55afc16bb595bdb618e11b2fc7591bc08120411bb`, MIT) | `Assets/StreamingAssets/VoiceSTT/` | 다운로드 없이 STT_Prototype 폴더에서 복사. **git 제외** (아래 "음성 인식 모델 받기") | 사용자 승인 |

## 프로젝트 설정

| 날짜 | 변경 | 이유 | 승인 |
|---|---|---|---|
| 2026-11-19 | Editor Settings > Sprite Packer Mode: Disabled → **Sprite Atlas V2 - Enabled** | UI 스프라이트를 `Art/UI/UiAtlas.spriteatlasv2` 하나로 묶어 드로우콜을 줄임 (`UI_SPEC.md` 4-A-5) | 사용자 승인 (Claude 선택 위임) |
| 2026-11-27 | URP 에셋 `Assets/Settings/PC_RPAsset`(품질 PC, 유일한 단계) 그림자: 거리 50 → **30 m**, 캐스케이드 4 → **2**(경계 0.6 = 카메라에서 18 m), 소프트 섀도 지원 **끔**(Hard). 깊이·노멀 바이어스·해상도 2048은 그대로 | 뒷산에서 카메라 14.5 m 캐스케이드 경계가 플레이어 주변에 걸려, 가까운 나무 그림자는 선명하고 조금 뒤 나무는 흐려짐. 구간을 줄이고 첫 구간이 화면 대부분을 덮게 해 선명도를 고르게. 그림자 패스 4 → 2, 그림자 거리 축소, 소프트 필터 없음이라 비용은 줄어듦. **게임 전체(모든 씬)에 적용** — 30 m 밖 그림자는 안 그려짐 | 사용자 승인 ("성능을 해치지 않는 방향이라면 수정") |
| 2026-12-15 | `.gitignore`에 `Assets/_Project/Animations/Magic/3D Student Character-*.fbx`(+`.meta`) 추가 | 마법진 내리찍기 동작 원본 FBX가 62MB(모델 정점 29만 개)이고 모델은 쓰지 않음. 동작만 `.anim` 클립으로 뽑아 커밋 (`DESIGN_SPELL_DRAWING.md` 9-13 #6). 원본은 사용자 PC에만 있음 | 사용자 승인 |
| 2026-11-19 | `.gitignore`에 `Assets/_Project/Art/UI/Sprout Lands*/`와 `.meta` 추가 (원본 폴더 + `Sprout Lands (수정본)/`) | Sprout Lands 팩은 재배포 금지(수정본 포함). 팀원 저장소에는 이 스프라이트가 없으므로, 이를 쓰는 UI는 팀원 쪽에서 빈 이미지로 보인다 | 사용자 승인 |

## 입력 액션

| 날짜 | 변경 | 이유 | 승인 |
|---|---|---|---|
| 2026-11-02 | `Input/GameControls.inputactions`에 `SideScroll` 맵 추가 (Move: 1D Axis A/D·←/→, Run: Left Shift). 기존 `Gameplay` 맵은 그대로 | 복도 횡스크롤 조작. W/S는 바인딩 자체가 없음 | 사용자 승인 |
| 2026-11-04 | `SideScroll` 맵에 `ToggleCameraFollow`(C), `Interact`(E) 추가 | 복도 카메라 고정/부드럽게 전환, 오른쪽 문 포털 | 사용자 승인 |
| 2026-11-04 | `SideScroll` 맵에 `ToggleNight`(N) 추가 | 복도 낮/밤 전환 | 사용자 승인 |
| 2026-11-10 | `Gameplay` 맵에 `Run`(Left Shift, Button) 추가 | 텃밭·연못 달리기 (복도 Run과 같은 키) | 사용자 승인 (설계 9-3) |
| 2026-11-23 | `Gameplay` 맵에 `Submit`(Space, Button) 추가 | 열린 화면 진행(대사 넘기기, UI_SPEC 6-1). E는 기존 Interact가 같은 Submit으로 보냄 | 사용자 승인 |
| 2026-12-15 | `SideScroll` 맵 `ToggleCameraFollow`(C)·`TogglePixel`(P)·`ToggleNight`(N) 액션·바인딩 삭제 | C는 마법진 키, 도트·카메라 고정·밤은 치트 패널 "복도" 탭에서만 | 사용자 요청 |
| 2026-12-16 | `Gameplay`·`SideScroll` 맵에 `DrawSpell`(C, Button) 추가 | 마법진 그리기 열기·일찍 끝내기 (`DESIGN_SPELL_DRAWING.md` 9-8) | 사용자 승인 ("제작 시작") |

## 빌드 씬 목록 (Build Settings)

| 날짜 | 변경 | 이유 | 승인 |
|---|---|---|---|
| 2026-11-04 | `Scenes/Corridor_SideScroll.unity`, `Scenes/Prototype_FarmFishing.unity` 추가 (기존 `Assets/Scenes/SampleScene.unity`는 그대로 0번) | 복도 오른쪽 문 포털에서 실행 중 농장 씬을 열기 위해 (`SceneManager.LoadScene`은 목록에 있는 씬만 열 수 있음) | 사용자 승인 |
| 2026-11-09 | `Scenes/FarmPond.unity` 추가 (3번, 기존 목록 그대로) | 복도 ↔ 정식 텃밭·연못 씬 이동 (보이지 않는 트리거 + 픽셀 원형 페이드) | 사용자 승인 ("제작 시작") |
| 2026-11-17 | `Scenes/BackMountain.unity`(4번), `Scenes/Creature_Cave.unity`(5번) 추가 (기존 목록 그대로) | 복도 왼쪽 문 ↔ 뒷산, 뒷산 동굴 입구 ↔ 크리처 굴 씬 이동 | 사용자 승인 ("제작 시작") |

## 임포트 설정

| 날짜 | 대상 | 설정 | 바꾸는 법 |
|---|---|---|---|
| 2026-12-22 | `Art/Objects/Fishing_Items/fbx/*`(물고기 4), `Art/Objects/Farm_Crops/fbx/*`(농작물 10) + 팔레트 `fish_palette.png`·`farm_crops_palette.png` | FBX: 애니메이션·카메라·라이트 가져오기 끔, Bake Axis Conversion 끔(데이터 회전 X −90으로 세움) / PNG: Point, 압축 없음, Mip Map 끔. 공용 머티리얼 `M_Fishing_Items`·`M_Farm_Crops`(URP Lit + 팔레트, 매끈함 0.1) | 모델·텍스처 임포트 설정 (Inspector) |
| 2026-11-02 | `Art/Corridor/*.png`, `Art/Backdrop/*.png` | Sprite·Single·Full Rect, PPU 300, Bottom Center, Point, 압축 없음, Mip Map 끔, Alpha Is Transparency, Clamp, 최대 크기 4096 | `Data/SideScroll/CorridorConfig` 값 수정 → 메뉴 `VoxelMagic/복도/이미지 임포트 설정 적용` |
| 2026-11-04 | `Art/Lights/lamp_floor_glow.png` (복도 씬 생성 도구가 그림, 흰색 + 계단식 알파 원) | Sprite·Single, PPU = 그림 크기(1유닛), 가운데 기준점, Point, Clamp, 압축 없음, Mip Map 끔 | `CorridorConfig` 바닥 빛 도트 크기·단계 수정 → 복도 씬 다시 만들기 |
| 2026-11-05 | `Art/Map/Tile/**/*.png` (타일 팩 9개 테마 387장, 사용자 결정: 팩 전체) | Sprite·Single·Full Rect, PPU 32, 가운데 기준점, Point, 압축 없음, Mip Map 끔, Alpha Is Transparency, Clamp | `Data/Tiles/TileMapConfig`의 타일 픽셀 수정 → 메뉴 `VoxelMagic/타일 맵/타일 팩 임포트 설정 적용 (전체)` |
| 2026-11-06 | `Art/Characters/Student_Chibi/Sprites/Student_Chibi_sheet.png` | Sprite·Single, PPU 210(키 1.28), Point, 압축 없음, Mip Map 끔, Alpha Is Transparency, Clamp (칸은 `Data/Avatars/Student_Chibi_2D` 안의 스프라이트) | 메뉴 `VoxelMagic/아바타/선택한 2D 스프라이트 준비` (json 선택) |
| 2026-11-09 | `Art/Map/Farm/farm_grid.fbx`, `farm_grid.png` | FBX: 카메라·조명 가져오기 끔, 애니메이션 없음 / PNG: Point, Mip Map 끔, 압축 없음, Clamp | 모델 임포트 설정 (Inspector) |
| 2026-11-19 | `Art/UI/**/*.png` (`_preview` 제외) | Sprite·Full Rect, PPU 16, Point, 압축 없음, Mip Map 끔, Alpha Is Transparency, Clamp. 9-slice 경계·시트 자르기는 규칙 에셋 값 (`UI_SPEC.md` 4장) | `Data/Tools/UI/UiImportRules` 수정 → 메뉴 `VoxelMagic/UI/임포트 규칙 적용` |
| 2026-11-09 | `Art/Map/Farm/Farm_Field_Dry.fbx`, `Farm_Field_Wet.fbx`, `farm_field_dry_palette.png`, `farm_field_wet_palette.png` (밭 칸, 지금 씬이 쓰는 것) | FBX: 카메라·조명 가져오기 끔, 애니메이션 없음(Animation Type None) / PNG: Point, Mip Map 끔, 압축 없음, Clamp | 모델 임포트 설정 (Inspector) |

## 아바타 임포트 설정 (메뉴 `VoxelMagic/아바타/`로 적용)

| 날짜 | 대상 | 설정 |
|---|---|---|
| 2026-11-03 | `Animations/Mixamo/*.fbx` | Rig Humanoid (이 모델로 Avatar 생성), 클립 이름 = `@` 뒤, 반복 재생·Loop Pose 켬, 루트 회전·높이·앞뒤 이동 Bake Into Pose |
| 2026-11-03 | `Art/Characters/Student_Male/Model/Student_Male_v02.fbx` (11-03 폴더 정리로 Model/로 이동) | Rig Humanoid, 배율 1.58 (목표 키 1.6, `Data/Avatars/Student_Male`) |
| 2026-11-03 | `Art/Characters/Student_Male/Model/*.png` | Point, 압축 없음, Mip Map 끔 |
| 2026-12-16 | `Animations/Magic/Lite Magic Pack/Standing 1H Cast Spell 01.fbx` | Rig Humanoid (이 모델로 Avatar 생성), 클립 "Firework Cast" 0~끝, 이벤트 `CircleRelease` 22/69 (`ClipImportPlan` 표, 메뉴 `VoxelMagic/주문/불꽃 동작 클립 준비`) |

## 조명 그림자 (씬별)

| 날짜 | 씬 | 설정 | 이유 |
|---|---|---|---|
| 2026-11-03 | Prototype_FarmFishing, Tools/AnimationLab (11-06 Sandbox에서 옮김) | 조명 그림자 보정을 파이프라인 대신 직접: Depth Bias 0.1, Normal Bias 0 (`Editor/VoxelShadowSettings`) | 복셀 아바타 그림자 구멍. 프로젝트 URP 설정(`PC_RPAsset`)은 그대로 |

## 어셈블리 (asmdef)

| 이름 | 위치 | 참조 |
|---|---|---|
| VoxelMagic.Core | `Assets/_Project/Scripts/Core` | 없음 (UnityEngine만) |
| VoxelMagic.Gameplay | `Assets/_Project/Scripts/Gameplay` | Core, Unity.InputSystem, Unity.TextMeshPro |
| VoxelMagic.UI | `Assets/_Project/Scripts/UI` | Core, Unity.TextMeshPro, UnityEngine.UI |
| VoxelMagic.Editor | `Assets/_Project/Scripts/Editor` (에디터 전용) | Core, Unity.TextMeshPro |
| VoxelMagic.Tests | `Assets/_Project/Tests` (EditMode 테스트) | Core, **UI**(2026-11-19 추가: 정수 배율 계산 테스트), Test Runner, NUnit |
| VoxelMagic.Tools (2026-11-03, 11-06 `VoxelMagic.Sandbox`에서 이름 변경) | `Assets/_Project/Scripts/Tools` (애니메이션 랩, 자동 참조 끔) | Core, **Gameplay**(2026-11-06 추가: 농장과 같은 소켓·장착 부품을 랩에서 그대로 사용), Unity.InputSystem, Unity.TextMeshPro, UnityEngine.UI |
| VoxelMagic.DebugTools (2026-11-24, 의뢰·타이머 작업) | `Assets/_Project/Scripts/Debug` (치트·디버그 표시, 자동 참조 끔. 모든 파일을 `#if UNITY_EDITOR \|\| DEVELOPMENT_BUILD`로 감싸 정식 빌드에서는 빈 어셈블리. 어느 어셈블리도 참조하지 않음) | Core, Gameplay, Unity.InputSystem, **VoxelMagic.SpellDrawing**(2026-12-16 추가: 치트에 마법진 도안별 점수 표시) |
| VoxelMagic.Tools.Editor (2026-11-03, 11-06 `VoxelMagic.Sandbox.Editor`에서 이름 변경) | `Assets/_Project/Scripts/Tools/Editor` (에디터 전용) | Tools, Core, Gameplay, Editor, TMP, UI, InputSystem, **Unity.2D.Sprite.Editor**(2026-11-19 추가: UI 시트 자르기) |
| VoxelMagic.Voice (2026-12-11, 음성 주문) | `Assets/_Project/Scripts/Voice` (STT_Prototype에서 가져옴, 2026-12-17 `Assets/VoiceSTT/Runtime`에서 옮김) | Unity.InputSystem, UnityEngine.UI, com.whisper.unity (패키지가 있을 때만 `VOICESTT_WHISPER` 정의). 게임 어셈블리를 참조하지 않음 |
| VoxelMagic.Voice.Debug (2026-12-11) | `Assets/_Project/Scripts/Debug/Voice` (테스트 화면·기록, 프리팹은 `Prefabs/Voice/SttTestPanel`. 테스트 씬 `Scenes/Tools/VoiceSttTest`에서만 씀) | VoxelMagic.Voice, Unity.InputSystem, UnityEngine.UI |
| VoxelMagic.Voice.Editor / VoxelMagic.Voice.Tests (2026-12-11) | `Assets/_Project/Scripts/Editor/Voice`(유사도 확인 창 `Tools/VoiceSTT/Similarity Check`), `Assets/_Project/Tests/Voice`(EditMode) | Voice (+Debug, NUnit) |
| VoxelMagic.SpellDrawing (2026-12-14, 마법진) | `Assets/SpellDrawing/Runtime` (Mahojin_Prototype에서 가져옴, 네임스페이스 `VoxelMagic.SpellDrawing`) | Unity.InputSystem. 게임 어셈블리를 참조하지 않음. **2026-12-15: Gameplay·Editor가 이 어셈블리를 참조**(마법진 게임 연결: 분류·그리기 세션) |
| VoxelMagic.SpellDrawing.Debug (2026-12-14) | `Assets/SpellDrawing/Debug` (테스트 화면·기록·씬 빌더, 네임스페이스 `…DebugUI`. 테스트 씬 `Scenes/Tools/SpellDrawingTest`에서만 씀) | SpellDrawing, Unity.InputSystem, UnityEngine.UI |
| VoxelMagic.SpellDrawing.Editor / .Tests (2026-12-14) | `Assets/SpellDrawing/Editor`(메뉴 `Tools/SpellDrawing/…`, 도안 미리보기 인스펙터, 네임스페이스 `…EditorTools`), `Assets/SpellDrawing/Tests`(EditMode 34개) | SpellDrawing (+NUnit) |

## 저장 파일 (2026-11-10)
- 위치: `Application.persistentDataPath/Saves/save_<슬롯>.json` → Windows: `C:/Users/<사용자>/AppData/LocalLow/DefaultCompany/VoxelMagicSchool/Saves/` (회사·제품 이름은 Player Settings 값, 바꾸면 위치도 바뀜)
- 프로젝트 폴더 밖에 게임이 실행 중 쓰는 파일이다 (git에 안 들어감). 지금은 슬롯 0만 사용
- 저장 시점: 씬 이동(페이드 아웃 뒤, 로드 전), 게임 종료(에디터는 플레이 끄기). `_Bootstrap`의 `_autoSave`를 끄면 저장 안 함
- 불러오기: 게임 시작 후 텃밭 씬 부트스트랩이 처음 진행 상태를 만들 때 파일이 있으면 불러옴, 없으면 시작 아이템 지급
- ID 표: `Data/Save/DefinitionCatalog` — 새 아이템·의뢰를 만들면 메뉴 `VoxelMagic/저장/정의 목록 채우기`를 다시 실행 (안 하면 그 아이템은 저장은 되지만 불러올 때 건너뜀)
- 메뉴: `VoxelMagic/저장/` 정의 목록 채우기(+ 지금 씬 부트스트랩 연결) · 저장 폴더 열기 · 저장 지우기(슬롯 0)

## 게임 타이머 설정 (2026-11-24)
- 설정 에셋: `Data/Time/TimeConfig`(하루 구간·경고·하루 시작 시각·경비원 지연·보정 범위), `Data/Time/CalendarConfig`(8일 날 종류, 시험 날, 새 게임 시작 날)
- `FarmPond`·`BackMountain`·`Creature_Cave`·`Prototype_FarmFishing` 씬의 `GameBootstrap`에 `Time`·`Calendar` 연결. 비어 있으면 시계 없이 경고 로그
- 2026-11-24 2단계: `GameBootstrap`에 `Gathering`(`Data/Config/GatheringConfig`)·`Quest`(`Data/Quest/QuestConfig`)·`Request Pool`(`Data/Quest/RequestPool`) 연결(네 씬). 뒷산 서식지 슬롯 3칸(채집 밸런스 창 '슬롯 수 적용', 서식지 프리팹 4종도 바뀜)
- **임시**: `CalendarConfig.New Game Start Day = 2`(튜토리얼이 아직 없어 1일은 시계가 멈춘 스토리 날이라서). 튜토리얼 단계에서 1로 되돌린다
- 시계는 진행 상태(`PlayerProgress`)에 있어 씬을 옮겨도 이어진다. 저장 파일에는 아직 안 들어감(게임을 다시 켜면 새 게임 시작 날부터) — 의뢰 단계에서 세이브 v2로 추가 예정

## 음성 인식 모델 받기 (2026-12-11)

모델 파일은 크기 때문에 git에 올리지 않는다 (`.gitignore`: `/[Aa]ssets/[Ss]treaming[Aa]ssets/VoiceSTT/*.bin`, `*.bin.meta`). 저장소를 새로 받으면 아래로 받는다 (Git Bash, 프로젝트 루트):

```bash
mkdir -p Assets/StreamingAssets/VoiceSTT
curl -L -o Assets/StreamingAssets/VoiceSTT/ggml-small-q5_1.bin https://huggingface.co/ggerganov/whisper.cpp/resolve/main/ggml-small-q5_1.bin
sha256sum Assets/StreamingAssets/VoiceSTT/ggml-small-q5_1.bin   # ae85e4a9…0411bb 와 같아야 함
```

- 설정 에셋: `Assets/_Project/Data/Spells/VoiceSttSettings.asset` (Whisper small-q5_1, GPU 켬, 초기 프롬프트 켬, 녹음 키 V, 주문 빛나라·느려져라·숨어라, 예열 2초)
- 테스트 씬: `Assets/_Project/Scenes/Tools/VoiceSttTest.unity` (빌드 씬 목록에는 넣지 않음). 기록은 `%USERPROFILE%/AppData/LocalLow/DefaultCompany/VoxelMagicSchool/STTLogs/`
## 주문 시전 기록 (2026-12-15, 음성 주문 B7)
- 에디터·개발 빌드에서만, 주문 판정마다 한 줄: `%USERPROFILE%/AppData/LocalLow/DefaultCompany/VoxelMagicSchool/SpellLogs/spell_{실행 시각}.jsonl` (저장소 밖, 게임 한 번 켤 때 파일 하나). 출시 빌드는 자동으로 안 씀
- 끄기: `Assets/_Project/Data/Spells/SpellConfig.asset`의 `Logging Enabled`. 후보 개수는 플레이어의 `SpellAttemptLogger › Max Candidates`
- 칸: 시각·씬·게임 날짜/시각·입력 종류·받아쓴 글자·고른 주문·유사도·결과·후보·몇 번째 받아쓰기(`voiceIndex`, 1 = 첫 시전)·받아쓰기 ms·전체 지연 ms·녹음 길이·마이크·엔진 오류. 녹음 소리는 저장 안 함
- 요약: 메뉴 `VoxelMagic/주문/기록 요약 (가장 최근 파일)` / `(모든 파일)` → 콘솔에 주문별 성공률·실패 이유·받아쓰기 평균/최대·첫 시전 ms·마이크. `기록 폴더 열기`

## 마법진 모듈 (2026-12-14)
- `Assets/SpellDrawing/` — Mahojin_Prototype(`spelldrawing-prototype`)의 같은 폴더를 .meta째 복사. 추가 패키지·프로젝트 설정 변경 없음. 모듈 문서: 같은 폴더의 `SETUP.md`·`DESIGN.md`·`TESTING.md`·`CHANGELOG.md`
- 테스트 씬: `Assets/_Project/Scenes/Tools/SpellDrawingTest.unity` (빌드 씬 목록에 넣지 않음). 다시 만들기: `Tools/SpellDrawing/Build Test Scene`
- 도안: `Assets/SpellDrawing/Data/Templates/` (자리표시·찾아라·하트, 목록은 `SpellTemplateLibrary.asset`). 원본 점 목록은 `Docs/SpellDrawingTemplates/*.json`
- 기록: 에디터·개발 빌드에서만 `%USERPROFILE%/AppData/LocalLow/DefaultCompany/VoxelMagicSchool/DrawingLogs/{세션 시각}/` (저장소 밖). 출시 빌드는 기록하지 않음
- 한글: 테스트 화면만 OS 맑은 고딕(레거시 Text). 게임 그리기 화면은 B단계에서 Galmuri
- B단계 게임 연결 (2026-12-16): 셰이더 `Assets/_Project/Shaders/AdditiveVertexColor.shader`(`VoxelMagic/Additive Vertex Color`, 바닥 마법진·불꽃 빛) + 재질 `Art/Materials/SpellCircleGlow.mat`. 메뉴 `VoxelMagic/주문/플레이 씬 플레이어에 시전 연결`이 마법진 부품(그리기·바닥 마법진·불꽃·찾아라)까지 붙임, `찾아라 표식을 뒷산 채집물에 붙이기`. 시전 기록 jsonl에 마법진 칸(`circleCause`·`drawSeconds`·`strokeCount`·`circleTemplate`·`circleScore`·`circleRingScore`·`circleInnerScore`). 패키지·프로젝트 설정 변경 없음

- GPU(Vulkan)가 없으면 whisper가 조용히 CPU로 동작한다(small은 1~2초). 실제 장치는 Editor.log의 `whisper_backend_init_gpu` 줄로 확인

## 렌더러 설정 (2026-12-18, 렌더링 룩 2단계)
- `Assets/Settings/PC_Renderer.asset`: SSAO 세기 1.0·반경 0.5. 기능 "HeightFog"(Full Screen Pass, 재료 `_Project/Settings/Look/HeightFog.mat`, 투명 물체 전, Depth 필요)는 에셋에서 꺼 둠 — `LookRendererSwitches`가 실행 중에만 켜고 끈다
- `PC_RPAsset`의 부드러운 그림자는 꺼진 채(비교 결과는 `DESIGN_LOOKDEV.md` 10-1)

## 연결 메모
- 한글 폰트: `Fonts/Pretendard SDF.asset`은 고정(Static) 아틀라스라 플레이해도 파일이 바뀌지 않는다. 문자 목록에 없는 글자를 쓰려면 `VoxelMagic/한글 폰트 다시 굽기`를 실행한다.
- MCP는 stdio 방식, 포트 6400. STT_Prototype 에디터를 같이 열면 두 에디터가 함께 보이므로, 세션 시작 시 `VoxelMagicSchool` 인스턴스를 지정한다.
