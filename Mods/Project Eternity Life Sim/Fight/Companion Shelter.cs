using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A companion that flies to an ally and rides on it while a spell lasts, as a witch's familiar whose wings shelter the ally: it flies toward the ally,
    // and once beside it, it moves along with it. The spell's bonuses, as the cover its wings give, last only for an ally it reached.
    public static class CompanionShelter
    {
        // The spell user's companion of the class, conscious and in the fight, flies toward the creature, over the creatures in its way, to the space beside it
        // on its own side. Within the distance, it lands there and rides on the creature while the spell lasts; farther, it doesn't fly and the spell ends
        // for the creature.
        public static void Shelter(OverworldEncounter Encounter, PlayerCharacter SpellUser, PlayerCharacter Creature, ActiveSpell LastingSpell, string CompanionClassPath, int FlightFeet)
        {
            PlayerCharacter Companion = GetCompanion(Encounter.Fight, SpellUser, CompanionClassPath);
            if (Companion == null)
            {
                return;
            }

            Vector3 CreaturePosition = CombatFrame.PositionSeenBy(Companion, Creature);
            Vector3 FromCreature = Companion.Position - CreaturePosition;
            FromCreature.Z = 0f;
            float AdjacentUnits = Math.Min(OverworldEncounter.GetReachUnits(Companion, Creature, 5), PracticeMath.ToUnits(5f));
            Vector3 Landing = Companion.Position;
            if (FromCreature.Length() > AdjacentUnits)
            {
                FromCreature.Normalize();
                Landing = CreaturePosition + FromCreature * AdjacentUnits;
            }

            if (Vector3.Distance(Landing, Companion.Position) > PracticeMath.ToUnits(FlightFeet))
            {
                Encounter.Fight.ReportOutcome(new CombatLogLine().AddCombatant(Companion).AddText(" can't reach ").AddCombatant(Creature).AddText("."));
                SpellUser.ActiveSpells.EndForCreature(LastingSpell, Creature);
                return;
            }

            Companion.Movement.PlaceAt(Landing);
            LastingSpell.CarriedCompanion = Companion;
            LastingSpell.Carrier = Creature;
            LastingSpell.CarrierPosition = Creature.Position;
            LastingSpell.CarrierFrame = CombatFrame.FrameOf(Creature);
            Encounter.Fight.ReportOutcome(new CombatLogLine().AddCombatant(Companion).AddText(" flies to ").AddCombatant(Creature).AddText(" and lands on its back."));
        }

        // Each companion riding on a creature moves along with it: by as much as the creature moved since it was last seen.
        public static void MoveCarriedCompanions(Skirmish Fight)
        {
            foreach (PlayerCharacter Carrier in Fight.Bodies)
            {
                foreach (ActiveSpell AffectingSpell in Carrier.ActiveSpells.GetAffectingSpells())
                {
                    if (AffectingSpell.Carrier != Carrier || AffectingSpell.CarriedCompanion.CurrentHP <= 0)
                    {
                        continue;
                    }

                    Vector3 PreviousPosition = CombatFrame.PointForCreature(Carrier, AffectingSpell.CarrierPosition, AffectingSpell.CarrierFrame);
                    if (Carrier.Position == PreviousPosition)
                    {
                        continue;
                    }

                    PlayerCharacter Companion = AffectingSpell.CarriedCompanion;
                    Companion.Movement.PlaceAt(Companion.Position + Carrier.Position - PreviousPosition);
                    AffectingSpell.CarrierPosition = Carrier.Position;
                    AffectingSpell.CarrierFrame = CombatFrame.FrameOf(Carrier);
                }
            }
        }

        private static PlayerCharacter GetCompanion(Skirmish Fight, PlayerCharacter SpellUser, string CompanionClassPath)
        {
            foreach (PlayerCharacter Body in Fight.Bodies)
            {
                if (Body.Combat.Owner == SpellUser && Body.CurrentHP > 0 && Body.Class.RelativePath == CompanionClassPath)
                {
                    return Body;
                }
            }

            return null;
        }
    }
}
