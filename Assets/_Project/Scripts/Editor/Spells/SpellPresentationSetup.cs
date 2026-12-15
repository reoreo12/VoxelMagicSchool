// 주문 시전 연출 연결 도구: 연출 설정(SpellPresentationConfig)·지팡이 끝 빛(WandGlow, 점광원 + 도트 빛 그림)을 없을 때만 만들고,
// 플레이어(3D·복도)에 SpellCastPresenter·클립 이벤트 받는 부품을 붙인다. 복도 캐릭터에는 지팡이를 들 수 있게 소켓·장착 부품도 붙인다.
using UnityEditor;
using UnityEngine;
using VoxelMagic.Core;
using VoxelMagic.Gameplay;

namespace VoxelMagic.EditorTools
{
    public static class SpellPresentationSetup
    {
        public const string ConfigPath = SpellSetupTools.Folder + "/SpellPresentationConfig.asset";
        private const string WandItemPath = "Assets/_Project/Data/Items/Tool_Wand.asset";
        private const string GlowTexturePath = "Assets/_Project/Art/Spells/wand_glow.png";
        private const string GlowMaterialPath = "Assets/_Project/Art/Materials/WandGlow.mat";
        private const string AdditiveShader = "VoxelMagic/Sprite Additive";
        private const int GlowTextureSize = 16;
        private const string GlowObjectName = "Glow";

        /// <summary>연출 부품을 붙이고 연결한다. 바꿨으면 true.</summary>
        public static bool Connect(GameObject player, SpellCaster caster)
        {
            var config = EnsureConfig();
            EnsureWandGlow();

            var avatarView = player.GetComponent<PlayerAvatarAnimator>();
            var animator = avatarView != null
                ? new SerializedObject(avatarView).FindProperty("_animator").objectReferenceValue as Animator
                : player.GetComponentInChildren<Animator>(true);
            if (animator == null)
            {
                Debug.LogWarning($"[주문] '{player.name}'에서 Animator를 찾지 못해 시전 연출을 붙이지 않았습니다.", player);
                return false;
            }
            bool changed = false;
            var events = GetOrAdd<CharacterAnimationEvents>(animator.gameObject, ref changed);
            var equipment = player.GetComponent<CharacterEquipment>();
            if (equipment == null) equipment = AddEquipment(player, animator, ref changed); // 복도 캐릭터

            var presenter = GetOrAdd<SpellCastPresenter>(player, ref changed);
            var so = new SerializedObject(presenter);
            changed |= Set(so, "_caster", caster);
            changed |= Set(so, "_animator", animator);
            changed |= Set(so, "_events", events);
            changed |= Set(so, "_equipment", equipment);
            changed |= Set(so, "_actionConfig", CharacterControllerBuilder.GetOrCreateActionConfig());
            changed |= Set(so, "_config", config);
            so.ApplyModifiedPropertiesWithoutUndo();
            return changed;
        }

        // 복도 캐릭터는 들고 다니는 물건이 없어 소켓·장착 부품이 없다. 3D 플레이어와 같은 부품을 붙인다 (인벤토리 연결은 없음).
        private static CharacterEquipment AddEquipment(GameObject player, Animator animator, ref bool changed)
        {
            var source = GetOrAdd<HumanoidSocketSource>(animator.gameObject, ref changed);
            var host = GetOrAdd<SocketHost>(player, ref changed);
            var hostSo = new SerializedObject(host);
            if (hostSo.FindProperty("_profile").objectReferenceValue == null)
                hostSo.FindProperty("_profile").objectReferenceValue = CharacterSocketSetup.FindProfileFor(animator.gameObject);
            hostSo.FindProperty("_source").objectReferenceValue = source;
            hostSo.ApplyModifiedPropertiesWithoutUndo();
            var equipment = GetOrAdd<CharacterEquipment>(player, ref changed);
            var equipSo = new SerializedObject(equipment);
            equipSo.FindProperty("_sockets").objectReferenceValue = host;
            equipSo.ApplyModifiedPropertiesWithoutUndo();
            return equipment;
        }

