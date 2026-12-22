// 낚시 미니게임 패널 (UI_SPEC 15장): 캐릭터 옆을 따라다니며 물고기·잡기 바·게이지를 정수 px로 그린다.
// FishingSession의 값과 FishingAnchor의 위치만 읽는다. 좌우는 미니게임이 시작될 때 한 번 정하고 끝까지 바꾸지 않는다.
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VoxelMagic.Core;

namespace VoxelMagic.UI
{
    public sealed class FishingMinigameHud : ThemedWidget, IGameContextBinder
    {
        [SerializeField, Tooltip("보이고 숨길 묶음 = 패널 (이 오브젝트는 늘 켜 둠)")] private RectTransform _body;
        [SerializeField] private Image _panel;
        [SerializeField] private RectTransform _track;
        [SerializeField] private Image _catchBar;
        [SerializeField] private Image _fish;
        [SerializeField] private Image _fishRing;
        [SerializeField] private RectTransform _gauge;
        [SerializeField] private Image _gaugeFill;
        [SerializeField] private Image _hint;
        [SerializeField] private Image _hintIcon;
        [SerializeField] private ThemedText _hintText;

        private FishingSession _session;
        private FishingAnchor _anchor;
        private Camera _camera;
        private Canvas _canvas;
        private bool _onRight = true;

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
            if (_body == null) return;
            var values = theme.Fishing;
            PixelLayout.Stretch((RectTransform)transform);
            PixelLayout.PlaceBottomLeft(_body, 0, 0, values.PanelSize.x, values.PanelSize.y);
            _panel.sprite = values.Panel;
            Place(_track, values.Track);
            Place(_gauge, values.Gauge);

            _catchBar.sprite = values.CatchBar;
            _fish.sprite = values.Fish;
            _fishRing.sprite = values.FishRing;
            PixelLayout.Stretch(_fishRing.rectTransform);
            _gaugeFill.sprite = values.GaugeFill;

            _hint.sprite = values.HintPanel;
            _hintIcon.sprite = values.ScrollIcon;
            _hintText.SetStyle(values.HintStyle);
            _hintText.SetKey(UiTextKeys.FishingHint);
            PlaceHint(values);
            if (_session == null) _body.gameObject.SetActive(false);
        }

        private static void Place(RectTransform rect, RectInt area) =>
            PixelLayout.PlaceTopLeft(rect, area.x, area.y, area.width, area.height);

        private void PlaceHint(FishingValues values)
        {
            PixelLayout.PlaceBottomLeft(_hint.rectTransform, FishingPanelLayout.HintOffsetX(_onRight, values),
                values.PanelSize.y + values.HintGap, values.HintSize.x, values.HintSize.y);
            var icon = values.ScrollIcon != null ? Vector2Int.RoundToInt(values.ScrollIcon.rect.size) : Vector2Int.zero;
            PixelLayout.PlaceTopLeft(_hintIcon.rectTransform, values.HintIconX, PixelLayout.CenterOffset(values.HintSize.y, icon.y), icon.x, icon.y);
            var label = _hintText.GetComponent<TMP_Text>();
            PixelLayout.PlaceTopLeft(label.rectTransform, values.HintTextX, 0, values.HintSize.x - values.HintTextX, values.HintSize.y);
            label.lineSpacing = values.HintLineSpacing * 100f / Mathf.Max(1f, label.fontSize); // TMP 단위는 글자 크기의 1/100
            UiTextInk.CenterVertically(label, 0, values.HintSize.y);
        }

        private void OnStateChanged(FishingState state)
        {
            if (this == null) { OnDestroy(); return; }
            if (_body == null || Theme == null) return;
            bool playing = state == FishingState.Minigame && _session.Minigame != null;
            _body.gameObject.SetActive(playing);
            if (!playing) return;

            _fish.color = _session.Minigame.Fish.IconColor;
            _onRight = !TryProjectAnchor(out var character, out _, out float bobberX)
                || FishingPanelLayout.PlaceOnRight(character.x, bobberX);
            PlaceHint(Theme.Fishing);
            Refresh();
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

        // 카메라 따라가기까지 끝난 뒤에 그려야 캐릭터와 어긋나 흔들리지 않는다.
        private void OnWillRenderCanvases()
        {
            if (_session?.Minigame != null && _body != null && _body.gameObject.activeSelf) Refresh();
        }

        private void Refresh()
        {
            Redraw(_session.Minigame, Theme.Fishing);
            if (!TryProjectAnchor(out var character, out float halfWidth, out _)) return;
            int bottom = Theme.QuickSlots.BottomMargin + Theme.QuickSlots.BarSize.y + Theme.Fishing.ScreenMargin;
            _body.anchoredPosition = FishingPanelLayout.PanelPosition(character, halfWidth, _onRight,
                HudScreenAnchor.VirtualSize(_canvas), Theme.Fishing, bottom);
        }

        private bool TryProjectAnchor(out Vector2 character, out float halfWidth, out float bobberX)
        {
            character = Vector2.zero;
            halfWidth = bobberX = 0f;
            if (_camera == null || !_camera.isActiveAndEnabled) _camera = Camera.main;
            if (_canvas == null) _canvas = GetComponentInParent<Canvas>()?.rootCanvas;
            if (_camera == null || _canvas == null || _anchor == null || !_anchor.HasValue) return false;

            if (!HudScreenAnchor.TryProject(_camera, _canvas, _anchor.Center, out character)) return false;
            HudScreenAnchor.TryProject(_camera, _canvas, _anchor.Center + _camera.transform.right * _anchor.HalfWidth, out var side);
            HudScreenAnchor.TryProject(_camera, _canvas, _anchor.Bobber, out var bobber);
            halfWidth = side.x - character.x;
            bobberX = bobber.x;
            return true;
        }

        private void Redraw(FishingMinigame game, FishingValues values)
        {
            int track = values.Track.height;
            var bar = FishingPanelLayout.CatchBar(game.BarCenter, game.BarSize, track);
            PixelLayout.PlaceBottomLeft(_catchBar.rectTransform, 0, bar.x, values.Track.width, bar.y);
            _catchBar.color = game.IsFishInBar ? values.BarOnFish : values.BarOffFish;

            var fish = values.FishSize;
            PixelLayout.PlaceBottomLeft(_fish.rectTransform, (values.Track.width - fish.x) / 2,
                FishingPanelLayout.FishBottom(game.FishPosition, fish.y, track), fish.x, fish.y);

            int fill = Mathf.Max(values.GaugeMinHeight, Mathf.RoundToInt(game.Gauge * values.Gauge.height));
            PixelLayout.PlaceBottomLeft(_gaugeFill.rectTransform, 0, 0, values.Gauge.width, fill);
            _gaugeFill.color = Color.Lerp(values.GaugeLow, values.GaugeHigh, game.Gauge);
        }
    }
}
