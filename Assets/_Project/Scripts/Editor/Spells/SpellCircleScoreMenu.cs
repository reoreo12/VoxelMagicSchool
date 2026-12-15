// 마법진 점수표 메뉴: 코드로 만든 그림(정확한 똥·손떨림·서툰 똥·원+삼각형·원+하트·원+낙서·원만)을 찾아라 도안과 비교해
// 전체 한 번에 / 원 / 안쪽 / 판정 점수(원·안쪽 가중 합)를 콘솔 표로 낸다. 기준값·원 비중을 정할 때 보는 기계 부분 (사람 그림은 시전 기록에서).
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
using VoxelMagic.Core;
using VoxelMagic.Gameplay;
using VoxelMagic.SpellDrawing;

namespace VoxelMagic.EditorTools
{
    public static class SpellCircleScoreMenu
    {
        public const string ConfigPath = "Assets/_Project/Data/Spells/SpellDrawingConfig.asset";
        private const string SpellConfigPath = "Assets/_Project/Data/Spells/SpellConfig.asset";
        private const string FindTemplateId = "spell_find";
        private const string HeartTemplateId = "firework_heart_demo";

        [MenuItem("VoxelMagic/주문/마법진 점수표")]
        public static void PrintMenu() => Debug.Log(BuildReport());

        /// <summary>마법진 설정 에셋이 없으면 모듈 기본 에셋을 연결해 만든다.</summary>
        public static SpellDrawingConfig EnsureConfig()
        {
            var config = AssetDatabase.LoadAssetAtPath<SpellDrawingConfig>(ConfigPath);
            if (config != null) return config;
            config = ScriptableObject.CreateInstance<SpellDrawingConfig>();
            var so = new SerializedObject(config);
            so.FindProperty("_session").objectReferenceValue = AssetDatabase.LoadAssetAtPath<DrawingSessionSettings>("Assets/SpellDrawing/Data/Settings/DrawingSessionSettings.asset");
            so.FindProperty("_judge").objectReferenceValue = AssetDatabase.LoadAssetAtPath<JudgeSettings>("Assets/SpellDrawing/Data/Settings/JudgeSettings.asset");
            so.FindProperty("_templates").objectReferenceValue = AssetDatabase.LoadAssetAtPath<SpellTemplateLibrary>("Assets/SpellDrawing/Data/Templates/SpellTemplateLibrary.asset");
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(config, ConfigPath);
            AssetDatabase.SaveAssets();
            return config;
        }

        public static string BuildReport()
        {
            var config = EnsureConfig();
            var find = config.FindTemplate(FindTemplateId);
            if (find == null) return $"[마법진 점수표] 도안 {FindTemplateId}을 찾지 못했습니다.";
            var spellConfig = AssetDatabase.LoadAssetAtPath<SpellConfig>(SpellConfigPath);
            float threshold = spellConfig != null ? spellConfig.CircleThreshold : 0.75f;

            var circle = find.Strokes.GetStroke(0);
            var inner = find.Strokes.GetStroke(1);
            var heart = config.FindTemplate(HeartTemplateId);
            var classifier = config.CreateClassifier();

            var rows = new List<(string name, StrokeSet drawn)>
            {
                ("똥 정확", find.Strokes),
                ("똥 성실히(손떨림)", Set(Wobble(circle, 0.012f, 0.97f, Vector2.zero, 1), Wobble(inner, 0.015f, 0.95f, new Vector2(0.01f, -0.01f), 2))),
                ("똥 조금 서툼", Set(Wobble(circle, 0.015f, 0.95f, new Vector2(0.01f, 0f), 3), Wobble(inner, 0.02f, 0.9f, new Vector2(0.02f, -0.02f), 4))),
                ("똥 대충", Set(Wobble(circle, 0.02f, 0.93f, new Vector2(0.02f, 0f), 5), Wobble(inner, 0.03f, 0.85f, new Vector2(0.03f, -0.03f), 6))),
                ("원+똥 한 획", Set(Joined(Wobble(circle, 0.012f, 0.97f, Vector2.zero, 7), Wobble(inner, 0.015f, 0.95f, Vector2.zero, 8)))),
                ("원+삼각형", Set(Wobble(circle, 0.012f, 0.97f, Vector2.zero, 9), Triangle())),
                ("원+하트", heart != null ? Concat(Set(Wobble(circle, 0.012f, 0.97f, Vector2.zero, 10)), Fit(heart.Strokes, 0.25f)) : null),
                ("원+낙서", Set(Wobble(circle, 0.012f, 0.97f, Vector2.zero, 11), Scribble())),
                ("원만", Set(Wobble(circle, 0.012f, 0.97f, Vector2.zero, 12))),
                ("하트만(원 없음)", heart != null ? Fit(heart.Strokes, 0.3f) : null),
            };

            var sb = new StringBuilder();
            sb.AppendLine($"[마법진 점수표] 도안 {find.Id} · 원 비중 {config.CircleWeight:0.00} · 나눠 채점 {(config.ScoreCircleSeparately ? "켬" : "끔")} · 기준값 {threshold:0.00}");
            sb.AppendLine("그린 것 | 전체 한 번에 | 원 | 안쪽 | 판정 점수 | 결과");
            foreach (var (name, drawn) in rows)
            {
                if (drawn == null) continue;
                var m = classifier.Score(drawn, find.Strokes, find.Id);
                sb.AppendLine($"{name} | {m.WholeScore:0.00} | {(m.IsSplit ? m.CircleScore.ToString("0.00") : "-")} | {(m.IsSplit ? m.InnerScore.ToString("0.00") : "-")} | {m.Score:0.00} | {(m.Score >= threshold ? "통과" : "실패")}");
            }
            return sb.ToString();
        }

