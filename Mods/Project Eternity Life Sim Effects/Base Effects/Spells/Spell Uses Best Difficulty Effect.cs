using System;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The DC of the action is the class DC of its user or its best spell DC, whichever is higher, as that of a breath. Runs at the Spell Cast moment.
    public sealed class SpellUsesBestDifficultyEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Uses Best Difficulty";

        public SpellUsesBestDifficultyEffect()
            : base(Name, false)
        {
        }

        public SpellUsesBestDifficultyEffect(LifeSimCharacterParams Params)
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
            PlayerCharacter SpellUser = LastingSpell.SpellUser;
            int BestDifficulty = Math.Max(ClassDifficulty.GetClassDC(SpellUser), SpellUser.Combat.GetBestSpellDifficultyClass());
            LastingSpell.FixedDifficulty = new FixedDifficulty(BestDifficulty, false);
            LastingSpell.DifficultyClass = LastingSpell.FixedDifficulty.GetDifficultyClass(SpellUser);
            SpellCastContext.DifficultyClass = LastingSpell.DifficultyClass;
            return "DC " + SpellCastContext.DifficultyClass;
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellUsesBestDifficultyEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
