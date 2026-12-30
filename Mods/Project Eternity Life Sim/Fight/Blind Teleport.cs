using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A creature a spell sends somewhere nobody chooses.
    public static class BlindTeleport
    {
        private const float StepFeet = 5f;

        // To a free space drawn at random within the distance.
        public static void SendAway(Skirmish Fight, PlayerCharacter Creature, int DistanceFeet, ActiveSpell SourceSpell)
        {
            List<Vector3> ListArrival = new List<Vector3>();
            for (float F = StepFeet; F <= DistanceFeet; F += StepFeet)
            {
                ListArrival.AddRange(LandingSpace.GetArrivalsAround(Fight, Creature, PracticeMath.ToUnits(F)));
            }

            if (ListArrival.Count > 0)
            {
                Send(Fight, Creature, ListArrival[RandomHelper.Next(ListArrival.Count)], SourceSpell);
            }
        }

        // Out of one of the areas of the spell drawn at random, by the side it went out of the one it was in. The same area lets it go.
        public static void SendOutOfOtherArea(Skirmish Fight, PlayerCharacter Creature, ActiveSpell SourceSpell)
        {
            foreach (SpellZone CreasedZone in SourceSpell.ListZone)
            {
                if (!CreasedZone.IsPlaced())
                {
                    continue;
                }

                List<SpellDamageArea> ListPiece = CreasedZone.GetPlacedArea().InFrame(CombatFrame.FrameOf(Creature)).GetPieces();
                SpellDamageArea LeftPiece = GetNearestPiece(ListPiece, Creature.Position);
                SpellDamageArea DrawnPiece = ListPiece[RandomHelper.Next(ListPiece.Count)];
                Vector3 Arrival;
                if (DrawnPiece != LeftPiece && LandingSpace.GetNearestArrival(Fight, Creature, Creature.Position + DrawnPiece.Origin - LeftPiece.Origin, out Arrival))
                {
                    Send(Fight, Creature, Arrival, SourceSpell);
                }

                return;
            }
        }

        private static SpellDamageArea GetNearestPiece(List<SpellDamageArea> ListPiece, Vector3 Point)
        {
            SpellDamageArea NearestPiece = ListPiece[0];
            foreach (SpellDamageArea ActivePiece in ListPiece)
            {
                if (Vector3.Distance(ActivePiece.Origin, Point) < Vector3.Distance(NearestPiece.Origin, Point))
                {
                    NearestPiece = ActivePiece;
                }
            }

            return NearestPiece;
        }

        private static void Send(Skirmish Fight, PlayerCharacter Creature, Vector3 Arrival, ActiveSpell SourceSpell)
        {
            if (PlanarBars.StopsTeleport(Fight, Creature, Arrival, SourceSpell))
            {
                return;
            }

            Creature.Combat.CombatEncounter.StopMove(Creature);
            Creature.Movement.PlaceAt(Arrival);
            Creature.Combat.Fall.Reset(Creature, Creature.Position.Z);
            Fight.ReportOutcome(new CombatLogLine().AddCombatant(Creature).AddText(" finds itself somewhere else."));
        }
    }
}
