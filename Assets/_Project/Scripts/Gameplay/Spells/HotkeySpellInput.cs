// 스킬 방식 주문 입력 (플레이어에 붙음): F1~F3 → 그 칸 주문을 바로 시전(SpellCaster.CastSkill, 배움·허용·시전 가능 검사 그대로).
// 음성 방식일 때는 아무것도 하지 않는다 (환경 설정의 주문 입력 방식 = IVoiceSettingsPort.IsVoiceEnabled). 음성 설정이 없으면 스킬 방식으로 본다.
using UnityEngine;
using VoxelMagic.Core;

namespace VoxelMagic.Gameplay
{
    public sealed class HotkeySpellInput : MonoBehaviour, IGameContextBinder
    {
        [SerializeField, Tooltip("F1~F3를 알리는 입력 리더 (ISpellCastInput: 3D GameInputReader / 복도 SideScrollInputReader)")]
        private MonoBehaviour _input;
        [SerializeField] private SpellCaster _caster;

        private GameContext _context;

        public void Bind(GameContext context) => _context = context;

        /// <summary>지금 스킬 방식인지 (음성 끔).</summary>
        public static bool IsSkillMode(GameContext context)
            => context == null || context.VoiceSettings == null || !context.VoiceSettings.IsVoiceEnabled;

        private void OnEnable()
        {
            if (_input is ISpellCastInput input) input.SkillPressed += OnSkill;
        }

        private void OnDisable()
        {
            if (_input is ISpellCastInput input) input.SkillPressed -= OnSkill;
        }

        private void OnSkill(int index)
        {
            if (_caster == null || !_caster.IsBound || !IsSkillMode(_context)) return;
            var spells = _caster.SkillSpells;
            if (index < 0 || index >= spells.Count) return;
            _caster.CastSkill(spells[index]);
        }
    }
}
