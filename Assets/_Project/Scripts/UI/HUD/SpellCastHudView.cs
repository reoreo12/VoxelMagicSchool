// 주문 시전 HUD (임시, 화면 아래 가운데·퀵슬롯 위): 듣는 중(음량 막대)·알아듣는 중·성공(주문 이름)·실패(받아쓴 글자 + 다시 말하기 안내)·잠깐 안내.
// Core SpellCastChannel만 구독한다. 정식 아트·위치는 UI 작업에서 바꾸고, 지금은 위치·크기·색을 인스펙터 값으로 둔다.
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VoxelMagic.Core;

namespace VoxelMagic.UI
{
    public sealed class SpellCastHudView : ThemedWidget, IGameContextBinder
    {
        [SerializeField] private ThemedText _message;
        [SerializeField] private ThemedText _detail;
        [SerializeField] private Image _barBack;
        [SerializeField] private Image _barFill;

        [Header("배치 (가상 px, 임시)")]
        [SerializeField, Tooltip("화면 아래에서 아랫줄까지 (퀵슬롯 위)")] private int _bottomMargin = 64;
        [SerializeField] private int _lineGap = 2;
        [SerializeField] private int _barWidth = 80;
        [SerializeField] private int _barHeight = 4;
        [SerializeField] private Color _barBackColor = new Color(0f, 0f, 0f, 0.55f);
        [SerializeField] private Color _barFillColor = new Color(1f, 0.92f, 0.55f, 1f);
        [SerializeField, Tooltip("안내 문구를 띄워 두는 시간 (초)")] private float _noticeSeconds = 2.5f;

        private SpellCastChannel _channel;
        private float _noticeTimer;
        private string _noticeKey;

        public void Bind(GameContext context)
        {
            _channel = context.SpellChannel;
            if (_channel == null) return;
            _channel.StateChanged += Refresh;
            _channel.LevelChanged += OnLevel;
            _channel.NoticeShown += OnNotice;
            Refresh();
        }

        private void OnDestroy()
        {
            if (_channel == null) return;
            _channel.StateChanged -= Refresh;
            _channel.LevelChanged -= OnLevel;
            _channel.NoticeShown -= OnNotice;
        }

        protected override void Apply(UiTheme theme)
        {
            var root = (RectTransform)transform;
            root.anchorMin = Vector2.zero;
            root.anchorMax = new Vector2(1f, 0f);
            root.pivot = new Vector2(0.5f, 0f);
            root.anchoredPosition = Vector2.zero;
            if (_message != null) _message.SetStyle(UiTextStyle.HudLabel);
            if (_detail != null) _detail.SetStyle(UiTextStyle.HudLabel);
            if (_barBack != null) _barBack.color = _barBackColor;
            if (_barFill != null) _barFill.color = _barFillColor;
            Refresh();
        }

        private void Update()
        {
            if (_noticeTimer <= 0f) return;
            _noticeTimer -= Time.unscaledDeltaTime;
            if (_noticeTimer <= 0f) { _noticeKey = null; Refresh(); }
        }

        private void OnNotice(SpellNotice notice)
        {
            if (this == null) { OnDestroy(); return; }
            _noticeKey = notice switch
            {
                SpellNotice.VoiceDisabled => UiTextKeys.SpellVoiceOff,
                SpellNotice.NoMicrophone => UiTextKeys.SpellNoMic,
                SpellNotice.EngineLoading => UiTextKeys.SpellLoading,
                SpellNotice.NoCircleLearned => UiTextKeys.SpellNoCircle,
                _ => null
            };
            _noticeTimer = _noticeKey != null ? _noticeSeconds : 0f;
            Refresh();
        }

        private void OnLevel(float level)
        {
            if (this == null) { OnDestroy(); return; }
            if (_barFill == null || _barBack == null || !_barBack.enabled) return;
            int width = Mathf.RoundToInt(_barWidth * Mathf.Clamp01(level));
            var rect = (RectTransform)_barFill.transform;
            rect.sizeDelta = new Vector2(width, _barHeight);
        }

