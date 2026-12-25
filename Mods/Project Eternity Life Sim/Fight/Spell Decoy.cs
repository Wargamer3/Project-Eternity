using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The double a creature leaves behind to slip away: it looks like the creature and stands there, the foes lose sight of the creature itself, and the first blow that hits the
    // double dispels it.
    public static class SpellDecoy
    {
        private const int RangeFeet = 5;

        public static void Leave(OverworldEncounter Encounter, PlayerCharacter SpellUser, ActiveSpell DecoySpell)
        {
            Encounter.SummonDecoy(SpellUser, CreateDouble(SpellUser), DecoySpell, RangeFeet);
            foreach (PlayerCharacter Observer in Encounter.Fight.Bodies)
            {
                if (Encounter.Fight.Relations.IsHostile(Observer, SpellUser))
                {
                    Encounter.Fight.Awareness.NoteStealth(Observer, SpellUser, EncounterAwareness.DetectionStates.Undetected);
                }
            }
        }

        // A creature with the look and the defenses of the spell user, but neither its Hit Points nor its attacks.
        public static BestiaryEntry CreateDouble(PlayerCharacter SpellUser)
        {
            BestiaryEntry Double = new BestiaryEntry();
            Double.Name = SpellUser.Name + "'s decoy";
            Double.Description = "An illusion that looks like " + SpellUser.Name + ".";
            Double.Level = SpellUser.Level;
            Double.Size = SpellUser.Ancestry.Size;
            Double.CreatureTrait = SpellUser.Combat.CreatureTrait;
            Double.ModelPath = SpellUser.Model3DPath;
            Double.FactionId = SpellUser.Combat.CombatFactionId;
            Double.Perception = SpellUser.Combat.GetPerceptionDC() - 10;
            Double.ArmorClass = SpellUser.Combat.GetArmorClass();
            Double.Fortitude = SpellUser.Combat.GetSaveModifier("Fortitude", 0);
            Double.Reflex = SpellUser.Combat.GetSaveModifier("Reflex", 0);
            Double.Will = SpellUser.Combat.GetSaveModifier("Will", 0);
            Double.HitPoints = 1;
            Double.SpeedFeet = PracticeMath.LandSpeedFeet(SpellUser);
            return Double;
        }
    }
}
