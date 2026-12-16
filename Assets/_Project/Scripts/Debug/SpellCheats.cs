// 주문 치트 (치트 패널 "주문" 탭): 주문 배우기·잊기·전부, 강제 시전(검사 없이 효과), 일반 경로 시전(배움·허용 검사), 이벤트 허용 목록 켜기.
// 디버그 표시에는 시전 가능 여부와 막힌 이유, 걸린 효과의 남은 시간, 마지막 판정(후보별 유사도)을 보인다.
#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Text;
using UnityEngine;
using VoxelMagic.Core;
using VoxelMagic.Gameplay;

namespace VoxelMagic.DebugTools
{
    public static class SpellCheats
    {
        private const string AllowCause = "치트";
        private static SpellCaster _caster;

        public static void Register(CheatPanel panel, DebugOverlay overlay)
        {
            panel.AddTab("주문", DrawTab);
            overlay.AddSection(AppendLines);
        }

        private static SpellCaster Caster(CheatTargets t)
        {
            if (t.Context == null) return null;
            if (_caster == null || _caster.Context != t.Context) _caster = Object.FindFirstObjectByType<SpellCaster>();
            return _caster;
        }

        private static void DrawTab(CheatTargets t)
        {
            var context = t.Context;
            var caster = Caster(t);
            if (context == null || caster == null || caster.Catalog == null)
            {
                GUILayout.Label("이 씬에는 주문 시전이 연결돼 있지 않습니다.\n(메뉴 VoxelMagic/주문/플레이 씬 플레이어에 시전 연결)");
                return;
            }
            var learned = context.Spells.Learned;
            var catalog = caster.Catalog;

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("전부 배우기"))
                foreach (var s in catalog.Spells) learned.Learn(s);
            if (GUILayout.Button("모두 잊기")) learned.Clear();
            if (GUILayout.Button("효과 모두 끝내기")) context.Spells.Effects?.EndAll();
            GUILayout.EndHorizontal();

            GUILayout.Label("주문 (배움 표시 · 시전 = 일반 판정 · 강제 = 검사 없이 성공)");
            foreach (var spell in catalog.Spells)
            {
                if (spell == null) continue;
                GUILayout.BeginHorizontal();
                bool has = learned.Has(spell);
                bool want = GUILayout.Toggle(has, $"{spell.DisplayName} ({spell.InputKind})", GUILayout.Width(170f));
                if (want != has) { if (want) learned.Learn(spell); else learned.Forget(spell); }
                if (GUILayout.Button("시전")) caster.CastDirect(spell, SpellInputKind.Hotkey);
                if (GUILayout.Button("강제")) caster.ForceCast(spell);
                GUILayout.EndHorizontal();
            }

            DrawCircleScene(context, caster);

            // 찾아라 (마법진 C4): 보이는 효과는 셰이더 단계라 여기서 걸린 수로 확인
            GUILayout.BeginHorizontal();
            GUILayout.Label($"찾아라 걸린 대상 {RevealTarget.RevealedCount}개 / 표식 {RevealTarget.All.Count}개", GUILayout.Width(220f));
            if (GUILayout.Button("찾아라 시험 표적 놓기")) PlaceRevealTestTarget(caster.transform);
            GUILayout.EndHorizontal();

            GUILayout.Label("이벤트 허용 목록 (치트로 켜기)");
            var gate = context.SpellGate;
            GUILayout.BeginHorizontal();
            bool none = gate.AllowListCause != AllowCause;
            if (GUILayout.Toggle(none, "없음", GUI.skin.button) && !none) gate.PopAllowList(AllowCause);
            foreach (var list in catalog.AllowLists)
            {
                if (list == null) continue;
                bool on = gate.AllowListCause == AllowCause && gate.AllowList == list;
                if (GUILayout.Toggle(on, list.DisplayName, GUI.skin.button) && !on) gate.PushAllowList(AllowCause, list);
            }
            GUILayout.EndHorizontal();
        }

        private const string SceneCause = "치트 장면";
        private static string _lastTutorResult = "";

