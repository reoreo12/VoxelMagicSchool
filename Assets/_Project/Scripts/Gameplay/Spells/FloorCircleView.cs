// 바닥 마법진 (플레이어에 붙음, 모든 맵): 마법진 성공 동작에서 손이 바닥에 닿으면, 그린 선 그대로 발밑에 두꺼운 픽셀 선(격자 칸)을 그리고
// 선을 따라 복셀 빛이 위로 솟은 뒤 사라진다. 도안이 아니라 그린 선이고, 자유 그리기(불꽃)는 바닥 대신 하늘로 쏘아 올리므로 그리지 않는다.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using VoxelMagic.Core;
using VoxelMagic.SpellDrawing;

namespace VoxelMagic.Gameplay
{
    public sealed class FloorCircleView : MonoBehaviour
    {
        [SerializeField] private DrawingSpellInput _drawing;

        private SpellGlowParticles _voxels;

        private void OnEnable() { if (_drawing != null) _drawing.CircleLanded += OnLanded; }
        private void OnDisable() { if (_drawing != null) _drawing.CircleLanded -= OnLanded; }

        private void OnLanded(SpellDefinition spell, StrokeSet drawn)
        {
            var config = _drawing != null ? _drawing.Config : null;
            if (config == null || drawn == null || drawn.IsEmpty || (spell != null && spell.FreeDraw)) return;
            StartCoroutine(Play(config, drawn));
        }

        private IEnumerator Play(SpellDrawingConfig config, StrokeSet drawn)
        {
            // 판의 위쪽(y)이 플레이어가 바라보는 방향이 되게 눕힌다 (사용자 결정 2026-12-16). 픽셀 격자도 이 축에 맞춤.
            Vector3 up = Flat(transform.forward, Vector3.forward);
            Vector3 right = Vector3.Cross(Vector3.up, up);
            Vector3 origin = transform.position + Vector3.up * config.FloorLift;
            float scale = config.FloorRadius / Mathf.Max(0.01f, config.CircleRadius);
            float pixel = config.FloorPixelSize;
            var edges = new List<float>();
            var cells = Rasterize(drawn, config.CircleCenter, scale, pixel, config.FloorBrushPixels, edges);
            if (cells.Count == 0) yield break;

            // 칸마다 사각형 하나 (그린 순서대로 늘어놓아 앞에서부터 보이게 함)
            var vertices = new Vector3[cells.Count * 4];
            var colors = new Color[vertices.Length];
            var indices = new int[cells.Count * 6];
            float half = pixel * 0.5f;
            for (int i = 0; i < cells.Count; i++)
            {
                Vector3 c = origin + right * (cells[i].x * pixel) + up * (cells[i].y * pixel);
                int v = i * 4;
                vertices[v] = c + (-right - up) * half;
                vertices[v + 1] = c + (-right + up) * half;
                vertices[v + 2] = c + (right + up) * half;
                vertices[v + 3] = c + (right - up) * half;
                int t = i * 6;
                indices[t] = v; indices[t + 1] = v + 1; indices[t + 2] = v + 2;
                indices[t + 3] = v; indices[t + 4] = v + 2; indices[t + 5] = v + 3;
            }
            // 칸마다 색: 붓 가운데는 흰색 쪽, 가장자리·뒤에 그린 곳은 하늘색 쪽, 조금씩 무작위
            var baseColors = new Color[cells.Count];
            for (int i = 0; i < cells.Count; i++)
            {
                baseColors[i] = config.FloorColorAt(edges[i], cells.Count > 1 ? i / (float)(cells.Count - 1) : 0f, Random.value);
                for (int k = 0; k < 4; k++) colors[i * 4 + k] = baseColors[i];
            }

            var root = new GameObject("FloorCircle");
            var mesh = new Mesh { name = "FloorCirclePixels" };
            mesh.indexFormat = vertices.Length > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.vertices = vertices;
            mesh.colors = colors;
            mesh.SetIndices(indices, 0, 0, MeshTopology.Triangles, 0, false);
            mesh.RecalculateBounds();
            root.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = root.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = config.GlowMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            // 1) 그린 순서대로 칸이 채워진다.
            for (float t = 0f; t < config.FloorDrawSeconds; t += Time.deltaTime)
            {
                int shown = Mathf.Clamp(Mathf.CeilToInt(cells.Count * t / config.FloorDrawSeconds), 0, cells.Count);
                mesh.SetIndices(indices, 0, shown * 6, MeshTopology.Triangles, 0, false);
                yield return null;
            }
            mesh.SetIndices(indices, 0, indices.Length, MeshTopology.Triangles, 0, false);

            // 2) 칸들에서 복셀 빛이 위로 솟는다 (붓 두께만큼 겹치므로 몇 칸마다 하나).
            if (_voxels == null || !_voxels.IsAlive)
                _voxels = new SpellGlowParticles(transform, "FloorCircleVoxels", config.GlowMaterial, 0f);
            int every = Mathf.Max(1, Mathf.RoundToInt(config.RiseSpacing / pixel));
            for (int i = 0; i < cells.Count; i += every)
            {
                Vector3 c = origin + right * (cells[i].x * pixel) + up * (cells[i].y * pixel);
                _voxels.Emit(c, Vector3.up * config.RiseSpeed * Random.Range(0.6f, 1.2f), config.RiseVoxelSize,
                    config.RiseLifetime * Random.Range(0.7f, 1.1f), config.RiseColorAt(Random.value));
            }
            yield return new WaitForSeconds(config.FloorHoldSeconds);

            // 3) 흐려지며 사라진다.
            for (float t = 0f; t < config.FloorFadeSeconds; t += Time.deltaTime)
            {
                float alpha = 1f - t / config.FloorFadeSeconds;
                for (int i = 0; i < colors.Length; i++)
                {
                    var color = baseColors[i / 4];
                    color.a *= alpha;
                    colors[i] = color;
                }
                mesh.colors = colors;
                yield return null;
            }
            Destroy(root);
            Destroy(mesh);
        }

