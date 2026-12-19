using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character casts spells from spell slots: it has at least one daily slot from the source of its slot spells.
    public sealed class HasSpellSlotsUnlockRequirementEvaluator : UnlockRequirementEvaluator
    {
        public const string UnlockTypeName = "Has Spell Slots";

        public HasSpellSlotsUnlockRequirementEvaluator()
            : base(UnlockTypeName)
        {
        }

        public override bool CanBeUnlocked()
        {
            return Params.Owner.Combat.HasDailySpellSlots();
        }

        protected override void DoWrite(BinaryWriter BW)
        {
        }

        public override UnlockRequirementEvaluator Copy()
        {
            return new HasSpellSlotsUnlockRequirementEvaluator();
        }

        public override UnlockRequirementEvaluator LoadCopy(BinaryReader BR)
        {
            return new HasSpellSlotsUnlockRequirementEvaluator();
        }
    }
}
