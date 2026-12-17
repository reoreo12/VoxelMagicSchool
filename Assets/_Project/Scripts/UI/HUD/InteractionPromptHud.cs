// 상호작용 안내 (B안, UI_SPEC 14장): 대상 머리 위에 키캡("E")을 띄우고 그 아래 행동 글자를 외곽선 글씨로 둔다. 할 수 없으면 키캡이 회색, 글자는 이유.
// PromptChannel만 읽는다. 위치는 카메라가 움직인 뒤(캔버스를 그리기 직전) 대상 점을 화면 픽셀 단위로 맞춰 세상과 같이 부드럽게 움직이고, 화면 밖이면 가장자리 안쪽으로 밀어 넣는다. 나타날 때 몇 px 올라온다.
using UnityEngine;
using UnityEngine.UI;
using VoxelMagic.Core;

namespace VoxelMagic.UI
{
    public sealed class InteractionPromptHud : ThemedWidget, IGameContextBinder
    {
        [SerializeField, Tooltip("보이고 숨길 묶음 (이 오브젝트는 늘 켜 둠)")] private RectTransform _body;
        [SerializeField] private Image _key;
        [SerializeField] private ThemedText _keyText;
        [SerializeField] private ThemedText _action;

        private PromptChannel _channel;
        private Camera _camera;
        private Canvas _canvas;
        private float _shownAt;

        public void Bind(GameContext context)
        {
            if (_channel != null) _channel.Changed -= Show;
            _channel = context.Prompt;
            if (_channel != null) _channel.Changed += Show;
            Show(_channel != null ? _channel.Current : InteractionPrompt.None);
        }

        private void OnDestroy()
        {
            if (_channel != null) _channel.Changed -= Show;
        }

        protected override void Apply(UiTheme theme)
        {
            var root = (RectTransform)transform;
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;
            if (_body != null)
            {
                _body.anchorMin = _body.anchorMax = Vector2.zero;
                _body.pivot = Vector2.zero;
            }
            var values = theme.Prompt;
            if (_keyText != null) _keyText.SetStyle(values.KeyStyle);
            if (_action != null) _action.SetStyle(values.ActionStyle);
            if (_channel != null) Show(_channel.Current, false);
            else if (_body != null) _body.gameObject.SetActive(false);
        }

        private void Show(InteractionPrompt prompt) => Show(prompt, true);

        private void Show(InteractionPrompt prompt, bool restartRise)
        {
            if (_body == null || Theme == null) return;
            bool wasVisible = _body.gameObject.activeSelf;
            _body.gameObject.SetActive(prompt.IsVisible);
            if (!prompt.IsVisible) return;

            var values = Theme.Prompt;
            bool ok = prompt.IsAvailable;
            _key.sprite = ok ? values.Key : (values.KeyBlocked != null ? values.KeyBlocked : values.Key);
            _key.SetNativeSize(); // PPU 16·캔버스 기준 PPU 16 → 13×14 가상 px
            _keyText.SetText(prompt.KeyLabel);
            _keyText.SetColorOverride(true, ok ? values.KeyColor : values.KeyBlockedColor);
            _action.SetText(ok ? prompt.ActionLabel : prompt.BlockedReason);
            _action.SetColorOverride(!ok, values.BlockedColor);
            Layout(values);
            if (restartRise && !wasVisible) _shownAt = Time.unscaledTime;
            Reposition();
        }

        // 몸통 안(왼쪽 아래 기준, 정수 px): 행동 글자를 바닥 가운데, 키캡을 그 위 가운데에 놓는다. 가운데는 내림으로 맞춰 반 픽셀을 피한다.
        private void Layout(PromptValues values)
        {
            var label = _action.GetComponent<TMPro.TMP_Text>();
            label.ForceMeshUpdate();
            var text = new Vector2Int(Mathf.CeilToInt(label.preferredWidth), Mathf.CeilToInt(label.preferredHeight));
            var keyRect = (RectTransform)_key.transform;
            var key = new Vector2Int(Mathf.RoundToInt(keyRect.sizeDelta.x), Mathf.RoundToInt(keyRect.sizeDelta.y));
            int width = Mathf.Max(text.x, key.x);

            Place((RectTransform)_action.transform, new Vector2Int((width - text.x) / 2, 0), text);
            Place(keyRect, new Vector2Int((width - key.x) / 2, text.y + values.Gap), key);
            Place((RectTransform)_keyText.transform, values.KeyTextOffset, key); // 키캡의 자식: 키캡 전체 크기, 가운데 정렬 글자
            _body.sizeDelta = new Vector2(width, text.y + values.Gap + key.y);
        }

        private static void Place(RectTransform rect, Vector2Int position, Vector2Int size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            Canvas.willRenderCanvases += OnWillRenderCanvases;
        }

        protected override void OnDisable()
        {
            Canvas.willRenderCanvases -= OnWillRenderCanvases;
            base.OnDisable();
        }

        // 모든 LateUpdate(카메라 따라가기 포함)가 끝난 뒤에 위치를 정한다. LateUpdate끼리는 순서가 정해져 있지 않아 한 프레임 전 카메라를 쓰면 흔들린다.
        private void OnWillRenderCanvases()
        {
            if (_body != null && _body.gameObject.activeSelf) Reposition();
        }

        private void Reposition()
        {
            if (_channel == null || Theme == null) return;
            if (_camera == null || !_camera.isActiveAndEnabled) _camera = Camera.main;
            if (_canvas == null) _canvas = GetComponentInParent<Canvas>()?.rootCanvas;
            if (_camera == null || _canvas == null) return;

            var values = Theme.Prompt;
            Vector3 screen = _camera.WorldToScreenPoint(_channel.Current.WorldAnchor);
            if (screen.z < 0f) { _body.gameObject.SetActive(false); return; }
            float scale = Mathf.Max(0.0001f, _canvas.scaleFactor);
            var virtualSize = ((RectTransform)_canvas.transform).rect.size;
            var size = _body.sizeDelta;
            int margin = values.ScreenMargin;

            // 대상 점을 화면 픽셀 단위로 맞춘 뒤 가상 px로 (가상 px로 반올림하면 배율만큼 툭툭 뛴다). 몸통 크기·띄움은 가상 px 정수.
            float x = Mathf.Round(screen.x) / scale - Mathf.Floor(size.x / 2f);
            float y = Mathf.Round(screen.y) / scale + values.Lift - RiseOffset(values);
            x = Mathf.Clamp(x, margin, Mathf.Max(margin, Mathf.Floor(virtualSize.x) - margin - size.x));
            y = Mathf.Clamp(y, margin, Mathf.Max(margin, Mathf.Floor(virtualSize.y) - margin - size.y));
            _body.anchoredPosition = new Vector2(x, y);
        }

        // 나타난 직후 risePx만큼 아래에서 시작해 정수 px씩 올라온다.
        private int RiseOffset(PromptValues values)
        {
            if (values.RisePx <= 0 || values.RiseSeconds <= 0f) return 0;
            float t = Mathf.Clamp01((Time.unscaledTime - _shownAt) / values.RiseSeconds);
            return Mathf.RoundToInt((1f - t) * values.RisePx);
        }
    }
}
