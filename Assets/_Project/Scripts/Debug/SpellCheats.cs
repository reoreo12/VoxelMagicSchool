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
