using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The DC of the action is the spell DC of the owner of its user, as for an animal whose howl carries the magic of a druid. Put it first at the Spell Cast moment.
    public sealed class SpellUsesOwnerDifficultyEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Uses Owner Difficulty";

        public SpellUsesOwnerDifficultyEffect()
            : base(Name, false)
        {
        }

        public SpellUsesOwnerDifficultyEffect(LifeSimCharacterParams Params)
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
            PlayerCharacter Owner = LastingSpell.SpellUser.Combat.Owner;
            if (Owner == null)
            {
                return "No owner";
            }

            LastingSpell.FixedDifficulty = new FixedDifficulty(Owner.Combat.GetBestSpellDifficultyClass(), true);
            LastingSpell.DifficultyClass = LastingSpell.FixedDifficulty.GetDifficultyClass(LastingSpell.SpellUser);
            SpellCastContext.DifficultyClass = LastingSpell.DifficultyClass;
            return "DC " + SpellCastContext.DifficultyClass;
        }

        protected override BaseEffect DoCopy()
        {
            SpellUsesOwnerDifficultyEffect NewEffect = new SpellUsesOwnerDifficultyEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
