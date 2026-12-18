// 연못 찌 물결 고리 목록 (DESIGN_LOOKDEV 5-6): 고리를 최대 8개 들고 매 프레임 나이를 셰이더 전역 배열로 넘긴다. PixelWater가 칸 단위 고리로 그린다.
// 고리를 넣는 쪽(BobberWaterFx)은 Add만 부른다. 수명이 다한 고리는 빈 자리가 된다.
using UnityEngine;

namespace VoxelMagic.Gameplay
{
    public sealed class PondRipples : MonoBehaviour
    {
        public const int MaxRipples = 8; // PixelWater의 VM_MAX_RIPPLES와 같아야 한다
        private static readonly int RipplesId = Shader.PropertyToID("_VMRipples");
        private static readonly int Ripples2Id = Shader.PropertyToID("_VMRipples2");

        private readonly Vector4[] _a = new Vector4[MaxRipples];  // 중심 x, 중심 z, 나이, 최대 반지름
        private readonly Vector4[] _b = new Vector4[MaxRipples];  // 세기, 수명, 굵기 배율
        private readonly float[] _born = new float[MaxRipples];
        private int _next;

        /// <summary>살아 있는 고리 수 (확인용).</summary>
        public int ActiveCount { get; private set; }

        private void Awake()
        {
            for (int i = 0; i < MaxRipples; i++) _born[i] = float.NegativeInfinity;
        }

        /// <summary>물결 고리 하나를 더한다. 자리가 없으면 가장 오래된 것을 덮는다.</summary>
        public void Add(Vector3 center, float maxRadius, float seconds, float strength, float width)
        {
            int slot = -1;
            for (int i = 0; i < MaxRipples; i++)
                if (Time.time - _born[i] >= _b[i].y) { slot = i; break; }
            if (slot < 0) { slot = _next; _next = (_next + 1) % MaxRipples; }
            _born[slot] = Time.time;
            _a[slot] = new Vector4(center.x, center.z, 0f, maxRadius);
            _b[slot] = new Vector4(strength, seconds, width, 0f);
        }

        private void LateUpdate()
        {
            int active = 0;
            for (int i = 0; i < MaxRipples; i++)
            {
                float age = Time.time - _born[i];
                bool alive = age >= 0f && age < _b[i].y;
                _a[i].z = alive ? age : -1f;
                if (alive) active++;
            }
            ActiveCount = active;
            Shader.SetGlobalVectorArray(RipplesId, _a);
            Shader.SetGlobalVectorArray(Ripples2Id, _b);
        }

        private void OnDisable()
        {
            for (int i = 0; i < MaxRipples; i++) _a[i].z = -1f;
            Shader.SetGlobalVectorArray(RipplesId, _a);
        }
    }
}