        public static SpellPresentationConfig EnsureConfig()
        {
            var config = AssetDatabase.LoadAssetAtPath<SpellPresentationConfig>(ConfigPath);
            if (config != null) return config;
            config = ScriptableObject.CreateInstance<SpellPresentationConfig>();
            AssetDatabase.CreateAsset(config, ConfigPath);
            var so = new SerializedObject(config);
            so.FindProperty("_wand").objectReferenceValue = AssetDatabase.LoadAssetAtPath<ToolDefinition>(WandItemPath);
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            return config;
        }

        /// <summary>임시 지팡이 프리팹 끝(Tip)에 빛(점광원 + 빛 그림)과 WandGlow를 없을 때만 붙인다.</summary>
        public static void EnsureWandGlow()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterSocketSetup.WandPrefabPath);
            if (prefab == null || prefab.GetComponentInChildren<WandGlow>(true) != null) return;
            var sprite = EnsureGlowSprite();
            var material = EnsureGlowMaterial();

            var root = PrefabUtility.LoadPrefabContents(CharacterSocketSetup.WandPrefabPath);
            try
            {
                var wand = root.GetComponent<WandAttachment>();
                var tip = wand != null && wand.Tip != null ? wand.Tip : root.transform;
                var glowGo = new GameObject(GlowObjectName);
                glowGo.transform.SetParent(tip, false);
                var light = glowGo.AddComponent<Light>();
                light.type = LightType.Point;
                light.shadows = LightShadows.None;
                light.enabled = false;
                var haloGo = new GameObject("Halo");
                haloGo.transform.SetParent(glowGo.transform, false);
                var halo = haloGo.AddComponent<SpriteRenderer>();
                halo.sprite = sprite;
                halo.sharedMaterial = material;
                halo.enabled = false;
                halo.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                glowGo.AddComponent<WandGlow>().SetRef("_light", light).SetRef("_halo", halo);
                PrefabUtility.SaveAsPrefabAsset(root, CharacterSocketSetup.WandPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // 가운데가 밝고 가장자리로 갈수록 계단처럼 흐려지는 16×16 도트 원.
        private static Sprite EnsureGlowSprite()
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(GlowTexturePath);
            if (sprite != null) return sprite;
            string folder = System.IO.Path.GetDirectoryName(GlowTexturePath).Replace('\\', '/');
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/_Project/Art", "Spells");
            var texture = new Texture2D(GlowTextureSize, GlowTextureSize, TextureFormat.RGBA32, false);
            float center = (GlowTextureSize - 1) / 2f;
            for (int y = 0; y < GlowTextureSize; y++)
            for (int x = 0; x < GlowTextureSize; x++)
            {
                float d = Mathf.Sqrt((x - center) * (x - center) + (y - center) * (y - center)) / (GlowTextureSize / 2f);
                float a = Mathf.Floor(Mathf.Clamp01(1f - d) * 4f) / 4f; // 4단계 계단
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            System.IO.File.WriteAllBytes(GlowTexturePath, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(GlowTexturePath);
            var importer = (TextureImporter)AssetImporter.GetAtPath(GlowTexturePath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spritePixelsPerUnit = GlowTextureSize;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(GlowTexturePath);
        }

        private static Material EnsureGlowMaterial()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(GlowMaterialPath);
            if (material != null) return material;
            var shader = Shader.Find(AdditiveShader);
            if (shader == null) Debug.LogWarning($"[주문] 셰이더 {AdditiveShader}를 찾지 못했습니다.");
            material = new Material(shader != null ? shader : Shader.Find("Sprites/Default")) { name = "WandGlow" };
            AssetDatabase.CreateAsset(material, GlowMaterialPath);
            return material;
        }

        private static T GetOrAdd<T>(GameObject target, ref bool changed) where T : Component
        {
            var existing = target.GetComponent<T>();
            if (existing != null) return existing;
            changed = true;
            return target.AddComponent<T>();
        }

        private static bool Set(SerializedObject so, string field, Object value)
        {
            var property = so.FindProperty(field);
            if (property.objectReferenceValue == value) return false;
            property.objectReferenceValue = value;
            return true;
        }
    }
}
