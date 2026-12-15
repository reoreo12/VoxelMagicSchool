// 게임의 주문 전체 목록 (음성·마법진을 한 목록에서). 입력 종류별로 고르거나 id로 찾는다.
using System.Collections.Generic;
using UnityEngine;

namespace VoxelMagic.Core
{
    [CreateAssetMenu(menuName = "VoxelMagic/Spells/Spell Catalog", fileName = "SpellCatalog")]
    public sealed class SpellCatalog : ScriptableObject
    {
        [SerializeField] private List<SpellDefinition> _spells = new List<SpellDefinition>();
        [Tooltip("이벤트별 허용 목록 모음 (이벤트·치트가 골라 쓴다)")]
        [SerializeField] private List<SpellAllowList> _allowLists = new List<SpellAllowList>();

        public IReadOnlyList<SpellDefinition> Spells => _spells;
        public IReadOnlyList<SpellAllowList> AllowLists => _allowLists;

        /// <summary>그 입력으로 시전하는 주문들 (목록 순서 그대로).</summary>
        public List<SpellDefinition> ByInput(SpellInputKind kind)
        {
            var list = new List<SpellDefinition>();
            foreach (var spell in _spells)
                if (spell != null && spell.InputKind == kind) list.Add(spell);
            return list;
        }

        public SpellDefinition Find(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (var spell in _spells)
                if (spell != null && spell.Id == id) return spell;
            return null;
        }

        /// <summary>코드·테스트에서 목록을 채운다.</summary>
        public void SetSpells(IEnumerable<SpellDefinition> spells) => _spells = new List<SpellDefinition>(spells);

        public void SetAllowLists(IEnumerable<SpellAllowList> lists) => _allowLists = new List<SpellAllowList>(lists);
    }
}