        private void Refresh()
        {
            if (this == null) { OnDestroy(); return; }
            if (Theme == null || _message == null || _detail == null) return;
            string message = null, detail = null;
            bool bar = false;
            var state = _channel != null ? _channel.State : SpellCastState.Idle;
            switch (state)
            {
                case SpellCastState.Listening:
                    message = Text(UiTextKeys.SpellListening);
                    bar = true;
                    break;
                case SpellCastState.Recognizing:
                    message = Text(UiTextKeys.SpellRecognizing);
                    break;
                case SpellCastState.Succeeded:
                    message = string.Format(Text(UiTextKeys.SpellSuccess), _channel.LastAttempt?.Best?.DisplayName ?? "");
                    break;
                case SpellCastState.Failed:
                    var attempt = _channel.LastAttempt;
                    if (attempt != null && !string.IsNullOrWhiteSpace(attempt.Transcript) && attempt.Input == SpellInputKind.Voice)
                        message = string.Format(Text(UiTextKeys.SpellTranscript), attempt.Transcript);
                    detail = Text(FailKey(attempt));
                    if (message == null) { message = detail; detail = null; }
                    break;
            }
            // 시전 표시가 없을 때만 안내 문구를 보인다.
            if (message == null && _noticeKey != null) message = Text(_noticeKey);
            Layout(message, detail, bar);
        }

        private static string FailKey(SpellAttempt attempt)
        {
            if (attempt == null) return UiTextKeys.SpellFail;
            if (attempt.Input == SpellInputKind.MagicCircle) return UiTextKeys.SpellCircleFail;
            if (attempt.Input != SpellInputKind.Voice) return attempt.Outcome == SpellCastOutcome.NotAllowed ? UiTextKeys.SpellNotAllowed : UiTextKeys.SpellFailKey;
            return attempt.Outcome switch
            {
                SpellCastOutcome.NotLearned => UiTextKeys.SpellNotLearned,
                SpellCastOutcome.NotAllowed => UiTextKeys.SpellNotAllowed,
                SpellCastOutcome.NoInput => UiTextKeys.SpellNoSpeech,
                SpellCastOutcome.Timeout => UiTextKeys.SpellTimeout,
                SpellCastOutcome.EngineError => UiTextKeys.SpellTimeout,
                _ => UiTextKeys.SpellFail
            };
        }

        private string Text(string key) => Theme.Texts != null ? Theme.Texts.Get(key) : key;

        // 아래에서 위로: 아랫줄(detail) → 윗줄(message) → 음량 막대. 가운데는 왼쪽 끝 기준 정수 px.
        private void Layout(string message, string detail, bool bar)
        {
            var root = (RectTransform)transform;
            float width = root.rect.width;
            int y = _bottomMargin;
            y = PlaceLine(_detail, detail, width, y);
            y = PlaceLine(_message, message, width, y);
            _barBack.enabled = _barFill.enabled = bar;
            if (bar)
            {
                PixelLayout.PlaceBottomCenter((RectTransform)_barBack.transform, width, y, _barWidth, _barHeight);
                var fill = (RectTransform)_barFill.transform;
                fill.anchorMin = fill.anchorMax = fill.pivot = new Vector2(0f, 0.5f);
                fill.anchoredPosition = Vector2.zero;
                fill.sizeDelta = new Vector2(Mathf.RoundToInt(_barWidth * (_channel != null ? _channel.InputLevel : 0f)), _barHeight);
                y += _barHeight + _lineGap;
            }
            root.sizeDelta = new Vector2(0f, y);
        }

        private int PlaceLine(ThemedText line, string text, float parentWidth, int y)
        {
            bool show = !string.IsNullOrEmpty(text);
            line.gameObject.SetActive(show);
            if (!show) return y;
            line.SetText(text);
            var tmp = line.GetComponent<TMP_Text>();
            var size = tmp.GetPreferredValues(text);
            int w = Mathf.CeilToInt(size.x);
            int h = Mathf.CeilToInt(size.y);
            PixelLayout.PlaceBottomCenter((RectTransform)line.transform, parentWidth, y, w, h);
            return y + h + _lineGap;
        }

        private void OnRectTransformDimensionsChange()
        {
            if (Theme != null) Refresh();
        }
    }
}
