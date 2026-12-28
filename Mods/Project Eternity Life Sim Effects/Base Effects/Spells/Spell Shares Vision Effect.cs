using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell user and the creatures the spell affects see as well as the one of them that sees best in the dark, as through each other's eyes. Added at the Spell Cast
    // moment.
    public sealed class SpellSharesVisionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Shares Vision";

        public SpellSharesVisionEffect()
            : base(Name, false)
        {
        }

        public SpellSharesVisionEffect(LifeSimCharacterParams Params)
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
            ActiveSpell LastingSpell = Params.SpellCastContext.LastingSpell;
            LastingSpell.SharesVision = true;
            return "Shares its vision";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellSharesVisionEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
