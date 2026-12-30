using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The leashes the spells of a fight keep creatures on (CreatureLeash): what they stop, what they drag, and when they break.
    public static class CreatureLeashes
    {
        // How far a creature dragged behind another one can be from it before what moved them apart counts as a teleportation.
        private const float FarthestDragFeet = 20f;

        public static List<CreatureLeash> GetLeashesOn(PlayerCharacter Creature)
        {
            List<CreatureLeash> ListLeash = new List<CreatureLeash>();
            foreach (ActiveSpell AffectingSpell in Creature.ActiveSpells.GetAffectingSpells())
            {
                AddLeashesOn(Creature, AffectingSpell, ListLeash);
            }

            // Those that tie the user of a spell to the creature it holds.
            foreach (ActiveSpell OwnSpell in Creature.ActiveSpells.GetCastSpells())
            {
                AddLeashesOn(Creature, OwnSpell, ListLeash);
            }

            return ListLeash;
        }

        private static void AddLeashesOn(PlayerCharacter Creature, ActiveSpell TyingSpell, List<CreatureLeash> ListLeash)
        {
            foreach (CreatureLeash ActiveLeash in TyingSpell.ListLeash)
            {
                if (ActiveLeash.Creature == Creature && !ListLeash.Contains(ActiveLeash))
                {
                    ListLeash.Add(ActiveLeash);
                }
            }
        }

        // The leashes that keep the creature from going where it wants. One that drags what it is tied to goes freely.
        public static List<CreatureLeash> GetStoppingLeashes(PlayerCharacter Creature)
        {
            List<CreatureLeash> ListStoppingLeash = new List<CreatureLeash>();
            foreach (CreatureLeash ActiveLeash in GetLeashesOn(Creature))
            {
                if (ActiveLeash.Anchor.Creature == null || !Drags(Creature, ActiveLeash.Anchor.Creature))
                {
                    ListStoppingLeash.Add(ActiveLeash);
                }
            }

            return ListStoppingLeash;
        }

        private static bool Drags(PlayerCharacter Dragger, PlayerCharacter DraggedCreature)
        {
            foreach (CreatureLeash ActiveLeash in GetLeashesOn(DraggedCreature))
            {
                if (ActiveLeash.DragsCreature && ActiveLeash.Anchor.Creature == Dragger)
                {
                    return true;
                }
            }

            return false;
        }

        // True when the creature hangs in the air from one that flies.
        public static bool HoldsInAir(PlayerCharacter Creature)
        {
            foreach (CreatureLeash ActiveLeash in GetLeashesOn(Creature))
            {
                if (ActiveLeash.DragsCreature && ActiveLeash.Anchor.Creature != null && OverworldEncounter.IsHoldingFlight(ActiveLeash.Anchor.Creature))
                {
                    return true;
                }
            }

            return false;
        }

        // Every leash of the fight.
        public static List<CreatureLeash> GetLeashes(Skirmish Fight)
        {
            List<CreatureLeash> ListLeash = new List<CreatureLeash>();
            foreach (PlayerCharacter SpellUser in Fight.Bodies)
            {
                foreach (ActiveSpell OwnSpell in SpellUser.ActiveSpells.GetCastSpells())
                {
                    ListLeash.AddRange(OwnSpell.ListLeash);
                }
            }

            return ListLeash;
        }

        // True when a leash keeps the creature from going to the point, in the frame of its chunk.
        public static bool Stops(PlayerCharacter Creature, Vector3 Point)
        {
            foreach (CreatureLeash ActiveLeash in GetStoppingLeashes(Creature))
            {
                if (ActiveLeash.Stops(Creature.Position, Point, CombatFrame.FrameOf(Creature)))
                {
                    return true;
                }
            }

            return false;
        }

        // The spell ties the creature to its user or to the place it is in, or its user to the creature.
        public static void Tie(ActiveSpell SourceSpell, PlayerCharacter Creature, SpellLeash Rules)
        {
            Untie(SourceSpell, Creature);
            if (Rules.Tied != SpellLeash.TiedCreatures.SpellUser)
            {
                SourceSpell.ListLeash.Add(CreatureLeash.Create(SourceSpell, Creature, SourceSpell.SpellUser, Rules));
            }

            if (Rules.Tied != SpellLeash.TiedCreatures.Target)
            {
                SourceSpell.ListLeash.Add(CreatureLeash.Create(SourceSpell, SourceSpell.SpellUser, Creature, Rules));
            }
        }

        // The spell no longer lasts on the creature.
        public static void Untie(ActiveSpell SourceSpell, PlayerCharacter Creature)
        {
            for (int L = SourceSpell.ListLeash.Count - 1; L >= 0; L--)
            {
                if (SourceSpell.ListLeash[L].Creature == Creature || SourceSpell.ListLeash[L].Anchor.Creature == Creature)
                {
                    SourceSpell.ListLeash.RemoveAt(L);
                }
            }
        }

        // Follows the creatures of the fight: what clings to one moves with it, a creature dragged by another comes along, and a leash whose anchor went too far breaks,
        // which ends its spell for the creature.
        public static void Follow(OverworldEncounter Encounter)
        {
            foreach (CreatureLeash ActiveLeash in GetLeashes(Encounter.Fight))
            {
                if (Encounter.IsMoving(ActiveLeash.Creature))
                {
                    continue;
                }

                if (ActiveLeash.DragsCreature && ActiveLeash.IsStretched())
                {
                    Drag(ActiveLeash);
                }

                if (ActiveLeash.IsBroken())
                {
                    Break(Encounter.Fight, ActiveLeash);
                }
            }

            foreach (SpellBarrier StandingBarrier in Encounter.Fight.GetSpellBarriers())
            {
                StandingBarrier.FollowClungCreature();
            }
        }

        // The creature slides along behind its anchor, over the ground or through the air as that one does. Too far at once, it stays where it is.
        private static void Drag(CreatureLeash StretchedLeash)
        {
            PlayerCharacter Creature = StretchedLeash.Creature;
            Vector3 DraggedPosition = StretchedLeash.GetDraggedPosition();
            if (Vector3.Distance(DraggedPosition, Creature.Position) > PracticeMath.ToUnits(FarthestDragFeet))
            {
                return;
            }

            Vector3 Ground;
            if (LandingSpace.GetGround(Creature, DraggedPosition, out Ground) && System.Math.Abs(Ground.Z - DraggedPosition.Z) <= PhysicsManager.CharacterStepHeight)
            {
                DraggedPosition = Ground;
            }

            Creature.Movement.PlaceAt(DraggedPosition);
            Creature.Combat.Fall.Reset(Creature, Creature.Position.Z);
            if (OverworldEncounter.IsHoldingFlight(Creature))
            {
                Creature.Combat.Flight.SetPosition(Creature, false);
            }
        }

        private static void Break(Skirmish Fight, CreatureLeash BrokenLeash)
        {
            ActiveSpell SourceSpell = BrokenLeash.SourceSpell;
            PlayerCharacter HeldCreature = BrokenLeash.Creature;
            if (HeldCreature == SourceSpell.SpellUser)
            {
                HeldCreature = BrokenLeash.Anchor.Creature;
            }

            Fight.ReportOutcome(new CombatLogLine().AddAction(SourceSpell.CastSpell.Name).AddText(" lets go of ").AddCombatant(HeldCreature).AddText("."));
            SourceSpell.SpellUser.ActiveSpells.EndForCreature(SourceSpell, HeldCreature);
        }
    }
}
