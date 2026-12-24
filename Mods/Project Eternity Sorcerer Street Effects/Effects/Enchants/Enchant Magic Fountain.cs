using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //The first player who stops on the land gains 400G.
    public sealed class EnchantMagicFountainEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Magic Fountain";

        public EnchantMagicFountainEffect()
            : base(Name, false)
        {
        }

        public EnchantMagicFountainEffect(SorcererStreetBattleParams Params)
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
            AIEffectPreview Preview = Params.AIEffectPreview;
            if (Preview.SpellContext == null || Preview.SpellContext.Terrain == null)
            {
                return false;
            }

            if (Preview.SpellContext.Terrain.Enchant != null)
            {
                Preview.TargetExcludedByAI = true;
            }

            if (Preview.ExpectedCreatureState != null)
            {
                Preview.ExpectedCreatureState.SetEnchantmentGoldEstimate(Name, 0);
            }

            Preview.ResourceEstimates.AddBoardGoldEstimate(SpellBoardValue.GetWaitingEffectValueForAI(Params.Map, Preview, Preview.SpellContext.Terrain, CreateStopEffect()));
            return true;
        }

        private GainGoldEffect CreateStopEffect()
        {
            GainGoldEffect StopEffect = new GainGoldEffect(Params);
            StopEffect.Target = GainGoldEffect.Targets.SelectedPlayer;
            StopEffect.Value = "400";
            return StopEffect;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            LocalContext.ActiveTerrain.Enchant = EnchantHelper.CreatePassiveEnchant(Name, CreateStopEffect(), IconHolder.Icons.sprCreatureGreed);
            return "Magic Fountain";
        }

        protected override BaseEffect DoCopy()
        {
            return new EnchantMagicFountainEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
