// 걸려 있는 지속 주문 효과. 끝나는 시각을 게임 절대 분으로 저장해, 시계가 멈추면 같이 멈추고 배속이면 같이 빨라진다.
// 같은 주문을 다시 걸면 끝 시각만 새로 시작하고, 하루가 시작되면(DayStarted) 모두 끝낸다.
using System;
using System.Collections.Generic;

namespace VoxelMagic.Core
{
    public sealed class ActiveSpellEffects
    {
        private sealed class Entry
        {
            public SpellDefinition Spell;
            public float EndMinute;
            public bool EndingSoonSent;
        }

        private readonly GameClock _clock;
        private readonly List<Entry> _entries = new List<Entry>();

        public ActiveSpellEffects(GameClock clock, DayFlow days)
        {
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _clock.MinuteChanged += Check;
            if (days != null) days.DayStarted += (day, kind) => EndAll();
        }

        public event Action<SpellDefinition> Started;
        /// <summary>이미 걸린 주문을 다시 걸어 끝 시각만 새로 시작함.</summary>
        public event Action<SpellDefinition> Refreshed;
        public event Action<SpellDefinition> EndingSoon;
        public event Action<SpellDefinition> Ended;

        public int Count => _entries.Count;

        /// <summary>지금 걸린 주문들.</summary>
        public List<SpellDefinition> Active
        {
            get
            {
                var list = new List<SpellDefinition>(_entries.Count);
                foreach (var e in _entries) list.Add(e.Spell);
                return list;
            }
        }

        /// <summary>지속형 효과를 건다. 일회성(지속 0)이면 아무것도 하지 않고 false.</summary>
        public bool Start(SpellDefinition spell)
        {
            if (spell == null || !spell.IsLasting) return false;
            float end = _clock.AbsoluteMinute + spell.DurationMinutes;
            var entry = Find(spell.Id);
            if (entry != null)
            {
                entry.EndMinute = end;
                entry.EndingSoonSent = false;
                Refreshed?.Invoke(spell);
                return true;
            }
            _entries.Add(new Entry { Spell = spell, EndMinute = end });
            Started?.Invoke(spell);
            return true;
        }

        public bool IsActive(SpellDefinition spell) => spell != null && Find(spell.Id) != null;
        public bool IsActive(SpellEffectKind kind) => TryGet(kind, out _);

        /// <summary>그 종류의 효과가 걸려 있으면 그 주문.</summary>
        public bool TryGet(SpellEffectKind kind, out SpellDefinition spell)
        {
            foreach (var e in _entries)
                if (e.Spell.EffectKind == kind) { spell = e.Spell; return true; }
            spell = null;
            return false;
        }

        /// <summary>남은 게임 분 (안 걸려 있으면 0).</summary>
        public float RemainingMinutes(SpellDefinition spell)
        {
            var entry = spell != null ? Find(spell.Id) : null;
            return entry == null ? 0f : Math.Max(0f, entry.EndMinute - _clock.AbsoluteMinute);
        }

        public bool IsEndingSoon(SpellDefinition spell)
        {
            var entry = spell != null ? Find(spell.Id) : null;
            return entry != null && entry.EndingSoonSent;
        }

        public void End(SpellDefinition spell)
        {
            var entry = spell != null ? Find(spell.Id) : null;
            if (entry == null) return;
            _entries.Remove(entry);
            Ended?.Invoke(entry.Spell);
        }

        public void EndAll()
        {
            if (_entries.Count == 0) return;
            var ended = _entries.ToArray();
            _entries.Clear();
            foreach (var e in ended) Ended?.Invoke(e.Spell);
        }

        /// <summary>시각이 바뀔 때마다 끝남·끝나 감을 확인한다 (시계 이벤트로 자동 호출).</summary>
        public void Check()
        {
            if (_entries.Count == 0) return;
            float now = _clock.AbsoluteMinute;
            foreach (var e in _entries.ToArray())
            {
                if (now >= e.EndMinute)
                {
                    _entries.Remove(e);
                    Ended?.Invoke(e.Spell);
                }
                else if (!e.EndingSoonSent && e.EndMinute - now <= e.Spell.EndingSoonMinutes)
                {
                    e.EndingSoonSent = true;
                    EndingSoon?.Invoke(e.Spell);
                }
            }
        }

        private Entry Find(string id)
        {
            foreach (var e in _entries)
                if (e.Spell.Id == id) return e;
            return null;
        }
    }
}
