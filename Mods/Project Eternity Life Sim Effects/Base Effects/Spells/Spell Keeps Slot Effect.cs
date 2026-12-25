using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell spends no spell slot. Runs at the Spell Cast or the Shapes Spell moment.
    public sealed class SpellKeepsSlotEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Keeps Slot";

        public SpellKeepsSlotEffect()
            : base(Name, false)
        {
        }

        public SpellKeepsSlotEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.Outcome.KeepsSpellSlot = true;
            return "Keeps the slot";
        }

        protected override BaseEffect DoCopy()
        {
            SpellKeepsSlotEffect NewEffect = new SpellKeepsSlotEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
