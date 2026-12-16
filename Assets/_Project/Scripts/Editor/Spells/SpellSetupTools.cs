// 주문 에디터 도구: 기본 주문 데이터(음성 주문 3개·목록·설정·허용 목록)를 없을 때만 만들고, 플레이 씬의 플레이어에 SpellCaster·VoiceSpellInput·HotkeySpellInput·SpellAttemptLogger를,
// 씬에 음성 엔진 호스트(VoiceSpellService, 씬 사이 유지·중복은 자기 삭제)를 붙여 연결한다. 시전 연출은 SpellPresentationSetup.
// 값은 처음 한 번만 채우고 이미 있는 에셋은 덮어쓰지 않는다 (조정한 값 보존).
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VoxelMagic.Core;
using VoxelMagic.Gameplay;

namespace VoxelMagic.EditorTools
{
    public static class SpellSetupTools
    {
        private const string MenuRoot = "VoxelMagic/주문/";
        public const string Folder = "Assets/_Project/Data/Spells";
        public const string CatalogPath = Folder + "/SpellCatalog.asset";
        public const string ConfigPath = Folder + "/SpellConfig.asset";
        public const string SttSettingsPath = Folder + "/VoiceSttSettings.asset";
        private const string ServiceObjectName = "VoiceSpellService";

        [MenuItem(MenuRoot + "기본 데이터 만들기 (없는 것만)")]
        public static void CreateDefaultsMenu()
        {
            var (catalog, config) = CreateDefaults();
            Debug.Log($"[주문] 기본 데이터: 주문 {catalog.Spells.Count}개, 허용 목록 {catalog.AllowLists.Count}개 ({Folder})", catalog);
            Selection.activeObject = config;
        }

        [MenuItem(MenuRoot + "플레이 씬 플레이어에 시전 연결 (빌드 목록 전체)")]
        public static void ConnectAllScenesMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            CreateDefaults();
            string original = EditorSceneManager.GetActiveScene().path;
            var done = new List<string>();
            foreach (var entry in EditorBuildSettings.scenes)
            {
                if (!entry.enabled || string.IsNullOrEmpty(entry.path)) continue;
                var scene = EditorSceneManager.OpenScene(entry.path, OpenSceneMode.Single);
                // 씬을 열면 쓰지 않는 에셋이 내려가 참조가 끊길 수 있어, 씬마다 경로로 다시 읽는다.
                var catalog = AssetDatabase.LoadAssetAtPath<SpellCatalog>(CatalogPath);
                var config = AssetDatabase.LoadAssetAtPath<SpellConfig>(ConfigPath);
                if (Connect(catalog, config))
                {
                    EditorSceneManager.SaveScene(scene);
                    done.Add(scene.name);
                }
            }
            if (!string.IsNullOrEmpty(original)) EditorSceneManager.OpenScene(original, OpenSceneMode.Single);
            Debug.Log($"[주문] SpellCaster 연결: {(done.Count > 0 ? string.Join(", ", done) : "바꾼 씬 없음")}");
        }

