# prompt_ui — 상호작용 안내 (B안, 2026-12-17)

대상 위에 키캡만 띄우고, 그 아래 행동 글자를 외곽선 글씨(테마 `HudLabel`)로 둔다. Claude 제작. 설계는 `Docs/UI_SPEC.md` 14장.

| 파일 | 크기 | 용도 |
|---|---|---|
| prompt_key.png | 13×14 | 키캡 (할 수 있음). 글자는 스프라이트에 없고 위에 글자(`GameTexts.InteractKey`)를 얹는다 |
| prompt_key_blocked.png | 13×14 | 키캡 (할 수 없음, 회색) |
| _preview/mock_A_B.png | | A안·B안 시안 (게임에서 쓰지 않음) |

- 윗면 11×10(1,1~11,10), 아래 2px은 진한 옆면, 외곽선 `#5C4128`, 모서리 1px 깎음. 9-slice 없음, PPU 16.
- 팔레트: 윗면 `#F7EBCF`·옆면 `#C9A972` / 흐림 윗면 `#C4B9A4`·옆면 `#8E8370`.
