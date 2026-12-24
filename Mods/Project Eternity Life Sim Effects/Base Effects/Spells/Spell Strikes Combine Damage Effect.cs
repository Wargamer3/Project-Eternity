using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The damage of the Strikes the spell has its user make is combined, for the weaknesses and the resistances of a creature that several of them hit. Runs at the Spell Cast
    // moment.
    public sealed class SpellStrikesCombineDamageEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Strikes Combine Damage";

        public SpellStrikesCombineDamageEffect()
            : base(Name, false)
        {
        }

        public SpellStrikesCombineDamageEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.CombinesStrikeDamage = true;
            return "Combines the damage";
        }

        protected override BaseEffect DoCopy()
        {
            SpellStrikesCombineDamageEffect NewEffect = new SpellStrikesCombineDamageEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
