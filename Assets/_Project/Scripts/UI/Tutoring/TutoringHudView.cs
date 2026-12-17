// 과외 HUD (임시, 화면 위 가운데·점수 아래): 과외 이름과 차례(1/2), 가이드 글자(주문 이름), 할 일 안내, 시범 도안, "Esc 나가기".
// Core TutoringSession의 단계만 읽는다 (차례·시범 동안만 보임). 문구는 과외 설정(TutoringConfig) 데이터, 배치·색은 인스펙터 값.
using TMPro;
using UnityEngine;
using VoxelMagic.Core;

namespace VoxelMagic.UI
{
    public sealed class TutoringHudView : ThemedWidget, IGameContextBinder
    {
        [SerializeField] private ThemedText _title;
        [SerializeField, Tooltip("가이드 글자 (음성 주문 이름, 크게)")] private ThemedText _guide;
        [SerializeField] private ThemedText _prompt;
        [SerializeField] private ThemedText _leave;
        [SerializeField, Tooltip("시범 도안 판 배경")] private UnityEngine.UI.Image _demoBack;
        [SerializeField] private UiPolylineGraphic _demo;

        [Header("배치 (가상 px, 임시)")]
        [SerializeField, Tooltip("화면 위에서 첫 줄까지 (점수 HUD 아래)")] private int _topMargin = 60;
        [SerializeField] private int _lineGap = 3;
        [SerializeField, Tooltip("가이드 글자 크기 배율")] private float _guideScale = 2f;
        [SerializeField] private int _demoSize = 120;
        [SerializeField] private float _demoThickness = 3f;
        [SerializeField] private Color _demoBackColor = new Color(0.1f, 0.08f, 0.15f, 0.75f);
        [SerializeField] private Color _demoColor = new Color(1f, 0.92f, 0.6f, 1f);
        [SerializeField] private Color _guideColor = new Color(1f, 0.92f, 0.6f, 1f);

        private TutoringSession _session;

        public void Bind(GameContext context)
        {
            _session = context.Tutoring;
            if (_session != null) _session.StepChanged += Refresh;
            Refresh();
        }

        private void OnDestroy()
        {
            if (_session != null) _session.StepChanged -= Refresh;
        }

        protected override void Apply(UiTheme theme)
        {
            var root = (RectTransform)transform;
            root.anchorMin = new Vector2(0f, 1f);
            root.anchorMax = Vector2.one;
            root.pivot = new Vector2(0.5f, 1f);
            root.anchoredPosition = Vector2.zero;
            foreach (var line in new[] { _title, _guide, _prompt, _leave })
                if (line != null) line.SetStyle(UiTextStyle.HudLabel);
            if (_demoBack != null) _demoBack.color = _demoBackColor;
            if (_demo != null) { _demo.color = _demoColor; _demo.Thickness = _demoThickness; }
            Refresh();
        }

        private void Refresh()
        {
            if (this == null) { OnDestroy(); return; }
            if (Theme == null || _title == null) return;
            var step = _session != null ? _session.Step : TutoringStep.Idle;
            bool visible = _session != null && _session.IsActive
                && (step == TutoringStep.Turn || step == TutoringStep.TurnResult || step == TutoringStep.Demo);
            if (!visible)
            {
                Hide(_title); Hide(_guide); Hide(_prompt); Hide(_leave);
                ShowDemo(false);
                return;
            }

            var config = _session.Config;
            var lesson = _session.Lesson;
            var turn = _session.CurrentTurn;
            string name = lesson.Spell.DisplayName;
            int count = Mathf.Max(1, lesson.TurnCount);
            int index = Mathf.Min(_session.TurnIndex + 1, count);
            string title = string.Format(config.TurnTitleFormat, name, index, count);
            string guide = step != TutoringStep.Demo && lesson.IsVoice && turn.ShowGuide ? lesson.Spell.Phrase : null;
            string prompt = step == TutoringStep.Demo ? config.DemoCaption
                : lesson.IsVoice ? config.VoicePrompt
                : step == TutoringStep.TurnResult ? config.DrawRetry : config.DrawPrompt;
            // 마법진 차례는 그리기 판이 화면 가운데를 쓰므로 시범 도안은 시범 단계에서만.
            bool demo = step == TutoringStep.Demo && _session.DemoStrokes != null;

            float width = ((RectTransform)transform).rect.width;
            int y = _topMargin;
            y = Place(_title, title, width, y, 1f, null);
            y = Place(_guide, guide, width, y, _guideScale, _guideColor);
            if (demo)
            {
                ShowDemo(true);
                int x = Mathf.RoundToInt((width - _demoSize) / 2f);
                PixelLayout.PlaceTopLeft((RectTransform)_demoBack.transform, x, y, _demoSize, _demoSize);
                PixelLayout.Stretch((RectTransform)_demo.transform);
                _demo.SetStrokes(_session.DemoStrokes);
                y += _demoSize + _lineGap;
            }
            else ShowDemo(false);
            y = Place(_prompt, prompt, width, y, 1f, null);
            Place(_leave, step == TutoringStep.Demo ? null : config.LeaveHint, width, y, 1f, null);
        }

        private void ShowDemo(bool show)
        {
            if (_demoBack != null) _demoBack.gameObject.SetActive(show);
        }

        private static void Hide(ThemedText line)
        {
            if (line != null) line.gameObject.SetActive(false);
        }

        // 한 줄을 위 가운데 정렬로 놓고 다음 줄 y를 돌려준다. scale은 글자 크기 배율(정수 배가 아니면 반올림).
        private int Place(ThemedText line, string text, float parentWidth, int y, float scale, Color? color)
        {
            if (line == null) return y;
            bool show = !string.IsNullOrEmpty(text);
            line.gameObject.SetActive(show);
            if (!show) return y;
            line.SetText(text);
            var tmp = line.GetComponent<TMP_Text>();
            line.transform.localScale = new Vector3(scale, scale, 1f);
            if (color.HasValue) tmp.color = color.Value;
            var size = tmp.GetPreferredValues(text);
            int w = Mathf.CeilToInt(size.x);
            int h = Mathf.CeilToInt(size.y);
            int x = Mathf.RoundToInt((parentWidth - w * scale) / 2f);
            PixelLayout.PlaceTopLeft((RectTransform)line.transform, x, y, w, h);
            return y + Mathf.CeilToInt(h * scale) + _lineGap;
        }

        private void OnRectTransformDimensionsChange()
        {
            if (Theme != null) Refresh();
        }
    }
}
