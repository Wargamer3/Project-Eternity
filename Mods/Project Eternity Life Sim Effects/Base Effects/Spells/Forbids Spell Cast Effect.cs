using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character can't cast the spell now, as a second hex in the same turn. Its traits and feats run it at the Spell Cast Check moment of each of its spells.
    public sealed class ForbidsSpellCastEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Forbids Spell Cast";

        public ForbidsSpellCastEffect()
            : base(Name, false)
        {
        }

        public ForbidsSpellCastEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.CastForbidden = true;
            return "Forbids the spell";
        }

        protected override BaseEffect DoCopy()
        {
            ForbidsSpellCastEffect NewEffect = new ForbidsSpellCastEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
