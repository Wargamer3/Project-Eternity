using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A creature that flies through a barrier that holds back flyers, as a wall of wind, saves against it once per turn, and the result holds for the rest of the
    /// turn. A critical success flies through freely, a success flies through as through difficult terrain, a failure stops at the barrier, and a critical
    /// failure also pushes it back.
    /// </summary>
    public static class BarrierFlightCrossing
    {
        // How far a critical failure pushes the flyer back from the barrier, in steps of 5 feet.
        private const int PushBackSteps = 2;

        /// <summary>
        /// The first barrier the straight flight from the flyer to the destination passes through that holds back flyers, for which the flyer has no save this round.
        /// Null when there is none.
        /// </summary>
        public static SpellBarrier GetUnsavedBarrier(Skirmish Fight, PlayerCharacter Flyer, Vector3 Destination)
        {
            SpellBarrier FirstBarrier = null;
            float FirstShare = float.MaxValue;
            foreach (SpellBarrier CrossedBarrier in Fight.GetSpellBarriers())
            {
                if (CrossedBarrier.Form.FlyerSave.Length == 0 || CrossedBarrier.HasFlightSaveThisRound(Flyer, Fight.Round))
                {
                    continue;
                }

                float Share = GetCrossingShare(Flyer, Destination, CrossedBarrier);
                if (Share < FirstShare)
                {
                    FirstBarrier = CrossedBarrier;
                    FirstShare = Share;
                }
            }

            return FirstBarrier;
        }

        // Starts the flyer's save against the barrier, at its spell's DC.
        public static DefensiveSave RollSave(Skirmish Fight, PlayerCharacter Flyer, SpellBarrier CrossedBarrier)
        {
            ActiveSpell SourceSpell = CrossedBarrier.SourceSpell;
            string Save = CrossedBarrier.Form.FlyerSave;
            SaveEffect CrossingEffect = new SaveEffect(SourceSpell.SpellUser, SourceSpell.CastSpell.Name, SourceSpell.CastSpell.ListTraitsRelativePath, new List<string>(), true, Flyer);
            return Fight.RollDefensiveSave(CrossingEffect, Flyer, Save, RandomHelper.Next(20) + 1, Flyer.Combat.GetSaveModifier(Save, 0), 0, SourceSpell.DifficultyClass, 0);
        }

        /// <summary>
        /// Where the flight ends once the flyer's saves this round are known: short of the first barrier it failed against, or shortened by the length of each barrier
        /// it succeeded against, as difficult terrain. PushingBarrier is the barrier that stopped it on a critical failure, null when none did.
        /// </summary>
        public static Vector3 GetReachedDestination(Skirmish Fight, PlayerCharacter Flyer, Vector3 Destination, out SpellBarrier PushingBarrier)
        {
            PushingBarrier = null;
            Vector3 Start = Flyer.Position;
            float StopShare = 1f;
            float ExtraUnits = 0f;
            foreach (SpellBarrier CrossedBarrier in Fight.GetSpellBarriers())
            {
                if (CrossedBarrier.Form.FlyerSave.Length == 0 || !CrossedBarrier.HasFlightSaveThisRound(Flyer, Fight.Round))
                {
                    continue;
                }

                float Share = GetCrossingShare(Flyer, Destination, CrossedBarrier);
                if (Share > 1f)
                {
                    continue;
                }

                StrikeDegree Degree = CrossedBarrier.GetFlightSaveDegree(Flyer);
                if (Degree == StrikeDegree.Success)
                {
                    ExtraUnits += PracticeMath.ToUnits(CrossedBarrier.Form.ThicknessFeet);
                }
                else if (Degree != StrikeDegree.CriticalSuccess && Share < StopShare)
                {
                    StopShare = Share;
                    PushingBarrier = null;
                    if (Degree == StrikeDegree.CriticalFailure)
                    {
                        PushingBarrier = CrossedBarrier;
                    }
                }
            }

            Vector3 Reached = Vector3.Lerp(Start, Destination, StopShare);
            float FlownUnits = Vector3.Distance(Start, Reached);
            if (ExtraUnits > 0f && FlownUnits > .01f)
            {
                Reached = Vector3.Lerp(Start, Reached, Math.Max(0f, FlownUnits - ExtraUnits) / FlownUnits);
            }

            return Reached;
        }

        // Pushes the flyer that critically failed back from the barrier, the way it came.
        public static void PushBack(OverworldEncounter Encounter, PlayerCharacter Flyer, Vector3 Destination, SpellBarrier PushingBarrier)
        {
            Encounter.Fight.ReportOutcome(new CombatLogLine().AddCombatant(Flyer).AddText(" is thrown back by ").AddAction(PushingBarrier.SourceSpell.CastSpell.Name).AddText("."));
            Encounter.ForceCombatantMovement(PushingBarrier.SourceSpell.SpellUser, Flyer, Flyer.Position - Destination, PushBackSteps, false, null);
        }

        // The share of the straight flight from the flyer to the destination at which it reaches a standing section of the barrier, a little before it.
        // Above 1 when it doesn't reach one.
        private static float GetCrossingShare(PlayerCharacter Flyer, Vector3 Destination, SpellBarrier CrossedBarrier)
        {
            MapInfo FlyerFrame = CombatFrame.FrameOf(Flyer);
            Vector3 From = CrossedBarrier.ToBarrierFrame(Flyer.Position + SpellBarrier.LineRise, FlyerFrame);
            Vector3 To = CrossedBarrier.ToBarrierFrame(Destination + SpellBarrier.LineRise, FlyerFrame);
            float Nearest = float.MaxValue;
            foreach (BarrierSection Section in CrossedBarrier.ListSection)
            {
                if (Section.IsDestroyed)
                {
                    continue;
                }

                float Share = Section.GetEntryShare(From, To);
                if (Share < Nearest)
                {
                    Nearest = Share;
                }
            }

            float FlightUnits = Vector3.Distance(From, To);
            if (Nearest > 1f || FlightUnits < .01f)
            {
                return float.MaxValue;
            }

            float BackOffShare = (Flyer.CreatureSize.GetSpaceRadiusUnits() + PracticeMath.ToUnits(.5f)) / FlightUnits;
            return Math.Max(0f, Nearest - BackOffShare);
        }
    }
}