        /// <summary>열린 씬에서 GameBootstrap이 있는 씬의 플레이어(3D PlayerMover 또는 복도 SideScrollCharacter)에 SpellCaster·VoiceSpellInput을 붙이고,
        /// 씬에 VoiceSpellService를 둔다. 바꿨으면 true.</summary>
        public static bool Connect(SpellCatalog catalog, SpellConfig config)
        {
            if (Object.FindFirstObjectByType<GameBootstrap>(FindObjectsInactive.Include) == null) return false;
            Component player;
            Object input;
            var mover = Object.FindFirstObjectByType<PlayerMover>(FindObjectsInactive.Include);
            if (mover != null)
            {
                player = mover;
                input = new SerializedObject(mover).FindProperty("_input").objectReferenceValue; // 이동과 같은 입력 읽기
            }
            else
            {
                player = Object.FindFirstObjectByType<SideScrollCharacter>(FindObjectsInactive.Include);
                input = Object.FindFirstObjectByType<SideScrollInputReader>(FindObjectsInactive.Include);
            }
            if (player == null || input == null) return false;
            var caster = player.GetComponent<SpellCaster>();
            bool changed = false;
            if (caster == null)
            {
                caster = player.gameObject.AddComponent<SpellCaster>();
                changed = true;
            }
            var so = new SerializedObject(caster);
            changed |= SetRef(so, "_catalog", catalog);
            changed |= SetRef(so, "_config", config);
            so.ApplyModifiedPropertiesWithoutUndo();

            var voice = player.GetComponent<VoiceSpellInput>();
            if (voice == null) { voice = player.gameObject.AddComponent<VoiceSpellInput>(); changed = true; }
            var voiceSo = new SerializedObject(voice);
            changed |= SetRef(voiceSo, "_input", input);
            changed |= SetRef(voiceSo, "_caster", caster);
            voiceSo.ApplyModifiedPropertiesWithoutUndo();
            changed |= SpellPresentationSetup.Connect(player.gameObject, caster); // 시전 동작·지팡이 꺼내기·지팡이 빛 (B4)

            var hotkeys = player.GetComponent<HotkeySpellInput>(); // 스킬 방식 F1~F3 (B6)
            if (hotkeys == null) { hotkeys = player.gameObject.AddComponent<HotkeySpellInput>(); changed = true; }
            var hotkeySo = new SerializedObject(hotkeys);
            changed |= SetRef(hotkeySo, "_input", input);
            changed |= SetRef(hotkeySo, "_caster", caster);
            hotkeySo.ApplyModifiedPropertiesWithoutUndo();

            changed |= SpellDrawingSetup.Connect(player.gameObject, caster, input); // 마법진 그리기 C키·과외 입구 (마법진 C3)

            var logger = player.GetComponent<SpellAttemptLogger>(); // 시전 기록 (B7, 에디터·개발 빌드만)
            if (logger == null) { logger = player.gameObject.AddComponent<SpellAttemptLogger>(); changed = true; }
            var loggerSo = new SerializedObject(logger);
            changed |= SetRef(loggerSo, "_caster", caster);
            loggerSo.ApplyModifiedPropertiesWithoutUndo();

            var service = Object.FindFirstObjectByType<VoiceSpellService>(FindObjectsInactive.Include);
            if (service == null)
            {
                var go = new GameObject(ServiceObjectName);
                SceneManager.MoveGameObjectToScene(go, player.gameObject.scene);
                service = go.AddComponent<VoiceSpellService>();
                changed = true;
            }
            var serviceSo = new SerializedObject(service);
            changed |= SetRef(serviceSo, "_settings", AssetDatabase.LoadAssetAtPath<ScriptableObject>(SttSettingsPath));
            serviceSo.ApplyModifiedPropertiesWithoutUndo();
            if (changed) EditorSceneManager.MarkSceneDirty(player.gameObject.scene);
            return changed;
        }

        private static bool SetRef(SerializedObject so, string field, Object value)
        {
            var prop = so.FindProperty(field);
            if (prop.objectReferenceValue == value) return false;
            prop.objectReferenceValue = value;
            return true;
        }