        private static StrokeSet Set(params IReadOnlyList<Vector2>[] strokes) => new StrokeSet(strokes);

        private static StrokeSet Concat(StrokeSet a, StrokeSet b)
        {
            var list = new List<IReadOnlyList<Vector2>>();
            for (int i = 0; i < a.StrokeCount; i++) list.Add(a.GetStroke(i));
            for (int i = 0; i < b.StrokeCount; i++) list.Add(b.GetStroke(i));
            return new StrokeSet(list);
        }

        private static Vector2[] Joined(IReadOnlyList<Vector2> a, IReadOnlyList<Vector2> b)
        {
            var list = new List<Vector2>(a);
            list.AddRange(b);
            return list.ToArray();
        }

        // 손떨림 흉내: 부드러운 흔들림 + 크기·위치 어긋남 (중심 0.5,0.5 기준).
        private static Vector2[] Wobble(IReadOnlyList<Vector2> stroke, float amplitude, float scale, Vector2 offset, int seed)
        {
            float phase = seed * 1.7f;
            var center = new Vector2(0.5f, 0.5f);
            var result = new Vector2[stroke.Count];
            for (int i = 0; i < stroke.Count; i++)
            {
                var p = center + (stroke[i] - center) * scale + offset;
                result[i] = p + amplitude * new Vector2(Mathf.Sin(i * 0.3f + phase), Mathf.Cos(i * 0.23f + phase));
            }
            return result;
        }

        private static Vector2[] Triangle() => new[]
        {
            new Vector2(0.5f, 0.75f), new Vector2(0.28f, 0.37f), new Vector2(0.72f, 0.37f), new Vector2(0.5f, 0.75f)
        };

        private static Vector2[] Scribble()
        {
            var points = new Vector2[60];
            for (int t = 0; t < points.Length; t++)
                points[t] = new Vector2(0.5f + 0.25f * Mathf.Sin(t * 0.7f) * Mathf.Cos(t * 0.13f), 0.5f + 0.25f * Mathf.Sin(t * 0.5f));
            return points;
        }

        // 모양을 가운데에 놓고 긴 변이 size×2가 되게 맞춘다.
        private static StrokeSet Fit(StrokeSet strokes, float halfSize)
        {
            var bounds = strokes.GetBounds();
            float k = halfSize * 2f / Mathf.Max(bounds.width, bounds.height, 1e-4f);
            var center = new Vector2(0.5f, 0.5f);
            return strokes.Select(p => center + (p - bounds.center) * k);
        }
    }
}
