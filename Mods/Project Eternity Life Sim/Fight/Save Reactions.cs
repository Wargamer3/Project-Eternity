using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The reactions used against one effect that creatures save against, for each creature they reach: an area keeps them for all the creatures it reaches, so one
    /// reaction can help several of them, as a united defense. Bonuses of a kind don't stack: the highest counts.
    /// </summary>
    public sealed class SaveReactions
    {
        public readonly List<SaveReaction> ListUsedReaction;
        // The luck of the creatures that rolled again, which those near them that fail after them have too.
        public readonly List<SharedReroll> ListSharedReroll;
        // The creature that drew the whole effect into itself: the others aren't affected. Null for none.
        public PlayerCharacter SparingCreature;

        public SaveReactions()
        {
            ListUsedReaction = new List<SaveReaction>();
            ListSharedReroll = new List<SharedReroll>();
        }

        public bool SparesCreature(PlayerCharacter Creature)
        {
            return SparingCreature != null && SparingCreature != Creature;
        }

        public bool SharesReroll(Skirmish Fight, PlayerCharacter Creature)
        {
            foreach (SharedReroll ActiveReroll in ListSharedReroll)
            {
                if (ActiveReroll.Helps(Fight, Creature))
                {
                    return true;
                }
            }

            return false;
        }

        // The highest status bonus the reactions give the creature's save, a predicted success included.
        public int GetStatusBonus(PlayerCharacter Creature)
        {
            int Bonus = 0;
            foreach (SaveReaction UsedReaction in ListUsedReaction)
            {
                if (UsedReaction.Reaches(Creature))
                {
                    Bonus = Math.Max(Bonus, UsedReaction.StatusBonus);
                    if (UsedReaction.PredictionSpell != null && UsedReaction.PredictsSuccess)
                    {
                        Bonus = Math.Max(Bonus, UsedReaction.PredictionAmount);
                    }
                }
            }

            return Bonus;
        }

        // The highest status penalty the reactions give the creature's save, a predicted failure included.
        public int GetStatusPenalty(PlayerCharacter Creature)
        {
            int Penalty = 0;
            foreach (SaveReaction UsedReaction in ListUsedReaction)
            {
                if (UsedReaction.Reaches(Creature))
                {
                    Penalty = Math.Max(Penalty, UsedReaction.StatusPenalty);
                    if (UsedReaction.PredictionSpell != null && !UsedReaction.PredictsSuccess)
                    {
                        Penalty = Math.Max(Penalty, UsedReaction.PredictionAmount);
                    }
                }
            }

            return Penalty;
        }

        public int GetCircumstanceBonus(PlayerCharacter Creature)
        {
            int Bonus = 0;
            foreach (SaveReaction UsedReaction in ListUsedReaction)
            {
                if (UsedReaction.Reaches(Creature))
                {
                    Bonus = Math.Max(Bonus, UsedReaction.CircumstanceBonus);
                }
            }

            return Bonus;
        }

        public int GetCircumstancePenalty(PlayerCharacter Creature)
        {
            int Penalty = 0;
            foreach (SaveReaction UsedReaction in ListUsedReaction)
            {
                if (UsedReaction.Reaches(Creature))
                {
                    Penalty = Math.Max(Penalty, UsedReaction.CircumstancePenalty);
                }
            }

            return Penalty;
        }

        public bool HasFortune(PlayerCharacter Creature)
        {
            foreach (SaveReaction UsedReaction in ListUsedReaction)
            {
                if (UsedReaction.Reaches(Creature) && (UsedReaction.IsFortune || UsedReaction.RollsTwice))
                {
                    return true;
                }
            }

            return false;
        }

        public bool RollsTwice(PlayerCharacter Creature)
        {
            foreach (SaveReaction UsedReaction in ListUsedReaction)
            {
                if (UsedReaction.Reaches(Creature) && UsedReaction.RollsTwice)
                {
                    return true;
                }
            }

            return false;
        }

        // The creature whose save modifier the creature uses, a reactor or an ally it follows, the best one when it is better than its own. Null when it uses its own.
        public PlayerCharacter GetModifierLender(PlayerCharacter Creature, string Save, int OwnModifier)
        {
            PlayerCharacter Lender = null;
            int Modifier = OwnModifier;
            foreach (SaveReaction UsedReaction in ListUsedReaction)
            {
                PlayerCharacter ReactionLender = UsedReaction.GetLender();
                if (ReactionLender != null && UsedReaction.Reaches(Creature) && ReactionLender.Combat.GetSaveModifier(Save, 0) > Modifier)
                {
                    Lender = ReactionLender;
                    Modifier = Lender.Combat.GetSaveModifier(Save, 0);
                }
            }

            return Lender;
        }

        public int GetIncapacitationLevels(PlayerCharacter Creature)
        {
            int Levels = 0;
            foreach (SaveReaction UsedReaction in ListUsedReaction)
            {
                if (UsedReaction.Reaches(Creature))
                {
                    Levels = Math.Max(Levels, UsedReaction.IncapacitationLevels);
                }
            }

            return Levels;
        }

        // The degree of the creature's save, or of a check a reaction rolled for it against the same DC when that one is better, as a performance against a song.
        public StrikeDegree GetBetterCheckDegree(PlayerCharacter Creature, StrikeDegree Degree, int DC)
        {
            foreach (SaveReaction UsedReaction in ListUsedReaction)
            {
                if (UsedReaction.Reaches(Creature) && UsedReaction.HasCheck)
                {
                    StrikeDegree CheckDegree = PracticeMath.Degree(UsedReaction.CheckNatural, UsedReaction.CheckModifier, 0, DC);
                    if (CheckDegree > Degree)
                    {
                        Degree = CheckDegree;
                    }
                }
            }

            return Degree;
        }

        // The degree once the reactions changed it: an extreme outcome first, whose critical failure nothing improves, then one degree better at most.
        // ImprovesSuccess: something else the creature has makes the successes of this save critical.
        public StrikeDegree ChangeDegree(PlayerCharacter Creature, StrikeDegree Degree, bool ImprovesSuccess)
        {
            bool IsLocked = false;
            bool IsImproved = false;
            foreach (SaveReaction UsedReaction in ListUsedReaction)
            {
                if (!UsedReaction.Reaches(Creature))
                {
                    continue;
                }

                if (UsedReaction.DegreeChange == SaveReaction.DegreeChanges.Extreme)
                {
                    if (Degree == StrikeDegree.Success)
                    {
                        Degree = StrikeDegree.CriticalSuccess;
                    }
                    else if (Degree == StrikeDegree.Failure || Degree == StrikeDegree.CriticalFailure)
                    {
                        Degree = StrikeDegree.CriticalFailure;
                        IsLocked = true;
                    }
                }
                else if (UsedReaction.DegreeChange == SaveReaction.DegreeChanges.BetterSuccess || UsedReaction.DegreeChange == SaveReaction.DegreeChanges.StackingSuccess)
                {
                    if (Degree == StrikeDegree.Success)
                    {
                        Degree = StrikeDegree.CriticalSuccess;
                    }
                    else if (Degree == StrikeDegree.CriticalFailure && !IsLocked && StacksSuccess(Creature, UsedReaction, ImprovesSuccess))
                    {
                        Degree = StrikeDegree.Failure;
                    }
                }
                else if (UsedReaction.DegreeChange == SaveReaction.DegreeChanges.BetterCriticalFailure)
                {
                    if (Degree == StrikeDegree.CriticalFailure && !IsLocked)
                    {
                        Degree = StrikeDegree.Failure;
                    }
                }
                else if (UsedReaction.DegreeChange == SaveReaction.DegreeChanges.BetterFailure)
                {
                    if (Degree == StrikeDegree.Failure)
                    {
                        Degree = StrikeDegree.Success;
                    }
                }
                else if (UsedReaction.DegreeChange == SaveReaction.DegreeChanges.OneDegreeBetter)
                {
                    IsImproved = true;
                }
            }

            if (IsImproved && !IsLocked)
            {
                Degree = PracticeMath.Improve(Degree);
            }

            return Degree;
        }

        // True for a change that does more when another one improves the successes of the creature too, which this one is.
        private bool StacksSuccess(PlayerCharacter Creature, SaveReaction StackingReaction, bool ImprovesSuccess)
        {
            if (StackingReaction.DegreeChange != SaveReaction.DegreeChanges.StackingSuccess)
            {
                return false;
            }

            if (ImprovesSuccess)
            {
                return true;
            }

            foreach (SaveReaction OtherReaction in ListUsedReaction)
            {
                bool IsSuccessChange = OtherReaction.DegreeChange == SaveReaction.DegreeChanges.BetterSuccess || OtherReaction.DegreeChange == SaveReaction.DegreeChanges.StackingSuccess;
                if (OtherReaction != StackingReaction && IsSuccessChange && OtherReaction.Reaches(Creature))
                {
                    return true;
                }
            }

            return false;
        }

        // The creature that takes the outcome of the creature's save in its place, as a champion for an ally. Null when it takes its own.
        public PlayerCharacter GetSubstitute(PlayerCharacter Creature)
        {
            foreach (SaveReaction UsedReaction in ListUsedReaction)
            {
                if (UsedReaction.Reaches(Creature) && UsedReaction.TakesOutcome)
                {
                    return UsedReaction.Reactor;
                }
            }

            return null;
        }

        // The creatures that take the same outcome as the creature, as one that shoulders an ally's burden.
        public List<PlayerCharacter> GetSharingCreatures(PlayerCharacter Creature)
        {
            List<PlayerCharacter> ListSharingCreature = new List<PlayerCharacter>();
            foreach (SaveReaction UsedReaction in ListUsedReaction)
            {
                if (UsedReaction.Reaches(Creature) && UsedReaction.SharesOutcome && !ListSharingCreature.Contains(UsedReaction.Reactor))
                {
                    ListSharingCreature.Add(UsedReaction.Reactor);
                }
            }

            return ListSharingCreature;
        }

        public int GetDamageReduction(PlayerCharacter Creature)
        {
            int Reduction = 0;
            foreach (SaveReaction UsedReaction in ListUsedReaction)
            {
                if (UsedReaction.Reaches(Creature))
                {
                    Reduction = Math.Max(Reduction, UsedReaction.DamageReduction);
                }
            }

            return Reduction;
        }

        public List<SaveReaction> GetPredictions(PlayerCharacter Creature)
        {
            List<SaveReaction> ListPrediction = new List<SaveReaction>();
            foreach (SaveReaction UsedReaction in ListUsedReaction)
            {
                if (UsedReaction.Reaches(Creature) && UsedReaction.PredictionSpell != null)
                {
                    ListPrediction.Add(UsedReaction);
                }
            }

            return ListPrediction;
        }
    }
}
