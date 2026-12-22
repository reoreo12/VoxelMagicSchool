// 프로토타입 예시 데이터(지팡이, 물고기, 작물 기본 도형 프리팹) ScriptableObject를 만든다. 이미 있는 에셋은 건드리지 않는다.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using VoxelMagic.Core;

namespace VoxelMagic.EditorTools
{
    public static class PrototypeDataBuilder
    {
        private const string Root = "Assets/_Project/Data";

        public sealed class Result
        {
            public ToolDefinition Wand;
            public List<RequestDefinition> Requests = new List<RequestDefinition>();
        }

        [MenuItem("VoxelMagic/예시 데이터 만들기")]
        private static void CreateFromMenu() => CreateAll();

        public static Result CreateAll()
        {
            var wand = Item<ToolDefinition>("Items/Tool_Wand", "wand", "지팡이", "물도 주고 낚싯줄도 내리는 만능 지팡이.",
                new Color(0.55f, 0.35f, 0.2f), 1,
                "지팡이로 물도 주고 낚시도 한다고? …그게 원래 용도야. 주문은 덤이지.");

            // 옛 무·대파·호박 작물과 그 의뢰 3개는 모델이 없어 2026-12-22 삭제. 작물 데이터는 정식 씨앗(검은 무·벼·괴물 고구마)을 쓴다.
            EnsureCropPrefabs();

            var crucian = Fish("Crucian", "crucian", "붕어", "연못 어디에나 있는 평범한 붕어.", new Color(0.75f, 0.65f, 0.35f),
                10f, 25f, 0.45f, 1.2f, 2.2f, 0f, 2f,
                "붕어는 기억력이 3초라서 저주가 안 걸려. 부러운 녀석.");
            var catfish = Fish("Catfish", "catfish", "메기", "수염이 마력을 감지한다는 소문이 있다.", new Color(0.35f, 0.3f, 0.25f),
                30f, 60f, 0.7f, 0.7f, 1.5f, 0.15f, 3f,
                "메기 수염은 마력을 감지해. 시험 감독관들이 몰래 기른다는 소문이 있지.");
            var result = new Result { Wand = wand };
            FillPondFish(new[] { crucian, catfish }, new[] { 60f, 30f });
            AssetDatabase.SaveAssets();
            return result;
        }

        // ── 종류별 생성 ──────────────────────────────────────

        private static FishDefinition Fish(string key, string id, string name, string description, Color color,
            float minCm, float maxCm, float speed, float retargetMin, float retargetMax, float dartChance, float dartMultiplier,
            string note)
        {
            var asset = Item<FishDefinition>($"Fish/Fish_{key}", id, name, description, color, 99, note, out bool created);
            if (created)
                Edit(asset, so =>
                {
                    SetRange(so, "_sizeRangeCm", minCm, maxCm);
                    so.FindProperty("_moveSpeed").floatValue = speed;
                    SetRange(so, "_retargetIntervalSeconds", retargetMin, retargetMax);
                    so.FindProperty("_dartChance").floatValue = dartChance;
                    so.FindProperty("_dartSpeedMultiplier").floatValue = dartMultiplier;
                });
            return asset;
        }

        private static void FillPondFish(FishDefinition[] fish, float[] weights)
        {
            var config = AssetDatabase.LoadAssetAtPath<FishingConfig>($"{Root}/Config/FishingConfig.asset");
            if (config == null || config.PondFish.Count > 0) return;
            Edit(config, so =>
            {
                var list = so.FindProperty("_pondFish");
                list.arraySize = fish.Length;
                for (int i = 0; i < fish.Length; i++)
                {
                    var element = list.GetArrayElementAtIndex(i);
                    element.FindPropertyRelative("_fish").objectReferenceValue = fish[i];
                    element.FindPropertyRelative("_weight").floatValue = weights[i];
                }
            });
        }

        // ── 작물 모양 프리팹 (기본 도형) ─────────────────────

        private const string CropFolder = "Assets/_Project/Prefabs/Crops";

