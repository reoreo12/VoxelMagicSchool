// 불꽃 시전 동작 준비 도구: ClipImportPlan(동작 클립 표)에 Lite Magic Pack의 "Standing 1H Cast Spell 01" 줄을 처음 한 번 넣고
// (전체 한 구간, 손이 꼭대기에 닿는 순간 CircleRelease 이벤트), 그 파일만 Humanoid로 다시 임포트한 뒤 공용 Controller를 다시 만든다.
// 처음 넣은 뒤 이벤트 위치·구간은 표 에셋(Data/Avatars/ClipImportPlan)에서 고친다 (DESIGN_SPELL_DRAWING 9-11-2).
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using VoxelMagic.Gameplay;

namespace VoxelMagic.EditorTools
{
    public static class FireworkClipSetup
    {
        public const string FilePath = "Assets/_Project/Animations/Magic/Lite Magic Pack/Standing 1H Cast Spell 01.fbx";

        // 첫 값 (69프레임 클립, 기획 6-3): 22프레임에 오른손이 머리 위 꼭대기 (0 = 처음, 1 = 끝)
        private const int ReleaseFrame = 22;
        private const int TotalFrames = 69;

        [MenuItem("VoxelMagic/주문/불꽃 동작 클립 준비 (+ 공용 Controller 다시 만들기)")]
        public static void PrepareMenu()
        {
            var file = AssetDatabase.LoadAssetAtPath<GameObject>(FilePath);
            if (file == null)
            {
                Debug.LogError($"[불꽃] 동작 파일이 없습니다: {FilePath}");
                return;
            }
            var plan = ActionClipTools.GetOrCreatePlan();
            bool added = plan.AddSourceIfMissing(new ClipImportPlan.Source(file,
                new ClipImportPlan.Segment(SpellClipNames.FireworkCast, 0, -1, false, false,
                    new ClipImportPlan.EventMark(CharacterAnimationEvents.CircleRelease, ReleaseFrame / (float)TotalFrames))));
            if (added) EditorUtility.SetDirty(plan);
            var source = plan.Sources.First(s => s.File == file);

            var report = new List<string>();
            ActionClipTools.PrepareSource(source, report);
            AssetDatabase.SaveAssets();
            report.AddRange(CharacterControllerBuilder.RebuildAll());
            Debug.Log("[불꽃] 동작 클립 준비" + (added ? " (표에 줄 추가)" : "") + "\n" + string.Join("\n", report));
        }
    }
}
