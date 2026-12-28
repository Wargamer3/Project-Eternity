using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Only the spell user and its allies walk on the barrier laid as a bridge. Added at the Spell Cast moment after the barrier.
    public sealed class SpellBarrierCarriesAlliesEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Barrier Carries Allies";

        public SpellBarrierCarriesAlliesEffect()
            : base(Name, false)
        {
        }

        public SpellBarrierCarriesAlliesEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.Barrier.CarriesOnlyAllies = true;
            return "Carries allies";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellBarrierCarriesAlliesEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
