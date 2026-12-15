// "지금 시전을 시작해도 되나?"를 한 곳에서 판단한다 (씬마다, GameContext 소속). 시계 멈춤·열린 화면·대사·맵 이동·다른 시전 중이면 막는다.
// 과외·시험·보스전은 Allow(원인)로 일부 조건을 건너뛰고, 이벤트는 PushAllowList로 허용 주문을 좁힌다.
using System;
using System.Collections.Generic;

namespace VoxelMagic.Core
{
    public sealed class SpellCastGate
    {
        private readonly TimePause _pause;
        private readonly ScreenStack _screens;
        private readonly DialogueChannel _dialogue;
        private readonly Func<GameClock> _clock;
        private readonly Func<bool> _fishingBusy;
        private readonly Func<bool> _traveling;
        private readonly Dictionary<string, SpellGateBypass> _bypasses = new Dictionary<string, SpellGateBypass>();
        private readonly List<KeyValuePair<string, SpellAllowList>> _allowLists = new List<KeyValuePair<string, SpellAllowList>>();

        public SpellCastGate(TimePause pause, ScreenStack screens, DialogueChannel dialogue,
            Func<GameClock> clock, Func<bool> fishingBusy, Func<bool> traveling = null)
        {
            _pause = pause;
            _screens = screens;
            _dialogue = dialogue;
            _clock = clock ?? (() => null);
            _fishingBusy = fishingBusy ?? (() => false);
            _traveling = traveling ?? (() => SceneTravel.IsTraveling);
        }

        /// <summary>시전 시작·끝, 허용 목록·예외가 바뀔 때.</summary>
        public event Action Changed;

        /// <summary>시전이 진행 중인지 (듣기·인식·그리기·시전 동작). 이 동안 이동·상호작용·퀵슬롯을 막는다.</summary>
        public bool IsCasting { get; private set; }
        public SpellInputKind CastingInput { get; private set; }

        /// <summary>지금 걸린 허용 목록 (가장 최근에 올린 것). 없으면 null = 모두 허용.</summary>
        public SpellAllowList AllowList => _allowLists.Count > 0 ? _allowLists[_allowLists.Count - 1].Value : null;
        public string AllowListCause => _allowLists.Count > 0 ? _allowLists[_allowLists.Count - 1].Key : null;

        public SpellGateBypass Bypass
        {
            get
            {
                var all = SpellGateBypass.None;
                foreach (var b in _bypasses.Values) all |= b;
                return all;
            }
        }

        public bool CanBegin(SpellInputKind input) => Check(input, ignoreBusy: false) == SpellCastBlock.None;

        public bool CanBegin(SpellInputKind input, out SpellCastBlock block)
        {
            block = Check(input, ignoreBusy: false);
            return block == SpellCastBlock.None;
        }

        /// <summary>진행 중인 시전을 계속해도 되는지 (도중에 책을 열거나 대화가 시작되면 막힘).</summary>
        public SpellCastBlock CheckOngoing() => IsCasting ? Check(CastingInput, ignoreBusy: true) : SpellCastBlock.None;

        public SpellCastBlock Check(SpellInputKind input, bool ignoreBusy)
        {
            if (!ignoreBusy && IsCasting) return SpellCastBlock.Busy;
            if (_traveling()) return SpellCastBlock.SceneTravel;
            var bypass = Bypass;
            if ((bypass & SpellGateBypass.Screens) == 0 && _screens != null && _screens.HasAny) return SpellCastBlock.ScreenOpen;
            if ((bypass & SpellGateBypass.Dialogue) == 0 && _dialogue != null && _dialogue.IsPlaying) return SpellCastBlock.Dialogue;
            if ((bypass & SpellGateBypass.ClockPause) == 0)
            {
                var clock = _clock();
                if ((clock != null && clock.IsHeld) || (_pause != null && _pause.IsClockPaused)) return SpellCastBlock.ClockPaused;
            }
            if (input == SpellInputKind.MagicCircle && _fishingBusy()) return SpellCastBlock.Fishing;
            return SpellCastBlock.None;
        }

        /// <summary>시전을 시작한다 (막히면 false).</summary>
        public bool BeginCast(SpellInputKind input)
        {
            if (!CanBegin(input)) return false;
            IsCasting = true;
            CastingInput = input;
            Changed?.Invoke();
            return true;
        }

        public void EndCast()
        {
            if (!IsCasting) return;
            IsCasting = false;
            Changed?.Invoke();
        }

        /// <summary>장면이 차단 조건 일부를 건너뛰게 한다 (과외: 대사창·시계 멈춤 중에도 시전).</summary>
        public void Allow(string cause, SpellGateBypass bypass = SpellGateBypass.All)
        {
            if (string.IsNullOrEmpty(cause)) return;
            _bypasses[cause] = bypass;
            Changed?.Invoke();
        }

        public void Release(string cause)
        {
            if (string.IsNullOrEmpty(cause) || !_bypasses.Remove(cause)) return;
            Changed?.Invoke();
        }

        /// <summary>이벤트 허용 목록을 올린다. 같은 원인은 바꿔 끼우고 맨 위로.</summary>
        public void PushAllowList(string cause, SpellAllowList list)
        {
            if (string.IsNullOrEmpty(cause) || list == null) return;
            RemoveAllowList(cause);
            _allowLists.Add(new KeyValuePair<string, SpellAllowList>(cause, list));
            Changed?.Invoke();
        }

        public void PopAllowList(string cause)
        {
            if (RemoveAllowList(cause)) Changed?.Invoke();
        }

        private bool RemoveAllowList(string cause)
        {
            int index = _allowLists.FindIndex(p => p.Key == cause);
            if (index < 0) return false;
            _allowLists.RemoveAt(index);
            return true;
        }
    }
}
