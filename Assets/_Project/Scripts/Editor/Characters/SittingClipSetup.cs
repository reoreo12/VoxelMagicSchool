// 앉기 동작 준비 도구: UAL1(Quaternius, CC0) FBX를 Animations/UAL/에 잠시 넣고 메뉴를 누르면 Humanoid로 임포트해 앉기·앉아 있기·일어나기를
// Animations/Sitting/*.anim으로 뽑고(앉아 있기는 반복) 공용 Controller를 다시 만든다. 23MB FBX는 뽑은 뒤 지워도 되고 저장소에 넣지 않는다.
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace VoxelMagic.EditorTools
{
    public static class SittingClipSetup
    {
        public const string SourcePath = "Assets/_Project/Animations/UAL/UAL1_Standard.fbx";
        public const string ClipFolder = "Assets/_Project/Animations/Sitting";

        public const string SitDownName = "Sit Down";
        public const string SitIdleName = "Sit Idle";
        public const string StandUpName = "Stand Up";

        // FBX 안 클립 이름 (GroundSit 판을 받으면 여기만 바꾼다)
        private const string SourceSitDown = "Armature|Sitting_Enter";
        private const string SourceSitIdle = "Armature|Sitting_Idle_Loop";
        private const string SourceStandUp = "Armature|Sitting_Exit";

        [MenuItem("VoxelMagic/아바타/앉기 동작 클립 준비 (+ 공용 Controller 다시 만들기)")]
        public static void PrepareMenu()
        {
            var report = new List<string>();
            if (!Prepare(report)) return;
            report.AddRange(CharacterControllerBuilder.RebuildAll());
            Debug.Log("[앉기] 동작 클립 준비\n" + string.Join("\n", report));
        }

        public static bool Prepare(List<string> report)
        {
            var importer = AssetImporter.GetAtPath(SourcePath) as ModelImporter;
            if (importer == null)
            {
                Debug.LogError($"[앉기] 원본 FBX가 없습니다 (저장소에 넣지 않음): {SourcePath}\n이미 뽑아 둔 {ClipFolder}/*.anim은 그대로 씁니다.");
                return false;
            }
            if (importer.animationType != ModelImporterAnimationType.Human || importer.materialImportMode != ModelImporterMaterialImportMode.None)
            {
                importer.animationType = ModelImporterAnimationType.Human;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.SaveAndReimport();
            }

            var clips = AssetDatabase.LoadAllAssetsAtPath(SourcePath).OfType<AnimationClip>()
                .Where(c => !c.name.StartsWith("__preview__")).ToDictionary(c => c.name);
            Write(clips, SourceSitDown, SitDownName, false, report);
            Write(clips, SourceSitIdle, SitIdleName, true, report);
            Write(clips, SourceStandUp, StandUpName, false, report);
            AssetDatabase.SaveAssets();
            return true;
        }

        private static void Write(Dictionary<string, AnimationClip> clips, string source, string name, bool loop, List<string> report)
        {
            if (!clips.TryGetValue(source, out var clip))
            {
                report.Add($"{source}: FBX에 없음");
                return;
            }
            var written = ActionClipTools.WriteClip(clip, $"{ClipFolder}/{name}.anim", reverse: false);
            var settings = AnimationUtility.GetAnimationClipSettings(written);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(written, settings);
            EditorUtility.SetDirty(written);
            report.Add($"→ {AssetDatabase.GetAssetPath(written)} ({written.length:0.00}초, 반복={loop})");
        }
    }
}
