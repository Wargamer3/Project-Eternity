using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Several Strikes against one target whose damage is combined against its resistances. Every Strike is rolled first, with the answers of the target, then the damage is applied at once.
    /// A miss the target reacted to is applied on the spot, so its reaction is played before the next roll.
    /// </summary>
    public sealed class EncounterCombinedStrikes : EncounterSequence
    {
        public enum Stages { PrepareStrike, RollStrike, ApplyMissedStrike, ApplyCombinedDamage }

        // The roll of every Strike that reached its damage roll, in order. Complete once IsComplete is set.
        public readonly List<StrikeRoll> ListRoll;
        private readonly Skirmish Fight;
        private readonly PlayerCharacter Attacker;
        private readonly PlayerCharacter Target;
        private readonly Weapon Attack;
        private readonly List<int> ListNatural;
        private readonly string Activity;
        private readonly int CountForAttackPenalty;
        private readonly int ExtraAttackPenalty;
        private readonly bool UsesFortune;
        // One entry per natural roll: the Strike whose damage is still to apply, or null when nothing is left to apply.
        private readonly List<StrikeContext> ListRolledStrike;
        private Stages Stage;
        private int NextNaturalIndex;
        private EncounterStrikeRolls StrikeRolls;
        private EncounterStrikeDamage MissedStrikeDamage;
        // The reactions to the damage of the Strikes that hit, combined, and the offer that asks about it.
        private readonly DamageReactions CombinedDamageReactions;
        private EncounterDamageReactionOffer CombinedDamageOffer;
        private bool CombinedDamageApplied;
        private int NextFollowUpIndex;
        private int TotalDamage;

        public EncounterCombinedStrikes(Skirmish Fight, PlayerCharacter Attacker, PlayerCharacter Target, Weapon Attack, List<int> ListNatural, string Activity,
            int CountForAttackPenalty, int ExtraAttackPenalty, bool UsesFortune)
        {
            this.Fight = Fight;
            this.Attacker = Attacker;
            this.Target = Target;
            this.Attack = Attack;
            this.ListNatural = ListNatural;
            this.Activity = Activity;
            this.CountForAttackPenalty = CountForAttackPenalty;
            this.ExtraAttackPenalty = ExtraAttackPenalty;
            this.UsesFortune = UsesFortune;
            ListRoll = new List<StrikeRoll>();
            ListRolledStrike = new List<StrikeContext>();
            CombinedDamageReactions = new DamageReactions();
            Stage = Stages.PrepareStrike;
        }

        public override void PlayStages()
        {
            while (Stage != Stages.ApplyCombinedDamage)
            {
                if (Stage == Stages.PrepareStrike)
                {
                    PrepareNextStrike();
                }

                if (Stage == Stages.RollStrike)
                {
                    StrikeRolls.PlayStages();
                    if (!StrikeRolls.IsComplete)
                    {
                        return;
                    }

                    KeepRolledStrike();
                }

                if (Stage == Stages.ApplyMissedStrike)
                {
                    MissedStrikeDamage.PlayStages();
                    if (!MissedStrikeDamage.IsComplete)
                    {
                        return;
                    }

                    TotalDamage += MissedStrikeDamage.DamageDealt;
                    EndStrike(null);
                }
            }

            // The creatures of the fight are asked about the damage of the Strikes that hit, combined, then it is applied.
            if (CombinedDamageOffer == null)
            {
                List<PlayerCharacter> ListTarget = new List<PlayerCharacter>();
                ListTarget.Add(Target);
                CombinedDamageOffer = new EncounterDamageReactionOffer(Fight, Attacker, ListTarget, Fight.Strikes.GetCombinedDamageByType(Target, ListRolledStrike), null, Attack.Name,
                    CombinedDamageReactions);
            }

            if (!CombinedDamageApplied)
            {
                CombinedDamageOffer.PlayStages();
                if (!CombinedDamageOffer.IsComplete)
                {
                    return;
                }

                ApplyCombinedDamage();
                CombinedDamageApplied = true;
            }

            while (NextFollowUpIndex < CombinedDamageReactions.ListFollowUpSequence.Count)
            {
                EncounterSequence FollowUpSequence = CombinedDamageReactions.ListFollowUpSequence[NextFollowUpIndex];
                FollowUpSequence.PlayStages();
                if (!FollowUpSequence.IsComplete)
                {
                    return;
                }

                NextFollowUpIndex++;
            }

            IsComplete = true;
        }

        private void PrepareNextStrike()
        {
            if (NextNaturalIndex >= ListNatural.Count)
            {
                Stage = Stages.ApplyCombinedDamage;
                return;
            }

            StrikeContext PreparedStrike = Fight.Strikes.PrepareCombinedStrike(Attacker, Target, Attack, ListNatural[NextNaturalIndex], Activity, ExtraAttackPenalty, UsesFortune);
            NextNaturalIndex++;
            if (PreparedStrike == null)
            {
                EndStrike(null);
            }
            else
            {
                StrikeRolls = new EncounterStrikeRolls(Fight, PreparedStrike);
                Stage = Stages.RollStrike;
            }
        }

        private void KeepRolledStrike()
        {
            StrikeContext RolledStrike = StrikeRolls.Context;
            if (StrikeRolls.FlatCheckFailed)
            {
                EndStrike(null);
                return;
            }

            Attacker.Combat.Attacked = true;
            ListRoll.Add(RolledStrike.Roll);
            // A missed Strike is applied on its own, for the reaction of the target to the miss.
            if (!RolledStrike.Roll.Hit)
            {
                MissedStrikeDamage = new EncounterStrikeDamage(Fight, RolledStrike);
                Stage = Stages.ApplyMissedStrike;
            }
            else
            {
                EndStrike(RolledStrike);
            }
        }

        // Keeps what is left to apply for the Strike and its message so far, then goes to the next natural roll.
        private void EndStrike(StrikeContext StrikeToApply)
        {
            ListRolledStrike.Add(StrikeToApply);
            Stage = Stages.PrepareStrike;
        }

        private void ApplyCombinedDamage()
        {
            Attacker.Combat.StrikesThisTurn += CountForAttackPenalty;
            TotalDamage += Fight.Strikes.ApplyCombinedDamage(Target, ListRolledStrike, CombinedDamageReactions);
            bool Hit = false;
            foreach (StrikeContext AppliedStrike in ListRolledStrike)
            {
                if (AppliedStrike != null && AppliedStrike.Roll.Hit)
                {
                    Hit = true;
                }
            }

            if (Hit)
            {
                Target.Animation.ReactToCombatHit();
            }

            Fight.LastDamage = TotalDamage;
        }
    }
}
