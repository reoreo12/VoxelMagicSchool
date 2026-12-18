// 성능 측정 기준 컷: 이 자리로 플레이어를 옮기고 쿼터뷰 카메라 거리를 맞춰, 단계마다 같은 화면에서 프레임 시간을 재게 한다.
using UnityEngine;

namespace VoxelMagic.Gameplay
{
    public sealed class LookBenchmarkCut : MonoBehaviour
    {
        [SerializeField, Tooltip("표에 적을 이름")] private string _label = "기준 컷";
        [SerializeField, Min(0f), Tooltip("쿼터뷰 카메라 거리 (0이면 지금 거리 유지)")] private float _cameraDistance = 10f;

        public string Label => _label;

        /// <summary>플레이어를 이 자리로 옮기고 카메라를 바로 맞춘다.</summary>
        public bool Apply()
        {
            var player = FindFirstObjectByType<PlayerMover>();
            if (player == null) return false;
            var controller = player.GetComponent<CharacterController>();
            if (controller != null) controller.enabled = false;
            player.transform.SetPositionAndRotation(transform.position, transform.rotation);
            if (controller != null) controller.enabled = true;

            var camera = FindFirstObjectByType<QuarterViewCamera>();
            if (camera != null)
            {
                if (_cameraDistance > 0f) camera.SetDistance(_cameraDistance);
                camera.Snap();
            }
            return true;
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.6f, 0.2f, 0.9f);
            Gizmos.DrawWireCube(transform.position + Vector3.up * 0.5f, Vector3.one * 0.8f);
        }
    }
}
