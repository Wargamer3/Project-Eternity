using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The action spends the highest spell slot its user has left, whatever spell it holds, and is used at the rank of that slot. Runs first at the Spell Cast moment, with Life
    // Sim Character Has Slot at the Spell Cast Check moment.
    public sealed class SpellSpendsHighestSlotEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Spends Highest Slot";

        public SpellSpendsHighestSlotEffect()
            : base(Name, false)
        {
        }

        public SpellSpendsHighestSlotEffect(LifeSimCharacterParams Params)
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
            int SlotRank = SpellCastContext.LastingSpell.SpellUser.Combat.GetHighestUnspentSlotRank();
            if (SlotRank > 0)
            {
                SpellCastContext.CastRank = SlotRank;
                SpellCastContext.HeightenSteps = SpellCastContext.CastSpell.GetHeightenSteps(SlotRank);
                SpellCastContext.Outcome.SpentSlotRank = SlotRank;
            }

            return "Spends a slot";
        }

        protected override BaseEffect DoCopy()
        {
            SpellSpendsHighestSlotEffect NewEffect = new SpellSpendsHighestSlotEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
