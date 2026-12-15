// 스킬 HUD (퀵슬롯 오른쪽, DESIGN_VOICE_SPELL 9-14): 스킬 방식(음성 끔)일 때만 배운 주문 칸을 왼쪽부터 보인다. 키는 주문마다 고정(F1 빛나라 · F2 느려져라 · F3 숨어라).
// 칸 클릭 = 시전(Core ISpellSkillCommands), 마우스 올림 = 자세히 패널. 배움·방식·시전 가능 상태는 매 프레임 비교해 바뀐 것만 다시 그린다.
using System.Collections.Generic;
using UnityEngine;
using VoxelMagic.Core;

namespace VoxelMagic.UI
{
    public sealed class SpellSkillBarView : ThemedWidget, IGameContextBinder
    {
        [SerializeField] private RectTransform _bar;
        [SerializeField] private ThemedPanel _background;
        [SerializeField] private List<SpellSkillSlotView> _slots = new List<SpellSkillSlotView>();
        [SerializeField, Tooltip("UI_Root Overlay 층의 자세히 패널 (비우면 같은 UI_Root에서 찾는다)")] private UiDetailTooltipView _detail;

        private GameContext _context;
        private readonly List<int> _shownKeys = new List<int>(); // 칸마다 주문의 스킬 번호 (0 = F1)
        private readonly List<int> _wantKeys = new List<int>();
        private bool _visible;
        private int _hovered = -1;
        private string _detailShown;

        public void Bind(GameContext context)
        {
            _context = context;
            for (int i = 0; i < _slots.Count; i++) _slots[i].Setup(i, OnClick, OnHover, OnExit);
            if (_detail == null)
            {
                var canvas = GetComponentInParent<Canvas>();
                if (canvas != null) _detail = canvas.rootCanvas.GetComponentInChildren<UiDetailTooltipView>(true);
            }
            Refresh(force: true);
        }

        private ISpellSkillCommands Skills => _context?.SpellSkills;

        private bool IsSkillMode => _context != null && (_context.VoiceSettings == null || !_context.VoiceSettings.IsVoiceEnabled);

        private void Update()
        {
            if (_context != null) Refresh(force: false);
        }

        private void Refresh(bool force)
        {
            _wantKeys.Clear();
            var skills = Skills;
            var learned = _context.Spells?.Learned;
            if (skills != null && learned != null && IsSkillMode)
            {
                var spells = skills.SkillSpells;
                for (int i = 0; i < spells.Count && _wantKeys.Count < _slots.Count; i++)
                    if (learned.Has(spells[i])) _wantKeys.Add(i);
            }
            bool visible = _wantKeys.Count > 0;
            bool changed = force || visible != _visible || !Same(_wantKeys, _shownKeys);
            if (changed)
            {
                _visible = visible;
                _shownKeys.Clear();
                _shownKeys.AddRange(_wantKeys);
                if (_bar != null) _bar.gameObject.SetActive(visible);
                if (Theme != null) Layout(Theme);
                if (!visible) HideDetail();
            }
            if (!visible || Theme == null) return;

            var spellsNow = skills.SkillSpells;
            bool available = _context.SpellGate == null || _context.SpellGate.CanBegin(SpellInputKind.Hotkey);
            var effects = _context.Spells?.Effects;
            for (int i = 0; i < _shownKeys.Count; i++)
            {
                var spell = spellsNow[_shownKeys[i]];
                _slots[i].SetAvailable(available, Theme.Skills.UnavailableAlpha);
                float remaining = effects != null && spell.IsLasting ? effects.RemainingMinutes(spell) : 0f;
                _slots[i].SetRemaining(spell.DurationMinutes > 0f ? remaining / spell.DurationMinutes : 0f);
            }
            if (_hovered >= 0) ShowDetail(); // 남은 시간이 바뀌면 글도 바꾼다 (같은 글이면 다시 계산 안 함)
        }

        private static bool Same(List<int> a, List<int> b)
        {
            if (a.Count != b.Count) return false;
            for (int i = 0; i < a.Count; i++) if (a[i] != b[i]) return false;
            return true;
        }

        private void OnClick(int slot)
        {
            var spell = SpellAt(slot);
            if (spell != null && IsSkillMode) Skills?.CastSkill(spell);
        }

        private void OnHover(int slot)
        {
            _hovered = slot;
            ShowDetail();
        }

        private void OnExit(int slot)
        {
            if (slot != _hovered) return;
            _hovered = -1;
            HideDetail();
        }

