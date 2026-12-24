using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The creature cannot be replaced with the exchange territory command.
    /// </summary>
    public sealed class CreatureExchangeLimitEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Creature Exchange Limit";

        public CreatureExchangeLimitEffect()
            : this(null)
        {
        }

        public CreatureExchangeLimitEffect(SorcererStreetBattleParams Params)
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

        protected override string DoExecuteSorcererStreetEffect()
        {
            LocalContext.SelfCreature.Creature.GetCurrentAbilities(LocalContext.EffectActivationPhase).ExchangeLimit = true;
            return null;
        }

        protected override BaseEffect DoCopy()
        {
            return new CreatureExchangeLimitEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
