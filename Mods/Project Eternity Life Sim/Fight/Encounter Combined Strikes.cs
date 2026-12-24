using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Several Strikes against one target whose damage is combined against its resistances. Every Strike is rolled first, with the answers of the target, then the damage is applied at once.
    /// A miss the target reacted to is applied on the spot, so its reaction is played before the next roll.
    /// </summary>
    public sealed class EncounterCombinedStrikes : EncounterSequence
    {
        public enum Stages { StartMotion, WaitForContact, PrepareStrike, RollStrike, ApplyMissedStrike, ApplyCombinedDamage }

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
        // The moment the shots reach the target. Null outside of an encounter.
        private StrikeContact Contact;
        private int NextNaturalIndex;
        private EncounterStrikeRolls StrikeRolls;
        private EncounterStrikeDamage MissedStrikeDamage;
        // The reactions to the damage of the Strikes that hit, combined, and the offer that asks about it.
        private readonly DamageReactions CombinedDamageReactions;
        private EncounterDamageReactionOffer CombinedDamageOffer;
        private Dictionary<string, int> DicCombinedDamageByType;
        private bool CombinedDamageApplied;
        // What follows the combined damage: the reactions to the damage taken (EncounterAfterDamage), then what the reactions to the damage do.
        private readonly List<EncounterSequence> ListFollowUpSequence;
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
            ListFollowUpSequence = new List<EncounterSequence>();
            Stage = Stages.StartMotion;
        }

        public override void PlayStages()
        {
            if (Stage == Stages.StartMotion)
            {
                if (Attacker.Combat.CombatEncounter != null)
                {
                    Contact = Attacker.Combat.CombatEncounter.StartStrikeMotion(Attacker, Target, Attack, true);
                }

                Stage = Stages.WaitForContact;
            }

            if (Stage == Stages.WaitForContact)
            {
                if (Contact != null && !Contact.IsReached())
                {
                    return;
                }

                Stage = Stages.PrepareStrike;
            }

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
                DicCombinedDamageByType = Fight.Strikes.GetCombinedDamageByType(Target, ListRolledStrike);
                DamageEvent WouldTakeDamage = new DamageEvent(Attacker, ListTarget, LifeSimDamageContext.DamageKinds.Strike, DicCombinedDamageByType, GetFirstHitRoll(),
                    Attack.Name, CombinedDamageReactions);
                CombinedDamageOffer = new EncounterDamageReactionOffer(Fight, EncounterDamageReactionOffer.DamageMoments.WouldTakeDamage, WouldTakeDamage);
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

            if (!CombinedDamageReactions.AreHurtsTaken())
            {
                return;
            }

            while (NextFollowUpIndex < ListFollowUpSequence.Count)
            {
                EncounterSequence FollowUpSequence = ListFollowUpSequence[NextFollowUpIndex];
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
            if (StrikeRolls.IsStrikeLost)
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

        // The roll of the first Strike that hit, whose weapon the reactions to the combined damage read. Null when none hit.
        private StrikeRoll GetFirstHitRoll()
        {
            foreach (StrikeContext RolledStrike in ListRolledStrike)
            {
                if (RolledStrike != null && RolledStrike.Roll.Hit)
                {
                    return RolledStrike.Roll;
                }
            }

            return null;
        }

        private void ApplyCombinedDamage()
        {
            Attacker.Combat.StrikesThisTurn += CountForAttackPenalty;
            int CombinedDamage = Fight.Strikes.ApplyCombinedDamage(Target, ListRolledStrike, CombinedDamageReactions);
            TotalDamage += CombinedDamage;
            bool Hit = false;
            List<string> ListInflictedPersistentType = new List<string>();
            foreach (StrikeContext AppliedStrike in ListRolledStrike)
            {
                if (AppliedStrike != null && AppliedStrike.Roll.Hit)
                {
                    Hit = true;
                    ListInflictedPersistentType.AddRange(FightRoll.GetStrikePersistentTypes(AppliedStrike.Roll));
                }
            }

            if (CombinedDamage > 0)
            {
                ListFollowUpSequence.Add(new EncounterAfterDamage(Fight, new DamageEvent(Attacker, Target, LifeSimDamageContext.DamageKinds.Strike, DicCombinedDamageByType,
                    GetFirstHitRoll(), Attack.Name, CombinedDamageReactions, CombinedDamageReactions.GetDamageTakenByType(Target), CombinedDamage, ListInflictedPersistentType)));
            }

            ListFollowUpSequence.AddRange(CombinedDamageReactions.ListFollowUpSequence);

            if (Hit)
            {
                Target.Animation.ReactToCombatHit();
            }

            Fight.LastDamage = TotalDamage;
        }
    }
}
