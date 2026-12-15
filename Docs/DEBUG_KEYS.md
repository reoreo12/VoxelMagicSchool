# 디버그 키 · 치트 정리

> 개발용 키와 치트를 한곳에 모은 목록이다. 키를 추가하거나 바꾸면 이 문서도 함께 고친다.
> 기준: 2026-12-11, 브랜치 `feature/voice-spell` 코드에서 직접 확인함.
> 모든 치트는 **에디터와 개발 빌드에서만** 동작한다.

## 1. 모든 씬에서 쓰는 키

| 키 | 기능 | 위치 (스크립트) | 비고 |
|---|---|---|---|
| `` ` `` (백쿼트) | 치트 패널 열기/닫기 (화면 왼쪽 `치트` 버튼과 같음) | `Scripts/Debug/CheatHub.cs` `_panelKey` | 패널 안의 기능은 3장 |
| F8 | 자유 카메라 켜기/끄기 (켜 있는 동안 WASD·QE·Shift로 카메라만 이동) | `Scripts/Gameplay/Debug/FreeCameraToggle.cs` `_toggleKey` | 플레이 시작 때 스스로 생김. 씬이 바뀌면 꺼짐 |
| F9 | 플레이어 걷기·달리기 속도 ×3 켜기/끄기 | `Scripts/Gameplay/Debug/MoveSpeedCheatKey.cs` `_toggle` | 플레이 시작 때 스스로 생김 (`[Cheat] MoveSpeed`) |
| `]` / `[` | 대사창이 떠 있을 때 초상화 다음/이전 표정 (그 줄에서만) | `Scripts/Gameplay/Debug/DialogueCheatKeys.cs` | 플레이 시작 때 스스로 생김 (`[Cheat] Dialogue`) |

`CheatHub`에는 오버레이·일시정지·배속·+1시간 키 자리도 있지만 **기본값은 모두 없음(None)**. Inspector에서 지정할 수 있다.

## 2. 특정 씬에서만 쓰는 키

| 씬 | 키 | 기능 | 위치 |
|---|---|---|---|
| Creature_Cave | 마우스 왼쪽 클릭 (F8 자유 카메라 중) | 크리처 반응 동작 재생 | `Scripts/Gameplay/Debug/CreatureReactionClickDebug.cs` |
| Corridor_SideScroll | ~~P~~ | ~~도트(픽셀) 렌더 켜기/끄기~~ | **2026-12-15 삭제**. 치트 패널 "복도" 탭(켜기·크기 슬라이더)에서만 |
| Corridor_SideScroll | ~~V~~ | ~~캐릭터 2D/3D 보기 전환~~ | **2026-12-15 삭제** (V = 주문 키, 복도는 3D 모습 그대로) |
| Corridor_SideScroll | ~~C~~ | ~~카메라 따라가기 고정/부드럽게~~ | **2026-12-15 삭제** (C = 마법진 키). 치트 패널 "복도" 탭의 "카메라 고정" 토글로만 바꿈 |
| Corridor_SideScroll | ~~N~~ | ~~낮/밤 전환~~ | **2026-12-15 삭제**. 치트 패널 "복도" 탭에서만 |
| Tools/SpellDrawingTest | Space · 마우스 왼쪽 · Esc · Tab(Shift+Tab) | 테스트 시작 · 그리기 · 취소 · 도안 바꾸기 | `Assets/SpellDrawing/Debug/SpellDrawingBootstrap.cs` (`Keyboard.current` 직접, 게임 입력과 무관) |
| Tools/AnimationLab | Space · ←/→ · 1/2/3 · L · P · E | 일시정지 · 한 프레임 이동 · 대기/걷기/달리기 · 반복 · 도트 · 장착물 표시 | `Scripts/Tools/AnimationLab.cs` |

뒷산 디버그 키(F1·F3~F6)와 왼쪽 아래 안내 UI는 2026-12-11에 삭제했다 (음성 주문 임시 시전 키와 겹침). 채집 자리 다시 뽑기·시각 이동은 치트 패널에 있다. 입질 즉시·마법진 성공/실패 강제는 지금 없다 (`CaptureService.ForceNext`는 코드에 남아 있어 필요하면 치트 패널에 붙일 수 있음).

## 3. 치트 패널 (`` ` `` 키 또는 화면 왼쪽 `치트` 버튼)

| 묶음 | 기능 | 스크립트 |
|---|---|---|
| 시간 | 16:00 / 19:00 / 20:00 / 23:00 / 23:59로 이동, +1시간, 배속 | `Scripts/Debug/TimeCheats.cs` |
| 날짜 | 다음 날로, 스토리 날 끝내기, 스스로 하루 끝내기, 하루 시작 시각 ±30·+60분 조정 | `TimeCheats.cs`, `DayStartCheats.cs` |
| 맵 | 채집 자리 다시 뽑기, 작물 모두 다 자라게, 게시판 새로 뽑기, 다음 물고기 희귀도 고정/해제 | `Scripts/Debug/MapCheats.cs` |
| 의뢰 | 게시판 창 열기, 크리처에게 전달(어디서나), 진행 중 의뢰 재료 넣기, 받은 의뢰 모두 비우기 | `Scripts/Debug/RequestCheats.cs` |
| 오버레이 | 디버그 정보 표시 — **처음엔 꺼짐** (2026-12-15), 치트 패널 버튼으로 켬 | `Scripts/Debug/DebugOverlay.cs` |

## 4. 게임 조작 키 (참고: 디버그 키와 겹치지 않게)

| 맵 | 키 |
|---|---|
| Gameplay (3D) | WASD/방향키 이동, LShift 달리기, E 상호작용, 1~5 퀵슬롯, 휠, Q 추적, Esc 취소, Space 확인 |
| SideScroll (복도) | A/D·←/→ 이동, LShift 달리기, E 상호작용, V 주문, 1~5 퀵슬롯, Q 의뢰 목록, Esc, Space, W/S·↑/↓ 화면 선택 (2026-12-15 추가, `GameplayKeyRouter`로 3D와 같은 동작) (+ 2장의 P·C·N) |

## 5. 예정 (음성 주문 작업, `Docs/DESIGN_VOICE_SPELL.md`)

| 키 | 기능 | 상태 |
|---|---|---|
| V | 누르고 말하기 (음성 주문) — 3D·복도 공통 | 플레이 씬 5곳 모두 동작 (복도는 2026-12-15 게임 시스템 연결) |
| F1 / F2 / F3 | 스킬 방식(환경 설정 "주문 입력: 스킬")일 때 시전: 빛나라 / 느려져라 / 숨어라. 화면 아래 스킬 HUD 칸 클릭도 같음 — 3D·복도 공통 | 2026-12-15 동작 (입력 액션 `Skill1~3`, `HotkeySpellInput`) |
| 치트 패널 | 음성 주문 모두 배우기 / 배운 주문 지우기, 이벤트 허용 목록 켜고 끄기 | 설계 |

## 6. 비어 있는 F키 (2026-12-11 기준)
F4~F7, F10, F11, F12 (F1~F3은 2026-12-15부터 스킬 시전 키)
