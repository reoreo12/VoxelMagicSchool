// 획득 창(UI_Root HudAnimated 층): 뽑거나 낚은 아이템을 화면 위 가운데 밝은 종이 창에 잠시 보인다. 왼쪽은 도는 재료 모델(툰 + 도트 외곽선),
// 모델이 없는 아이템은 아이콘을 크게. 오른쪽은 "○○ 획득!"과 설명. 창은 그림+글자 상자 둘레에 상하좌우 같은 여백을 둔 크기로 늘고 준다. 크기는 데이터·규칙에 남기고 화면에는 쓰지 않는다(사용자 결정 2026-11-27).
// 움직여서 닫기 요청이 와도 최소 표시 시간은 보이고 닫는다. 보이는 중에 새로 획득하면 바로 새 아이템으로 바뀐다(시간도 처음부터).
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VoxelMagic.Core;

namespace VoxelMagic.UI
{
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class AcquireView : MonoBehaviour, IGameContextBinder
    {
        [SerializeField] private UiTheme _theme;
        [SerializeField] private ThemedPanel _panel;
        [SerializeField] private RawImage _model;
        [SerializeField] private Image _icon;
        [SerializeField] private ThemedText _title;
        [SerializeField] private ThemedText _description;

        private GameMessages _messages;
        private AcquireModelStage _stage;
        private Material _outline;
        private CanvasGroup _group;
        private float _duration;
        private float _minimum;
        private float _elapsed;
        private bool _dismissRequested;
        private bool _visible;

        private RectTransform Rect => (RectTransform)transform;

        public void Bind(GameContext context)
        {
            _messages = context.Messages;
            _duration = context.Balance.AcquiredInfoSeconds;
            _minimum = context.Balance.AcquiredInfoMinSeconds;
            _messages.ItemAcquired += OnAcquired;
            _messages.AcquiredDismissed += OnDismissRequested;
            Hide();
        }

        private void OnDestroy()
        {
            if (_messages != null)
            {
                _messages.ItemAcquired -= OnAcquired;
                _messages.AcquiredDismissed -= OnDismissRequested;
            }
            if (_stage != null) Destroy(_stage.gameObject);
            if (_outline != null) Destroy(_outline);
        }

        private void OnAcquired(AcquiredInfo info)
        {
            if (this == null) { OnDestroy(); return; } // 꺼진 채 씬이 내려가 OnDestroy가 불리지 않은 구독자
            if (_theme == null || info.Item == null) return;
            Layout(info.Item);
            _elapsed = 0f;
            _dismissRequested = false;
            SetVisible(true);
        }

        // 움직이거나 낚시를 다시 던질 때: 최소 시간이 지났으면 바로, 아니면 최소 시간이 차면 닫는다.
        private void OnDismissRequested()
        {
            if (this == null || !_visible) return;
            if (_elapsed >= _minimum) Hide();
            else _dismissRequested = true;
        }

        private void Hide()
        {
            if (this == null) return;
            if (_stage != null) _stage.Clear();
            _dismissRequested = false;
            SetVisible(false);
        }

        private void Update()
        {
            if (!_visible) return;
            _elapsed += Time.deltaTime;
            if (_elapsed >= _duration || (_dismissRequested && _elapsed >= _minimum)) Hide();
        }

        // 내용 상자 = 왼쪽 그림(모델 칸 또는 아이콘) + 글자 묶음(제목, 설명). 둘 중 큰 쪽이 상자의 위·아래, 그림 왼쪽 면이 왼쪽,
        // 가장 긴 글줄 끝이 오른쪽. 창은 이 상자 둘레에 상하좌우 같은 여백(Padding)을 둔 크기. 작은 쪽은 세로 가운데.
        private void Layout(ItemDefinition item)
        {
            var values = _theme.Acquire;
            int pad = values.Padding;

            // 왼쪽 그림: 모델이 있으면 모델 칸, 없으면 아이콘(16px × 배수)
            if (_stage == null) _stage = AcquireModelStage.Create(values);
            bool hasModel = _stage.Show(item);
            int picture = hasModel ? values.CellSize : 16 * values.IconScale;

            // 글자 묶음: 설명을 최대 너비로 줄바꿈하고, 제목·설명 중 가장 긴 줄 너비를 잰다
            int titleLine = Line(values.TitleStyle), bodyLine = Line(values.DescriptionStyle);
            string title = string.Format(GameTexts.AcquiredFormat, item.DisplayName);
            _title.SetStyle(values.TitleStyle);
            _title.SetText(title);
            _description.SetStyle(values.DescriptionStyle);
            var label = _description.GetComponent<TMP_Text>();
            string wrapped = UiTextWrap.ByWords(label, item.Description ?? string.Empty, values.MaxTextWidth);
            int lines = 1;
            foreach (char c in wrapped) if (c == '\n') lines++;
            bool hasDescription = !string.IsNullOrEmpty(wrapped);
            int textWidth = Mathf.Max(TextWidth(_title, title), hasDescription ? TextWidth(_description, wrapped) : 0);
            int textHeight = titleLine + (hasDescription ? values.DescriptionGap + bodyLine * lines : 0);

            // 내용 상자와 창
            int contentHeight = Mathf.Max(picture, textHeight);
            int textX = pad + picture + values.TextGap;
            var size = new Vector2Int(textX + textWidth + pad, pad + contentHeight + pad);
            var parent = Vector2Int.RoundToInt(((RectTransform)Rect.parent).rect.size);
            PixelLayout.PlaceTopLeft(Rect, PixelLayout.CenterOffset(parent.x, size.x), values.Top, size.x, size.y);
            PixelLayout.Stretch((RectTransform)_panel.transform);

            int pictureTop = pad + PixelLayout.CenterOffset(contentHeight, picture);
            _model.gameObject.SetActive(hasModel);
            _icon.gameObject.SetActive(!hasModel);
            if (hasModel)
            {
                _model.texture = _stage.Texture;
                _model.material = OutlineMaterial(values);
                _model.raycastTarget = false;
                PixelLayout.PlaceTopLeft(_model.rectTransform, pad, pictureTop, picture, picture);
            }
            else
            {
                _icon.sprite = item.Icon;
                _icon.color = item.Icon != null ? Color.white : item.IconColor;
                _icon.preserveAspect = true;
                _icon.raycastTarget = false;
                PixelLayout.PlaceTopLeft(_icon.rectTransform, pad, pictureTop, picture, picture);
            }

            int textTop = pad + PixelLayout.CenterOffset(contentHeight, textHeight);
            PixelLayout.PlaceTopLeft((RectTransform)_title.transform, textX, textTop, textWidth, titleLine);
            _description.SetText(wrapped);
            _description.gameObject.SetActive(hasDescription);
            PixelLayout.PlaceTopLeft((RectTransform)_description.transform, textX, textTop + titleLine + values.DescriptionGap, textWidth, bodyLine * lines);
        }

        // 스타일이 적용된 글자의 실제 너비(px, 올림). 여러 줄이면 가장 긴 줄.
        private static int TextWidth(ThemedText text, string value)
        {
            var label = text.GetComponent<TMP_Text>();
            return Mathf.CeilToInt(label.GetPreferredValues(value, 9999f, 9999f).x);
        }

        private Material OutlineMaterial(AcquireValues values)
        {
            if (values.OutlineShader == null) return null;
            if (_outline == null) _outline = new Material(values.OutlineShader) { name = "AcquireOutline" };
            _outline.SetColor("_OutlineColor", values.OutlineColor);
            _outline.SetFloat("_OutlineWidth", values.OutlineWidth);
            return _outline;
        }

        private void SetVisible(bool visible)
        {
            _visible = visible;
            if (_group == null) _group = GetComponent<CanvasGroup>();
            _group.alpha = visible ? 1f : 0f;
            _group.blocksRaycasts = false;
            _group.interactable = false;
        }

        private int Line(UiTextStyle id)
        {
            var style = _theme.TextStyle(id);
            return style != null ? style.LineHeightFrom(_theme.Fonts) : 16;
        }
    }
}
