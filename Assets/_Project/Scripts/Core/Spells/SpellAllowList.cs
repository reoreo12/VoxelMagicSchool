// 이벤트별 허용 주문 목록 (마법 대결 = 느려져라 등). 이벤트가 SpellCastGate에 올려 두면 목록 밖 주문은 NotAllowed로 실패한다.
using System.Collections.Generic;
using UnityEngine;

namespace VoxelMagic.Core
{
    [CreateAssetMenu(menuName = "VoxelMagic/Spells/Spell Allow List", fileName = "Allow_")]
    public sealed class SpellAllowList : ScriptableObject
    {
        [SerializeField] private string _displayName;
        [SerializeField] private List<SpellDefinition> _allowed = new List<SpellDefinition>();

        public string DisplayName => string.IsNullOrEmpty(_displayName) ? name : _displayName;
        public IReadOnlyList<SpellDefinition> Allowed => _allowed;

        public bool Allows(SpellDefinition spell)
        {
            if (spell == null) return false;
            foreach (var allowed in _allowed)
                if (allowed != null && allowed.Id == spell.Id) return true;
            return false;
        }

        public void SetAllowed(IEnumerable<SpellDefinition> spells) => _allowed = new List<SpellDefinition>(spells);
    }
}
