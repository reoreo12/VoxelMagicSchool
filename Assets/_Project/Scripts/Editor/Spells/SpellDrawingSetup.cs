// 마법진 에디터 도구: 마법진 주문 데이터(찾아라·불꽃)를 없을 때만 만들어 주문 목록에 넣고, 플레이어에 DrawingSpellInput을 붙여 연결한다 (SpellSetupTools.Connect가 부름).
// 메뉴 "마법진 동작 클립 준비"는 내리찍기 FBX(저장소에 없음)를 Humanoid로 임포트해 구간을 자르고 Animations/Magic/Circle/*.anim으로 뽑은 뒤 공용 Controller를 다시 만든다.
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using VoxelMagic.Core;
using VoxelMagic.Gameplay;

namespace VoxelMagic.EditorTools
{
    public static class SpellDrawingSetup
    {
        public const string DrawingConfigPath = SpellSetupTools.Folder + "/SpellDrawingConfig.asset";
        public const string CircleFilePath = "Assets/_Project/Animations/Magic/3D Student Character-7dfb50e90ee30e5b9ebab224ca025e0f.fbx";
        public const string CircleClipFolder = "Assets/_Project/Animations/Magic/Circle";
        private const string CastSource = "Circle Cast Src";
        private const string RiseSource = "Circle Rise Src";

        // 첫 값 (228프레임 클립 측정, 2026-12-15, DESIGN_SPELL_DRAWING 9-6): 56~170 손 들기 → 유지 → 내리찍기(136 손이 바닥에 닿음) → 짚고 잠깐,
        // 일어나기 = 쪼그려 앉는 114~136을 거꾸로. 처음 넣은 뒤 구간 값은 표 에셋(Data/Avatars/ClipImportPlan)에서 고친다.
        private const int CastFirst = 56, CastLast = 170, ImpactFrame = 136, RiseFirst = 114, RiseLast = 136;

        /// <summary>찾아라 주문 에셋을 없을 때만 만들고 주문 목록에 없으면 넣는다.</summary>
        public static SpellDefinition EnsureFindSpell(SpellCatalog catalog)
        {
            string path = SpellSetupTools.Folder + "/Spell_Find.asset";
            var spell = AssetDatabase.LoadAssetAtPath<SpellDefinition>(path);
            if (spell == null)
            {
                spell = ScriptableObject.CreateInstance<SpellDefinition>();
                var so = new SerializedObject(spell);
                so.FindProperty("_id").stringValue = "spell_find";
                so.FindProperty("_displayName").stringValue = "찾아라";
                so.FindProperty("_phrase").stringValue = "찾아라";
                so.FindProperty("_inputKind").enumValueIndex = (int)SpellInputKind.MagicCircle;
                so.FindProperty("_templateId").stringValue = "spell_find";
                so.FindProperty("_effectKind").enumValueIndex = (int)SpellEffectKind.Reveal;
                so.FindProperty("_targetRule").enumValueIndex = (int)SpellTargetRule.Environment;
                so.FindProperty("_durationMinutes").floatValue = 20f;  // 9-9 임시 값
                so.FindProperty("_endingSoonMinutes").floatValue = 3f;
                so.FindProperty("_range").floatValue = 15f;
                so.FindProperty("_learnDay").intValue = 3;
                so.FindProperty("_description").stringValue = "숨어 있는 것을 드러낸다.";
                so.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.CreateAsset(spell, path);
            }
            if (catalog != null && !catalog.Spells.Contains(spell))
            {
                catalog.SetSpells(catalog.Spells.Append(spell).ToList());
                EditorUtility.SetDirty(catalog);
            }
            return spell;
        }

        /// <summary>불꽃 주문 에셋을 없을 때만 만들고 주문 목록에 없으면 넣는다. 자유 그리기 + 평소 사용 (사용자 결정 2026-12-16, 9-11-1).</summary>
        public static SpellDefinition EnsureFireworkSpell(SpellCatalog catalog)
        {
            string path = SpellSetupTools.Folder + "/Spell_Firework.asset";
            var spell = AssetDatabase.LoadAssetAtPath<SpellDefinition>(path);
            if (spell == null)
            {
                spell = ScriptableObject.CreateInstance<SpellDefinition>();
                var so = new SerializedObject(spell);
                so.FindProperty("_id").stringValue = "spell_firework";
                so.FindProperty("_displayName").stringValue = "불꽃";
                so.FindProperty("_phrase").stringValue = "불꽃";
                so.FindProperty("_inputKind").enumValueIndex = (int)SpellInputKind.MagicCircle;
                so.FindProperty("_templateId").stringValue = "firework_heart_demo"; // 판정에 쓰지 않음, 목록 견본 그림
                so.FindProperty("_freeDraw").boolValue = true;
                so.FindProperty("_everydayCastable").boolValue = true;
                so.FindProperty("_effectKind").enumValueIndex = (int)SpellEffectKind.Firework;
                so.FindProperty("_targetRule").enumValueIndex = (int)SpellTargetRule.Environment;
                so.FindProperty("_durationMinutes").floatValue = 0f; // 일회성
                so.FindProperty("_endingSoonMinutes").floatValue = 0f;
                so.FindProperty("_range").floatValue = 0f;
                so.FindProperty("_learnDay").intValue = 5;
                so.FindProperty("_description").stringValue = "그린 모양 그대로 하늘에 불꽃을 쏘아 올린다.";
                so.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.CreateAsset(spell, path);
            }
            if (catalog != null && !catalog.Spells.Contains(spell))
            {
                catalog.SetSpells(catalog.Spells.Append(spell).ToList());
                EditorUtility.SetDirty(catalog);
            }
            return spell;
        }

