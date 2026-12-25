using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Whatever holds its user lets it go once the spell or the action took effect. Added at the Spell Cast moment.
    public sealed class SpellBreaksHoldsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Breaks Holds";

        public SpellBreaksHoldsEffect()
            : base(Name, false)
        {
        }

        public SpellBreaksHoldsEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.ListFollowUp.Add(new SpellBrokenHoldsFollowUp());
            return "Breaks the holds";
        }

        protected override BaseEffect DoCopy()
        {
            SpellBreaksHoldsEffect NewEffect = new SpellBreaksHoldsEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
