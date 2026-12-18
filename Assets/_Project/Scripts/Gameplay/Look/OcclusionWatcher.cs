// 가려짐 A (DESIGN_LOOKDEV 5-2): 카메라 → 플레이어 몇 높이로 선을 긋고, 그 선이 지나는 나무·바위(경계 상자)를 도트로 비운다.
// 가리는 동안만 그 렌더러의 머티리얼을 LitDither 복사본으로 바꿔 끼우고 도트 정도를 렌더러별 값으로 넣는다. 다 빠지면 원래 머티리얼로 되돌린다.
using System.Collections.Generic;
using UnityEngine;
using VoxelMagic.Core;

namespace VoxelMagic.Gameplay
{
    [RequireComponent(typeof(LookRig))]
    [DefaultExecutionOrder(100)] // 카메라가 LateUpdate에서 움직인 뒤
    public sealed class OcclusionWatcher : MonoBehaviour
    {
        private static readonly int DitherId = Shader.PropertyToID("_VMDither");
        private static readonly int GridId = Shader.PropertyToID("_VMDitherGrid");
        private const string LitShaderName = "Universal Render Pipeline/Lit";

        private sealed class Occluder
        {
            public string Name;
            public MeshRenderer[] Renderers;
            public Material[][] Originals;
            public Bounds Bounds;
            public bool Hit;
            public bool Swapped;
            public float Amount;
        }

        private readonly List<Occluder> _occluders = new List<Occluder>();
        private readonly Dictionary<Material, Material> _ditherCopies = new Dictionary<Material, Material>();
        private MaterialPropertyBlock _block;
        private LookRig _rig;
        private QuarterViewCamera _view;
        private Camera _camera;
        private int _frame;

        /// <summary>찾은 가림 대상 수 (치트·확인용).</summary>
        public int OccluderCount => _occluders.Count;
        /// <summary>플레이어가 지금 무언가에 가려져 있는지 (A·B 모드 모두에서 판정, 초점 흐림이 약해지는 데 씀).</summary>
        public bool PlayerOccluded { get; private set; }
        /// <summary>지금 도트로 비우는 중인 대상 수.</summary>
        public int ActiveCount { get; private set; }

        private void Awake()
        {
            _rig = GetComponent<LookRig>();
            _block = new MaterialPropertyBlock();
        }

        private void Start() => Collect();

        private void OnDisable()
        {
            foreach (var o in _occluders) Restore(o);
            ActiveCount = 0;
        }

        private void OnDestroy()
        {
            foreach (var copy in _ditherCopies.Values) Destroy(copy);
            _ditherCopies.Clear();
        }

        private void LateUpdate()
        {
            var config = _rig.Config;
            if (config == null) return;
            var mode = _rig.Settings.OcclusionOverride ?? config.OcclusionMode;
            bool judge = mode != OcclusionMode.Off && _rig.Kind != LookSceneKind.Corridor2D && FindCamera();
            bool on = judge && mode == OcclusionMode.DitherOccluder && config.LitDitherShader != null;

            if (judge && ++_frame >= config.OcclusionCheckInterval)
            {
                _frame = 0;
                Check(config);
            }
            if (!judge) PlayerOccluded = false;

            float rad = config.DitherRotation * Mathf.Deg2Rad;
            Shader.SetGlobalVector(GridId, new Vector4(config.DitherCellPixels * Screen.height / 1080f, Mathf.Cos(rad), Mathf.Sin(rad), 0f));

            float step = Time.unscaledDeltaTime / config.OcclusionFadeSeconds;
            int active = 0;
            foreach (var o in _occluders)
            {
                float target = on && o.Hit ? config.OcclusionDitherAmount : 0f;
                if (o.Amount == target)
                {
                    if (o.Swapped) active++;
                    continue;
                }
                o.Amount = Mathf.MoveTowards(o.Amount, target, step * Mathf.Max(config.OcclusionDitherAmount, 0.01f));
                if (o.Amount <= 0f) { Restore(o); continue; }
                Apply(o, config.LitDitherShader);
                active++;
            }
            ActiveCount = active;
        }

        // 카메라에서 플레이어 각 높이까지 선분이 경계 상자를 지나면 가림
        private void Check(LookConfig config)
        {
            var player = _view != null ? _view.Target : null;
            Vector3 from = _camera.transform.position;
            foreach (var o in _occluders) o.Hit = false;
            if (player == null) return;
            foreach (float h in config.OcclusionProbeHeights)
            {
                Vector3 to = player.position + Vector3.up * h;
                Vector3 delta = to - from;
                float length = delta.magnitude;
                if (length < 0.01f) continue;
                var ray = new Ray(from, delta / length);
                foreach (var o in _occluders)
                    if (!o.Hit && o.Bounds.IntersectRay(ray, out float d) && d < length) o.Hit = true;
            }
            bool any = false;
            foreach (var o in _occluders) any |= o.Hit;
            PlayerOccluded = any;
        }

