using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The action is as hard to resist as the spell that goes on with it or that gave it, as the beam that follows a ray that hit. Runs at the Spell Cast moment.
    public sealed class SpellKeepsDifficultyEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Keeps Difficulty";

        public SpellKeepsDifficultyEffect()
            : base(Name, false)
        {
        }

        public SpellKeepsDifficultyEffect(LifeSimCharacterParams Params)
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
            ActiveSpell LastingSpell = SpellCastContext.LastingSpell;
            ActiveSpell GivingSpell = SpellCastContext.GetGivingSpell();
            if (GivingSpell != null)
            {
                int KeptDifficulty = GivingSpell.DifficultyClass;
                LastingSpell.FixedDifficulty = new FixedDifficulty(KeptDifficulty, false);
                LastingSpell.DifficultyClass = KeptDifficulty;
                SpellCastContext.DifficultyClass = KeptDifficulty;
                CharacterCombat GiverCombat = GivingSpell.SpellUser.Combat;
                string GivingSourceName = GivingSpell.SourceCastableSpell.GetSourceName();
                if (SpellCastContext.CastSpell.IsAction() && GiverCombat.HasSpellcastingSource(GivingSourceName))
                {
                    SpellCastContext.AttackBonus = GiverCombat.SpellAttackModifier(GivingSourceName);
                }
            }

            return "DC " + SpellCastContext.DifficultyClass;
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellKeepsDifficultyEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
