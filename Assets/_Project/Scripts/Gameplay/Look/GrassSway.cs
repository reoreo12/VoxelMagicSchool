// 풀 흔들림 담당 (DESIGN_LOOKDEV 5-5): 시작할 때 풀·화초 렌더러에만 흔들림 키워드를 켠 LitDither 머티리얼 복사본을 끼우고, 흔들림 값을 전역으로 넣는다.
// 풀이 다른 소품과 머티리얼(M_Voxel)을 함께 써서 에셋은 그대로 두고 실행 중에만 바꾼다. 시간은 여기서 끊어 넣어 톡톡 움직인다.
using System.Collections.Generic;
using UnityEngine;
using VoxelMagic.Core;

namespace VoxelMagic.Gameplay
{
    [RequireComponent(typeof(LookRig))]
    public sealed class GrassSway : MonoBehaviour
    {
        private const string Keyword = "_GRASS_SWAY";
        private static readonly int SwayId = Shader.PropertyToID("_VMGrassSway");
        private static readonly int Sway2Id = Shader.PropertyToID("_VMGrassSway2");

        private readonly Dictionary<Material, Material> _copies = new Dictionary<Material, Material>();
        private LookRig _rig;

        /// <summary>흔들림 머티리얼을 끼운 렌더러 수 (확인용).</summary>
        public int RendererCount { get; private set; }

        private void Awake() => _rig = GetComponent<LookRig>();

        private void Start()
        {
            var config = _rig.Config;
            if (config == null || config.LitDitherShader == null || config.GrassSwayPrefixes == null) return;
            foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                if (!MatchesAncestor(r.transform, config.GrassSwayPrefixes)) continue;
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    var copy = SwayCopy(mats[i], config.LitDitherShader);
                    if (copy != mats[i]) { mats[i] = copy; changed = true; }
                }
                if (!changed) continue;
                r.sharedMaterials = mats;
                RendererCount++;
            }
        }

        private void OnDisable() => Shader.SetGlobalVector(SwayId, Vector4.zero);

        private void OnDestroy()
        {
            foreach (var copy in _copies.Values) if (copy != null) Destroy(copy);
        }

        private void Update()
        {
            var config = _rig.Config;
            bool on = config != null && _rig.Settings.GrassSway && _rig.Kind != LookSceneKind.Corridor2D;
            if (!on)
            {
                Shader.SetGlobalVector(SwayId, Vector4.zero);
                return;
            }
            float fps = Mathf.Max(1, config.GrassSwayFps);
            float time = Mathf.Floor(Time.time * fps) / fps;
            Shader.SetGlobalVector(SwayId, new Vector4(config.GrassSwayAmount, config.GrassSwayStep, time * config.GrassSwaySpeed, config.GrassSwayWaveLength));
            Shader.SetGlobalVector(Sway2Id, new Vector4(config.GrassSwayHeight, 0f, 0f, 0f));
        }

        // 원래 머티리얼의 값을 그대로 두고 셰이더만 LitDither + 흔들림 키워드 (URP Lit만)
        private Material SwayCopy(Material source, Shader shader)
        {
            if (source == null || source.shader.name != "Universal Render Pipeline/Lit") return source;
            if (_copies.TryGetValue(source, out var copy)) return copy;
            copy = new Material(source) { name = source.name + " (Sway)", shader = shader };
            copy.EnableKeyword(Keyword);
            _copies[source] = copy;
            return copy;
        }

        private static bool MatchesAncestor(Transform t, string[] prefixes)
        {
            for (var current = t; current != null; current = current.parent)
                foreach (var prefix in prefixes)
                    if (!string.IsNullOrEmpty(prefix) && current.name.StartsWith(prefix)) return true;
            return false;
        }
    }
}
