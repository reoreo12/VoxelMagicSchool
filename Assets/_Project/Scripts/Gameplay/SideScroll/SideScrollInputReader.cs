// 복도 씬의 SideScroll 액션 맵을 읽는 곳. 이동은 MoveIntent로(화면이 열렸거나 주문 시전 중이면 멈춤), E·V는 이벤트로 알리고,
// P 도트 렌더링·C 카메라·N 낮/밤은 복도 상태로, 퀵슬롯·Q·Esc·Space·W/S 화면 선택은 GameplayKeyRouter(3D와 공용)로 보낸다.
using System;
using UnityEngine;
using UnityEngine.InputSystem;
using VoxelMagic.Core;

namespace VoxelMagic.Gameplay
{
    public sealed class SideScrollInputReader : MonoBehaviour, ISideScrollBinder, IGameContextBinder, ISpellCastInput
    {
        private const float AxisDeadZone = 0.5f;

        [SerializeField] private InputActionAsset _actions;
        [SerializeField] private string _mapName = "SideScroll";

        private InputActionMap _map;
        private InputAction _move;
        private InputAction _run;
        private SideScrollContext _context;
        private GameContext _game;

        public event Action InteractPressed;
        public event Action CastSpellPressed;
        public event Action CastSpellReleased;
        public event Action<int> SkillPressed;

        /// <summary>창이 열렸거나 주문 시전 중이라 캐릭터가 움직이면 안 되는지 (3D PlayerMover와 같은 규칙).</summary>
        public bool BlocksMovement => _game != null && (_game.Screens.BlocksGameplay || _game.SpellGate.IsCasting);

        public void Bind(SideScrollContext context) => _context = context;
        public void Bind(GameContext context) => _game = context;

        private void Awake()
        {
            _map = _actions.FindActionMap(_mapName, throwIfNotFound: true);
            _move = _map.FindAction("Move", true);
            _run = _map.FindAction("Run", true);
            _map.FindAction("TogglePixel", true).performed += _ => _context?.PixelRender.Toggle();
            _map.FindAction("ToggleCameraFollow", true).performed += _ => _context?.CameraFollow.Toggle();
            _map.FindAction("ToggleNight", true).performed += _ => _context?.TimeOfDay.Toggle();
            _map.FindAction("Interact", true).performed += _ => InteractPressed?.Invoke();
            var cast = _map.FindAction("CastSpell", true);
            cast.started += _ => CastSpellPressed?.Invoke();
            cast.canceled += _ => CastSpellReleased?.Invoke();
            for (int i = 0; ; i++)
            {
                var skill = _map.FindAction("Skill" + (i + 1)); // Skill1~ (F1~), 맵에 있는 만큼
                if (skill == null) break;
                int index = i;
                skill.performed += _ => SkillPressed?.Invoke(index);
            }
            new GameplayKeyRouter(_map, () => _game, "Navigate"); // 액션 이벤트가 붙잡고 있어 따로 보관하지 않음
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

        public MoveIntent Read()
        {
            if (BlocksMovement) return new MoveIntent(0, false);
            float axis = _move.ReadValue<float>();
            int direction = axis > AxisDeadZone ? 1 : axis < -AxisDeadZone ? -1 : 0;
            return new MoveIntent(direction, _run.IsPressed());
        }
    }
}
