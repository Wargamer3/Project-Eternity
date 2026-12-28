using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Clears the squares of the zones of spells: as creatures move through them, with an Interact action beside one, by an attack at one, or with the damage of an
    // area. A spell ends once every square of its zone is cleared.
    public static class SpellZoneClearing
    {
        // Follows the creatures from square to square. The Spell Zone Square Enter moment runs for each one a creature moves into, and a square that is cleared once
        // entered, or by the creature that leaves it, is.
        public static void FollowCreatures(Skirmish Fight, SpellZone SquaredZone)
        {
            SpellZoneSquares Squares = SquaredZone.Squares;
            foreach (PlayerCharacter Creature in Fight.Bodies)
            {
                Vector3 Position = SquaredZone.GetPlacedPosition(Creature.Position, CombatFrame.FrameOf(Creature));
                Point StoodSquare = Squares.GetSquare(Position);
                if (!Squares.HasCreature(Creature))
                {
                    // One that joined the fight didn't move into its square.
                    Squares.PlaceCreature(Creature, StoodSquare);
                    continue;
                }

                Point LeftSquare = Squares.GetSquareOf(Creature);
                if (LeftSquare == StoodSquare || !Squares.IsWellInside(Position))
                {
                    continue;
                }

                if (SquaredZone.IsClearingSquares(Creature))
                {
                    Squares.ClearSquare(LeftSquare);
                }

                Squares.PlaceCreature(Creature, StoodSquare);
                if (SquaredZone.Contains(Fight, Creature) && (!Squares.Rules.OnGroundOnly || IsOnGround(Creature)))
                {
                    EnterSquare(Fight, SquaredZone, Creature, StoodSquare);
                }
            }

            EndClearedSpell(Fight, SquaredZone);
        }

        private static bool IsOnGround(PlayerCharacter Creature)
        {
            return Creature.Movement.IsGroundedForCombat() && !OverworldEncounter.IsHoldingFlight(Creature);
        }

        private static void EnterSquare(Skirmish Fight, SpellZone SquaredZone, PlayerCharacter Creature, Point EnteredSquare)
        {
            CastableSpell SourceCastableSpell = SquaredZone.SourceSpell.SourceCastableSpell;
            if (IgnoredTerrain.IgnoresHazards(Creature) || !SourceCastableSpell.CanAffect(Fight, Creature))
            {
                return;
            }

            // Cleared first: what the square does to the creature is the last thing it does.
            if (SquaredZone.Squares.Rules.ClearedOnceEntered)
            {
                SquaredZone.Squares.ClearSquare(EnteredSquare);
            }

            if (SquaredZone.Squares.Rules.ClearsWholeArea)
            {
                SquaredZone.Squares.ClearAreaAt(SquaredZone.GetPlacedArea(), EnteredSquare);
            }

            SourceCastableSpell.ApplyZoneMoment(Fight, SquaredZone, Creature, LifeSimRequirement.SpellZoneSquareEnterRequirementName);
        }

        private static void EndClearedSpell(Skirmish Fight, SpellZone SquaredZone)
        {
            if (SquaredZone.Squares.GetSquares(SquaredZone.GetPlacedArea()).Count == 0)
            {
                Fight.Report(new CombatLogLine().AddText("Nothing is left of ").AddAction(SquaredZone.SourceSpell.CastSpell.Name).AddText("."));
                SquaredZone.SourceSpell.SpellUser.ActiveSpells.EndSpell(SquaredZone.SourceSpell);
            }
        }

        // The squares the creature can clear with an Interact action: its own and those beside it.
        public static List<SpellZoneSquareTarget> GetInteractTargets(Skirmish Fight, PlayerCharacter Creature)
        {
            List<SpellZoneSquareTarget> ListTarget = new List<SpellZoneSquareTarget>();
            foreach (SpellZone SquaredZone in Fight.GetSpellZones())
            {
                if (SquaredZone.Squares == null || !SquaredZone.Squares.Rules.ClearedByInteract)
                {
                    continue;
                }

                Vector3 Position = SquaredZone.GetPlacedPosition(Creature.Position, CombatFrame.FrameOf(Creature));
                foreach (Point Square in SquaredZone.Squares.GetSquares(SquaredZone.GetPlacedArea()))
                {
                    if (SquaredZone.Squares.IsWithinReach(Square, Position, Creature.CreatureSize.GetSpaceRadiusUnits()))
                    {
                        ListTarget.Add(new SpellZoneSquareTarget(SquaredZone, Square));
                    }
                }
            }

            return ListTarget;
        }

        public static void ClearWithInteract(OverworldEncounter Encounter, PlayerCharacter Creature, CharacterCapability Capability, SpellZoneSquareTarget Target, int ActionCost)
        {
            Creature.Combat.SpendEncounterActions(ActionCost);
            CreatureAction ClearAction = new CreatureAction(Encounter.Fight, Creature, CreatureAction.Kinds.Other, CreatureAction.Scopes.Whole, Capability, null);
            Encounter.Fight.StartAction(ClearAction, new EncounterClearSquareAction(Encounter, Creature, Capability, Target));
        }

        public static void ClearByHand(Skirmish Fight, PlayerCharacter Creature, SpellZoneSquareTarget Target)
        {
            Target.Zone.Squares.ClearSquare(Target.Square);
            Fight.Report(new CombatLogLine().AddCombatant(Creature).AddText(" clears a square of ").AddAction(Target.Zone.SourceSpell.CastSpell.Name).AddText("."));
            EndClearedSpell(Fight, Target.Zone);
        }

        // The square at the point an attack can clear, as a square of a web. The point is in the frame of the map given. Null when there is none.
        public static SpellZoneSquareTarget GetAttackedSquare(Skirmish Fight, Vector3 AttackedPoint, MapInfo Frame)
        {
            foreach (SpellZone SquaredZone in Fight.GetSpellZones())
            {
                if (SquaredZone.Squares != null && SquaredZone.Squares.Rules.IsClearedByDamage() && SquaredZone.ContainsPoint(AttackedPoint, Frame))
                {
                    return new SpellZoneSquareTarget(SquaredZone, SquaredZone.Squares.GetSquare(SquaredZone.GetPlacedPosition(AttackedPoint, Frame)));
                }
            }

            return null;
        }

        // The damage of an attack that hit the square clears it when it is enough.
        public static void DamageSquare(Skirmish Fight, SpellZoneSquareTarget Target, Dictionary<string, int> DicDamageByType)
        {
            string SpellName = Target.Zone.SourceSpell.CastSpell.Name;
            if (!Target.Zone.Squares.Rules.IsClearedBy(DicDamageByType))
            {
                Fight.ReportOutcome(new CombatLogLine().AddAction(SpellName).AddText(" holds."));
                return;
            }

            Target.Zone.Squares.ClearSquare(Target.Square);
            Fight.ReportOutcome(new CombatLogLine().AddText("A square of ").AddAction(SpellName).AddText(" is cleared."));
            EndClearedSpell(Fight, Target.Zone);
        }

        // The damage of a spell's area clears each square in it: squares fail their saves. The zone of the spell that deals the damage is spared by it.
        public static void DamageSquaresInArea(Skirmish Fight, string SpellName, SpellDamageArea Area, Dictionary<string, int> DicDamageByType, ActiveSpell DamagingSpell)
        {
            foreach (SpellZone SquaredZone in Fight.GetSpellZones())
            {
                if (SquaredZone.Squares == null || SquaredZone.SourceSpell == DamagingSpell || !SquaredZone.Squares.Rules.IsClearedBy(DicDamageByType))
                {
                    continue;
                }

                SpellDamageArea ZoneArea = SquaredZone.GetPlacedArea();
                SpellDamageArea DamagedArea = Area.InFrame(ZoneArea.Frame);
                int ClearedSquares = 0;
                foreach (Point Square in SquaredZone.Squares.GetSquares(ZoneArea))
                {
                    if (DamagedArea.Contains(SquaredZone.Squares.GetCenter(Square)))
                    {
                        SquaredZone.Squares.ClearSquare(Square);
                        ClearedSquares++;
                    }
                }

                if (ClearedSquares > 0)
                {
                    Fight.Report(new CombatLogLine().AddAction(SpellName).AddText(" clears ").AddNumber(ClearedSquares).AddText(" squares of ")
                        .AddAction(SquaredZone.SourceSpell.CastSpell.Name).AddText("."));
                    EndClearedSpell(Fight, SquaredZone);
                }
            }
        }
    }
}