        private void Apply(Occluder o, Shader shader)
        {
            if (!o.Swapped)
            {
                for (int i = 0; i < o.Renderers.Length; i++)
                {
                    var r = o.Renderers[i];
                    if (r == null) continue;
                    var mats = o.Originals[i];
                    var swapped = new Material[mats.Length];
                    for (int m = 0; m < mats.Length; m++) swapped[m] = DitherCopy(mats[m], shader);
                    r.sharedMaterials = swapped;
                }
                o.Swapped = true;
            }
            foreach (var r in o.Renderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(_block);
                _block.SetFloat(DitherId, o.Amount);
                r.SetPropertyBlock(_block);
            }
        }

        private void Restore(Occluder o)
        {
            o.Amount = 0f;
            if (!o.Swapped) return;
            for (int i = 0; i < o.Renderers.Length; i++)
            {
                var r = o.Renderers[i];
                if (r == null) continue;
                r.sharedMaterials = o.Originals[i];
                r.SetPropertyBlock(null); // SRP 배처로 돌아가게
            }
            o.Swapped = false;
        }

        // 원래 머티리얼의 값·키워드를 그대로 두고 셰이더만 LitDither로 (속성 이름이 URP Lit과 같다)
        private Material DitherCopy(Material source, Shader shader)
        {
            if (source == null || source.shader.name != LitShaderName) return source; // Lit이 아닌 것은 그대로
            if (_ditherCopies.TryGetValue(source, out var copy)) return copy;
            copy = new Material(source) { name = source.name + " (Dither)", shader = shader };
            _ditherCopies[source] = copy;
            return copy;
        }

        private void Collect()
        {
            _occluders.Clear();
            var config = _rig.Config;
            FindCamera();
            var player = _view != null ? _view.Target : null;
            var roots = new HashSet<Transform>();
            foreach (var marked in FindObjectsByType<DitherOccluder>(FindObjectsSortMode.None)) roots.Add(marked.transform);
            var all = FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
            if (config != null && config.OccluderNamePrefixes != null)
                foreach (var r in all)
                {
                    var root = MatchingAncestor(r.transform, config.OccluderNamePrefixes);
                    if (root != null) roots.Add(root);
                }
            var taken = new HashSet<MeshRenderer>();
            foreach (var root in roots)
            {
                var renderers = root.GetComponentsInChildren<MeshRenderer>();
                if (renderers.Length == 0) continue;
                foreach (var r in renderers) taken.Add(r);
                Add(root.name, renderers);
            }

            // 그 밖의 정적 물체: 렌더러 하나씩, 키가 충분하고 움직이지 않는 것만
            if (config == null || !config.AutoOccluders) return;
            foreach (var r in all)
            {
                if (taken.Contains(r) || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                var size = r.bounds.size;
                if (size.y < config.AutoOccluderMinHeight || Mathf.Max(size.x, size.z) > config.AutoOccluderMaxWidth || !HasLit(r)) continue;
                if (player != null && r.transform.IsChildOf(player)) continue;
                if (r.GetComponentInParent<Animator>() != null || r.GetComponentInParent<Rigidbody>() != null
                    || r.GetComponentInParent<CharacterController>() != null) continue;
                if (config.OccluderExcludePrefixes != null && MatchingAncestor(r.transform, config.OccluderExcludePrefixes) != null) continue;
                Add(r.name, new[] { r });
            }
        }

        private void Add(string name, MeshRenderer[] renderers)
        {
            var o = new Occluder { Name = name, Renderers = renderers, Originals = new Material[renderers.Length][] };
            o.Bounds = renderers[0].bounds;
            for (int i = 0; i < renderers.Length; i++)
            {
                o.Originals[i] = renderers[i].sharedMaterials;
                o.Bounds.Encapsulate(renderers[i].bounds);
            }
            _occluders.Add(o);
        }

        private static bool HasLit(Renderer r)
        {
            foreach (var m in r.sharedMaterials)
                if (m != null && m.shader.name == LitShaderName) return true;
            return false;
        }

        // 자신부터 위로 올라가며 이름이 목록의 앞부분으로 시작하는 첫 물체 (나무 프리팹 인스턴스의 맨 위)
        private static Transform MatchingAncestor(Transform t, string[] prefixes)
        {
            for (var current = t; current != null; current = current.parent)
                foreach (var prefix in prefixes)
                    if (!string.IsNullOrEmpty(prefix) && current.name.StartsWith(prefix)) return current;
            return null;
        }

        private bool FindCamera()
        {
            if (_camera != null) return true;
            _view = FindFirstObjectByType<QuarterViewCamera>();
            _camera = _view != null ? _view.GetComponent<Camera>() : Camera.main;
            return _camera != null;
        }
    }
}
