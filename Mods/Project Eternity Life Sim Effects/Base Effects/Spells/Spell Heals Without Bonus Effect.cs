using System.Collections.Generic;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell restores only what its dice give, as one that reaches everyone around its user instead of one creature.
    public sealed class SpellHealsWithoutBonusEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Heals Without Bonus";

        public SpellHealsWithoutBonusEffect()
            : base(Name, false)
        {
        }

        public SpellHealsWithoutBonusEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void Save(BinaryWriter BW)
        {
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            List<DamageExpression> ListHealing = Params.SpellCastContext.ListHealing;
            for (int H = 0; H < ListHealing.Count; H++)
            {
                DamageExpression PlainHealing = ListHealing[H];
                PlainHealing.Bonus = 0;
                ListHealing[H] = PlainHealing;
            }

            return "Heals without a bonus";
        }

        protected override BaseEffect DoCopy()
        {
            SpellHealsWithoutBonusEffect NewEffect = new SpellHealsWithoutBonusEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
