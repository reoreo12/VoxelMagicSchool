// 씬의 룩 담당 뿌리 (씬마다 하나). 룩 설정을 들고, 자식의 성능 측정 기준 컷을 모아 보여 준다. 시간대·후처리 담당은 다음 단계에서 붙는다.
using System.Collections.Generic;
using UnityEngine;
using VoxelMagic.Core;

namespace VoxelMagic.Gameplay
{
    public sealed class LookRig : MonoBehaviour
    {
        [SerializeField] private LookConfig _config;

        private readonly List<LookBenchmarkCut> _cuts = new List<LookBenchmarkCut>();

        public LookConfig Config => _config;

        /// <summary>자식에 둔 기준 컷 (계층 순서).</summary>
        public IReadOnlyList<LookBenchmarkCut> Cuts
        {
            get
            {
                _cuts.Clear();
                GetComponentsInChildren(true, _cuts);
                return _cuts;
            }
        }
    }
}
