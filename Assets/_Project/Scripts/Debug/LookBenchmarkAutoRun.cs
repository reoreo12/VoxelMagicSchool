// 개발 빌드 최종 측정 (DESIGN_LOOKDEV 8장): 실행 인자 -lookbench가 있으면 기준 씬을 차례로 열어 LookBenchmark를 돌리고 끝나면 종료한다.
// -lookbench-noreflect를 함께 주면 물 반사만 끄고 연못 씬만 잰다 (반사 비용 비교). VSync·프레임 제한은 실행 중에만 끈다. 결과는 persistentDataPath/perf_log.md.
#if DEVELOPMENT_BUILD && !UNITY_EDITOR
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using VoxelMagic.Core;

namespace VoxelMagic.DebugTools
{
    public sealed class LookBenchmarkAutoRun : MonoBehaviour
    {
        private const string Arg = "-lookbench";
        private const string NoReflectArg = "-lookbench-noreflect";
        private static readonly string[] Scenes = { "FarmPond", "BackMountain" };
        private const int SettleFrames = 120;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), Arg) < 0) return;
            var go = new GameObject("[Debug] LookBenchmarkAutoRun");
            DontDestroyOnLoad(go);
            go.AddComponent<LookBenchmarkAutoRun>();
        }

        private IEnumerator Start()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            LookSettings.Shared.SetAllEffects(true);
            bool noReflect = Array.IndexOf(Environment.GetCommandLineArgs(), NoReflectArg) >= 0;
            if (noReflect) LookSettings.Shared.WaterReflection = false;
            string stage = noReflect ? "최종 비교: 물 반사 끔 (개발 빌드)" : "최종 (개발 빌드)";
            var bench = gameObject.AddComponent<LookBenchmark>();
            bench.ShowCorner = true;

            foreach (string scene in noReflect ? new[] { "FarmPond" } : Scenes)
            {
                SceneManager.LoadScene(scene);
                for (int i = 0; i < SettleFrames; i++) yield return null;
                foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) canvas.enabled = false;
                bench.Begin(stage);
                while (bench.IsRunning) yield return null;
            }

            Debug.Log("[Look] 빌드 측정 끝");
            Application.Quit();
        }
    }
}
#endif
