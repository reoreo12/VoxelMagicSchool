# 상태 바 v2 (2026-12-23, Claude 제작) — 기력 노랑 · 마력 보라, 차분한 톤

원본(v1) 파일은 그대로 두고 `_v2`를 추가했다. 임포트: Point, 압축 없음, PPU 16, Full Rect.

| 파일 | 크기 | 테마(UiTheme › Status Bars) |
|---|---|---|
| bar_frame_vertical_v2.png | 16×20, 9-slice 왼5/위6/오5/아래5 (위 6: 빈 칸 맨 위 그림자 1줄이 늘어나지 않게) | 프레임 (홈 색만 갈색 #8F6A50) |
| bar_fill_stamina_v2 / bar_fill_mana_v2 | 6×16 | Stamina Fill / Mana Fill |
| bar_cap_stamina_v2 / bar_cap_mana_v2 | 6×2 | Stamina Cap / Mana Cap |
| icons/icon_stamina_v2 / icon_mana_v2 | 18×18 | A안: 프레임 배지 |
| icons/icon_*_v2_outline | 16×16 | B안: 외곽선 아이콘 |

- **Icon Scale 1.125 → 1.5** (바의 Scale과 같게). 1.125는 도트 폭이 고르지 않다. A안은 1.5배에서 27px로 지금 크기와 같고, B안은 24px.
- 색: 기력 #F4DC96 #E6C064 #D2A447 #B2843A #8C642F / 마력 #CDB4D4 #AE8DB9 #92709F #775887 #5C426C