        // 마법진 C5: 장면 흉내(보스전·축제 규칙), 과외 입구 시험, 마지막 마법진 판정의 도안별 점수
        private static void DrawCircleScene(GameContext context, SpellCaster caster)
        {
            var rules = context.DrawingRules;
            var gate = context.SpellGate;
            var catalog = caster.Catalog;
            if (rules == null) return;
            GUILayout.Label($"마법진 장면 흉내 (지금: {rules.CurrentCause ?? "없음"})");
            GUILayout.BeginHorizontal();
            if (GUILayout.Toggle(rules.CurrentCause == null, "없음", GUI.skin.button) && rules.CurrentCause != null)
            {
                rules.Pop(SceneCause);
                gate.PopAllowList(SceneCause);
            }
            bool boss = rules.CurrentCause == SceneCause && rules.Current.PauseClockWhileDrawing;
            if (GUILayout.Toggle(boss, "보스전 (찾아라만·시간 정지)", GUI.skin.button) && !boss)
            {
                rules.Push(SceneCause, new SpellDrawingRule { PauseClockWhileDrawing = true });
                var list = FindList(catalog, "Allow_Boss");
                if (list != null) gate.PushAllowList(SceneCause, list); else gate.PopAllowList(SceneCause);
            }
            bool festival = rules.CurrentCause == SceneCause && rules.Current.LockedSpell != null;
            if (GUILayout.Toggle(festival, "축제 (불꽃 잠금·높이)", GUI.skin.button) && !festival)
            {
                var firework = catalog.Find("spell_firework");
                rules.Push(SceneCause, new SpellDrawingRule { LockedSpell = firework, FireworkHeight = 12f, FireworkSize = 8f });
                var list = FindList(catalog, "Allow_Festival");
                if (list != null) gate.PushAllowList(SceneCause, list); else gate.PopAllowList(SceneCause);
            }
            GUILayout.EndHorizontal();

            var commands = context.SpellDrawingCommands;
            GUILayout.BeginHorizontal();
            GUI.enabled = commands != null && !commands.IsOpen;
            if (GUILayout.Button("과외 시험 ① 전체 가이드·찾아라 판정·안 배워도 됨"))
                commands.Open(new SpellDrawingRequest
                {
                    Guide = SpellDrawingGuide.Full, JudgeMode = SpellDrawingJudgeMode.Template,
                    Spell = catalog.Find("spell_find"), RequireLearned = false, Cause = "치트 과외①"
                }, a => _lastTutorResult = Describe(a));
            if (GUILayout.Button("과외 시험 ② 가이드 없음·판정 없음"))
                commands.Open(new SpellDrawingRequest
                {
                    Guide = SpellDrawingGuide.None, JudgeMode = SpellDrawingJudgeMode.None,
                    Spell = catalog.Find("spell_find"), RequireLearned = false, Cause = "치트 과외②"
                }, a => _lastTutorResult = Describe(a));
            GUI.enabled = true;
            GUILayout.EndHorizontal();
            if (!string.IsNullOrEmpty(_lastTutorResult)) GUILayout.Label("과외 입구 결과: " + _lastTutorResult);

            var last = context.SpellChannel.LastAttempt;
            if (last != null && last.Payload is SpellDrawingResult drawing)
            {
                var line = new StringBuilder($"마지막 마법진: {last.Outcome} · {drawing.DrawSeconds:0.0}초 · 획 {drawing.Drawn.StrokeCount}개");
                foreach (var m in drawing.Matches)
                    line.Append($"\n  {m.TemplateId} {m.Score:0.00}")
                        .Append(m.IsSplit ? $" (원 {m.Circle.Similarity:0.00} · 안쪽 {m.Inner.Similarity:0.00} · 원 포함 {m.WholeScore:0.00})" : "");
                GUILayout.Label(line.ToString());
            }
        }

        private static SpellAllowList FindList(SpellCatalog catalog, string assetName)
        {
            foreach (var list in catalog.AllowLists) if (list != null && list.name == assetName) return list;
            return null;
        }

        private static string Describe(SpellAttempt a)
            => a == null ? "열지 못함" : $"{a.Outcome} {(a.Best != null ? a.Best.DisplayName : "-")} {a.Similarity:0.00}";

        // 플레이어 앞 몇 m에 작은 상자 + 찾아라 표식. 드러나면 밝은 색, 끝나 가면 주황, 아니면 회색 (치트 확인용).
        private static void PlaceRevealTestTarget(Transform player)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = "Cheat_RevealTarget";
            Object.Destroy(box.GetComponent<Collider>());
            box.transform.localScale = Vector3.one * 0.4f;
            box.transform.position = player.position + player.forward * 4f + Vector3.up * 0.2f;
            var renderer = box.GetComponent<Renderer>();
            var target = box.AddComponent<RevealTarget>();
            void Paint(RevealTarget r) => renderer.material.color =
                !r.IsRevealed ? Color.gray : r.IsEndingSoon ? new Color(1f, 0.6f, 0.2f) : new Color(0.4f, 1f, 1f);
            target.Changed += Paint;
            Paint(target);
        }

        private static void AppendLines(StringBuilder text, CheatTargets t)
        {
            var context = t.Context;
            if (context?.SpellGate == null) return;
            var gate = context.SpellGate;
            var block = gate.Check(SpellInputKind.Voice, ignoreBusy: false);
            text.Append("\n주문: ").Append(block == SpellCastBlock.None ? "시전 가능" : "막힘(" + block + ")");
            if (gate.IsCasting) text.Append(" · 시전 중(").Append(gate.CastingInput).Append(')');
            if (gate.AllowList != null) text.Append(" · 허용 목록 ").Append(gate.AllowList.DisplayName);
            var learned = context.Spells?.Learned;
            if (learned != null) text.Append("\n  배운 주문: ").Append(learned.Count == 0 ? "없음" : string.Join(", ", learned.Ids));
            var effects = context.Spells?.Effects;
            if (effects != null)
                foreach (var spell in effects.Active)
                    text.Append("\n  효과 ").Append(spell.DisplayName).Append(" 남은 ")
                        .Append(effects.RemainingMinutes(spell).ToString("0.0")).Append("분")
                        .Append(effects.IsEndingSoon(spell) ? " (끝나 감)" : "");
            var last = context.SpellChannel?.LastAttempt;
            if (last != null)
            {
                text.Append("\n  마지막 판정: ").Append(last.Outcome).Append(" 「").Append(last.Transcript).Append("」");
                foreach (var c in last.Candidates)
                    text.Append(' ').Append(c.Spell != null ? c.Spell.DisplayName : "?").Append(' ').Append(c.Similarity.ToString("0.00"));
            }
        }
    }
}
#endif
