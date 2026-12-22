// 낚시 UI(미니게임 패널·입질 느낌표)가 따라갈 캐릭터·찌 위치를 매 프레임 Core 창구(FishingAnchor)에 쓴다. 플레이어에 붙인다.
using UnityEngine;
using VoxelMagic.Core;

namespace VoxelMagic.Gameplay
{
    [DefaultExecutionOrder(100)] // FishingDriver가 LateUpdate에서 찌를 옮긴 뒤에 쓴다
    public sealed class FishingAnchorSource : MonoBehaviour, IGameContextBinder
    {
        [SerializeField] private FishingDriver _driver;
        [Tooltip("발에서 몸 가운데까지 높이 (m). 패널 세로 가운데가 여기에 맞는다")]
        [SerializeField, Min(0f)] private float _centerHeight = 0.85f;
        [Tooltip("발에서 머리 꼭대기까지 높이 (m). 느낌표가 이 위에 뜬다")]
        [SerializeField, Min(0f)] private float _headHeight = 1.7f;
        [Tooltip("캐릭터 반폭 (m). 카메라를 당겼을 때 패널이 겹치지 않게 벌리는 데 쓴다")]
        [SerializeField, Min(0f)] private float _halfWidth = 0.55f;

        private FishingAnchor _anchor;

        public void Bind(GameContext context) => _anchor = context.FishingAnchor;

        private void OnDisable() => _anchor?.Clear();

        private void LateUpdate()
        {
            if (_anchor == null || _driver == null) return;
            var feet = transform.position;
            _anchor.Set(feet + Vector3.up * _centerHeight, feet + Vector3.up * _headHeight, _halfWidth, _driver.Bobber.position);
        }
    }
}
