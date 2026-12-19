using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The bodies an aura reaches: the living allies of its source within the radius, not the source itself.
    public static class ArenaAura
    {
        public static List<ArenaFighter> GetAlliesInRadius(ArenaMatch Match, PlayerCharacter Source, float RadiusMeters)
        {
            List<ArenaFighter> ListAlly = new List<ArenaFighter>();
            ArenaFighter SourceFighter = Match.Fight.GetFighter(Source);
            Vector3 SourcePosition = ArenaGround.GetWorldPosition(Source);
            float RadiusUnits = RadiusMeters * PracticeMath.UnitsPerMeter;
            foreach (ArenaFighter ActiveFighter in Match.Fight.ListFighter)
            {
                if (ActiveFighter == SourceFighter || ActiveFighter.IsDead() || ActiveFighter.Team != SourceFighter.Team)
                {
                    continue;
                }

                Vector3 Offset = ArenaGround.GetWorldPosition(ActiveFighter.Character) - SourcePosition;
                if (Offset.X * Offset.X + Offset.Y * Offset.Y <= RadiusUnits * RadiusUnits)
                {
                    ListAlly.Add(ActiveFighter);
                }
            }

            return ListAlly;
        }
    }
}
