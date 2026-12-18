// 연못 픽셀 반사 (DESIGN_LOOKDEV 5-4): 수면 기준으로 뒤집은 반사 카메라를 낮은 해상도·점 필터 텍스처에 그려 PixelWater 셰이더에 넘긴다.
// 연못이 화면에 보이고 치트에서 켜져 있을 때만 그리고, 카메라가 멈춰 있으면 설정한 횟수(초당)로 줄인다. 낚시 판정(PondArea)은 건드리지 않는다.
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using VoxelMagic.Core;

namespace VoxelMagic.Gameplay
{
    [RequireComponent(typeof(Renderer))]
    public sealed class PondReflection : MonoBehaviour
    {
        private static readonly int TexId = Shader.PropertyToID("_VMReflectionTex");
        private static readonly int TexelId = Shader.PropertyToID("_VMReflectionTexel");

        private Renderer _water;
        private LookRig _rig;
        private Camera _main;
        private Camera _cam;
        private RenderTexture _texture;
        private float _nextRender;
        private bool _rendering;
        private Matrix4x4 _lastView;
        private readonly Plane[] _frustum = new Plane[6];

        /// <summary>이번 프레임에 반사를 새로 그리는지 (확인용).</summary>
        public bool RenderingThisFrame => _rendering;

        private void Awake() => _water = GetComponent<Renderer>();

        private void OnEnable()
        {
            RenderPipelineManager.beginCameraRendering += OnBeginCamera;
            RenderPipelineManager.endCameraRendering += OnEndCamera;
        }

        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= OnBeginCamera;
            RenderPipelineManager.endCameraRendering -= OnEndCamera;
            Shader.SetGlobalVector(TexelId, Vector4.zero);
            if (_cam != null) _cam.enabled = false;
        }

        private void OnDestroy()
        {
            if (_cam != null) Destroy(_cam.gameObject);
            if (_texture != null) _texture.Release();
            if (_texture != null) Destroy(_texture);
        }

        private void LateUpdate()
        {
            _rendering = false;
            if (_rig == null) _rig = FindFirstObjectByType<LookRig>();
            if (_main == null) _main = Camera.main;
            var config = _rig != null ? _rig.Config : null;
            bool on = config != null && _main != null && LookSettings.Shared.WaterReflection && Visible();
            if (!on)
            {
                if (_cam != null) _cam.enabled = false;
                Shader.SetGlobalVector(TexelId, Vector4.zero);
                return;
            }

            EnsureCamera(config);
            // 카메라가 움직이는 동안은 매 프레임 그린다 (반사가 한 박자 늦으면 수면 위에서 떨려 보임)
            bool cameraMoved = config.WaterReflectionEveryFrameWhileMoving && _main.worldToCameraMatrix != _lastView;
            _lastView = _main.worldToCameraMatrix;
            if (cameraMoved || Time.unscaledTime >= _nextRender)
            {
                _nextRender = Time.unscaledTime + 1f / config.WaterReflectionFps;
                Place(config);
                _rendering = true;
            }
            _cam.enabled = _rendering;
            Shader.SetGlobalTexture(TexId, _texture);
            Shader.SetGlobalVector(TexelId, new Vector4(_texture.width, _texture.height, 1f, 0f));
        }

        private bool Visible()
        {
            GeometryUtility.CalculateFrustumPlanes(_main, _frustum);
            return GeometryUtility.TestPlanesAABB(_frustum, _water.bounds);
        }

        private void EnsureCamera(LookConfig config)
        {
            int height = config.WaterReflectionHeight;
            int width = Mathf.Max(1, Mathf.RoundToInt(height * _main.aspect));
            if (_texture == null || _texture.width != width || _texture.height != height)
            {
                if (_texture != null) { _texture.Release(); Destroy(_texture); }
                _texture = new RenderTexture(width, height, 24, RenderTextureFormat.DefaultHDR)
                {
                    name = "Pond Reflection", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
                };
            }
            if (_cam == null)
            {
                var go = new GameObject("Pond Reflection Camera") { hideFlags = HideFlags.DontSave };
                go.transform.SetParent(transform, false);
                _cam = go.AddComponent<Camera>();
                _cam.enabled = false;
                // 반사 카메라로 표시: 화면 전체 패스(높이 안개 등)가 이 카메라를 건너뛴다 (빌드에서 색 버퍼 없음 경고가 나던 것)
                _cam.cameraType = CameraType.Reflection;
                var data = _cam.GetUniversalAdditionalCameraData();
                data.renderPostProcessing = false;
                data.requiresDepthTexture = false;
                data.requiresColorTexture = false;
                data.antialiasing = AntialiasingMode.None;
            }
            _cam.GetUniversalAdditionalCameraData().renderShadows = config.WaterReflectionShadows;
            _cam.targetTexture = _texture;
        }

        // 메인 카메라를 수면 기준으로 뒤집고, 수면 아래는 잘라 낸다 (비스듬한 투영)
        private void Place(LookConfig config)
        {
            float h = _water.bounds.max.y;
            _cam.fieldOfView = _main.fieldOfView;
            _cam.aspect = _main.aspect;
            _cam.nearClipPlane = _main.nearClipPlane;
            _cam.farClipPlane = _main.farClipPlane;
            _cam.orthographic = _main.orthographic;
            _cam.orthographicSize = _main.orthographicSize;
            _cam.clearFlags = _main.clearFlags;
            _cam.backgroundColor = _main.backgroundColor;
            _cam.cullingMask = _main.cullingMask;
            _cam.depth = _main.depth - 1f; // 메인보다 먼저 그려 같은 프레임에 쓴다

            var reflect = Matrix4x4.identity;
            reflect.m11 = -1f;
            reflect.m13 = 2f * h;
            Vector3 pos = _main.transform.position;
            _cam.transform.position = new Vector3(pos.x, 2f * h - pos.y, pos.z);
            _cam.worldToCameraMatrix = _main.worldToCameraMatrix * reflect;

            var clipWorld = new Vector4(0f, 1f, 0f, -(h - config.WaterClipOffset));
            var clipCamera = _cam.worldToCameraMatrix.inverse.transpose * clipWorld;
            _cam.projectionMatrix = _main.projectionMatrix;
            _cam.projectionMatrix = _cam.CalculateObliqueMatrix(clipCamera);
        }

        private void OnBeginCamera(ScriptableRenderContext context, Camera camera)
        {
            if (camera != _cam) return;
            GL.invertCulling = true;
            _water.forceRenderingOff = true;
        }

        private void OnEndCamera(ScriptableRenderContext context, Camera camera)
        {
            if (camera != _cam) return;
            GL.invertCulling = false;
            _water.forceRenderingOff = false;
        }
    }
}
