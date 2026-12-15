// 스킬 HUD 주문 칸 하나: 퀵슬롯과 같은 밝은 칸 + 주문 아이콘(그림이 없으면 바탕색 + 첫 글자 임시 아이콘) + 단축키 글자(바 바깥 칸 위) + 지속 효과 남은 시간 막대.
// 클릭·마우스 올림·나감은 바(SpellSkillBarView)에 알리기만 한다. 시전할 수 없을 때는 칸 전체를 흐리게.
using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using VoxelMagic.Core;

namespace VoxelMagic.UI
{
    public sealed class SpellSkillSlotView : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private ThemedPanel _background;
        [SerializeField] private Image _icon;
        [SerializeField] private Image _placeholder;
        [SerializeField] private ThemedText _letter;
        [SerializeField] private ThemedText _key;
        [SerializeField] private Image _remainingBack;
        [SerializeField] private Image _remainingFill;
        [SerializeField] private CanvasGroup _group;

        private int _index;
        private Action<int> _onClick, _onHover, _onExit;
        private SpellDefinition _shown;
        private Vector2Int _slotSize;
        private int _barWidth;

        public RectTransform Rect => (RectTransform)transform;
        public SpellDefinition Spell => _shown;

        public void Setup(int index, Action<int> onClick, Action<int> onHover, Action<int> onExit)
        {
            _index = index;
            _onClick = onClick;
            _onHover = onHover;
            _onExit = onExit;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left) _onClick?.Invoke(_index);
        }
        public void OnPointerEnter(PointerEventData eventData) => _onHover?.Invoke(_index);
        public void OnPointerExit(PointerEventData eventData) => _onExit?.Invoke(_index);
        private void OnDisable() => _onExit?.Invoke(_index);

        /// <summary>주문과 단축키 글자를 넣는다 (바뀔 때만 다시 그림).</summary>
        public void Show(SpellDefinition spell, string key)
        {
            if (_shown != spell)
            {
                _shown = spell;
                bool hasIcon = spell != null && spell.Icon != null;
                _icon.enabled = hasIcon;
                if (hasIcon) _icon.sprite = spell.Icon;
                bool placeholder = spell != null && !hasIcon;
                _placeholder.enabled = placeholder;
                _letter.gameObject.SetActive(placeholder);
                if (placeholder)
                {
                    _placeholder.color = spell.PlaceholderColor;
                    _letter.SetText(spell.PlaceholderLetter);
                }
            }
            _key.SetText(key);
        }

        public void SetAvailable(bool available, float unavailableAlpha)
            => _group.alpha = available ? 1f : unavailableAlpha;

        /// <summary>남은 시간 비율 (0이면 막대 숨김).</summary>
        public void SetRemaining(float fraction)
        {
            bool on = fraction > 0f;
            _remainingBack.enabled = on;
            _remainingFill.enabled = on;
            if (!on) return;
            int width = Mathf.Clamp(Mathf.CeilToInt(_barWidth * Mathf.Clamp01(fraction)), 1, _barWidth);
            _remainingFill.rectTransform.sizeDelta = new Vector2(width, _remainingFill.rectTransform.sizeDelta.y);
        }

        /// <summary>칸 안쪽 요소를 정수 px로 놓는다 (퀵슬롯 칸과 같은 자리: 칸의 평평한 안쪽 가운데).</summary>
        /// <param name="slotTopInBar">바 위 끝에서 칸 위 끝까지 (단축키 글자를 바 바깥에 두려고).</param>
        public void Layout(UiTheme theme, Vector2Int slotSize, int iconSize, int borderSide, int borderTop, int borderBottom, int slotTopInBar)
        {
            var values = theme.Skills;
            _slotSize = slotSize;
            PixelLayout.Stretch((RectTransform)_background.transform);
            int innerHeight = slotSize.y - borderTop - borderBottom;
            int iconX = PixelLayout.CenterOffset(slotSize.x, iconSize);
            int iconY = borderTop + PixelLayout.CenterOffset(innerHeight, iconSize);
            PixelLayout.PlaceTopLeft(_icon.rectTransform, iconX, iconY, iconSize, iconSize);
            PixelLayout.PlaceTopLeft(_placeholder.rectTransform, iconX, iconY, iconSize, iconSize);
            PixelLayout.PlaceTopLeft((RectTransform)_letter.transform, iconX, iconY, iconSize, iconSize);
            _letter.SetStyle(values.LetterStyle);
            _key.SetStyle(values.KeyStyle);
            _key.SetColorOverride(true, values.KeyColor);
            var keyStyle = theme.TextStyle(values.KeyStyle);
            int keyLine = keyStyle != null ? keyStyle.LineHeightFrom(theme.Fonts) : 10;
            PixelLayout.PlaceTopLeft((RectTransform)_key.transform, 0, -(slotTopInBar + values.KeyGap + keyLine), slotSize.x, keyLine);

            _barWidth = Mathf.Max(1, slotSize.x - borderSide * 2);
            int barY = borderBottom + values.RemainingInset;
            PixelLayout.PlaceBottomLeft(_remainingBack.rectTransform, borderSide, barY, _barWidth, values.RemainingHeight);
            PixelLayout.PlaceBottomLeft(_remainingFill.rectTransform, borderSide, barY, _barWidth, values.RemainingHeight);
            _remainingBack.color = values.RemainingBack;
            _remainingFill.color = values.RemainingFill;
        }
    }
}
