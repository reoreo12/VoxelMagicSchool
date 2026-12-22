// 낚시 UI가 따라갈 월드 위치 창구 (UI_SPEC 15장). 낚시 규칙은 없고, Gameplay가 쓰고 UI가 읽는다.
using UnityEngine;

namespace VoxelMagic.Core
{
    public sealed class FishingAnchor
    {
        /// <summary>위치를 쓰는 쪽이 있는지 (낚시가 없는 씬이면 false).</summary>
        public bool HasValue { get; private set; }
        /// <summary>캐릭터 몸 가운데.</summary>
        public Vector3 Center { get; private set; }
        /// <summary>머리 바로 위 점.</summary>
        public Vector3 HeadTop { get; private set; }
        /// <summary>캐릭터 반폭 (m).</summary>
        public float HalfWidth { get; private set; }
        public Vector3 Bobber { get; private set; }

        public void Set(Vector3 center, Vector3 headTop, float halfWidth, Vector3 bobber)
        {
            Center = center;
            HeadTop = headTop;
            HalfWidth = halfWidth;
            Bobber = bobber;
            HasValue = true;
        }

        public void Clear() => HasValue = false;
    }
}