        /// <summary>마법진 C5 데이터: 불꽃은 제한 시간 없음, 보스전 허용 목록(찾아라만) 만들기, 축제 허용 목록에 불꽃 넣기. 이미 돼 있으면 그대로.</summary>
        public static void EnsureCircleRules(SpellCatalog catalog)
        {
            if (catalog == null) return;
            var find = catalog.Spells.FirstOrDefault(s => s != null && s.Id == "spell_find");
            var firework = catalog.Spells.FirstOrDefault(s => s != null && s.Id == "spell_firework");
            if (firework != null)
            {
                var so = new SerializedObject(firework);
                var prop = so.FindProperty("_noDrawTimeLimit");
                if (!prop.boolValue) { prop.boolValue = true; so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(firework); }
                // 불꽃 성공 동작 = 손을 머리 위로 뻗기 (기획 6-3, 2026-12-16)
                var action = so.FindProperty("_circleAction");
                if (action.enumValueIndex != (int)CharacterActionId.FireworkCast)
                {
                    action.enumValueIndex = (int)CharacterActionId.FireworkCast;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(firework);
                }
            }

            string bossPath = SpellSetupTools.Folder + "/Allow_Boss.asset";
            var boss = AssetDatabase.LoadAssetAtPath<SpellAllowList>(bossPath);
            if (boss == null && find != null)
            {
                boss = ScriptableObject.CreateInstance<SpellAllowList>();
                var so = new SerializedObject(boss);
                so.FindProperty("_displayName").stringValue = "보스전 (찾아라만)";
                so.ApplyModifiedPropertiesWithoutUndo();
                boss.SetAllowed(new[] { find });
                AssetDatabase.CreateAsset(boss, bossPath);
            }
            if (boss != null && !catalog.AllowLists.Contains(boss))
            {
                catalog.SetAllowLists(catalog.AllowLists.Append(boss).ToList());
                EditorUtility.SetDirty(catalog);
            }

            var festival = catalog.AllowLists.FirstOrDefault(l => l != null && l.name == "Allow_Festival");
            if (festival != null && firework != null && !festival.Allows(firework))
            {
                festival.SetAllowed(festival.Allowed.Append(firework).ToList());
                EditorUtility.SetDirty(festival);
            }
        }

        /// <summary>플레이어에 DrawingSpellInput을 붙이고 입력·시전·연출·설정을 연결한다. 바꿨으면 true.</summary>
        public static bool Connect(GameObject player, SpellCaster caster, Object input)
        {
            bool changed = false;
            var drawing = player.GetComponent<DrawingSpellInput>();
            if (drawing == null) { drawing = player.AddComponent<DrawingSpellInput>(); changed = true; }
            var so = new SerializedObject(drawing);
            changed |= Set(so, "_input", input);
            changed |= Set(so, "_caster", caster);
            changed |= Set(so, "_presenter", player.GetComponentInChildren<SpellCastPresenter>(true));
            var config = AssetDatabase.LoadAssetAtPath<SpellDrawingConfig>(DrawingConfigPath);
            changed |= Set(so, "_config", config);
            so.ApplyModifiedPropertiesWithoutUndo();

            // 마법진 C4: 바닥 마법진·불꽃·찾아라
            changed |= Ensure<FloorCircleView>(player, ("_drawing", drawing));
            changed |= Ensure<FireworkSpellEffect>(player, ("_caster", caster), ("_config", config), ("_drawing", drawing));
            changed |= Ensure<RevealSpellEffect>(player, ("_config", config));
            EnsureGlowMaterial(config);
            return changed;
        }

