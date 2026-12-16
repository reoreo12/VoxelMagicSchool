// 마법진 그리기 화면이 읽고 쓰는 창구 (씬마다, GameContext 소속): 열림·단계·남은 시간·가이드 획·그린 획을 알리고,
// 화면이 넣은 획 입력(0~1 좌표)·마법진 고르기·끝내기·취소 요청을 지휘자(DrawingSpellInput)에게 이벤트로 넘긴다.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace VoxelMagic.Core
{
    public sealed class SpellDrawingPad
    {
        private static readonly IReadOnlyList<Vector2[]> NoStrokes = Array.Empty<Vector2[]>();

        private IReadOnlyList<Vector2[]> _guide = NoStrokes;
        private IReadOnlyList<IReadOnlyList<Vector2>> _strokes = Array.Empty<IReadOnlyList<Vector2>>();
        private IReadOnlyList<SpellDefinition> _choices = Array.Empty<SpellDefinition>();
        private IReadOnlyList<IReadOnlyList<Vector2[]>> _choicePictures = Array.Empty<IReadOnlyList<Vector2[]>>();

        public SpellDrawingPhase Phase { get; private set; } = SpellDrawingPhase.Closed;
        /// <summary>그리기 화면을 보여 줄 때 (카운트다운·그리기).</summary>
        public bool IsOpen => Phase == SpellDrawingPhase.Countdown || Phase == SpellDrawingPhase.Drawing;
        public bool IsAcceptingInput => Phase == SpellDrawingPhase.Drawing;
        public float CountdownRemaining { get; private set; }
        public float TimeRemaining { get; private set; }
        public float TimeLimit { get; private set; }
        /// <summary>옅게 보여 줄 가이드 획 (0~1 좌표).</summary>
        public IReadOnlyList<Vector2[]> GuideStrokes => _guide;
        public float GuideAlpha { get; private set; }
        /// <summary>지금까지 그린 획 (0~1 좌표).</summary>
        public IReadOnlyList<IReadOnlyList<Vector2>> Strokes => _strokes;

        /// <summary>그리기 판 한 변의 화면 픽셀 크기 (화면이 알려 줌, 점 기록 간격 계산용).</summary>
        public float AreaPixels { get; private set; } = 560f;

        /// <summary>고를 수 있는 마법진 (왼쪽 목록, 비어 있으면 목록 없음).</summary>
        public IReadOnlyList<SpellDefinition> Choices => _choices;
        /// <summary>목록 줄마다 작은 견본 그림 (0~1 획).</summary>
        public IReadOnlyList<IReadOnlyList<Vector2[]>> ChoicePictures => _choicePictures;
        public int SelectedIndex { get; private set; } = -1;
        /// <summary>제한 시간 없음 (남은 시간 표시를 숨김).</summary>
        public bool HasTimeLimit => !float.IsInfinity(TimeLimit) && TimeLimit > 0f;
        public SpellDefinition Selected => SelectedIndex >= 0 && SelectedIndex < _choices.Count ? _choices[SelectedIndex] : null;
        /// <summary>장면이 주문을 정해 둬서 바꿀 수 없음 (축제 불꽃 등).</summary>
        public bool ChoicesLocked { get; private set; }

        public event Action Changed;
        /// <summary>목록·고른 것이 바뀜 (화면이 목록을 다시 그림).</summary>
        public event Action ChoicesChanged;
        /// <summary>화면·키가 다른 마법진을 골랐을 때 (지휘자가 가이드·판정을 바꿈).</summary>
        public event Action<int> SelectRequested;
        public event Action StrokesChanged;

        // 화면 → 지휘자
        public event Action<Vector2> StrokeBegan;
        public event Action<Vector2> PointAdded;
        public event Action<Vector2> StrokeEnded;
        public event Action FinishRequested;
        public event Action CancelRequested;

        // ── 지휘자가 부름 ──
        public void Open(IReadOnlyList<Vector2[]> guide, float guideAlpha, float timeLimit)
        {
            _guide = guide ?? NoStrokes;
            GuideAlpha = guideAlpha;
            TimeLimit = timeLimit;
            TimeRemaining = timeLimit;
            CountdownRemaining = 0f;
            _strokes = Array.Empty<IReadOnlyList<Vector2>>();
            Phase = SpellDrawingPhase.Countdown;
            Changed?.Invoke();
            StrokesChanged?.Invoke();
        }

        /// <summary>목록을 정한다 (열기 전에). selected는 처음 고른 줄.</summary>
        public void SetChoices(IReadOnlyList<SpellDefinition> choices, IReadOnlyList<IReadOnlyList<Vector2[]>> pictures, int selected, bool locked)
        {
            _choices = choices ?? Array.Empty<SpellDefinition>();
            _choicePictures = pictures ?? Array.Empty<IReadOnlyList<Vector2[]>>();
            SelectedIndex = _choices.Count == 0 ? -1 : Mathf.Clamp(selected, 0, _choices.Count - 1);
            ChoicesLocked = locked;
            ChoicesChanged?.Invoke();
        }

        /// <summary>지휘자가 고른 줄과 가이드를 바꾼다.</summary>
        public void SetSelected(int index, IReadOnlyList<Vector2[]> guide)
        {
            SelectedIndex = index;
            _guide = guide ?? NoStrokes;
            ChoicesChanged?.Invoke();
            Changed?.Invoke();
        }

        public void SetPhase(SpellDrawingPhase phase)
        {
            if (Phase == phase) return;
            Phase = phase;
            if (phase == SpellDrawingPhase.Closed) _strokes = Array.Empty<IReadOnlyList<Vector2>>();
            Changed?.Invoke();
        }

        public void SetTimes(float countdownRemaining, float timeRemaining)
        {
            CountdownRemaining = countdownRemaining;
            TimeRemaining = timeRemaining;
            Changed?.Invoke();
        }

        public void SetStrokes(IReadOnlyList<IReadOnlyList<Vector2>> strokes)
        {
            _strokes = strokes ?? Array.Empty<IReadOnlyList<Vector2>>();
            StrokesChanged?.Invoke();
        }

        // ── 화면이 부름 ──
        public void SetAreaPixels(float pixels) { if (pixels > 1f) AreaPixels = pixels; }
        public void BeginStroke(Vector2 point) { if (IsAcceptingInput) StrokeBegan?.Invoke(Clamp(point)); }
        public void AddPoint(Vector2 point) { if (IsAcceptingInput) PointAdded?.Invoke(Clamp(point)); }
        public void EndStroke(Vector2 point) { if (IsAcceptingInput) StrokeEnded?.Invoke(Clamp(point)); }
        public void RequestFinish() { if (IsOpen) FinishRequested?.Invoke(); }
        /// <summary>목록의 index번째 마법진을 고른다 (숫자 키·클릭). 열려 있고 잠겨 있지 않을 때만.</summary>
        public void Select(int index)
        {
            if (!IsOpen || ChoicesLocked || index < 0 || index >= _choices.Count || index == SelectedIndex) return;
            SelectRequested?.Invoke(index);
        }
        public void RequestCancel() { if (IsOpen) CancelRequested?.Invoke(); }

        private static Vector2 Clamp(Vector2 p) => new Vector2(Mathf.Clamp01(p.x), Mathf.Clamp01(p.y));
    }
}
