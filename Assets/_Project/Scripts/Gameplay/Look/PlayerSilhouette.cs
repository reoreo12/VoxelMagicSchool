// 가려짐 B (DESIGN_LOOKDEV 5-2): 플레이어가 물체 뒤에 가려지면 가려진 부분만 물체 위로 도트 실루엣을 그린다.
// 렌더러 설정(PC_Renderer)을 바꾸지 않고, B인 동안 플레이어 렌더러 끝에 머티리얼 두 개(보이는 곳 표시 → 가려진 곳 도트)를 덧붙였다가 끄면 뗀다.
using System.Collections.Generic;
using UnityEngine;
using VoxelMagic.Core;

namespace VoxelMagic.Gameplay
{
    [RequireComponent(typeof(LookRig))]
    public sealed class PlayerSilhouette : MonoBehaviour
    {
        private static readonly int ColorId = Shader.PropertyToID("_VMSilhouetteColor");
        private static readonly int DotSizeId = Shader.PropertyToID("_VMSilhouetteDotSize");
        private const float RefreshSeconds = 1f; // 장착물이 바뀌어도 따라가게 렌더러 목록을 다시 보는 간격

        private readonly Dictionary<Renderer, Material[]> _originals = new Dictionary<Renderer, Material[]>();
        private LookRig _rig;
        private QuarterViewCamera _view;
        private Material _mark;
        private Material _dots;
        private float _nextRefresh;

        /// <summary>실루엣을 덧붙인 렌더러 수 (확인용).</summary>
        public int AttachedCount => _originals.Count;

        private void Awake() => _rig = GetComponent<LookRig>();

        private void OnDisable() => DetachAll();

        private void OnDestroy()
        {
            if (_mark != null) Destroy(_mark);
            if (_dots != null) Destroy(_dots);
        }

        private void LateUpdate()
        {
            var config = _rig.Config;
            if (config == null) return;
            var mode = _rig.Settings.OcclusionOverride ?? config.OcclusionMode;
            bool on = mode == OcclusionMode.Silhouette && _rig.Kind != LookSceneKind.Corridor2D
                      && config.SilhouetteMarkShader != null && config.SilhouetteDotsShader != null;
            if (!on)
            {
                DetachAll();
                return;
            }

            Shader.SetGlobalColor(ColorId, config.SilhouetteColor);
            Shader.SetGlobalFloat(DotSizeId, config.SilhouetteDotSize);
            if (Time.unscaledTime < _nextRefresh) return;
            _nextRefresh = Time.unscaledTime + RefreshSeconds;
            Attach(config);
        }

        private void Attach(LookConfig config)
        {
            if (_view == null) _view = FindFirstObjectByType<QuarterViewCamera>();
            var player = _view != null ? _view.Target : null;
            if (player == null) return;
            if (_mark == null) _mark = new Material(config.SilhouetteMarkShader) { name = "Silhouette Mark (runtime)" };
            if (_dots == null) _dots = new Material(config.SilhouetteDotsShader) { name = "Silhouette Dots (runtime)" };

            // 사라진 렌더러 정리
            var gone = new List<Renderer>();
            foreach (var r in _originals.Keys) if (r == null) gone.Add(r);
            foreach (var r in gone) _originals.Remove(r);

            foreach (var r in player.GetComponentsInChildren<Renderer>())
            {
                if (_originals.ContainsKey(r) || Excluded(r.name, config.SilhouetteExcludeNames)) continue;
                if (!(r is SkinnedMeshRenderer) && !(r is MeshRenderer)) continue;
                var mats = r.sharedMaterials;
                var added = new Material[mats.Length + 2];
                mats.CopyTo(added, 0);
                added[mats.Length] = _mark;
                added[mats.Length + 1] = _dots;
                _originals[r] = mats;
                r.sharedMaterials = added;
            }
        }

        private void DetachAll()
        {
            if (_originals.Count == 0) return;
            foreach (var pair in _originals)
                if (pair.Key != null) pair.Key.sharedMaterials = pair.Value;
            _originals.Clear();
            _nextRefresh = 0f;
        }

        private static bool Excluded(string name, string[] names)
        {
            if (names == null) return false;
            foreach (var n in names) if (n == name) return true;
            return false;
        }
    }
}
