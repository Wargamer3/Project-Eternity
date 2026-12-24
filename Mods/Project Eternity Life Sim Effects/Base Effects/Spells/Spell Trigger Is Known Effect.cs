using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the Spell Cast moment, the creatures the spell affects know what it answers: their menus say so of the actions that would bring its damage, and the AI counts it.
    public sealed class SpellTriggerIsKnownEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Trigger Is Known";

        public SpellTriggerIsKnownEffect()
            : base(Name, false)
        {
        }

        public SpellTriggerIsKnownEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.LastingSpell.IsTriggerKnown = true;
            return "Its target knows what triggers it";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellTriggerIsKnownEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
