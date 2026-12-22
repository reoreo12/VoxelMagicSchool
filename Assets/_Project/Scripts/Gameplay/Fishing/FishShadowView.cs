// 입질·미니게임 동안 찌를 문 물고기 그림자를 수면 바로 위에 눕혀 보여 준다 (DESIGN_LOOKDEV 5-7).
// 낚시 상태는 FishingDriver에서 읽기만 한다. 입(스프라이트 pivot)은 찌 착수 지점에 두고(찌의 빠른 떨림은 따라가지 않음) 머리는 물가, 몸은 연못 안쪽을 향한다.
using UnityEngine;
using UnityEngine.Rendering;
using VoxelMagic.Core;

namespace VoxelMagic.Gameplay
{
    [RequireComponent(typeof(FishingDriver), typeof(PondArea))]
    public sealed class FishShadowView : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _renderer;
        [Tooltip("연못 물 콜라이더 (가운데를 읽어 몸이 뻗을 방향을 정한다)")]
        [SerializeField] private Collider _water;
        [Tooltip("꼬리 흔들기 프레임 (순서대로 반복)")]
        [SerializeField] private Sprite[] _frames;
        [Tooltip("찌 착수 지점(수면)보다 이만큼(m) 위에 둔다")]
        [SerializeField, Min(0f)] private float _heightOffset = 0.01f;
        [Tooltip("미니게임 중 꼬리 속도 (초당 프레임)")]
        [SerializeField, Min(0f)] private float _framesPerSecond = 4f;
        [Tooltip("입질 중 꼬리 속도 (초당 프레임)")]
        [SerializeField, Min(0f)] private float _bitingFramesPerSecond = 6f;
        [Tooltip("나타날 때 서서히 보이는 시간 (초)")]
        [SerializeField, Min(0f)] private float _fadeInSeconds = 0.15f;

        private FishingDriver _driver;
        private PondArea _pond;
        private Color _color;
        private float _shownTime;
        private float _frame;

        private void Awake()
        {
            _driver = GetComponent<FishingDriver>();
            _pond = GetComponent<PondArea>();
            _color = _renderer.color;
            _renderer.enabled = false;
        }

        private void OnEnable()
        {
            RenderPipelineManager.beginCameraRendering += OnBeginCamera;
            RenderPipelineManager.endCameraRendering += OnEndCamera;
        }

        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= OnBeginCamera;
            RenderPipelineManager.endCameraRendering -= OnEndCamera;
            _renderer.forceRenderingOff = false;
            _renderer.enabled = false;
        }

        private void LateUpdate()
        {
            var state = _driver.State;
            bool visible = (state == FishingState.Biting || state == FishingState.Minigame) && _frames.Length > 0;
            if (!visible)
            {
                _renderer.enabled = false;
                return;
            }

            if (!_renderer.enabled)
            {
                _shownTime = 0f;
                _frame = 0f;
                _renderer.enabled = true;
            }
            else
            {
                _shownTime += Time.deltaTime;
                float speed = state == FishingState.Biting ? _bitingFramesPerSecond : _framesPerSecond;
                _frame = Mathf.Repeat(_frame + speed * Time.deltaTime, _frames.Length);
            }

            _renderer.transform.position = _pond.CastPoint + Vector3.up * _heightOffset;
            FaceShore();
            _renderer.sprite = _frames[Mathf.Min((int)_frame, _frames.Length - 1)];

            var color = _color;
            color.a *= _fadeInSeconds > 0f ? Mathf.Clamp01(_shownTime / _fadeInSeconds) : 1f;
            _renderer.color = color;
        }

        // X 90도로 눕히면 스프라이트 위쪽(머리)이 +Z가 된다.
        private void FaceShore()
        {
            var toShore = _pond.CastPoint - _water.bounds.center;
            toShore.y = 0f;
            if (toShore.sqrMagnitude < 0.0001f) return;
            float yaw = Mathf.Atan2(toShore.x, toShore.z) * Mathf.Rad2Deg;
            _renderer.transform.rotation = Quaternion.Euler(90f, yaw, 0f);
        }

        // 수면보다 살짝 위라 반사에도 찍혀 두 번 어두워지므로, 반사 카메라가 그릴 때만 뺀다.
        private void OnBeginCamera(ScriptableRenderContext context, Camera camera)
        {
            if (camera.cameraType == CameraType.Reflection) _renderer.forceRenderingOff = true;
        }

        private void OnEndCamera(ScriptableRenderContext context, Camera camera)
        {
            if (camera.cameraType == CameraType.Reflection) _renderer.forceRenderingOff = false;
        }
    }
}
