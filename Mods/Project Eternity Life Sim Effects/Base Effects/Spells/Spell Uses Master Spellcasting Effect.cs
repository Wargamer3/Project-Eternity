using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The action of a companion is as hard to resist as a spell of its master, as what a patron does through the familiar of its witch. Runs first, at the Spell Cast moment.
    public sealed class SpellUsesMasterSpellcastingEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Uses Master Spellcasting";

        public SpellUsesMasterSpellcastingEffect()
            : base(Name, false)
        {
        }

        public SpellUsesMasterSpellcastingEffect(LifeSimCharacterParams Params)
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
            PlayerCharacter Master = LastingSpell.SpellUser.Combat.Owner;
            if (Master == null)
            {
                return "No master";
            }

            LastingSpell.FixedDifficulty = new FixedDifficulty(Master.Combat.GetBestSpellDifficultyClass(), false);
            LastingSpell.DifficultyClass = LastingSpell.FixedDifficulty.GetDifficultyClass(LastingSpell.SpellUser);
            SpellCastContext.DifficultyClass = LastingSpell.DifficultyClass;
            return "DC " + SpellCastContext.DifficultyClass;
        }

        protected override BaseEffect DoCopy()
        {
            SpellUsesMasterSpellcastingEffect NewEffect = new SpellUsesMasterSpellcastingEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
