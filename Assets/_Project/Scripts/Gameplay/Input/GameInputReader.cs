// 3D 씬의 Gameplay 액션 맵을 읽는 곳. 이동·E·카메라 줌(스크롤, HUD 위가 아닐 때)·V(주문)·C(마법진)는 이벤트로 내보내고,
// 퀵슬롯·Q·Esc·Space·화면 선택은 GameplayKeyRouter(복도와 공용)가 Core 명령으로 바꾼다.
using System;
using UnityEngine;
using UnityEngine.InputSystem;
using VoxelMagic.Core;

namespace VoxelMagic.Gameplay
{
    public sealed class GameInputReader : MonoBehaviour, IGameContextBinder, ISpellCastInput
    {
        [SerializeField] private InputActionAsset _actions;
        [SerializeField] private string _mapName = "Gameplay";

        private InputActionMap _map;
        private InputAction _move;
        private InputAction _run;
        private GameContext _context;

        public event Action InteractPressed;
        /// <summary>V(주문) 누름·뗌.</summary>
        public event Action CastSpellPressed;
        public event Action CastSpellReleased;
        public event Action<int> SkillPressed;
        public event Action DrawSpellPressed;
        /// <summary>마우스 스크롤 방향 (+1 = 위로 굴림 = 확대).</summary>
        public event Action<float> ZoomRequested;

        public Vector2 Move => _move != null ? _move.ReadValue<Vector2>() : Vector2.zero;
        /// <summary>달리기 키(Shift)를 누르고 있는지.</summary>
        public bool Run => _run != null && _run.IsPressed();

        public void Bind(GameContext context) => _context = context;

        private void Awake()
        {
            _map = _actions.FindActionMap(_mapName, throwIfNotFound: true);
            _move = _map.FindAction("Move", true);
            _run = _map.FindAction("Run", true);
            new GameplayKeyRouter(_map, () => _context, "Move"); // 액션 이벤트가 붙잡고 있어 따로 보관하지 않음
            _map.FindAction("Interact", true).performed += _ => InteractPressed?.Invoke();
            var cast = _map.FindAction("CastSpell", true);
            cast.started += _ => CastSpellPressed?.Invoke();
            cast.canceled += _ => CastSpellReleased?.Invoke();
            _map.FindAction("DrawSpell", true).performed += _ => DrawSpellPressed?.Invoke();
            for (int i = 0; ; i++)
            {
                var skill = _map.FindAction("Skill" + (i + 1)); // Skill1~ (F1~), 맵에 있는 만큼
                if (skill == null) break;
                int index = i;
                skill.performed += _ => SkillPressed?.Invoke(index);
            }
            _map.FindAction("Scroll", true).performed += OnScroll;
        }

        private void OnEnable()
        {
            SceneTravel.TravelingChanged += OnTravelingChanged;
            if (!SceneTravel.IsTraveling) _map?.Enable();
        }

        private void OnDisable()
        {
            SceneTravel.TravelingChanged -= OnTravelingChanged;
            _map?.Disable();
        }

        // 씬 이동(페이드) 중에는 게임플레이 키 전부 막기. 환경설정 같은 UI는 다른 액션 맵을 쓰면 영향 없음.
        private void OnTravelingChanged(bool traveling)
        {
            if (traveling) _map?.Disable();
            else _map?.Enable();
        }

        // 스크롤은 낚시 미니게임 중이면 잡기 바를 움직이고, 창이 열려 있지 않은 평소에는 카메라 줌으로 쓴다.
        private void OnScroll(InputAction.CallbackContext ctx)
        {
            float value = ctx.ReadValue<float>();
            if (Mathf.Approximately(value, 0f) || _context == null) return;
            if (_context.Fishing.State == FishingState.Minigame) _context.Fishing.Scroll(Mathf.Sign(value));
            // 마우스가 퀵슬롯 같은 HUD 위에 있으면 휠은 그 HUD가 쓴다(칸 바꾸기). 게임 화면 위일 때만 카메라 줌.
            else if (!_context.Screens.HasAny && !_context.Hud.IsPointerOverScrollHud) ZoomRequested?.Invoke(Mathf.Sign(value));
        }
    }
}
