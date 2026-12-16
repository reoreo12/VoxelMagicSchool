// 3D·복도가 함께 쓰는 게임 공통 키 연결: 퀵슬롯 1~5, Q 의뢰 목록, Esc, Space, 화면이 열렸을 때 위·아래 선택.
// 액션 맵 하나를 받아 Core 명령으로 바꾼다. 맵 켜고 끄기는 입력 리더가 맡는다.
using System;
using UnityEngine;
using UnityEngine.InputSystem;
using VoxelMagic.Core;

namespace VoxelMagic.Gameplay
{
    public sealed class GameplayKeyRouter
    {
        private readonly Func<GameContext> _context;
        private int _navigateHeld; // 위·아래 키를 한 번 누를 때 한 칸만 움직이게

        /// <param name="navigateAction">화면 선택지 위·아래에 쓸 액션 이름 (Vector2면 y, 축이면 값 그대로, +가 위).</param>
        public GameplayKeyRouter(InputActionMap map, Func<GameContext> context, string navigateAction)
        {
            _context = context;
            for (int i = 0; i < 5; i++)
            {
                int index = i;
                map.FindAction($"Slot{i + 1}", true).performed += _ => SelectSlot(index);
            }
            map.FindAction("ToggleTracker", true).performed += _ => _context()?.Hud.ToggleQuestList();
            map.FindAction("Cancel", true).performed += _ => OnCancel();
            // Space: 열린 화면 진행(대사 넘기기 등, UI_SPEC 6-1). E는 상호작용 쪽이 같은 Submit으로 보낸다.
            map.FindAction("Submit", true).performed += _ => { var c = _context(); if (c != null && c.Screens.HasAny) c.Screens.Submit(); };
            var navigate = map.FindAction(navigateAction, true);
            navigate.performed += OnNavigate;
            navigate.canceled += OnNavigate;
        }

        // 주문 시전 중에는 퀵슬롯 키 무시. 마법진 그리기 화면이 열려 있으면 숫자 키는 마법진 고르기.
        private void SelectSlot(int index)
        {
            var c = _context();
            if (c != null && c.SpellDrawing != null && c.SpellDrawing.IsOpen) { c.SpellDrawing.Select(index); return; }
            if (c != null && !c.SpellGate.IsCasting) c.Inventory.Select(index);
        }

        private void OnCancel()
        {
            var c = _context();
            if (c == null) return;
            // ESC는 마법진 그리기 중이면 그것부터 취소한다 (DESIGN_SPELL_DRAWING 9-3).
            if (c.SpellDrawing != null && c.SpellDrawing.IsOpen) { c.SpellDrawing.RequestCancel(); return; }
            // ESC는 열린 화면을 맨 위부터 닫고, 없으면 낚시를 취소하고, 그것도 아니면 책(메뉴 탭)을 연다 (UI_SPEC 5-2).
            if (c.Screens.Cancel()) return;
            if (c.Fishing.IsBusy) c.Fishing.Cancel();
            else c.Screens.RequestMenu();
        }

        private void OnNavigate(InputAction.CallbackContext ctx)
        {
            float up = ctx.valueType == typeof(Vector2) ? ctx.ReadValue<Vector2>().y : ctx.ReadValue<float>();
            int dir = up > 0.5f ? -1 : up < -0.5f ? 1 : 0; // 위 = 이전 선택지
            if (dir == _navigateHeld) return;
            _navigateHeld = dir;
            var c = _context();
            if (dir != 0 && c != null && c.Screens.HasAny) c.Screens.Navigate(dir);
        }
    }
}
