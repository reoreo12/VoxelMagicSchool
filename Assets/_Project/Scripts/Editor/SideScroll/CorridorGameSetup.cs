// 복도 씬에 다른 씬과 같은 게임 시스템을 붙이는 에디터 도구: GameBootstrap(설정은 FarmPond 것을 복사)·UI_Root·주문 시전·음성 엔진.
// 옛 복도 HUD(조작법·상태·도트/카메라/밤 패널)는 지운다 — 조작법은 UI_Root, 패널은 치트 "복도" 탭. 여러 번 실행해도 결과가 같다.
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using VoxelMagic.Core;
using VoxelMagic.Gameplay;
using VoxelMagic.UI;

namespace VoxelMagic.EditorTools
{
    public static class CorridorGameSetup
    {
        private const string SourceScenePath = "Assets/_Project/Scenes/FarmPond.unity"; // 부트스트랩 설정을 복사해 올 씬 (정의 목록까지 채워진 곳)
        private const string UiRootPath = "Assets/_Project/Prefabs/UI/UI_Root.prefab";
        private static readonly string[] OldHudNames = { "ControlsHint", "StateLabel", "PixelPanel", "CameraFollowPanel", "NightTogglePanel" };

        [MenuItem("VoxelMagic/복도/게임 시스템 연결 (부트스트랩·UI·주문)")]
        private static void ConnectFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene(CorridorSceneBuilder.ScenePath, OpenSceneMode.Single);
            Connect();
            EditorSceneManager.SaveScene(scene);
        }

        /// <summary>지금 열린 복도 씬에 연결한다 (저장은 부르는 쪽).</summary>
        public static void Connect()
        {
            var scene = SceneManager.GetActiveScene();
            var corridorBoot = Object.FindFirstObjectByType<CorridorBootstrap>(FindObjectsInactive.Include);
            var input = Object.FindFirstObjectByType<SideScrollInputReader>(FindObjectsInactive.Include);
            var character = Object.FindFirstObjectByType<SideScrollCharacter>(FindObjectsInactive.Include);
            if (corridorBoot == null || input == null || character == null)
            {
                Debug.LogError("[복도] CorridorBootstrap·SideScrollInputReader·SideScrollCharacter를 찾지 못했습니다. 복도 씬을 열고 실행하세요.");
                return;
            }

            RemoveOldHud();
            var camera = Camera.main;
            if (camera != null && camera.GetComponent<PixelRenderView>() != null && camera.GetComponent<PixelRenderLink>() == null)
                camera.gameObject.AddComponent<PixelRenderLink>();
            // 카메라도 복도 컨텍스트를 받아야 도트 렌더링 상태가 적용된다.
            if (camera != null) AddBindRoot(corridorBoot, camera.gameObject);

            var uiRoot = FindUiRoot(scene) ?? (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(UiRootPath), scene);
            var hint = EnsureHint();
            if (hint != null)
            {
                var hintSo = new SerializedObject(hint);
                hintSo.FindProperty("_sceneText").stringValue = SideScrollTexts.ControlsHint;
                hintSo.ApplyModifiedPropertiesWithoutUndo();
            }

            var game = corridorBoot.GetComponent<GameBootstrap>();
            if (game == null)
            {
                game = corridorBoot.gameObject.AddComponent<GameBootstrap>();
                CopyBootstrapSettings(game);
            }
            game.SetRef("_playerInteractor", null);
            if (new SerializedObject(game).FindProperty("_catalog").objectReferenceValue == null)
                game.SetRef("_catalog", FindFirstAsset<DefinitionCatalog>()); // 저장 ID → 에셋 표가 비면 저장된 아이템을 못 되찾음
            game.SetRefList("_bindRoots", new List<Object> { uiRoot, character.gameObject, input.gameObject });

            var (catalog, config) = SpellSetupTools.CreateDefaults();
            SpellSetupTools.Connect(catalog, config);
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("[복도] 게임 시스템 연결 완료 (GameBootstrap·UI_Root·주문 시전·음성 엔진)");
        }

        // 조작법(왼쪽 아래)은 다른 씬처럼 UI_Root 밖, 복도 자체 HUD Canvas에 둔다 (PrototypeSceneBuilder와 같은 모양).
        private static ControlsHintView EnsureHint()
        {
            var existing = Object.FindFirstObjectByType<ControlsHintView>(FindObjectsInactive.Include);
            if (existing != null) return existing;
            var canvas = GameObject.Find("HUD Canvas");
            if (canvas == null) return null;
            var go = new GameObject("ControlsHint", typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(canvas.transform, false);
            go.transform.SetSiblingIndex(1); // 도트 렌더링 출력(맨 뒤) 바로 위
            var text = go.GetComponent<TextMeshProUGUI>();
            text.font = KoreanFontAssetBuilder.GetOrCreate(); // 글자보다 폰트를 먼저 (기본 폰트로 한글을 그리면 폴백 파일이 바뀜)
            text.fontSize = 22;
            text.alignment = TextAlignmentOptions.BottomLeft;
            text.color = Color.white;
            text.raycastTarget = false;
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
            rect.anchoredPosition = new Vector2(24f, 24f);
            rect.sizeDelta = new Vector2(460f, 220f);
            go.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.6f);
            var view = go.AddComponent<ControlsHintView>();
            view.SetRef("_text", text);
            return view;
        }

        private static T FindFirstAsset<T>() where T : Object
        {
            var guids = AssetDatabase.FindAssets("t:" + typeof(T).Name);
            return guids.Length > 0 ? AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guids[0])) : null;
        }

        private static void RemoveOldHud()
        {
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                if (root.name != "HUD Canvas") continue;
                foreach (var name in OldHudNames)
                {
                    var child = root.transform.Find(name);
                    if (child != null) Object.DestroyImmediate(child.gameObject);
                }
            }
        }

        private static GameObject FindUiRoot(Scene scene)
        {
            foreach (var root in scene.GetRootGameObjects())
                if (PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(root) == UiRootPath) return root;
            return null;
        }

        private static void AddBindRoot(CorridorBootstrap boot, GameObject root)
        {
            var so = new SerializedObject(boot);
            var list = so.FindProperty("_bindRoots");
            for (int i = 0; i < list.arraySize; i++)
                if (list.GetArrayElementAtIndex(i).objectReferenceValue == root) return;
            list.InsertArrayElementAtIndex(list.arraySize);
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = root;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // 설정·데이터·저장 칸(에셋 참조)은 다른 씬의 부트스트랩과 같게 한다. 씬 안 참조(연결 칸)는 부르는 쪽이 다시 채운다.
        private static void CopyBootstrapSettings(GameBootstrap target)
        {
            var active = SceneManager.GetActiveScene();
            var source = EditorSceneManager.OpenScene(SourceScenePath, OpenSceneMode.Additive);
            try
            {
                GameBootstrap from = null;
                foreach (var root in source.GetRootGameObjects())
                {
                    from = root.GetComponentInChildren<GameBootstrap>(true);
                    if (from != null) break;
                }
                if (from == null) Debug.LogWarning($"[복도] {SourceScenePath}에서 GameBootstrap을 찾지 못해 설정을 비워 둡니다.");
                else EditorUtility.CopySerialized(from, target);
            }
            finally
            {
                EditorSceneManager.CloseScene(source, true);
                SceneManager.SetActiveScene(active);
            }
        }
    }
}
