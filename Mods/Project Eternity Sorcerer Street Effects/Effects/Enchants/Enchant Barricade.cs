using System.IO;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Effects;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //For 3 rounds, the toll of target territory is raised by 30%.
    public sealed class EnchantBarricadeEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Barricade";

        private const int Turns = 3;

        public EnchantBarricadeEffect()
            : base(Name, false)
        {
        }

        public EnchantBarricadeEffect(SorcererStreetBattleParams Params)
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

            ExpectedCreatureState.SetEnchantmentGoldEstimate(Name, ExpectedCreatureState.GetTollValue(Params.Map) * 3 / 10 * Turns);
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            ChangeTollEffect RaisedToll = new ChangeTollEffect(Params);
            RaisedToll.SignOperator = Core.Operators.SignOperators.MultiplicatedEqual;
            RaisedToll.TollModifier = "1.3";
            RaisedToll.Lifetime[0].LifetimeType = SkillEffect.LifetimeTypeTurns;
            RaisedToll.Lifetime[0].LifetimeTypeValue = Turns;

            LocalContext.SelfCreature.Creature.Enchant = EnchantHelper.CreateEnchant(Name, new SorcererStreetEnchantPhaseRequirement(Params), RaisedToll, IconHolder.Icons.sprCreatureGreed);
            return "Barricade";
        }

        protected override BaseEffect DoCopy()
        {
            return new EnchantBarricadeEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
