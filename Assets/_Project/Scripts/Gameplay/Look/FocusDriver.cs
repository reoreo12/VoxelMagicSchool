// 초점 흐림 담당 (DESIGN_LOOKDEV 4-1): 평소 초점은 플레이어, 대화·과외 요청이 있으면 크리처 쪽으로 부드럽게 옮긴다. 플레이어가 가려진 동안은 흐림을 약하게 해 가림 도트가 뭉개지지 않게 한다.
// 품질은 Bokeh / Gaussian(먼 배경만) / 끔, 줌하면 렌즈 초점 거리(mm)를 카메라 거리에 비례시켜 흐림 정도를 비슷하게 둔다. 2D 복도는 끔.
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using VoxelMagic.Core;

namespace VoxelMagic.Gameplay
{
    [RequireComponent(typeof(Volume))]
    [DefaultExecutionOrder(100)] // 카메라가 LateUpdate에서 움직인 뒤
    public sealed class FocusDriver : MonoBehaviour
    {
        private LookRig _rig;
        private DepthOfField _dof;
        private QuarterViewCamera _view;
        private Camera _camera;
        private float _focusDistance = -1f;
        private float _focusVelocity;
        private OcclusionWatcher _occlusion;
        private float _occludedBlend; // 0 = 평소, 1 = 가려진 동안 약한 흐림

        /// <summary>지금 초점 거리(m, 카메라 앞 방향). 초점 흐림이 꺼져 있으면 -1.</summary>
        public float FocusDistance => _dof != null && _dof.mode.value != DepthOfFieldMode.Off ? _focusDistance : -1f;

        private void Awake()
        {
            _rig = GetComponentInParent<LookRig>();
            _occlusion = _rig != null ? _rig.GetComponent<OcclusionWatcher>() : null;
            var profile = GetComponent<Volume>().profile; // 실행 중 복제본 (LookVolumeDriver와 같은 것)
            if (!profile.TryGet(out _dof)) _dof = profile.Add<DepthOfField>();
            _dof.active = true;
        }

        private void LateUpdate()
        {
            if (_rig == null || _rig.Config == null) return;
            var config = _rig.Config;
            var mode = _rig.Settings.DofOverride ?? config.DofMode;
            if (_rig.Kind == LookSceneKind.Corridor2D || !FindCamera()) mode = DofMode.Off;
            if (mode == DofMode.Off)
            {
                _dof.mode.Override(DepthOfFieldMode.Off);
                _focusDistance = -1f;
                return;
            }

            var camTransform = _camera.transform;
            Vector3 point = FocusPoint(config);
            float target = Mathf.Max(Vector3.Dot(point - camTransform.position, camTransform.forward), _camera.nearClipPlane);
            _focusDistance = _focusDistance < 0f || config.FocusSmoothTime <= 0f
                ? target
                : Mathf.SmoothDamp(_focusDistance, target, ref _focusVelocity, config.FocusSmoothTime);

            if (mode == DofMode.Bokeh)
            {
                float zoom = _focusDistance / config.DofReferenceDistance;
                bool occluded = _occlusion != null && _occlusion.PlayerOccluded;
                float speed = config.FocusSmoothTime > 0f ? Time.unscaledDeltaTime / config.FocusSmoothTime : 1f;
                _occludedBlend = Mathf.MoveTowards(_occludedBlend, occluded ? 1f : 0f, speed);
                zoom *= Mathf.Lerp(1f, config.DofOccludedScale, _occludedBlend);
                _dof.mode.Override(DepthOfFieldMode.Bokeh);
                _dof.focusDistance.Override(_focusDistance);
                _dof.focalLength.Override(Mathf.Clamp(config.DofFocalLength * zoom, 1f, 300f));
                _dof.aperture.Override(config.DofAperture);
            }
            else
            {
                _dof.mode.Override(DepthOfFieldMode.Gaussian);
                _dof.gaussianStart.Override(_focusDistance + config.GaussianStartOffset);
                _dof.gaussianEnd.Override(_focusDistance + Mathf.Max(config.GaussianEndOffset, config.GaussianStartOffset + 0.01f));
                _dof.gaussianMaxRadius.Override(config.GaussianMaxRadius);
            }
        }

        // 기본은 카메라가 따라가는 플레이어, 요청이 있으면 플레이어와 크리처 사이(비율은 설정 값)
        private Vector3 FocusPoint(LookConfig config)
        {
            var player = _view != null ? _view.Target : null;
            Vector3 basePoint = player != null ? player.position : _camera.transform.position + _camera.transform.forward * config.DofReferenceDistance;
            if (!FocusRequests.TryGetSubject(out var subject)) return basePoint;
            return player != null ? Vector3.Lerp(basePoint, subject.position, config.FocusSubjectBlend) : subject.position;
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
