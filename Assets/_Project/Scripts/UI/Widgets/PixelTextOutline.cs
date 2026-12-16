// TMP 글자에 도트 외곽선을 붙이는 도우미(일반 클래스). 갈무리 같은 픽셀 폰트는 TMP 기본 외곽선(SDF)이 깔끔하지 않아서,
// TMP가 글자 메시를 새로 만들어 올린 직후(TEXT_CHANGED, 글자·폰트·크기가 바뀔 때만) 글자 사각형을 두께만큼 사방으로 어긋나게 복사해
// 외곽선 색으로 원래 글자 뒤에 깔고, 그 메시로 바꿔 끼운다. 매 프레임 하는 일은 없다. 한글 Fallback 폰트의 하위 메시도 같이 처리한다.
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;

namespace VoxelMagic.UI
{
    public sealed class PixelTextOutline : IDisposable
    {
        private readonly TMP_Text _text;
        private readonly List<Mesh> _meshes = new List<Mesh>();
        private int _px;
        private Color32 _color;
        private bool _listening;

        public PixelTextOutline(TMP_Text text) => _text = text;

        /// <summary>두께(px)·색을 정하고 다시 그린다. 같은 값이면 아무것도 하지 않는다.</summary>
        public void Set(int px, Color color)
        {
            Color32 c = color;
            if (_listening && px == _px && c.Equals(_color)) return;
            _px = px;
            _color = c;
            if (!_listening)
            {
                TMPro_EventManager.TEXT_CHANGED_EVENT.Add(OnTextChanged);
                _listening = true;
            }
            Refresh(); // TMP가 다음 캔버스 갱신 때 다시 만들면 OnTextChanged가 외곽선을 붙인다
        }

        public void Dispose()
        {
            if (_listening) TMPro_EventManager.TEXT_CHANGED_EVENT.Remove(OnTextChanged);
            _listening = false;
            foreach (var mesh in _meshes)
                if (mesh != null) Object.DestroyImmediate(mesh);
            _meshes.Clear();
            Refresh(); // 외곽선 없는 원래 메시로 되돌림
        }

        private void Refresh()
        {
            if (_text == null) return;
            _text.havePropertiesChanged = true;
            _text.SetVerticesDirty();
        }

        private void OnTextChanged(Object changed)
        {
            if (changed == _text) Rebuild();
        }

        private void Rebuild()
        {
            var info = _text.textInfo;
            if (info == null || _px <= 0) return;
            for (int i = 0; i < info.materialCount && i < info.meshInfo.Length; i++)
            {
                var renderer = RendererFor(info.meshInfo[i].mesh, i);
                if (renderer == null) continue;
                renderer.SetMesh(Build(info.meshInfo[i], MeshAt(i)));
            }
        }

        // 0번은 글자 자체, 그 밖은 Fallback 폰트 글자를 그리는 하위 객체 (TMP가 같은 Mesh를 넘겨줌)
        private CanvasRenderer RendererFor(Mesh source, int index)
        {
            if (index == 0) return _text.canvasRenderer;
            foreach (var sub in _text.GetComponentsInChildren<TMP_SubMeshUI>(true))
                if (sub.mesh == source) return sub.canvasRenderer;
            return null;
        }

        private Mesh MeshAt(int index)
        {
            while (_meshes.Count <= index) _meshes.Add(null);
            if (_meshes[index] == null) _meshes[index] = new Mesh { name = "PixelTextOutline", hideFlags = HideFlags.HideAndDontSave };
            return _meshes[index];
        }

        // 글자 사각형마다 (2p+1)²-1개 복사본(외곽선 색)을 먼저, 원래 글자를 마지막에 넣어 글자가 위에 그려지게 한다.
        private Mesh Build(TMP_MeshInfo source, Mesh mesh)
        {
            int quads = Mathf.Min(source.vertexCount, source.vertices.Length) / 4;
            int side = _px * 2 + 1;
            int copies = side * side; // 마지막 하나가 원래 글자
            int count = quads * 4 * copies;
            var vertices = new Vector3[count];
            var uvs0 = new Vector4[count];
            var uvs2 = new Vector2[count];
            var colors = new Color32[count];
            var triangles = new int[quads * 6 * copies];

            int v = 0, t = 0;
            for (int dy = -_px; dy <= _px; dy++)
                for (int dx = -_px; dx <= _px; dx++)
                    if (dx != 0 || dy != 0) Append(source, quads, new Vector3(dx, dy, 0f), true, vertices, uvs0, uvs2, colors, triangles, ref v, ref t);
            Append(source, quads, Vector3.zero, false, vertices, uvs0, uvs2, colors, triangles, ref v, ref t);

            mesh.Clear();
            mesh.vertices = vertices;
            mesh.SetUVs(0, uvs0);
            mesh.uv2 = uvs2;
            mesh.colors32 = colors;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
            return mesh;
        }

        private void Append(TMP_MeshInfo source, int quads, Vector3 offset, bool outline, Vector3[] vertices, Vector4[] uvs0, Vector2[] uvs2,
            Color32[] colors, int[] triangles, ref int v, ref int t)
        {
            for (int q = 0; q < quads; q++)
            {
                int start = v;
                for (int k = 0; k < 4; k++)
                {
                    int s = q * 4 + k;
                    vertices[v] = source.vertices[s] + offset;
                    uvs0[v] = source.uvs0[s];
                    uvs2[v] = source.uvs2[s];
                    var c = source.colors32[s];
                    colors[v] = outline ? new Color32(_color.r, _color.g, _color.b, (byte)(_color.a * c.a / 255)) : c;
                    v++;
                }
                triangles[t++] = start; triangles[t++] = start + 1; triangles[t++] = start + 2;
                triangles[t++] = start + 2; triangles[t++] = start + 3; triangles[t++] = start;
            }
        }
    }
}
