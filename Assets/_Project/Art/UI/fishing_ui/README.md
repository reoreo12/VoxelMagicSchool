# fishing_ui — 낚시 미니게임과 입질 느낌표 (Claude 제작)

스타일: 패널은 HUD 탄색 프레임(대사창·퀵슬롯 계열), 느낌표는 책·가방 버튼 v2와 같은 외곽선(어두운 선 + 크림 링 + 탄 링).
임포트: Point, 압축 없음, PPU 16, Full Rect (_preview 제외).

| 파일 | 크기 | 9-slice (L/T/R/B) | 용도 |
|---|---|---|---|
| fishing_panel.png | 58×196 | 없음 (Simple, 고정) | 배경. 물 트랙과 게이지 홈이 그려져 있음 |
| fishing_catchbar.png | 12×12 | 4/4/4/4, Sliced | 잡기 바. 회색조 → 코드 색을 곱해 씀 |
| fishing_gauge_fill.png | 8×8 | 2/2/2/2, Sliced | 게이지 채움. 회색조 → 색 곱 |
| fishing_fish.png | 22×14 | 없음 | 물고기 마커. FishDefinition.IconColor를 곱해 씀 |
| fishing_fish_ring.png | 22×14 | 없음 | 마커의 크림 링(색 곱 안 함). FishIcon의 자식, 같은 위치 |
| icon_scroll.png | 11×15 | 없음 | 안내 옆 마우스 휠 아이콘 |
| bite_mark.png | 13×27 | 없음 | 입질 느낌표 |
| bite_mark_flash.png | 13×27 | 없음 | 깜빡임용 두 번째 프레임 (선택) |

## 배치 (패널 왼쪽 위 기준, 가상 px)
- Track (CatchBar·FishIcon의 부모): x=8, y=12, w=24, h=172. 배경 Image 없음(투명).
- Gauge (Fill의 부모): x=40, y=8, w=10, h=180. 배경 Image 없음.
- FishIcon: 22×14, anchor x 0.5.
- **패널 위치: 캐릭터 옆 (사용자 결정 2026-12-22).** 캐릭터 화면 위치를 따라간다.
  - 기본은 캐릭터 오른쪽. 찌가 화면에서 캐릭터 오른쪽에 있으면 왼쪽으로(찌·줄을 가리지 않게). 미니게임 중에는 좌우를 바꾸지 않는다.
  - 캐릭터 중심에서 패널 가까운 변까지 가로 36 가상 px(카메라 줌이 커서 겹치면 캐릭터 월드 폭만큼 더), 패널 세로 가운데 = 캐릭터 중심.
  - 화면 가장자리 8px 안쪽, 아래는 퀵슬롯 위로 밀어 넣는다. 위치는 1px 단위(InteractionPromptHud 방식).
  - UI_Root HudDynamic 층.
- 안내판: confirm_ui/confirm_panel.png(9-slice) 148×36 + icon_scroll + 갈무리11 12px 두 줄. 패널 위 4px, 패널에서 캐릭터 반대쪽으로 펼친다.

## 색 (회색조 그림에 곱할 값)
- 잡기 바: 겹침 #8EE05A α1.0 / 벗어남 #8EE05A α0.55
- 게이지: 낮음 #E0603A → 높음 #8EE05A
