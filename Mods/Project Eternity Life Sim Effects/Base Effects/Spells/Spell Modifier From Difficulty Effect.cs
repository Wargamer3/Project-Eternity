using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The attack rolls and the counteract checks of an action use its DC less 10 as their modifier, as those of a class without spells. Added at the Spell Cast moment.
    public sealed class SpellModifierFromDifficultyEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Modifier From Difficulty";

        public SpellModifierFromDifficultyEffect()
            : base(Name, false)
        {
        }

        public SpellModifierFromDifficultyEffect(LifeSimCharacterParams Params)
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
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            SpellCastContext.AttackBonus = SpellCastContext.DifficultyClass - 10;
            return "Modifier " + SpellCastContext.AttackBonus;
        }

        protected override BaseEffect DoCopy()
        {
            SpellModifierFromDifficultyEffect NewEffect = new SpellModifierFromDifficultyEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
