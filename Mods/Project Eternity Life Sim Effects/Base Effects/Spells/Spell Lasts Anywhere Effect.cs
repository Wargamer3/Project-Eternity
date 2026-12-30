using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell goes on after a fight and can be cast outside one, even when it has no set time, as the shape of another person that its user keeps for as long as it
    // wants. Added at the Spell Cast moment.
    public sealed class SpellLastsAnywhereEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Lasts Anywhere";

        public SpellLastsAnywhereEffect()
            : base(Name, false)
        {
        }

        public SpellLastsAnywhereEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.LastingSpell.LastsAnywhere = true;
            return "Lasts anywhere";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellLastsAnywhereEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
