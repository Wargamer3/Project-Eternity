using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Where someone who is followed was when the way to them was planned. Such a way ends at the edge of the chunk when it goes through several of them, so it can't be compared
    // with where they are now: it is planned again once they went further.
    public sealed class PursuedPlace
    {
        private const float MovedMeters = 3f;

        private Vector3 PlannedPlace;

        public void NotePlan(PlayerCharacter PursuedCharacter)
        {
            PlannedPlace = GetWorldPlace(PursuedCharacter);
        }

        public bool NeedsNewPlan(PlayerCharacter Pursuer, PlayerCharacter PursuedCharacter)
        {
            return Pursuer.SharedMapContex.CurrentMapInfo == PursuedCharacter.SharedMapContex.CurrentMapInfo
                || Vector3.Distance(PlannedPlace, GetWorldPlace(PursuedCharacter)) > MovedMeters * PracticeMath.UnitsPerMeter;
        }

        // From above, with the height last, as the positions of the characters.
        private static Vector3 GetWorldPlace(PlayerCharacter PursuedCharacter)
        {
            Vector3 Corner = ChunkOrigin.Shift(PursuedCharacter.SharedMapContex.CurrentMapInfo);
            return new Vector3(PursuedCharacter.Position.X + Corner.X, PursuedCharacter.Position.Y + Corner.Z, PursuedCharacter.Position.Z);
        }
    }
}
