using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Lets the spell be cast. A spell with skills for the Spell Cast Check moment is cast only once one of them runs this effect, such as one that requires a stance.
    public sealed class AllowSpellCastEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Allow Spell Cast";

        public AllowSpellCastEffect()
            : base(Name, false)
        {
        }

        public AllowSpellCastEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.CastAllowed = true;
            return Name;
        }

        protected override BaseEffect DoCopy()
        {
            AllowSpellCastEffect NewEffect = new AllowSpellCastEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
