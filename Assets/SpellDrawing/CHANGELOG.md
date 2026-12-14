# SpellDrawing 변경 기록

## 0.1.1 — VoxelMagicSchool 이식 (2026-12-14, 게임 프로젝트 `feature/voice-spell`)
- Mahojin_Prototype `spelldrawing-prototype`의 이 폴더를 .meta째 복사 (GUID 유지, 게임 프로젝트와 GUID 겹침 0)
- 도안 추가: `Data/Templates/FindSpell.asset`(`spell_find`, 바깥 원 + 원 안의 똥), `FireworkHeartDemo.asset`(`firework_heart_demo`, 하트 한 획). 라이브러리 순서: 자리표시 → 찾아라 → 하트
- 테스트 화면에 도안 고르기: 상단 [◀] [▶] 버튼, Tab(다음)·Shift+Tab(이전). 대기·결과 상태에서만 바뀜 (`SpellDrawingBootstrap.ChangeTemplate`)
- 파일 기록은 에디터·개발 빌드에서만: `AttemptFileLogger.IsAllowed`(`#if UNITY_EDITOR || DEVELOPMENT_BUILD`), `IsRecording`. 출시 빌드에선 로거를 붙이지 않고 [로그 폴더 열기]를 숨김 (`ResultPanelView.SetOpenFolderVisible`)
- 테스트 씬 위치: `DrawingTestSceneBuilder.ScenePath` → `Assets/_Project/Scenes/Tools/SpellDrawingTest.unity` (복사한 `DrawingTest.unity`를 옮겨 GUID 유지 후 메뉴로 다시 만듦)
- 테스트 수정: `DrawingSessionTests.CountdownThenDrawingThenResult`가 고정 8초를 흘려서 제한 시간 기본값 15초에서 실패하던 것 → 남은 시간만큼 흘리도록 (프로토타입에서도 같은 실패)
- 확인: 컴파일 에러 0, EditMode 276개 통과(모듈 34개 포함, 점별 방식 2개는 원래대로 Inconclusive), 플레이 모드 모의 시도 7회

## 0.1.0 (진행 중) — 1단계
### 2026-11-02
- 주 점수를 비정규화 + 평균거리로 결정 (사용자 승인), 테스트 정리 → EditMode 34개 통과
- Debug: 그리기 영역·선 그래픽·타이머·결과 패널·기록 리스트(토글)·썸네일 캐시·겹쳐 보기 이미지·한글 OS 폰트
- 기록: CSV(UTF-8 BOM)·JSONL·점 JSON·PNG 3장, `RecordSettings` 에셋
- 부트스트랩(`SpellDrawingBootstrap`), "방금 그린 것을 도안으로 저장"(에디터 전용)
- 씬 빌더 `Tools/SpellDrawing/Build Test Scene` → `Scenes/DrawingTest.unity`, `Debug/Prefabs/HistoryEntry.prefab`
- 플레이 모드 확인: 모의 시도 2회 → 판정·결과 UI·리스트 토글·파일 저장 동작, 한글 표시 정상, 콘솔 에러 0
- 프로젝트 설정 변경 없음

### 2026-10-30
- 설계 문서 `DESIGN.md` 작성, "제작 시작" 승인
- 폴더·asmdef 4개 생성 (Runtime / Debug / Editor / Tests)
- Runtime 계산 로직: 획 기록, 리샘플링, 정규화, 양방향 챔퍼 거리(점→선분), 판정, 세션 상태 기계, 썸네일 래스터라이저
- 설정 SO: `DrawingSessionSettings`, `JudgeSettings`, 도안 SO: `SpellTemplate`, `SpellTemplateLibrary`
- 에디터 메뉴: `Tools/SpellDrawing/Create Default Assets`, `Export Package`, 도안 미리보기 인스펙터
- 단위 테스트, 기준 비교표 테스트
- 설계 보완: `JudgeSettings.distanceScoring` 추가 (거리 → 점수 변환 두 방식 비교용, 기본값은 지침 방식)
- 패키지 추가 (사용자 승인): `com.coplaydev.unity-mcp` v10.3.0 — 개발 도구, 모듈 코드는 참조하지 않음
- 프로젝트 설정 변경 없음
