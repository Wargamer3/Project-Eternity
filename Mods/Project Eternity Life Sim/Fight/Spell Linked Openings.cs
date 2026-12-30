using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Two openings a spell links, the two pieces of its zone: a creature whose move ends in one comes out of the other as part of that move, then goes on with what is left of it.
    // A creature the AI plays only goes through to come nearer to its foes.
    public sealed class SpellLinkedOpenings
    {
        // The shortest move that is worth going on with.
        private const float LeastLeftFeet = 5f;

        // Only the first one leads to the other.
        public readonly bool IsOneWay;
        // Those that stand in an opening since they came out of it, or since it appeared: they don't go through until they leave it.
        private readonly List<PlayerCharacter> ListStandingCreature;

        public SpellLinkedOpenings(bool IsOneWay)
        {
            this.IsOneWay = IsOneWay;
            ListStandingCreature = new List<PlayerCharacter>();
        }

        // -1 for a creature that stands in neither.
        private static int GetOpeningIndex(List<SpellDamageArea> ListOpening, PlayerCharacter Creature)
        {
            for (int O = 0; O < ListOpening.Count; O++)
            {
                if (ListOpening[O].InFrame(CombatFrame.FrameOf(Creature)).Contains(Creature.Position))
                {
                    return O;
                }
            }

            return -1;
        }

        public void NoteStandingCreatures(Skirmish Fight, SpellZone OpeningZone)
        {
            List<SpellDamageArea> ListOpening = OpeningZone.GetPlacedArea().GetPieces();
            foreach (PlayerCharacter Creature in Fight.Bodies)
            {
                if (GetOpeningIndex(ListOpening, Creature) >= 0)
                {
                    ListStandingCreature.Add(Creature);
                }
            }
        }

        public void Follow(OverworldEncounter Encounter, SpellZone OpeningZone)
        {
            List<SpellDamageArea> ListOpening = OpeningZone.GetPlacedArea().GetPieces();
            foreach (PlayerCharacter Creature in new List<PlayerCharacter>(Encounter.Fight.Bodies))
            {
                int OpeningIndex = GetOpeningIndex(ListOpening, Creature);
                if (OpeningIndex < 0)
                {
                    ListStandingCreature.Remove(Creature);
                }
                else if (!ListStandingCreature.Contains(Creature) && !Encounter.IsMoving(Creature))
                {
                    ListStandingCreature.Add(Creature);
                    if ((OpeningIndex == 0 || !IsOneWay) && GoesThrough(Encounter, Creature, ListOpening[1 - OpeningIndex]))
                    {
                        Send(Encounter, OpeningZone.SourceSpell, Creature, ListOpening[1 - OpeningIndex]);
                    }
                }
            }
        }

        private static bool GoesThrough(OverworldEncounter Encounter, PlayerCharacter Creature, SpellDamageArea OtherOpening)
        {
            if (Creature.CurrentHP <= 0 || Creature.Combat.Immobilized)
            {
                return false;
            }

            bool IsPlayed = ActionCombat.IsPlayed(Creature) || OverworldEncounter.GetManualUser(Creature) != null;
            return IsPlayed || BringsNearerToFoe(Encounter.Fight, Creature, GetCenterFor(Creature, OtherOpening));
        }

        private static bool BringsNearerToFoe(Skirmish Fight, PlayerCharacter Creature, Vector3 Point)
        {
            float NearestDistance = float.MaxValue;
            float NearestDistanceThere = float.MaxValue;
            foreach (PlayerCharacter Foe in Fight.Bodies)
            {
                if (Foe.CurrentHP > 0 && Fight.Relations.IsHostile(Creature, Foe))
                {
                    Vector3 FoePosition = CombatFrame.PositionSeenBy(Creature, Foe);
                    NearestDistance = Math.Min(NearestDistance, Vector3.Distance(FoePosition, Creature.Position));
                    NearestDistanceThere = Math.Min(NearestDistanceThere, Vector3.Distance(FoePosition, Point));
                }
            }

            return NearestDistanceThere < NearestDistance;
        }

        private static Vector3 GetCenterFor(PlayerCharacter Creature, SpellDamageArea Opening)
        {
            return CombatFrame.PointForCreature(Creature, Opening.Origin, Opening.Frame);
        }

        // The creature comes out in the other opening, or as near to it as there is room.
        private static void Send(OverworldEncounter Encounter, ActiveSpell SourceSpell, PlayerCharacter Creature, SpellDamageArea OtherOpening)
        {
            Vector3 Arrival;
            bool HasRoom = LandingSpace.GetNearestArrival(Encounter.Fight, Creature, GetCenterFor(Creature, OtherOpening), out Arrival);
            if (!HasRoom || PlanarBars.StopsTeleport(Encounter.Fight, Creature, Arrival, SourceSpell))
            {
                return;
            }

            float LeftUnits = Creature.Combat.LeftMoveUnits;
            Creature.Combat.LeftMoveUnits = 0f;
            Creature.Movement.PlaceAt(Arrival);
            Creature.Combat.Fall.Reset(Creature, Creature.Position.Z);
            Encounter.Fight.ReportOutcome(new CombatLogLine().AddCombatant(Creature).AddText(" goes through ").AddAction(SourceSpell.CastSpell.Name).AddText("."));
            int LeftFeet = Convert.ToInt32(Math.Floor(LeftUnits / PracticeMath.ToUnits(1f)));
            if (LeftFeet < LeastLeftFeet || Encounter.RealTime)
            {
                return;
            }

            GrantedMoveRules LeftMoveRules = new GrantedMoveRules();
            LeftMoveRules.AllowedMoves = GrantedMoveRules.Moves.Stride;
            LeftMoveRules.Distance = GrantedMoveRules.Distances.Feet;
            LeftMoveRules.DistanceFeet = LeftFeet;
            List<GrantedMove> ListLeftMove = new List<GrantedMove>();
            ListLeftMove.Add(new GrantedMove(Creature, null, SourceSpell.CastSpell.Name, LeftMoveRules));
            Encounter.Fight.StartSequence(new EncounterGrantedMoves(Encounter, ListLeftMove), Creature);
        }
    }
}