        private static bool Ensure<T>(GameObject player, params (string field, Object value)[] refs) where T : Component
        {
            bool changed = false;
            var component = player.GetComponent<T>();
            if (component == null) { component = player.AddComponent<T>(); changed = true; }
            var so = new SerializedObject(component);
            foreach (var (field, value) in refs) changed |= Set(so, field, value);
            so.ApplyModifiedPropertiesWithoutUndo();
            return changed;
        }

        public const string GlowMaterialPath = "Assets/_Project/Art/Materials/SpellCircleGlow.mat";

        /// <summary>바닥 마법진·불꽃 빛 재질(정점 색 더하기)을 없을 때만 만들고 설정에 넣는다.</summary>
        public static Material EnsureGlowMaterial(SpellDrawingConfig config)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(GlowMaterialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("VoxelMagic/Additive Vertex Color")) { name = "SpellCircleGlow" };
                AssetDatabase.CreateAsset(material, GlowMaterialPath);
            }
            if (config != null)
            {
                var so = new SerializedObject(config);
                if (Set(so, "_glowMaterial", material))
                {
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(config);
                }
            }
            return material;
        }

        /// <summary>뒷산 채집물 프리팹(서식지)의 줍기 대상마다 찾아라 표식을 붙인다 (없을 때만).</summary>
        [MenuItem("VoxelMagic/주문/찾아라 표식을 뒷산 채집물에 붙이기")]
        public static void AddRevealTargetsToGatherPrefabs()
        {
            int added = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab Habitat_", new[] { "Assets/_Project/Prefabs/Mountain" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var root = PrefabUtility.LoadPrefabContents(path);
                int before = added;
                foreach (var pickup in root.GetComponentsInChildren<GatherPickup>(true))
                    if (pickup.GetComponent<RevealTarget>() == null) { pickup.gameObject.AddComponent<RevealTarget>(); added++; }
                if (added != before) PrefabUtility.SaveAsPrefabAsset(root, path);
                PrefabUtility.UnloadPrefabContents(root);
            }
            Debug.Log($"[마법진] 찾아라 표식 {added}개를 뒷산 채집물에 붙였습니다.");
        }

        private static bool Set(SerializedObject so, string field, Object value)
        {
            var prop = so.FindProperty(field);
            if (prop.objectReferenceValue == value) return false;
            prop.objectReferenceValue = value;
            return true;
        }

        [MenuItem("VoxelMagic/주문/마법진 동작 클립 준비 (+ 공용 Controller 다시 만들기)")]
        public static void PrepareCircleClipsMenu()
        {
            var file = AssetDatabase.LoadAssetAtPath<GameObject>(CircleFilePath);
            if (file == null)
            {
                Debug.LogError($"[마법진] 내리찍기 원본 FBX가 없습니다 (저장소에 넣지 않음): {CircleFilePath}\n이미 뽑아 둔 {CircleClipFolder}/*.anim은 그대로 씁니다.");
                return;
            }
            var plan = ActionClipTools.GetOrCreatePlan();
            float impact = (ImpactFrame - CastFirst) / (float)(CastLast - CastFirst);
            var source = new ClipImportPlan.Source(file,
                new ClipImportPlan.Segment(CastSource, CastFirst, CastLast, false, false,
                    new ClipImportPlan.EventMark(CharacterAnimationEvents.CircleImpact, impact)),
                new ClipImportPlan.Segment(RiseSource, RiseFirst, RiseLast, false, false));
            if (plan.AddSourceIfMissing(source)) EditorUtility.SetDirty(plan);
            source = plan.Sources.First(s => s.File == file);

            var report = new List<string>();
            ActionClipTools.PrepareSource(source, report);
            var avatar = AssetDatabase.LoadAllAssetsAtPath(CircleFilePath).OfType<Avatar>().FirstOrDefault();
            report.Add($"아바타: {(avatar == null ? "없음" : $"Humanoid={avatar.isHuman}, 유효={avatar.isValid}")}");

            var clips = AssetDatabase.LoadAllAssetsAtPath(CircleFilePath).OfType<AnimationClip>().ToDictionary(c => c.name);
            if (clips.TryGetValue(CastSource, out var cast))
                report.Add("→ " + AssetDatabase.GetAssetPath(ActionClipTools.WriteClip(cast, $"{CircleClipFolder}/{SpellClipNames.CircleCast}.anim", reverse: false)));
            if (clips.TryGetValue(RiseSource, out var rise))
                report.Add("→ " + AssetDatabase.GetAssetPath(ActionClipTools.WriteClip(rise, $"{CircleClipFolder}/{SpellClipNames.CircleRise}.anim", reverse: true)));
            AssetDatabase.SaveAssets();
            report.AddRange(CharacterControllerBuilder.RebuildAll());
            Debug.Log("[마법진] 동작 클립 준비\n" + string.Join("\n", report));
        }
    }
}