        private SpellDefinition SpellAt(int slot)
        {
            var skills = Skills;
            if (skills == null || slot < 0 || slot >= _shownKeys.Count) return null;
            int key = _shownKeys[slot];
            return key < skills.SkillSpells.Count ? skills.SkillSpells[key] : null;
        }

        private void ShowDetail()
        {
            var spell = SpellAt(_hovered);
            if (_detail == null || Theme == null || spell == null) { HideDetail(); return; }
            var texts = Theme.Texts;
            string key = KeyText(_shownKeys[_hovered]);
            var body = new System.Text.StringBuilder();
            body.Append(string.Format(texts.Get(UiTextKeys.SkillKeyPhrase), key, spell.Phrase));
            if (!string.IsNullOrEmpty(spell.Description)) body.Append('\n').Append(spell.Description);
            if (spell.IsLasting)
            {
                float remaining = _context.Spells?.Effects != null ? _context.Spells.Effects.RemainingMinutes(spell) : 0f;
                body.Append('\n').Append(remaining > 0f
                    ? string.Format(texts.Get(UiTextKeys.SkillRemaining), Mathf.CeilToInt(remaining))
                    : string.Format(texts.Get(UiTextKeys.SkillDuration), Mathf.RoundToInt(spell.DurationMinutes)));
            }
            string text = body.ToString();
            var rect = _slots[_hovered].Rect;
            var canvas = rect.GetComponentInParent<Canvas>();
            var camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            var top = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(new Vector3(rect.rect.center.x, rect.rect.yMax, 0f)));
            if (_detailShown == spell.DisplayName + text && _detail.IsShown) { _detail.Move(top, Theme.Skills.DetailOffset); return; }
            _detailShown = spell.DisplayName + text;
            _detail.Show(spell.DisplayName, text, top, Theme.Skills.DetailOffset);
        }

        private void HideDetail()
        {
            _detailShown = null;
            if (_detail != null) _detail.Hide();
        }

        private string KeyText(int key) => Theme != null && Theme.Texts != null ? string.Format(Theme.Texts.Get(UiTextKeys.SkillKey), key + 1) : $"F{key + 1}";

        private void OnRectTransformDimensionsChange()
        {
            if (Theme != null && _bar != null) Layout(Theme);
        }

        protected override void Apply(UiTheme theme) => Layout(theme);

        // 뿌리는 화면 아래 띠(퀵슬롯과 같음). 바는 퀵슬롯 바 오른쪽 끝 + 간격에, 칸 수만큼의 폭으로.
        private void Layout(UiTheme theme)
        {
            var quick = theme.QuickSlots;
            var root = (RectTransform)transform;
            root.anchorMin = new Vector2(0f, 0f);
            root.anchorMax = new Vector2(1f, 0f);
            root.pivot = new Vector2(0.5f, 0f);
            root.anchoredPosition = Vector2.zero;
            root.sizeDelta = new Vector2(0f, quick.BarSize.y + quick.BottomMargin);
            if (_bar == null || _background == null) return;

            int count = Mathf.Max(1, _shownKeys.Count);
            int width = count * quick.SlotSize.x + (count - 1) * quick.SlotGap + 2 * (quick.BorderSide + quick.InnerMargin);
            float rootWidth = root.rect.width;
            int quickLeft = Mathf.FloorToInt((rootWidth - quick.BarSize.x) / 2f); // PixelLayout.PlaceBottomCenter와 같은 계산
            var offset = theme.Skills.Offset;
            PixelLayout.PlaceBottomLeft(_bar, quickLeft + quick.BarSize.x + offset.x, quick.BottomMargin + offset.y, width, quick.BarSize.y);
            PixelLayout.Stretch((RectTransform)_background.transform);

            var skin = theme.Panel(UiPanelSkin.QuickSlot);
            var border = skin != null && skin.Sprite != null ? skin.Sprite.border : new Vector4(4, 7, 4, 5);
            var skills = Skills;
            for (int i = 0; i < _slots.Count; i++)
            {
                var slot = _slots[i];
                bool used = i < _shownKeys.Count;
                slot.gameObject.SetActive(used);
                if (!used) continue;
                var at = quick.SlotOffset(i);
                PixelLayout.PlaceTopLeft(slot.Rect, at.x, at.y, quick.SlotSize.x, quick.SlotSize.y);
                slot.Layout(theme, quick.SlotSize, quick.IconSize, Mathf.RoundToInt(border.x), Mathf.RoundToInt(border.w), Mathf.RoundToInt(border.y), at.y);
                var spell = skills != null && _shownKeys[i] < skills.SkillSpells.Count ? skills.SkillSpells[_shownKeys[i]] : null;
                slot.Show(spell, KeyText(_shownKeys[i]));
            }
        }
    }
}
