using System.IO;
using ProjectEternity.Core.Item;
using Microsoft.Xna.Framework;
using static ProjectEternity.Core.Units.UnitMapComponent;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //Every other player goes to the square of the target player, and the spell user stops there instead of rolling.
    public sealed class GatherPlayersEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Gather Players";

        public GatherPlayersEffect()
            : base(Name, false)
        {
        }

        public GatherPlayersEffect(SorcererStreetBattleParams Params)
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

            SorcererStreetMap Map = Params.Map;
            Player SpellUser = Preview.SpellContext.SpellUser;
            TerrainSorcererStreet Destination = Map.GetTerrain(Preview.SpellContext.Target.GamePiece.Position);
            decimal GoldValue = 0;
            foreach (Player GatheredPlayer in Map.ListPlayer)
            {
                if (GatheredPlayer.TeamIndex < 0)
                {
                    continue;
                }

                AIMovementForecast Forecast = Preview.GetMovementForecastForAI(Map, GatheredPlayer);
                Player.PlayerAbilities Abilities = GatheredPlayer.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant);
                decimal CurrentRollValue = Forecast.GetExpectedRollValue(Abilities);
                if (GatheredPlayer == SpellUser)
                {
                    GoldValue += Forecast.GetImmediateLandingValue(Destination) - CurrentRollValue;
                    continue;
                }

                decimal RollValueChange = Forecast.GetExpectedRollValue(Abilities, Destination.WorldPosition, DirectionNone) - CurrentRollValue;
                if (GatheredPlayer.TeamIndex == SpellUser.TeamIndex)
                {
                    GoldValue += RollValueChange;
                }
                else
                {
                    GoldValue -= RollValueChange;
                }
            }

            Preview.ResourceEstimates.AddBoardGoldEstimate(decimal.ToInt64(decimal.Truncate(GoldValue)));
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            SorcererStreetMap Map = Params.Map;
            TerrainSorcererStreet Destination = Map.GetTerrain(LocalContext.SpellContext.Target.GamePiece.Position);
            Vector3 GatheringPosition = Map.GetFinalPosition(Destination.WorldPosition) + new Vector3(Map.TileSize.X / 2, Map.TileSize.Y / 2, 0);
            foreach (Player GatheredPlayer in Map.ListPlayer)
            {
                if (GatheredPlayer.TeamIndex >= 0 && GatheredPlayer != LocalContext.SpellContext.Target)
                {
                    GatheredPlayer.GamePiece.SetPosition(GatheringPosition);
                    GatheredPlayer.GamePiece.Direction = DirectionNone;
                }
            }

            SorcererStreetAudio.PlayWarp(Map);
            Map.SetPendingArrival(string.Empty);
            return "Players gathered";
        }

        protected override BaseEffect DoCopy()
        {
            return new GatherPlayersEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
