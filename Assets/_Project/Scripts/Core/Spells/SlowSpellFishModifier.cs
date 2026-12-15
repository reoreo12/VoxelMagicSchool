// 낚시 물고기 속도 배율: "느려져라"가 걸려 있으면 그 주문의 배율, 아니면 1. 미니게임이 매 틱 읽어 도중에 걸어도 바로 느려진다.
namespace VoxelMagic.Core
{
    public sealed class SlowSpellFishModifier : IFishSpeedModifier
    {
        private readonly SpellBook _book;

        public SlowSpellFishModifier(SpellBook book) => _book = book;

        public float SpeedMultiplier(FishDefinition fish)
        {
            var effects = _book?.Effects;
            return effects != null && effects.TryGet(SpellEffectKind.Slow, out var spell) ? spell.Magnitude : 1f;
        }
    }
}
