# 프로젝트 규칙 (복셀 한국 마법 학교 게임)

- 이 프로젝트는 실제 게임 프로젝트다. 작업 지침은 아래 파일에 있다. 작업을 시작하거나 이어갈 때 지금 다루는 작업의 지침을 먼저 읽는다. 어느 작업인지 불분명하면 먼저 묻는다.

  | 작업 | 지침 | 설계 문서 |
  |---|---|---|
  | 프로토타입 1: 의뢰 · 농사 · 낚시 루프 | `GAMEPLAY_PROTOTYPE_SPEC.md` | `Docs/DESIGN.md` |
  | 프로토타입 2: 2D 횡스크롤 복도 + 캐릭터 | `CORRIDOR_SIDESCROLL_SPEC.md` | `Docs/DESIGN_CORRIDOR.md` |
  | 캐릭터 공용 시스템: 소켓·장착물 · 애니메이션 · 스탯 | `Docs/HANDOFF_CHARACTER_SYSTEMS.md` | `Docs/DESIGN_CHARACTER.md` |
  | 뒷산 맵: 채집 · 포획 프로토타입 (브랜치 `Back-mountain-map`, 채집 규칙은 의뢰·타이머 작업에서 바뀜) | `Docs/BACKMOUNTAIN_PROTOTYPE_GUIDE.md` (맨 아래 "추가 항목") | `Docs/HANDOFF_BACKMOUNTAIN.md` · `Docs/DESIGN_MOUNTAIN_FLOOR.md` |
  | UI: HUD · 책 · 의뢰 UI · UI 에디터 씬 (브랜치 `feature/tool-UI-editor`) | `Docs/HANDOFF_UI.md` (진행 상황 · 다음 단계 · 열린 질문, 먼저 읽기) | `Docs/UI_SPEC.md` (13장 결정이 우선) · `Docs/UI_INTEGRATION_GUIDE.md` (기능 연결) |
  | 의뢰 시스템 개편 · 게임 타이머 · 치트 (현재, 브랜치 `feature/quest-timer`, 1·2단계 완료 → 3단계 의뢰 개편부터) | `Docs/QUEST_TIMER_SPEC.md` | `Docs/DESIGN_QUEST_TIMER.md` (**12장 "제작 현황과 다음 대화 인수인계"를 먼저 읽기**, 결정은 맨 위 상태 줄과 10장) |
  | 음성 주문 적용 (브랜치 `feature/voice-spell`, STT 프로토타입은 `C:\Unity_Project\NCAI\STT_Prototype\Assets\VoiceSTT`) | `Docs/VOICE_SPELL_SPEC.md` | `Docs/DESIGN_VOICE_SPELL.md` |
  | 마법진 적용 (브랜치 `feature/voice-spell`, 프로토타입은 `C:\Unity_Project\NCAI\Mahojin_Prototype\Assets\SpellDrawing`, 브랜치 `spelldrawing-prototype`) | `Docs/SPELLDRAWING_SPEC.md` | `Docs/DESIGN_SPELL_DRAWING.md` |
  | 크리처 과외 (main에서 새 브랜치를 만들어 진행) | `Docs/TUTORING_SPEC.md` | `Docs/DESIGN_TUTORING.md` |
  | 렌더링 룩 개발 (브랜치 `feature/rendering-lookdev`, 레퍼런스는 `Docs/LookDev/References/`) | `Docs/LOOKDEV_SPEC.md` | `Docs/DESIGN_LOOKDEV.md` |

- **설계 먼저**: 코드를 만들기 전에 해당 설계 문서로 설계를 정리해 설명하고, 사용자가 "제작 시작"이라고 승인한 뒤에만 스크립트·씬·에셋을 만든다.
- 모든 스크립트 맨 위에 주석으로 스크립트의 용도와 의도를 적는다. 최대 3줄, 짧게 쓸 수 있으면 1줄로 충분하다.
- 설계 원칙: 캡슐화(private 필드 + 읽기 전용 공개, 이벤트로 상태 알림), 상속(공통 동작은 추상 기반 클래스, 깊이 2단계 이하), 다형성(상호작용 대상은 `IInteractable` 같은 인터페이스로 통일), 데이터는 ScriptableObject, 핵심 로직은 일반 C# 클래스.
- 의존 방향: `UI → Core`, `Gameplay → Core`. Core는 다른 어셈블리를 참조하지 않는다.
- 작업 파일은 `Assets/_Project/`와 `Docs/` 안에만 만든다. 음성 인식 모듈 VoiceSTT는 `Assets/_Project/Scripts/Voice`(실행)·`Scripts/Debug/Voice`·`Scripts/Editor/Voice`·`Tests/Voice`로 옮겨졌고 모듈 문서는 `Docs/VoiceSTT/`에 있다 (2026-12-17). `Assets/SpellDrawing/`은 Mahojin_Prototype에서 가져올 마법진 모듈 자리다.
- 패키지 설치, 외부 파일 다운로드, 프로젝트 설정 변경, 위 폴더 밖의 파일 생성·수정 전에는 반드시 사용자에게 묻는다.
- 설정이나 패키지를 바꾸면 즉시 `Docs/SETUP.md`와 `Docs/CHANGELOG.md`에 기록한다.
- 숫자 값은 코드에 박지 말고 데이터나 설정에서 조절 가능하게 한다.
- UI 텍스트는 한국어. 한글 폰트가 깨지지 않는지 확인한다.
- 기능 하나가 끝날 때마다 플레이 모드로 확인하고 짧게 보고한 뒤, 다음 단계 전에 사용자 확인을 받는다.
