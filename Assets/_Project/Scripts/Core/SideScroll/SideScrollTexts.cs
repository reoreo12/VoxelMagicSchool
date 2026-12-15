// 복도 씬 화면 문구(한국어). 프로토타입 1의 GameTexts와 따로 둔다.
namespace VoxelMagic.Core
{
    public static class SideScrollTexts
    {
        /// <summary>복도 조작 안내 (UI_Root의 ControlsHintView 씬 문구 칸에 넣음). P·C·N은 치트 패널 "복도" 탭에도 있음.</summary>
        public const string ControlsHint = "A/D / ←→ 걷기 (Shift 달리기)\nE 상호작용\nV 누르고 말하기  주문 (음성)\nF1-F3  스킬 (스킬 방식)\n1-5 퀵슬롯 선택\nQ 의뢰 진행 접기/펼치기\nEsc 창 닫기 · 책\nP 도트 · C 카메라 · N 밤";
        public const string StateFormat = "복도 캐릭터: {0}";
        public const string PixelToggle = "도트 렌더링 (P)";
        public const string PixelOn = "도트 {0}배 · {1}×{2}";
        public const string PixelOff = "도트 {0}배 (꺼짐)";
        public const string CameraToggle = "카메라 고정 (C)";
        public const string NightToggle = "밤 (N)";
        public const string PortalToFarm = "농장으로 가기";
        public const string PromptFormat = "{0}  {1}";

        public static string StateName(CharacterStateId state) => state switch
        {
            CharacterStateId.Idle => "서 있기",
            CharacterStateId.Walk => "걷기",
            CharacterStateId.Run => "달리기",
            _ => state.ToString()
        };
    }
}
