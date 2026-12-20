using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A creature that isn't hostile to the spell user fails its save against the spell without rolling, as a willing creature that agrees to swap places.
    // Added at the Spell Cast moment.
    public sealed class SpellWillingCreaturesFailEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Willing Creatures Fail";

        public SpellWillingCreaturesFailEffect()
            : base(Name, false)
        {
        }

        public SpellWillingCreaturesFailEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.Outcome.WillingCreaturesFail = true;
            return "Willing creatures fail";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellWillingCreaturesFailEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
