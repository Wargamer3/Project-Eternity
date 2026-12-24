using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //Lays a mine on the land where the player stands. The next player who stops there loses half of their magic.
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
            if (Preview.SpellContext == null)
            {
                return false;
            }

            TerrainSorcererStreet MinedLand = Params.Map.GetTerrain(Preview.SpellContext.SpellUser.GamePiece.Position);
            if (MinedLand.Enchant != null || (MinedLand.DefendingCreature != null && MinedLand.DefendingCreature.Enchant != null))
            {
                Preview.TargetExcludedByAI = true;
            }

            Preview.ResourceEstimates.AddBoardGoldEstimate(SpellBoardValue.GetWaitingEffectValueForAI(Params.Map, Preview, MinedLand, CreateStopEffect()));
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
            Enchant MineEnchant = EnchantHelper.CreatePassiveEnchant(Name, CreateStopEffect(), IconHolder.Icons.sprCreatureQuicksand);
            EnchantHelper.EnchantLandUnderPlayer(Params.Map, Params.GlobalContext, LocalContext.SelfCreature.Owner, MineEnchant);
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
