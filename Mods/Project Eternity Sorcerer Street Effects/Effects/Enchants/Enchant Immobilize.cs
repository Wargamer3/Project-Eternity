using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The creature cannot be moved with a territory command.
    /// </summary>
    public sealed class EnchantImmobilizeEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Immobilize";

        public EnchantImmobilizeEffect()
            : this(null)
        {
        }

        public EnchantImmobilizeEffect(SorcererStreetBattleParams Params)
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

        public override bool PreviewForAI()
        {
            AIExpectedCreatureState ExpectedCreatureState = Params.AIEffectPreview.ExpectedCreatureState;
            if (ExpectedCreatureState == null)
            {
                return false;
            }

            //A creature that cannot move only loses its invasions.
            ExpectedCreatureState.SetEnchantmentGoldEstimate(Name, -ExpectedCreatureState.ST);
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            LocalContext.SelfCreature.Creature.Enchant = EnchantHelper.CreatePassiveEnchant(Name, new CreatureMovementLimitEffect(Params), IconHolder.Icons.sprCreatureParalysis);
            return "Immobilize";
        }

        protected override BaseEffect DoCopy()
        {
            return new EnchantImmobilizeEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
