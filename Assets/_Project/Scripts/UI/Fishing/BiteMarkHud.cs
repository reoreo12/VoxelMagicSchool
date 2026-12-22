// 입질 느낌표 (UI_SPEC 15-5): 입질 동안 캐릭터 머리 위를 따라다니며 정수 px로 통통 튄다. 한 번 튈 때마다 깜빡임 그림과 번갈아 보인다(테마에서 끔).
// FishingSession의 상태와 FishingAnchor의 위치만 읽는다.
using UnityEngine;
using UnityEngine.UI;
using VoxelMagic.Core;

namespace VoxelMagic.UI
{
    public sealed class BiteMarkHud : ThemedWidget, IGameContextBinder
    {
        [SerializeField, Tooltip("보이고 숨길 그림 (이 오브젝트는 늘 켜 둠)")] private Image _mark;

        private FishingSession _session;
        private FishingAnchor _anchor;
        private Camera _camera;
        private Canvas _canvas;
        private float _shownAt;

        public void Bind(GameContext context)
        {
            if (_session != null) _session.StateChanged -= OnStateChanged;
            _session = context.Fishing;
            _anchor = context.FishingAnchor;
            _session.StateChanged += OnStateChanged;
            OnStateChanged(_session.State);
        }

        private void OnDestroy()
        {
            if (_session != null) _session.StateChanged -= OnStateChanged;
        }

        protected override void Apply(UiTheme theme)
        {
            if (_mark == null) return;
            PixelLayout.Stretch((RectTransform)transform);
            _mark.sprite = theme.Fishing.BiteMark;
            PixelLayout.PlaceBottomLeft(_mark.rectTransform, 0, 0, theme.Fishing.BiteSize.x, theme.Fishing.BiteSize.y);
            if (_session == null) _mark.gameObject.SetActive(false);
        }

        private void OnStateChanged(FishingState state)
        {
            if (this == null) { OnDestroy(); return; }
            if (_mark == null || Theme == null) return;
            bool biting = state == FishingState.Biting;
            _mark.gameObject.SetActive(biting);
            if (!biting) return;
            _shownAt = Time.time;
            Reposition();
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

        private void OnWillRenderCanvases()
        {
            if (_session != null && _mark != null && _mark.gameObject.activeSelf) Reposition();
        }

        private void Reposition()
        {
            if (_camera == null || !_camera.isActiveAndEnabled) _camera = Camera.main;
            if (_canvas == null) _canvas = GetComponentInParent<Canvas>()?.rootCanvas;
            var values = Theme.Fishing;
            bool visible = _camera != null && _canvas != null && _anchor != null && _anchor.HasValue;
            var head = Vector2.zero;
            visible = visible && HudScreenAnchor.TryProject(_camera, _canvas, _anchor.HeadTop, out head);
            _mark.enabled = visible;
            if (!visible) return;

            float elapsed = Time.time - _shownAt;
            var size = values.BiteSize;
            var position = new Vector2(head.x - size.x / 2,
                head.y + values.BiteLift + FishingPanelLayout.Bounce(elapsed, values.BiteBounceSeconds, values.BiteBouncePx));
            _mark.rectTransform.anchoredPosition =
                HudScreenAnchor.ClampInside(position, size, HudScreenAnchor.VirtualSize(_canvas), values.ScreenMargin, values.ScreenMargin);

            bool flash = values.BiteFlash && values.BiteMarkFlash != null && values.BiteBounceSeconds > 0f
                && Mathf.FloorToInt(elapsed / values.BiteBounceSeconds) % 2 == 1;
            var sprite = flash ? values.BiteMarkFlash : values.BiteMark;
            if (_mark.sprite != sprite) _mark.sprite = sprite;
        }
    }
}
