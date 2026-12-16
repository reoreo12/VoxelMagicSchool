// 마법진 그리기 화면 (임시, 화면 가운데): Core SpellDrawingPad만 읽고 쓴다. 반투명 종이 판·옅은 가이드·그린 선·남은 시간·안내·3·2·1,
// 판 왼쪽에 배운 마법진 목록(견본 그림 + 번호 + 이름, 클릭·숫자 키로 고름).
// 열려 있는 동안 화면 전체가 클릭을 막고(퀵슬롯·스킬 칸 클릭 방지), 마우스 왼쪽은 판 안에서 시작한 획만 그리며 판 밖으로 나가면 가장자리에 붙인다.
// 정식 아트·위치는 UI 작업에서 바꾼다. 크기·색은 인스펙터 값 (가상 px).
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using VoxelMagic.Core;

namespace VoxelMagic.UI
{
    public sealed class SpellDrawingPadView : ThemedWidget, IGameContextBinder, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField, Tooltip("화면 전체를 덮는 클릭 막이 (열렸을 때만 켬)")] private Image _blocker;
        [SerializeField, Tooltip("가이드·선·글자를 담은 판 (열렸을 때만 켬)")] private RectTransform _board;
        [SerializeField] private Image _paper;
        [SerializeField] private UiPolylineGraphic _guide;
        [SerializeField] private UiPolylineGraphic _ink;
        [SerializeField] private ThemedText _time;
        [SerializeField] private ThemedText _hint;
        [SerializeField] private ThemedText _countdown;
        [SerializeField, Tooltip("판 왼쪽 마법진 목록 (판의 자식)")] private RectTransform _list;
        [SerializeField] private ThemedText _listTitle;
        [SerializeField, Tooltip("목록 한 줄 원본 (Back 이미지·Picture 선·Label 글자, 꺼 둠)")] private RectTransform _rowTemplate;

        [Header("배치·색 (가상 px, 임시)")]
        [SerializeField, Min(32)] private int _boardSize = 300;
        [SerializeField] private int _labelGap = 4;
        [SerializeField] private Color _blockerColor = new Color(0f, 0f, 0f, 0.25f);
        [SerializeField] private Color _paperColor = new Color(0.96f, 0.92f, 0.82f, 0.85f);
        [SerializeField, Tooltip("가이드 색 (투명도는 설정의 가이드 투명도를 곱함)")] private Color _guideColor = new Color(0.35f, 0.25f, 0.6f, 1f);
        [SerializeField] private Color _inkColor = new Color(0.15f, 0.1f, 0.3f, 1f);
        [SerializeField, Min(0.5f)] private float _guideThickness = 2f;
        [SerializeField, Min(0.5f)] private float _inkThickness = 3f;
        [Header("마법진 목록 (가상 px, 임시)")]
        [SerializeField, Min(16)] private int _listWidth = 88;
        [SerializeField, Min(12)] private int _rowHeight = 28;
        [SerializeField] private int _listGap = 6;
        [SerializeField] private Color _rowColor = new Color(0.96f, 0.92f, 0.82f, 0.7f);
        [SerializeField] private Color _rowSelectedColor = new Color(1f, 0.85f, 0.45f, 0.95f);
        [SerializeField] private Color _pictureColor = new Color(0.25f, 0.18f, 0.45f, 1f);
        [SerializeField, Min(0.5f)] private float _pictureThickness = 1f;

        private SpellDrawingPad _pad;
        private bool _stroking;
        private readonly List<RectTransform> _rows = new List<RectTransform>();

        public void Bind(GameContext context)
        {
            Unsubscribe();
            _pad = context.SpellDrawing;
            if (_pad == null) return;
            _pad.Changed += Refresh;
            _pad.StrokesChanged += RefreshInk;
            _pad.ChoicesChanged += RefreshList;
            Refresh();
            RefreshInk();
            RefreshList();
        }

        private void OnDestroy() => Unsubscribe();

        private void Unsubscribe()
        {
            if (_pad == null) return;
            _pad.Changed -= Refresh;
            _pad.StrokesChanged -= RefreshInk;
            _pad.ChoicesChanged -= RefreshList;
            _pad = null;
        }

        protected override void Apply(UiTheme theme)
        {
            var root = (RectTransform)transform;
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;
            if (_blocker != null) _blocker.color = _blockerColor;
            if (_board != null)
            {
                _board.anchorMin = _board.anchorMax = _board.pivot = new Vector2(0.5f, 0.5f);
                _board.anchoredPosition = Vector2.zero;
                _board.sizeDelta = new Vector2(_boardSize, _boardSize);
            }
            if (_paper != null) _paper.color = _paperColor;
            if (_guide != null) _guide.Thickness = _guideThickness;
            if (_ink != null) { _ink.Thickness = _inkThickness; _ink.color = _inkColor; }
            Place(_time, new Vector2(0.5f, 1f), new Vector2(0.5f, 0f), _labelGap, UiTextStyle.HudLabel);
            Place(_hint, new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), -_labelGap, UiTextStyle.HudLabel);
            Place(_countdown, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), 0, UiTextStyle.Title);
            if (_hint != null) _hint.SetText(Text(UiTextKeys.CircleHint));
            if (_list != null)
            {
                _list.anchorMin = _list.anchorMax = new Vector2(0f, 1f);
                _list.pivot = new Vector2(1f, 1f);
                _list.anchoredPosition = new Vector2(-_listGap, 0f);
                _list.sizeDelta = new Vector2(_listWidth, _boardSize);
            }
            if (_listTitle != null)
            {
                var rect = (RectTransform)_listTitle.transform;
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 1f);
                rect.anchoredPosition = Vector2.zero;
                rect.sizeDelta = new Vector2(_listWidth, 16f);
                _listTitle.SetStyle(UiTextStyle.HudLabel);
                _listTitle.SetText(Text(UiTextKeys.CirclePick));
            }
            foreach (var row in _rows) if (row != null) Destroy(row.gameObject);
            _rows.Clear();
            Refresh();
            RefreshInk();
            RefreshList();
        }

        // 왼쪽 목록: 고를 수 있는 마법진마다 한 줄 (견본 그림 + "1 찾아라"), 고른 줄은 밝게.
        private void RefreshList()
        {
            if (this == null) { Unsubscribe(); return; }
            if (_list == null || _rowTemplate == null || !Application.isPlaying) return;
            int count = _pad != null ? _pad.Choices.Count : 0;
            _list.gameObject.SetActive(count > 0);
            while (_rows.Count < count)
            {
                var row = Instantiate(_rowTemplate, _list);
                row.name = "Row" + _rows.Count;
                _rows.Add(row);
            }
            for (int i = 0; i < _rows.Count; i++)
            {
                var row = _rows[i];
                bool used = i < count;
                row.gameObject.SetActive(used);
                if (!used) continue;
                row.anchorMin = row.anchorMax = row.pivot = new Vector2(0.5f, 1f);
                row.anchoredPosition = new Vector2(0f, -(18f + i * (_rowHeight + 2)));
                row.sizeDelta = new Vector2(_listWidth, _rowHeight);
                bool selected = i == _pad.SelectedIndex;
                var back = row.Find("Back")?.GetComponent<Image>();
                if (back != null) back.color = selected ? _rowSelectedColor : _rowColor;
                var picture = row.Find("Picture")?.GetComponent<UiPolylineGraphic>();
                if (picture != null)
                {
                    var rect = (RectTransform)picture.transform;
                    rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 0.5f);
                    rect.anchoredPosition = new Vector2(2f, 0f);
                    rect.sizeDelta = new Vector2(_rowHeight - 4, _rowHeight - 4);
                    picture.color = _pictureColor;
                    picture.Thickness = _pictureThickness;
                    picture.SetStrokes(i < _pad.ChoicePictures.Count ? _pad.ChoicePictures[i] : null);
                }
                var label = row.Find("Label")?.GetComponent<ThemedText>();
                if (label != null)
                {
                    var rect = (RectTransform)label.transform;
                    rect.anchorMin = new Vector2(0f, 0f);
                    rect.anchorMax = new Vector2(1f, 1f);
                    rect.offsetMin = new Vector2(_rowHeight, 0f);
                    rect.offsetMax = Vector2.zero;
                    label.SetStyle(UiTextStyle.HudLabel);
                    label.SetText((i + 1) + " " + _pad.Choices[i].DisplayName);
                }
            }
        }

        private void Place(ThemedText text, Vector2 anchor, Vector2 pivot, int offsetY, UiTextStyle style)
        {
            if (text == null) return;
            var rect = (RectTransform)text.transform;
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = new Vector2(0f, offsetY);
            rect.sizeDelta = new Vector2(_boardSize, 16f);
            text.SetStyle(style);
        }

        private void Refresh()
        {
            if (this == null) { Unsubscribe(); return; }
            bool open = _pad != null && _pad.IsOpen;
            if (_blocker != null) _blocker.enabled = open;
            if (_board != null && _board.gameObject.activeSelf != open) _board.gameObject.SetActive(open);
            if (!open) { _stroking = false; return; }
            if (_board != null)
            {
                var canvas = GetComponentInParent<Canvas>();
                _pad.SetAreaPixels(_board.rect.width * (canvas != null ? canvas.scaleFactor : 1f));
            }
            if (_guide != null)
            {
                var c = _guideColor;
                c.a *= _pad.GuideAlpha;
                _guide.color = c;
                _guide.SetStrokes(_pad.GuideStrokes);
            }
            bool counting = _pad.Phase == SpellDrawingPhase.Countdown;
            if (_countdown != null)
            {
                _countdown.gameObject.SetActive(counting);
                if (counting) _countdown.SetText(Mathf.CeilToInt(_pad.CountdownRemaining).ToString());
            }
            if (_time != null)
            {
                // 제한 시간 없는 그리기(불꽃)는 남은 시간을 숨김
                _time.gameObject.SetActive(_pad.HasTimeLimit);
                if (_pad.HasTimeLimit) _time.SetText(string.Format(Text(UiTextKeys.CircleTime), Mathf.CeilToInt(_pad.TimeRemaining)));
            }
        }

        private void RefreshInk()
        {
            if (this == null) { Unsubscribe(); return; }
            if (_ink != null && _pad != null) _ink.SetStrokes(_pad.Strokes);
        }

        // ── 마우스 왼쪽으로 그리기 ──
        public void OnPointerDown(PointerEventData eventData)
        {
            if (_pad == null || !_pad.IsOpen || eventData.button != PointerEventData.InputButton.Left) return;
            for (int i = 0; i < _rows.Count && i < _pad.Choices.Count; i++)
                if (RectTransformUtility.RectangleContainsScreenPoint(_rows[i], eventData.position, eventData.pressEventCamera))
                {
                    _pad.Select(i);
                    return;
                }
            if (!_pad.IsAcceptingInput) return;
            if (!ToBoard(eventData, out var p, out bool inside) || !inside) return;
            _stroking = true;
            _pad.BeginStroke(p);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!_stroking || _pad == null || eventData.button != PointerEventData.InputButton.Left) return;
            if (ToBoard(eventData, out var p, out _)) _pad.AddPoint(p);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!_stroking || eventData.button != PointerEventData.InputButton.Left) return;
            _stroking = false;
            if (_pad != null && ToBoard(eventData, out var p, out _)) _pad.EndStroke(p);
        }

        // 화면 좌표 → 판 0~1 (판 밖이면 가장자리에 붙임; 패드가 다시 0~1로 자름).
        private bool ToBoard(PointerEventData eventData, out Vector2 normalized, out bool inside)
        {
            normalized = default;
            inside = false;
            if (_board == null) return false;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_board, eventData.position, eventData.pressEventCamera, out var local))
                return false;
            var rect = _board.rect;
            normalized = new Vector2((local.x - rect.xMin) / rect.width, (local.y - rect.yMin) / rect.height);
            inside = normalized.x >= 0f && normalized.x <= 1f && normalized.y >= 0f && normalized.y <= 1f;
            return true;
        }

        private string Text(string key) => Theme != null && Theme.Texts != null ? Theme.Texts.Get(key) : key;
    }
}
