using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The flat check an observer attempts to target a creature of an encounter: 5 when the creature is concealed from it, 11 when it is hidden, 0 when it is seen.
    // It comes from the creature's concealment, from its invisibility, and from the light along the line of sight against the observer's vision.
    public static class EncounterSight
    {
        public const int ConcealedDifficulty = 5;
        public const int HiddenDifficulty = 11;
        // The flag of a condition that reveals the creature, such as the glow of a revealing light: an invisible creature is only concealed, and a concealed one is seen.
        public const string RevealedFlag = "Revealed";

        // Ignoring concealment leaves out the concealment of the creature, not its being hidden.
        public static int GetFlatCheckDifficulty(Skirmish Fight, PlayerCharacter Observer, PlayerCharacter Target, bool IgnoreConcealment)
        {
            bool IsRevealed = Target.Combat.HasFlag(RevealedFlag);
            int ConditionDifficulty = Target.Combat.GetConditionFlatCheckDC(IgnoreConcealment);
            int LightDifficulty = GetLightDifficulty(Fight, Observer, Target);
            if (IsRevealed || IgnoreConcealment)
            {
                ConditionDifficulty = RemoveConcealment(ConditionDifficulty);
                LightDifficulty = RemoveConcealment(LightDifficulty);
            }

            int ZoneDifficulty = 0;
            if (!IsRevealed && !IgnoreConcealment && IsInConcealingZone(Fight, Observer, Target))
            {
                ZoneDifficulty = ConcealedDifficulty;
            }

            return Math.Max(Math.Max(Math.Max(ConditionDifficulty, LightDifficulty), ZoneDifficulty), GetInvisibilityDifficulty(Observer, Target, IgnoreConcealment, IsRevealed));
        }

        // A zone such as smoke conceals the creatures standing in it, and the creatures outside it from those in it.
        private static bool IsInConcealingZone(Skirmish Fight, PlayerCharacter Observer, PlayerCharacter Target)
        {
            if (Fight == null)
            {
                return false;
            }

            foreach (PlayerCharacter SpellUser in Fight.Bodies)
            {
                if (SpellUser.ActiveSpells.HasConcealingZoneCovering(Target) || SpellUser.ActiveSpells.HasConcealingZoneCovering(Observer))
                {
                    return true;
                }
            }

            return false;
        }

        private static int RemoveConcealment(int Difficulty)
        {
            if (Difficulty == ConcealedDifficulty)
            {
                return 0;
            }

            return Difficulty;
        }

        // An invisible creature is hidden, and only concealed from an observer whose spell lets it see invisible creatures, or when it is revealed.
        // A creature its spell conceals is seen once it is revealed.
        private static int GetInvisibilityDifficulty(PlayerCharacter Observer, PlayerCharacter Target, bool IgnoreConcealment, bool IsRevealed)
        {
            int Difficulty = Target.Combat.GetSpellVisibilityCheck(IgnoreConcealment);
            if (IsRevealed)
            {
                Difficulty = RemoveConcealment(Difficulty);
            }

            if (Difficulty == HiddenDifficulty && (IsRevealed || Observer.ActiveSpells.SeesInvisible()))
            {
                if (IgnoreConcealment)
                {
                    return 0;
                }

                return ConcealedDifficulty;
            }

            return Difficulty;
        }

        // A creature in dim light is concealed from an observer without low-light vision, and one in darkness is hidden from an observer without darkvision.
        // Magical darkness anywhere on the line of sight, the observer's and the creature's places included, hides the creature unless a stronger light lights it.
        // Magical darkness that conceals from darkvision on the line of sight leaves the creature concealed from an observer with darkvision, but not from one with greater darkvision.
        private static int GetLightDifficulty(Skirmish Fight, PlayerCharacter Observer, PlayerCharacter Target)
        {
            CreatureVision.Visions ObserverVision = CreatureVision.GetVision(Observer);
            if (ObserverVision == CreatureVision.Visions.GreaterDarkvision)
            {
                return 0;
            }

            if (ObserverVision == CreatureVision.Visions.Darkvision)
            {
                if (EncounterLight.HasDarknessConcealingFromDarkvisionBetween(Fight, Observer, Target))
                {
                    return ConcealedDifficulty;
                }

                return 0;
            }

            EncounterLight.LightLevels TargetLight = EncounterLight.GetLightLevel(Fight, Target);
            if (TargetLight == EncounterLight.LightLevels.Darkness || EncounterLight.HasUnlitMagicalDarknessBetween(Fight, Observer, Target))
            {
                return HiddenDifficulty;
            }

            if (TargetLight == EncounterLight.LightLevels.Dim && ObserverVision == CreatureVision.Visions.Normal)
            {
                return ConcealedDifficulty;
            }

            return 0;
        }
    }
}