        // 그린 획을 바닥 격자 칸으로: 획을 반 칸 간격으로 따라가며 붓(정사각, brush칸) 안 칸을 처음 닿은 순서대로 모은다.
        // edges에는 칸마다 붓 가운데에서 떨어진 정도(0 = 가운데, 1 = 가장자리).
        private static List<Vector2Int> Rasterize(StrokeSet drawn, Vector2 center, float scale, float pixel, int brush, List<float> edges)
        {
            var cells = new List<Vector2Int>();
            var seen = new HashSet<Vector2Int>();
            int lo = -(brush - 1) / 2, hi = brush / 2;
            float step = pixel * 0.5f;
            for (int s = 0; s < drawn.StrokeCount; s++)
            {
                var stroke = drawn.GetStroke(s);
                for (int i = 0; i < stroke.Count; i++)
                {
                    Vector2 a = (stroke[i] - center) * scale;
                    Vector2 b = i + 1 < stroke.Count ? (stroke[i + 1] - center) * scale : a;
                    int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(a, b) / step));
                    for (int k = 0; k < steps; k++)
                    {
                        Vector2 p = Vector2.Lerp(a, b, k / (float)steps) / pixel;
                        int cx = Mathf.RoundToInt(p.x), cy = Mathf.RoundToInt(p.y);
                        for (int dx = lo; dx <= hi; dx++)
                            for (int dy = lo; dy <= hi; dy++)
                            {
                                var cell = new Vector2Int(cx + dx, cy + dy);
                                if (!seen.Add(cell)) continue;
                                cells.Add(cell);
                                float reach = Mathf.Max(-lo, hi);
                                edges.Add(reach <= 0f ? 0f : Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) / reach);
                            }
                    }
                }
            }
            return cells;
        }

        private static Vector3 Flat(Vector3 v, Vector3 fallback)
        {
            v.y = 0f;
            if (v.sqrMagnitude < 0.0001f) { v = fallback; v.y = 0f; }
            return v.sqrMagnitude < 0.0001f ? Vector3.forward : v.normalized;
        }
    }
}
