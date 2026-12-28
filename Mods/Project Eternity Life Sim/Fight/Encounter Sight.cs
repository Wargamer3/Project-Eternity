using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The flat check an observer attempts to target a creature of an encounter: 5 when the creature is concealed from it, 11 when it is hidden, 0 when it is seen.
    // It comes from the creature's concealment, from how the observer detects it (EncounterAwareness), and from the light along the line of sight against the observer's vision.
    public static class EncounterSight
    {
        public const int ConcealedDifficulty = 5;
        public const int HiddenDifficulty = 11;
        // The flag of a condition that reveals the creature, such as the glow of a revealing light: an invisible creature is only concealed, and a concealed one is seen.
        public const string RevealedFlag = "Revealed";
        // The flag of the invisible condition: the creature can't be seen, and is undetected or hidden (EncounterAwareness).
        public const string InvisibleFlag = "Invisible";
        // The flag of a condition that shows where the creature is to those that target it, as a weapon left in its body: they need no flat check when it is concealed, and an
        // easier one when it is hidden.
        public const string PinpointedFlag = "Pinpointed";

        // The flat check the observer attempts, with what it learned of fighting those it doesn't see well. Ignoring concealment leaves out the concealment of the creature,
        // not its being hidden.
        public static int GetFlatCheckDifficulty(Skirmish Fight, PlayerCharacter Observer, PlayerCharacter Target, bool IgnoreConcealment)
        {
            SightTraining Training = Observer.Combat.SightTraining;
            bool IsUndetected = EncounterAwareness.GetDetectionState(Fight, Observer, Target) == EncounterAwareness.DetectionStates.Undetected;
            return Training.GetDifficulty(GetSightDifficulty(Fight, Observer, Target, IgnoreConcealment || Training.IgnoresConcealment), IsUndetected);
        }

        // The flat check to target the creature: the one it asks of an observer, eased by what shows where it is.
        public static int GetTargetingDifficulty(Skirmish Fight, PlayerCharacter Observer, PlayerCharacter Target, bool IgnoreConcealment)
        {
            int Difficulty = GetFlatCheckDifficulty(Fight, Observer, Target, IgnoreConcealment);
            if (Observer.Combat.SightTraining.FeelsAlly(Fight, Observer, Target))
            {
                Difficulty = Math.Min(Difficulty, ConcealedDifficulty);
            }

            if (Target.Combat.HasFlag(PinpointedFlag))
            {
                Difficulty = Math.Min(RemoveConcealment(Difficulty), ConcealedDifficulty);
            }

            if (Difficulty > 0 && BlendsIn(Fight, Observer, Target))
            {
                return Difficulty + 1;
            }

            return Difficulty;
        }

        // True for a creature harder to target than others while it is concealed or hidden.
        private static bool BlendsIn(Skirmish Fight, PlayerCharacter Observer, PlayerCharacter Target)
        {
            return Target.Combat.BlendsWhenConcealed || (Target.Combat.BlendsInFog && IsInConcealingZone(Fight, Observer, Target));
        }

        // How hard the creature is to see for the observer, whatever it learned.
        public static int GetSightDifficulty(Skirmish Fight, PlayerCharacter Observer, PlayerCharacter Target, bool IgnoreConcealment)
        {
            if (SenseRules.SensesPrecisely(Observer, Target))
            {
                return 0;
            }

            return Math.Max(GetConcealmentDifficulty(Fight, Observer, Target, IgnoreConcealment, false), GetDetectionDifficulty(Fight, Observer, Target));
        }

        // What hides the creature from the observer apart from how the observer detects it: its conditions, the light, a concealing zone, a spell,
        // and its invisibility when the observer sees through it. Darkness that hides it from the observer gives the hidden difficulty.
        // Hiding counts only the concealment the creature can Hide or Sneak with, without a spell's that leaves its location obvious.
        public static int GetConcealmentDifficulty(Skirmish Fight, PlayerCharacter Observer, PlayerCharacter Target, bool IgnoreConcealment, bool Hiding)
        {
            if (Target.ActiveSpells.IsShownTo(Observer))
            {
                return 0;
            }

            bool IsRevealed = Target.Combat.HasFlag(RevealedFlag);
            int ConditionDifficulty = Target.Combat.GetConditionFlatCheckDC(IgnoreConcealment, Hiding);
            int LightDifficulty = GetLightDifficulty(Fight, Observer, Target);
            if (IsRevealed || IgnoreConcealment)
            {
                ConditionDifficulty = RemoveConcealment(ConditionDifficulty);
                LightDifficulty = RemoveConcealment(LightDifficulty);
            }

            int ZoneDifficulty = 0;
            bool IsInFog = !Observer.Combat.SightTraining.SeesThroughFog && IsInConcealingZone(Fight, Observer, Target);
            if (!IsRevealed && !IgnoreConcealment && (IsInFog || Target.Combat.WildSkills.IsConcealedFrom(Fight, Observer)))
            {
                ZoneDifficulty = ConcealedDifficulty;
            }

            int SpellDifficulty = Target.Combat.GetSpellVisibilityCheck(Observer, IgnoreConcealment, Hiding);
            if (IsRevealed)
            {
                SpellDifficulty = RemoveConcealment(SpellDifficulty);
            }

            int SeenThroughDifficulty = GetSeenThroughDifficulty(Observer, Target, IgnoreConcealment);
            int BarrierDifficulty = Math.Max(GetBarrierDifficulty(Fight, Observer, Target), GetTrailDifficulty(Fight, Observer, Target));
            if (IsRevealed || IgnoreConcealment)
            {
                BarrierDifficulty = RemoveConcealment(BarrierDifficulty);
            }

            int Difficulty = Math.Max(Math.Max(ConditionDifficulty, LightDifficulty), Math.Max(ZoneDifficulty, SpellDifficulty));
            return Math.Max(Difficulty, Math.Max(SeenThroughDifficulty, BarrierDifficulty));
        }

        // A barrier between the observer and the creature conceals it, as a wall of fire, or hides it from an observer whose vision can't see through it,
        // as a wall of shadow.
        private static int GetBarrierDifficulty(Skirmish Fight, PlayerCharacter Observer, PlayerCharacter Target)
        {
            if (Fight == null)
            {
                return 0;
            }

            CreatureVision.Visions Vision = CreatureVision.GetVision(Observer);
            int Difficulty = 0;
            foreach (SpellBarrier StandingBarrier in Fight.GetSpellBarriers())
            {
                if (IllusionExamination.IsDisbelieved(StandingBarrier.SourceSpell, Observer))
                {
                    continue;
                }

                Vector3 From = StandingBarrier.ToBarrierFrame(Observer.Position, CombatFrame.FrameOf(Observer)) + SpellBarrier.LineRise;
                Vector3 To = StandingBarrier.ToBarrierFrame(Target.Position, CombatFrame.FrameOf(Target)) + SpellBarrier.LineRise;
                SpellBarrierForm.Sights Sight = StandingBarrier.GetSightAcross(Vision, From, To);
                if (Sight == SpellBarrierForm.Sights.Opaque)
                {
                    return HiddenDifficulty;
                }

                if (Sight == SpellBarrierForm.Sights.Concealing)
                {
                    Difficulty = ConcealedDifficulty;
                }
            }

            return Difficulty;
        }

        // The trail of a spell between the observer and the creature can conceal it, as flames left behind a runner.
        private static int GetTrailDifficulty(Skirmish Fight, PlayerCharacter Observer, PlayerCharacter Target)
        {
            if (Fight == null)
            {
                return 0;
            }

            foreach (SpellZone ActiveZone in Fight.GetSpellZones())
            {
                if (ActiveZone.Trail != null && ActiveZone.Trail.ConcealsBetween(Observer.Position, CombatFrame.FrameOf(Observer), Target.Position, CombatFrame.FrameOf(Target)))
                {
                    return ConcealedDifficulty;
                }
            }

            return 0;
        }

        // A zone such as smoke conceals the creatures standing in it, and the creatures outside it from those in it.
        public static bool IsInConcealingZone(Skirmish Fight, PlayerCharacter Observer, PlayerCharacter Target)
        {
            if (Fight == null)
            {
                return false;
            }

            foreach (PlayerCharacter SpellUser in Fight.Bodies)
            {
                if (SpellUser.ActiveSpells.HasConcealingZoneCovering(Target, Observer) || SpellUser.ActiveSpells.HasConcealingZoneCovering(Observer, Observer))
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

        // A creature hidden from the observer, or undetected by it, asks the hidden flat check.
        private static int GetDetectionDifficulty(Skirmish Fight, PlayerCharacter Observer, PlayerCharacter Target)
        {
            if (EncounterAwareness.GetDetectionState(Fight, Observer, Target) != EncounterAwareness.DetectionStates.Observed)
            {
                return HiddenDifficulty;
            }

            return 0;
        }

        // An invisible creature the observer sees through its invisibility, with see the unseen or a revealing light, stays blurred: concealed.
        // Those its own spell makes invisible with it see it clearly, and so do those with true sight.
        private static int GetSeenThroughDifficulty(PlayerCharacter Observer, PlayerCharacter Target, bool IgnoreConcealment)
        {
            if (!IgnoreConcealment && ConditionRules.IsInvisible(Target) && EncounterAwareness.SeesThroughInvisibility(Observer, Target)
                && !EncounterAwareness.SharesInvisibility(Observer, Target) && !TrueSight.SeesThroughInvisibility(Observer, Target))
            {
                return ConcealedDifficulty;
            }

            return 0;
        }

        // A creature in dim light is concealed from an observer without low-light vision, and one in darkness is hidden from an observer without darkvision.
        // Magical darkness anywhere on the line of sight, the observer's and the creature's places included, hides the creature unless a stronger light lights it.
        // Magical darkness that conceals from darkvision on the line of sight leaves the creature concealed from an observer with darkvision, but not from one with greater darkvision.
        public static int GetLightDifficulty(Skirmish Fight, PlayerCharacter Observer, PlayerCharacter Target)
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

            EncounterLight.LightLevels TargetLight = SenseRules.GetSeenLight(Observer, EncounterLight.GetLightLevel(Fight, Target));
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
