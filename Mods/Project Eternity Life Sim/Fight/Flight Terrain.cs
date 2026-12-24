using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The difficult terrain the zones of spells are for a creature that flies through them, as a cloud of ash.
    public static class FlightTerrain
    {
        // The movement the flight costs past its distance, measured foot by foot along its straight line. Its points are in the frame of the flyer's chunk.
        public static float GetExtraCost(Skirmish Fight, PlayerCharacter Flyer, Vector3 Destination)
        {
            List<SpellZone> ListSlowingZone = new List<SpellZone>();
            foreach (SpellZone ActiveZone in Fight.GetSpellZones())
            {
                if (ActiveZone.SlowsMovement() && ActiveZone.Terrain.SlowedMove != SpellZoneTerrain.SlowedMoves.Ground)
                {
                    ListSlowingZone.Add(ActiveZone);
                }
            }

            if (ListSlowingZone.Count == 0)
            {
                return 0f;
            }

            int IgnoredMoveCost = IgnoredTerrain.GetMoveCost(Flyer);
            MapInfo Frame = CombatFrame.FrameOf(Flyer);
            Vector3 Offset = Destination - Flyer.Position;
            float Length = Offset.Length();
            float Foot = PracticeMath.ToUnits(1f);
            float ExtraCost = 0f;
            for (float D = 0f; D < Length; D += Foot)
            {
                float PieceLength = Math.Min(Foot, Length - D);
                Vector3 Middle = Flyer.Position + Offset * ((D + PieceLength * .5f) / Length);
                int ExtraMoveCost = 0;
                foreach (SpellZone SlowingZone in ListSlowingZone)
                {
                    ExtraMoveCost = Math.Max(ExtraMoveCost, SlowingZone.GetExtraMoveCost(Flyer, true, Middle, Frame));
                }

                ExtraCost += PieceLength * Math.Max(0, ExtraMoveCost - IgnoredMoveCost);
            }

            return ExtraCost;
        }
    }
}
