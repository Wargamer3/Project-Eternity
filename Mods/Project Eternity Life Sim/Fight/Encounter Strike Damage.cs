using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Applies the damage of a rolled Strike: the creatures of the fight are asked about the damage it would deal, then it is applied against the target's
    /// resistances and their reactions, and they are asked about the damage it took (EncounterAfterDamage). A Strike a reaction delays waits for its spell to end,
    /// and one a block takes in the target's place deals only what the block can't hold. When the Strike missed, what the reactions to it do follows: one that repels
    /// it sends it back at its attacker, then the reactions to the miss.
    /// </summary>
    public sealed class EncounterStrikeDamage : EncounterSequence
    {
        public enum Stages { StartDamage, OfferDamageReactions, ApplyDamage, PlayMissReaction, PlayFollowUps }

        private readonly Skirmish Fight;
        private readonly StrikeContext Context;
        // The Strike's damage is applied now, as its delayed consequence once the spell that delayed it ended.
        private readonly bool IsDelayedConsequence;
        private readonly DamageReactions Reactions;
        private Stages Stage;
        private EncounterDamageReactionOffer DamageReactionOffer;
        private EncounterMissReaction MissReaction;
        // The Strike's damage by type before the target's defenses.
        private Dictionary<string, int> DicDamageByType;
        private readonly List<EncounterSequence> ListFollowUpSequence;
        private int NextFollowUpIndex;

        // The damage the Strike dealt. 0 until the damage stage is played.
        public int DamageDealt;

        public EncounterStrikeDamage(Skirmish Fight, StrikeContext Context)
            : this(Fight, Context, false)
        {
        }

        private EncounterStrikeDamage(Skirmish Fight, StrikeContext Context, bool IsDelayedConsequence)
        {
            this.Fight = Fight;
            this.Context = Context;
            this.IsDelayedConsequence = IsDelayedConsequence;
            Reactions = new DamageReactions();
            ListFollowUpSequence = new List<EncounterSequence>();
            Stage = Stages.StartDamage;
        }

        public override void PlayStages()
        {
            if (Stage == Stages.StartDamage)
            {
                StartDamage();
            }

            if (Stage == Stages.OfferDamageReactions)
            {
                DamageReactionOffer.PlayStages();
                if (!DamageReactionOffer.IsComplete)
                {
                    return;
                }

                Stage = Stages.ApplyDamage;
            }

            if (Stage == Stages.ApplyDamage)
            {
                ApplyDamage();
            }

            if (Stage == Stages.PlayMissReaction)
            {
                if (!Reactions.AreHurtsTaken())
                {
                    return;
                }

                if (MissReaction != null)
                {
                    MissReaction.PlayStages();
                    if (!MissReaction.IsComplete)
                    {
                        return;
                    }

                    // A reaction to the miss sends the attack at another creature.
                    PlayerCharacter RedirectedTarget = Context.Reactions.GetRedirectedTarget();
                    if (RedirectedTarget != null && RedirectedTarget != Context.Target)
                    {
                        ListFollowUpSequence.Add(Fight.Strikes.CreateRedirectedStrike(Context, RedirectedTarget));
                    }
                }

                ListFollowUpSequence.AddRange(Reactions.ListFollowUpSequence);
                ListFollowUpSequence.AddRange(Context.Reactions.ListFollowUpSequence);
                Stage = Stages.PlayFollowUps;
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

        // A Strike a reaction delays waits for its spell to end. A Strike that deals damage asks the creatures of the fight about it first.
        private void StartDamage()
        {
            ActiveSpell DelayingSpell = Context.Reactions.GetDelayingSpell();
            if (!IsDelayedConsequence && DelayingSpell != null && Context.Roll.Hit)
            {
                DelayingSpell.DelayedConsequence = new EncounterStrikeDamage(Fight, Context, true);
                Fight.ReportOutcome(new CombatLogLine().AddCombatant(Context.Attacker).AddText("'s Strike on ").AddCombatant(Context.Target).AddText(" waits for its consequence."));
                Strike.AdvanceStrike(Context);
                Stage = Stages.PlayMissReaction;
                return;
            }

            DicDamageByType = Fight.Strikes.GetDamageByType(Context);
            if (Context.Roll.Hit && Context.Reactions.GetAbsorber() != null)
            {
                Stage = Stages.ApplyDamage;
                return;
            }

            Context.Reactions.AddDamageReduction(Reactions, Context.Target);
            List<PlayerCharacter> ListTarget = new List<PlayerCharacter>();
            ListTarget.Add(Context.Target);
            DamageEvent WouldTakeDamage = new DamageEvent(Context.Attacker, ListTarget, LifeSimDamageContext.DamageKinds.Strike, DicDamageByType, Context.Roll, Context.Attack.Name, Reactions);
            DamageReactionOffer = new EncounterDamageReactionOffer(Fight, EncounterDamageReactionOffer.DamageMoments.WouldTakeDamage, WouldTakeDamage);
            Stage = Stages.OfferDamageReactions;
        }

        private void ApplyDamage()
        {
            AttackAbsorber Absorber = Context.Reactions.GetAbsorber();
            Dictionary<string, int> DicDamageTakenByType;
            if (Context.Roll.Hit && Absorber != null)
            {
                DamageDealt = Fight.Strikes.ApplyAbsorbedStrike(Context, Absorber, Reactions);
                DicDamageTakenByType = DicDamageByType;
            }
            else
            {
                DamageDealt = Fight.Strikes.ApplyWithResistance(Context, Reactions);
                DicDamageTakenByType = Reactions.GetDamageTakenByType(Context.Target);
            }

            if (DamageDealt > 0)
            {
                PlayerCharacter HitTaker = Context.Target;
                if (Context.Roll.Hit && Context.Reactions.GetHitTaker() != null)
                {
                    HitTaker = Context.Reactions.GetHitTaker();
                }

                ListFollowUpSequence.Add(new EncounterAfterDamage(Fight, new DamageEvent(Context.Attacker, HitTaker, LifeSimDamageContext.DamageKinds.Strike, DicDamageByType, Context.Roll,
                    Context.Attack.Name, Reactions, DicDamageTakenByType, DamageDealt, FightRoll.GetStrikePersistentTypes(Context.Roll))));
            }

            if (!Context.Roll.Hit)
            {
                PlayerCharacter Defender = Context.Target;
                if (Context.Reactions.ReflectsMissedAttack())
                {
                    ReflectMissedStrike();
                }

                MissReaction = new EncounterMissReaction(Fight, Context.Reactions, Defender, Context.Attacker, true, Context.Ranged, Context.Roll, Context.Attack.Name, Context.Degree);
            }

            Stage = Stages.PlayMissReaction;
        }

        // The Strike that missed is sent back at its attacker. It stays the last result of the fight, and the damage it dealt stays the target's.
        private void ReflectMissedStrike()
        {
            Nullable<StrikeDegree> AttackDegree = Fight.LastDegree;
            int AttackDamage = Fight.LastDamage;
            Fight.Strikes.ReflectMissedStrike(Context);
            Fight.LastDegree = AttackDegree;
            Fight.LastDamage = AttackDamage;
        }
    }
}
