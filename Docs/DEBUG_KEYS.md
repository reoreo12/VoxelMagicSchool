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
| BackMountain | F1 | 채집 자리 다시 뽑기 (새 하루처럼) | `Scripts/Gameplay/Mountain/MountainDebugInput.cs` |
| BackMountain | F3 | 방과후 ↔ 밤 시각 이동 | 〃 |
| BackMountain | F4 | 입질 즉시 발생 | 〃 |
| BackMountain | F5 / F6 | 다음 마법진(포획) 성공 / 실패 강제 | 〃 |
| Creature_Cave | 마우스 왼쪽 클릭 (F8 자유 카메라 중) | 크리처 반응 동작 재생 | `Scripts/Gameplay/Debug/CreatureReactionClickDebug.cs` |
| Corridor_SideScroll | P | 도트(픽셀) 렌더 켜기/끄기 | `Input/GameControls.inputactions` SideScroll 맵 → `SideScrollInputReader` |
| Corridor_SideScroll | V | 캐릭터 2D/3D 보기 전환 | 〃 — **음성 주문 작업에서 삭제 예정** (V를 주문 키로 씀) |
| Corridor_SideScroll | C | 카메라 따라가기 켜기/끄기 | 〃 |
| Corridor_SideScroll | N | 낮/밤 전환 | 〃 |
| Tools/AnimationLab | Space · ←/→ · 1/2/3 · L · P · E | 일시정지 · 한 프레임 이동 · 대기/걷기/달리기 · 반복 · 도트 · 장착물 표시 | `Scripts/Tools/AnimationLab.cs` |

뒷산 디버그 키는 화면 왼쪽 아래 안내 목록(`MountainContext.Debug`)에도 표시된다.

## 3. 치트 패널 (`` ` `` 키 또는 화면 왼쪽 `치트` 버튼)

| 묶음 | 기능 | 스크립트 |
|---|---|---|
| 시간 | 16:00 / 19:00 / 20:00 / 23:00 / 23:59로 이동, +1시간, 배속 | `Scripts/Debug/TimeCheats.cs` |
| 날짜 | 다음 날로, 스토리 날 끝내기, 스스로 하루 끝내기, 하루 시작 시각 ±30·+60분 조정 | `TimeCheats.cs`, `DayStartCheats.cs` |
| 맵 | 채집 자리 다시 뽑기, 작물 모두 다 자라게, 게시판 새로 뽑기, 다음 물고기 희귀도 고정/해제 | `Scripts/Debug/MapCheats.cs` |
| 의뢰 | 게시판 창 열기, 크리처에게 전달(어디서나), 진행 중 의뢰 재료 넣기, 받은 의뢰 모두 비우기 | `Scripts/Debug/RequestCheats.cs` |
| 오버레이 | 디버그 정보 표시 | `Scripts/Debug/DebugOverlay.cs` |

## 4. 게임 조작 키 (참고: 디버그 키와 겹치지 않게)

| 맵 | 키 |
|---|---|
| Gameplay (3D) | WASD/방향키 이동, LShift 달리기, E 상호작용, 1~5 퀵슬롯, 휠, Q 추적, Esc 취소, Space 확인 |
| SideScroll (복도) | A/D·←/→ 이동, LShift 달리기, E 상호작용 (+ 2장의 P·V·C·N) |

## 5. 예정 (음성 주문 작업, `Docs/DESIGN_VOICE_SPELL.md`)

| 키 | 기능 | 상태 |
|---|---|---|
| V | 누르고 말하기 (음성 주문) — 3D·복도 공통 | 설계 |
| F1 / F2 / F3 | 음성을 껐을 때 임시 시전: 빛나라 / 느려져라 / 숨어라 | 설계 — 뒷산 F1·F3과 겹침, 처리 방법 결정 필요 |
| 치트 패널 | 음성 주문 모두 배우기 / 배운 주문 지우기, 이벤트 허용 목록 켜고 끄기 | 설계 |

## 6. 비어 있는 F키 (2026-12-11 기준)
F2, F7, F10, F11, F12 (뒷산이 아닌 씬에서는 F1, F3~F6도 비어 있음)
