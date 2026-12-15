// 배운 주문 id 목록 (씬 사이 유지, 세이브 대상). 과외·치트가 Learn/Forget을 부르고, 알림·책은 이벤트를 듣는다.
using System;
using System.Collections.Generic;

namespace VoxelMagic.Core
{
    public sealed class LearnedSpells
    {
        private readonly List<string> _ids = new List<string>();

        public event Action<string> Learned;
        public event Action<string> Forgotten;
        /// <summary>목록이 바뀔 때마다 (배움·잊음·되살림·비움).</summary>
        public event Action Changed;

        /// <summary>배운 순서대로.</summary>
        public IReadOnlyList<string> Ids => _ids;
        public int Count => _ids.Count;

        public bool Has(string id) => !string.IsNullOrEmpty(id) && _ids.Contains(id);
        public bool Has(SpellDefinition spell) => spell != null && Has(spell.Id);

        /// <summary>새로 배웠으면 true.</summary>
        public bool Learn(string id)
        {
            if (string.IsNullOrEmpty(id) || _ids.Contains(id)) return false;
            _ids.Add(id);
            Learned?.Invoke(id);
            Changed?.Invoke();
            return true;
        }

        public bool Learn(SpellDefinition spell) => spell != null && Learn(spell.Id);

        public bool Forget(string id)
        {
            if (!_ids.Remove(id)) return false;
            Forgotten?.Invoke(id);
            Changed?.Invoke();
            return true;
        }

        public bool Forget(SpellDefinition spell) => spell != null && Forget(spell.Id);

        public void Clear()
        {
            if (_ids.Count == 0) return;
            _ids.Clear();
            Changed?.Invoke();
        }

        /// <summary>저장 파일에서 되살린다 (알림 없이, 중복·빈 값은 건너뜀).</summary>
        public void Restore(IEnumerable<string> ids)
        {
            _ids.Clear();
            if (ids != null)
                foreach (var id in ids)
                    if (!string.IsNullOrEmpty(id) && !_ids.Contains(id)) _ids.Add(id);
            Changed?.Invoke();
        }
    }
}
