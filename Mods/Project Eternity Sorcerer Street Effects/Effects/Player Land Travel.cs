using Microsoft.Xna.Framework;
using static ProjectEternity.Core.Units.UnitMapComponent;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //Moves a player to a territory, plays the travel animation and lands the player there.
    public static class PlayerLandTravel
    {
        public static void MovePlayerAndLand(SorcererStreetMap Map, int TravelerIndex, TerrainSorcererStreet Destination, string TravelAnimationPath)
        {
            Player Traveler = Map.ListPlayer[TravelerIndex];
            Traveler.GamePiece.Direction = DirectionNone;
            Traveler.GamePiece.SetPosition(Map.GetFinalPosition(Destination.WorldPosition) + new Vector3(Map.TileSize.X / 2, Map.TileSize.Y / 2, 0));
            ActionPanelSpellLanding Landing = new ActionPanelSpellLanding(Map, TravelerIndex);
            if (Map.Content != null && !Map.IsServer && TravelAnimationPath.Length > 0)
            {
                Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelShrineEventAnimation(Map, TravelerIndex, TravelAnimationPath, Landing));
            }
            else
            {
                Map.ListActionMenuChoice.AddToPanelListAndSelect(Landing);
            }
        }
    }
}
