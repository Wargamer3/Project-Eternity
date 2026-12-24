using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The user of the spell Shoves a creature in the zone of the spell with its spell attack modifier. Runs at the Spell Cast moment, and at the Spell Sustain moment.
    public sealed class SpellShoveEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Shove";

        public SpellShoveEffect()
            : base(Name, false)
        {
        }

        public SpellShoveEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.ListFollowUp.Add(new SpellShoveFollowUp());
            return "Shove with the spell";
        }

        protected override BaseEffect DoCopy()
        {
            SpellShoveEffect NewEffect = new SpellShoveEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
