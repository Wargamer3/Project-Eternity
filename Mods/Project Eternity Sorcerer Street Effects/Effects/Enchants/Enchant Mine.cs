using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //The first player who stops on the land loses half of their magic.
    public sealed class EnchantMineEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Mine";

        public EnchantMineEffect()
            : base(Name, false)
        {
        }

        public EnchantMineEffect(SorcererStreetBattleParams Params)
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

            Preview.ResourceEstimates.AddBoardGoldEstimate(SpellBoardValue.GetWaitingEffectValueForAI(Params.Map, Preview, CreateStopEffect()));
            return true;
        }

        private GainGoldEffect CreateStopEffect()
        {
            GainGoldEffect StopEffect = new GainGoldEffect(Params);
            StopEffect.Target = GainGoldEffect.Targets.SelectedPlayer;
            StopEffect.Value = "-targetplayer.gold/2";
            return StopEffect;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            LocalContext.ActiveTerrain.Enchant = EnchantHelper.CreatePassiveEnchant(Name, CreateStopEffect(), IconHolder.Icons.sprCreatureQuicksand);
            return "Mine";
        }

        protected override BaseEffect DoCopy()
        {
            return new EnchantMineEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
