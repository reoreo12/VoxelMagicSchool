// uGUI 안에서 획 목록(0~1 좌표)을 굵은 선 메시로 그린다. 마법진 그리기 화면의 가이드·그린 선에 쓴다 (모듈 Debug의 선 그래픽과 같은 방식, UI가 모듈을 참조하지 않게 따로 둠).
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace VoxelMagic.UI
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class UiPolylineGraphic : MaskableGraphic
    {
        private const int MaxVertices = 60000;

        [SerializeField, Min(0.5f), Tooltip("선 굵기 (가상 px)")] private float _thickness = 3f;
        [SerializeField, Tooltip("선분 끝을 굵기 절반만큼 늘려 꺾이는 곳 틈을 메운다. 반투명 선은 겹친 곳이 진해지므로 끈다.")]
        private bool _extendEnds = true;

        private readonly List<IReadOnlyList<Vector2>> _strokes = new List<IReadOnlyList<Vector2>>();

        public float Thickness { get => _thickness; set { _thickness = Mathf.Max(0.5f, value); SetVerticesDirty(); } }
        public bool ExtendEnds { get => _extendEnds; set { _extendEnds = value; SetVerticesDirty(); } }

        public void SetStrokes(IReadOnlyList<IReadOnlyList<Vector2>> strokes)
        {
            _strokes.Clear();
            if (strokes != null) _strokes.AddRange(strokes);
            SetVerticesDirty();
        }

        public void SetStrokes(IReadOnlyList<Vector2[]> strokes)
        {
            _strokes.Clear();
            if (strokes != null) foreach (var s in strokes) _strokes.Add(s);
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect rect = rectTransform.rect;
            float half = _thickness * 0.5f;
            foreach (var stroke in _strokes)
            {
                if (stroke == null || stroke.Count == 0) continue;
                if (stroke.Count == 1)
                {
                    Vector2 p = ToLocal(stroke[0], rect);
                    AddQuad(vh, p + new Vector2(-half, -half), p + new Vector2(half, -half), p + new Vector2(half, half), p + new Vector2(-half, half));
                    continue;
                }
                for (int i = 1; i < stroke.Count; i++)
                {
                    if (vh.currentVertCount > MaxVertices) return;
                    Vector2 a = ToLocal(stroke[i - 1], rect);
                    Vector2 b = ToLocal(stroke[i], rect);
                    Vector2 dir = b - a;
                    if (dir.sqrMagnitude < 1e-6f) continue;
                    dir.Normalize();
                    Vector2 normal = new Vector2(-dir.y, dir.x) * half;
                    Vector2 extend = _extendEnds ? dir * half : Vector2.zero;
                    AddQuad(vh, a - extend + normal, a - extend - normal, b + extend - normal, b + extend + normal);
                }
            }
        }

        private static Vector2 ToLocal(Vector2 p, Rect rect) => new Vector2(rect.xMin + p.x * rect.width, rect.yMin + p.y * rect.height);

        private void AddQuad(VertexHelper vh, Vector2 v0, Vector2 v1, Vector2 v2, Vector2 v3)
        {
            int start = vh.currentVertCount;
            var vertex = UIVertex.simpleVert;
            vertex.color = color;
            vertex.position = v0; vh.AddVert(vertex);
            vertex.position = v1; vh.AddVert(vertex);
            vertex.position = v2; vh.AddVert(vertex);
            vertex.position = v3; vh.AddVert(vertex);
            vh.AddTriangle(start, start + 1, start + 2);
            vh.AddTriangle(start + 2, start + 3, start);
        }
    }
}
