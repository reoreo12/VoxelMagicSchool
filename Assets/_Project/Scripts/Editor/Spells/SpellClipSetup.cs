// 주문 시전 동작 준비 도구: ClipImportPlan(동작 클립 표)에 Lite Magic Pack의 1H 시전 파일 줄을 처음 한 번 넣고(당기기·유지·뻗기 구간, 뻗는 순간 이벤트),
// 표대로 클립을 자른 뒤 공용 Controller를 다시 만든다. 처음 넣은 뒤 구간 값은 표 에셋(Data/Avatars/ClipImportPlan)에서 고친다 (DESIGN_VOICE_SPELL 9-13).
using UnityEditor;
using UnityEngine;
using VoxelMagic.Gameplay;

namespace VoxelMagic.EditorTools
{
    /// <summary>주문 동작 클립 이름 (ClipImportPlan 구간 이름 = AvatarSetup 칸을 채우는 이름 규칙).</summary>
    public static class SpellClipNames
    {
        public const string Raise = "Spell Raise";
        public const string Hold = "Spell Hold";
        public const string Release = "Spell Release";
        /// <summary>마법진 내리찍기·일어나기 (Animations/Magic/Circle/*.anim, CircleClipSetup이 만듦)</summary>
        public const string CircleCast = "Circle Cast";
        public const string CircleRise = "Circle Rise";
        /// <summary>불꽃 손 뻗기 (Lite Magic Pack/Standing 1H Cast Spell 01.fbx 안의 클립, FireworkClipSetup이 자름)</summary>
        public const string FireworkCast = "Firework Cast";
    }

    public static class SpellClipSetup
    {
        public const string CastFilePath = "Assets/_Project/Animations/Magic/Lite Magic Pack/Standing 1H Magic Attack 01.fbx";

        // 첫 값 (69프레임 클립 측정, 2026-12-15): 0~14 손을 뒤로 당김, 14~17 당긴 자세, 17~끝 앞으로 뻗고 돌아옴(27프레임에 다 뻗음).
        private const int RaiseEnd = 14;
        private const int HoldEnd = 17;
        private const float ReleaseEventTime = 10f / 52f; // (27 - 17) / (69 - 17)

        [MenuItem("VoxelMagic/주문/시전 동작 클립 준비 (+ 공용 Controller 다시 만들기)")]
        public static void PrepareMenu()
        {
            var file = AssetDatabase.LoadAssetAtPath<GameObject>(CastFilePath);
            if (file == null)
            {
                Debug.LogError($"[주문] 시전 동작 파일이 없습니다: {CastFilePath}");
                return;
            }
            var plan = ActionClipTools.GetOrCreatePlan();
            bool added = plan.AddSourceIfMissing(new ClipImportPlan.Source(file,
                new ClipImportPlan.Segment(SpellClipNames.Raise, 0, RaiseEnd, false, true),
                new ClipImportPlan.Segment(SpellClipNames.Hold, RaiseEnd, HoldEnd, true, false),
                new ClipImportPlan.Segment(SpellClipNames.Release, HoldEnd, -1, false, false,
                    new ClipImportPlan.EventMark(CharacterAnimationEvents.SpellRelease, ReleaseEventTime))));
            if (added) EditorUtility.SetDirty(plan);
            var clipReport = ActionClipTools.Prepare(plan);
            var controllerReport = CharacterControllerBuilder.RebuildAll();
            Debug.Log("[주문] 시전 동작 준비" + (added ? " (표에 1H 시전 줄 추가)" : "") + "\n" +
                      string.Join("\n", clipReport) + "\n" + string.Join("\n", controllerReport));
        }
    }
}