        // 공용 새싹·옛 다 자란 모양 프리팹(기본 도형). 정식 씨앗이 FBX 모델로 바뀌기 전까지 쓴다.
        private static void EnsureCropPrefabs()
        {
            if (!AssetDatabase.IsValidFolder(CropFolder)) AssetDatabase.CreateFolder("Assets/_Project/Prefabs", "Crops");

            CropPrefab("Crop_Sprout", root =>
            {
                var green = PrototypeSceneBuilder.Mat("Sprout", new Color(0.45f, 0.85f, 0.35f));
                PrototypeSceneBuilder.Prim(PrimitiveType.Cube, "Stem", root, new Vector3(0f, 0.25f, 0f), new Vector3(0.1f, 0.3f, 0.1f), green);
                PrototypeSceneBuilder.Prim(PrimitiveType.Cube, "Leaf", root, new Vector3(0f, 0.4f, 0f), new Vector3(0.45f, 0.08f, 0.2f), green);
            });
            var leaf = PrototypeSceneBuilder.Mat("CropLeaf", new Color(0.3f, 0.7f, 0.25f));

            CropPrefab("Crop_Radish", root =>
            {
                PrototypeSceneBuilder.Prim(PrimitiveType.Cylinder, "Root", root, new Vector3(0f, 0.3f, 0f), new Vector3(0.5f, 0.25f, 0.5f),
                    PrototypeSceneBuilder.Mat("Radish", new Color(0.97f, 0.97f, 0.95f)));
                PrototypeSceneBuilder.Prim(PrimitiveType.Cube, "Leaves", root, new Vector3(0f, 0.75f, 0f), new Vector3(0.45f, 0.4f, 0.45f), leaf);
            });
            CropPrefab("Crop_GreenOnion", root =>
            {
                var white = PrototypeSceneBuilder.Mat("OnionWhite", new Color(0.95f, 0.97f, 0.9f));
                var green = PrototypeSceneBuilder.Mat("OnionGreen", new Color(0.35f, 0.75f, 0.3f));
                foreach (float z in new[] { -0.5f, 0.5f })
                {
                    PrototypeSceneBuilder.Prim(PrimitiveType.Cylinder, "White", root, new Vector3(0f, 0.35f, z), new Vector3(0.28f, 0.25f, 0.28f), white);
                    PrototypeSceneBuilder.Prim(PrimitiveType.Cylinder, "Green", root, new Vector3(0f, 1.05f, z), new Vector3(0.24f, 0.5f, 0.24f), green);
                }
            });
            CropPrefab("Crop_Pumpkin", root =>
            {
                PrototypeSceneBuilder.Prim(PrimitiveType.Sphere, "Body", root, new Vector3(0f, 0.6f, 0f), new Vector3(1.3f, 1f, 1.3f),
                    PrototypeSceneBuilder.Mat("Pumpkin", new Color(1f, 0.55f, 0.1f)));
                PrototypeSceneBuilder.Prim(PrimitiveType.Cube, "Stem", root, new Vector3(0f, 1.2f, 0f), new Vector3(0.12f, 0.25f, 0.12f), leaf);
            });
        }

        private static GameObject CropPrefab(string name, System.Action<Transform> build)
        {
            string path = $"{CropFolder}/{name}.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;

            var root = new GameObject(name);
            build(root.transform);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        // ── 도우미 ───────────────────────────────────────────

        private static T Item<T>(string relativePath, string id, string name, string description, Color color, int maxStack,
            string note) where T : ItemDefinition
            => Item<T>(relativePath, id, name, description, color, maxStack, note, out _);

        private static T Item<T>(string relativePath, string id, string name, string description, Color color, int maxStack,
            string note, out bool created) where T : ItemDefinition
        {
            string path = $"{Root}/{relativePath}.asset";
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            created = asset == null;
            if (!created) return asset;

            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            Edit(asset, so =>
            {
                so.FindProperty("_id").stringValue = id;
                so.FindProperty("_displayName").stringValue = name;
                so.FindProperty("_description").stringValue = description;
                so.FindProperty("_iconColor").colorValue = color;
                so.FindProperty("_maxStack").intValue = maxStack;
                so.FindProperty("_creatureNote").stringValue = note ?? string.Empty;
            });
            return asset;
        }

        private static void Edit(Object asset, System.Action<SerializedObject> change)
        {
            var so = new SerializedObject(asset);
            change(so);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
        }

        private static void SetRange(SerializedObject so, string field, float min, float max)
        {
            var range = so.FindProperty(field);
            range.FindPropertyRelative("_min").floatValue = min;
            range.FindPropertyRelative("_max").floatValue = max;
        }
    }
}
