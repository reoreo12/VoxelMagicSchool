// 새 Input System 액션을 읽는 유일한 곳. 이동·E·카메라 줌(스크롤, HUD 위가 아닐 때)·V(주문)는 이벤트로 내보내고, 나머지 키는 Core 명령으로 바꾼다.
// 주문 시전 중(SpellCastGate.IsCasting)에는 퀵슬롯 키를 무시한다 (이동·E는 받는 쪽이 막음).
using System;
using UnityEngine;
using UnityEngine.InputSystem;
using VoxelMagic.Core;

namespace VoxelMagic.Gameplay
{
    public sealed class GameInputReader : MonoBehaviour, IGameContextBinder
    {
        [SerializeField] private InputActionAsset _actions;
        [SerializeField] private string _mapName = "Gameplay";

        private InputActionMap _map;
        private InputAction _move;
        private InputAction _run;
        private InputAction[] _slots;
        private GameContext _context;
        private int _navigateHeld; // 화면이 열려 있을 때 위·아래 키를 한 번 누를 때 한 칸만 움직이게

        public event Action InteractPressed;
        /// <summary>V(주문) 누름·뗌.</summary>
        public event Action CastSpellPressed;
        public event Action CastSpellReleased;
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
            _slots = new InputAction[5];
            for (int i = 0; i < _slots.Length; i++)
            {
                int index = i;
                _slots[i] = _map.FindAction($"Slot{i + 1}", true);
                _slots[i].performed += _ => { if (_context != null && !_context.SpellGate.IsCasting) _context.Inventory.Select(index); };
            }
            _map.FindAction("Interact", true).performed += _ => InteractPressed?.Invoke();
            var cast = _map.FindAction("CastSpell", true);
            cast.started += _ => CastSpellPressed?.Invoke();
            cast.canceled += _ => CastSpellReleased?.Invoke();
            _map.FindAction("Scroll", true).performed += OnScroll;
            _map.FindAction("ToggleTracker", true).performed += _ => _context?.Hud.ToggleQuestList();
            _map.FindAction("Cancel", true).performed += _ => OnCancel();
            // Space: 열린 화면 진행(대사 넘기기 등, UI_SPEC 6-1). E는 PlayerInteractor가 같은 Submit으로 보낸다.
            _map.FindAction("Submit", true).performed += _ => { if (_context != null && _context.Screens.HasAny) _context.Screens.Submit(); };
            // 화면이 열려 있으면 W/S·↑/↓ = 선택지 위·아래 (대사창 선택지 등). 누른 방향이 바뀔 때만 한 칸.
            _move.performed += OnMoveForScreens;
            _move.canceled += OnMoveForScreens;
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

        private void OnMoveForScreens(InputAction.CallbackContext ctx)
        {
            float y = ctx.ReadValue<Vector2>().y;
            int dir = y > 0.5f ? -1 : y < -0.5f ? 1 : 0; // 위 = 이전 선택지
            if (dir == _navigateHeld) return;
            _navigateHeld = dir;
            if (dir != 0 && _context != null && _context.Screens.HasAny) _context.Screens.Navigate(dir);
        }

        private void OnCancel()
        {
            if (_context == null) return;
            // ESC는 열린 화면을 맨 위부터 닫고, 없으면 낚시를 취소하고, 그것도 아니면 책(메뉴 탭)을 연다 (UI_SPEC 5-2).
            if (_context.Screens.Cancel()) return;
            if (_context.Fishing.IsBusy) _context.Fishing.Cancel();
            else _context.Screens.RequestMenu();
        }
    }
}