        /// <summary>없는 에셋만 만든다. 이미 있으면 그대로 돌려준다.</summary>
        public static (SpellCatalog catalog, SpellConfig config) CreateDefaults()
        {
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/_Project/Data", "Spells");

            // 지속 시간은 게임 분 (방과후 1분 ≈ 0.875초, 밤 1분 ≈ 0.625초). 값은 DESIGN_VOICE_SPELL 2-5.
            var glow = GetOrCreate<SpellDefinition>("Spell_Glow", s => Fill(s, "spell_glow", "빛나라", SpellEffectKind.Glow,
                SpellTargetRule.Environment, minutes: 60f, endingSoon: 10f, magnitude: 2f, range: 6f, learnDay: 1));
            var slow = GetOrCreate<SpellDefinition>("Spell_Slow", s => Fill(s, "spell_slow", "느려져라", SpellEffectKind.Slow,
                SpellTargetRule.SlowableOnly, minutes: 10f, endingSoon: 2f, magnitude: 0.5f, range: 6f, learnDay: 2));
            var hide = GetOrCreate<SpellDefinition>("Spell_Hide", s => Fill(s, "spell_hide", "숨어라", SpellEffectKind.Hide,
                SpellTargetRule.Self, minutes: 30f, endingSoon: 6f, magnitude: 0.15f, range: 0f, learnDay: 4));

            // 스킬 HUD 설명·임시 글자 아이콘 (B6, 비어 있을 때만)
            FillSkillLook(glow, "주변을 환하게 비춘다.\n어두운 밤길이나 동굴에서 쓴다.", new Color(0.85f, 0.68f, 0.22f));
            FillSkillLook(slow, "가까이서 움직이는 것을 느리게 한다.\n낚시할 때 물고기가 천천히 움직인다.", new Color(0.3f, 0.52f, 0.85f));
            FillSkillLook(hide, "몸이 거의 보이지 않게 된다.\n들키고 싶지 않을 때 쓴다.", new Color(0.45f, 0.38f, 0.62f));
            FillSkillIcon(glow, "skill_icon_brighten");
            FillSkillIcon(slow, "skill_icon_slow");
            FillSkillIcon(hide, "skill_icon_hide");

            var duel = GetOrCreate<SpellAllowList>("Allow_Duel", a => FillAllow(a, "마법 대결", slow));
            var race = GetOrCreate<SpellAllowList>("Allow_Race", a => FillAllow(a, "지각 레이스"));
            var festival = GetOrCreate<SpellAllowList>("Allow_Festival", a => FillAllow(a, "불꽃 축제"));

            var config = GetOrCreate<SpellConfig>("SpellConfig", null);
            var catalog = GetOrCreate<SpellCatalog>("SpellCatalog", c =>
            {
                c.SetSpells(new[] { glow, slow, hide });
                c.SetAllowLists(new[] { duel, race, festival });
            });
            SpellDrawingSetup.EnsureFindSpell(catalog); // 마법진 주문 (마법진 C3, 없을 때만)
            SpellDrawingSetup.EnsureFireworkSpell(catalog);
            SpellDrawingSetup.EnsureCircleRules(catalog); // 불꽃 제한 시간 없음·보스전/축제 허용 목록 (마법진 C5)
            AssetDatabase.SaveAssets();
            return (catalog, config);
        }

        private static void Fill(SpellDefinition spell, string id, string name, SpellEffectKind kind, SpellTargetRule target,
            float minutes, float endingSoon, float magnitude, float range, int learnDay)
        {
            var so = new SerializedObject(spell);
            so.FindProperty("_id").stringValue = id;
            so.FindProperty("_displayName").stringValue = name;
            so.FindProperty("_phrase").stringValue = name;
            so.FindProperty("_inputKind").enumValueIndex = (int)SpellInputKind.Voice;
            so.FindProperty("_effectKind").enumValueIndex = (int)kind;
            so.FindProperty("_targetRule").enumValueIndex = (int)target;
            so.FindProperty("_durationMinutes").floatValue = minutes;
            so.FindProperty("_endingSoonMinutes").floatValue = endingSoon;
            so.FindProperty("_magnitude").floatValue = magnitude;
            so.FindProperty("_range").floatValue = range;
            so.FindProperty("_learnDay").intValue = learnDay;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void FillSkillLook(SpellDefinition spell, string description, Color color)
        {
            var so = new SerializedObject(spell);
            var text = so.FindProperty("_description");
            if (!string.IsNullOrEmpty(text.stringValue)) return;
            text.stringValue = description;
            so.FindProperty("_placeholderColor").colorValue = color;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(spell);
        }

        // 스킬 HUD 아이콘: Art/UI/skill_icons의 도트 그림을 스프라이트로 가져와 비어 있는 주문에만 넣는다.
        private const string SkillIconFolder = "Assets/_Project/Art/UI/skill_icons/";

        private static void FillSkillIcon(SpellDefinition spell, string fileName)
        {
            string path = SkillIconFolder + fileName + ".png";
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer)) return;
            if (importer.textureType != TextureImporterType.Sprite || importer.filterMode != FilterMode.Point)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.filterMode = FilterMode.Point;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            var so = new SerializedObject(spell);
            var icon = so.FindProperty("_icon");
            if (icon.objectReferenceValue != null) return;
            icon.objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(spell);
        }

        private static void FillAllow(SpellAllowList list, string name, params SpellDefinition[] spells)
        {
            var so = new SerializedObject(list);
            so.FindProperty("_displayName").stringValue = name;
            so.ApplyModifiedPropertiesWithoutUndo();
            list.SetAllowed(spells);
        }

        private static T GetOrCreate<T>(string name, System.Action<T> fill) where T : ScriptableObject
        {
            string path = $"{Folder}/{name}.asset";
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            fill?.Invoke(asset);
            EditorUtility.SetDirty(asset);
            return asset;
        }
    }
}
