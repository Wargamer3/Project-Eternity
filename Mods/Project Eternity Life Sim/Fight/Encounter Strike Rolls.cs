namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The rolls of one prepared Strike, played one stage at a time: its start as an action (EncounterActionStart), the reactions of those watching an attacker that shoots,
    /// the reactions to the Strike before it is rolled, the attack roll, the attacker's reroll of one that fails, the reroll of the target, the reactions to a Strike that would
    /// hit, then to one that hits, the damage roll, then the reactions to the Strike once it is rolled, as an ally's quick reload. It stops while a creature has a question
    /// to answer and goes on once the answer is written.
    /// The damage is left in the context, not applied.
    /// </summary>
    public sealed class EncounterStrikeRolls : EncounterSequence
    {
        public enum Stages
        {
            StartAction,
            ActInZones,
            OfferWatcherReactions,
            OfferBeforeRollReactions,
            RollAttack,
            OfferOwnReroll,
            OfferDefensiveRoll,
            OfferWouldHitReactions,
            OfferHitReactions,
            RollDamage,
            OfferAfterRollReactions
        }

        public readonly StrikeContext Context;
        private readonly Skirmish Fight;
        private readonly CreatureAction StrikeAction;
        private readonly EncounterActionStart ActionStart;
        // Null for a melee Strike, and for one made outside an encounter.
        private readonly EncounterWatcherReactions WatcherReactions;
        private readonly EncounterAttackReactionOffer BeforeRollReactionOffer;
        private EncounterAttackReactionOffer WouldHitReactionOffer;
        private EncounterAttackReactionOffer HitReactionOffer;
        private EncounterAttackReactionOffer AfterRollReactionOffer;
        private Stages Stage;
        private EncounterZoneActStart ZoneActStart;
        // Null when the attack doesn't fail, or when the attacker has no reaction for it.
        private DefensiveRollChoice OwnReroll;
        private DefensiveRollChoice DefensiveRoll;

        // Set when its start makes the attacker waste it, when the flat check fails, or when the attacker falls to a reaction to its Strike: the Strike ends there,
        // without a damage roll.
        public bool IsStrikeLost;

        public EncounterStrikeRolls(Skirmish Fight, StrikeContext Context)
        {
            this.Fight = Fight;
            this.Context = Context;
            BeforeRollReactionOffer = new EncounterAttackReactionOffer(Fight, Context.Attacker, Context.Target, true, Context.Ranged, Context.Roll, Context.Attack.Name,
                StrikeDegree.Failure, LifeSimRequirement.BeforeTargetedByAttackRequirementName, Context.Reactions);
            StrikeAction = CreatureAction.CreateStrike(Fight, Context.Attacker, Context.Target, Context.Attack, Context.ActionScope);
            ActionStart = new EncounterActionStart(Fight, StrikeAction);
            Stage = Stages.StartAction;
            OverworldEncounter Encounter = Context.Attacker.Combat.CombatEncounter;
            if (Context.IsRedirected)
            {
                // Its action is already made.
                Stage = Stages.OfferBeforeRollReactions;
            }
            else if (Context.Ranged && Encounter != null && Context.Attacker.Combat.GivesOpeningWithShots())
            {
                WatcherReactions = new EncounterWatcherReactions(Encounter, Context.Attacker, EncounterWatcherReactions.Openings.RangedAttack);
            }
        }

        public override void PlayStages()
        {
            if (Stage == Stages.StartAction)
            {
                ActionStart.PlayStages();
                if (!ActionStart.IsComplete)
                {
                    return;
                }

                if (StrikeAction.IsWasted)
                {
                    IsStrikeLost = true;
                    IsComplete = true;
                    return;
                }

                ZoneActStart = new EncounterZoneActStart(Fight, Context.Attacker, LifeSimRequirement.SpellZoneStrikeStartRequirementName);
                Stage = Stages.ActInZones;
            }

            if (Stage == Stages.ActInZones)
            {
                ZoneActStart.PlayStages();
                if (!ZoneActStart.IsComplete)
                {
                    return;
                }

                if (ZoneActStart.StopsAct())
                {
                    IsStrikeLost = true;
                    IsComplete = true;
                    return;
                }

                Stage = Stages.OfferWatcherReactions;
            }

            if (Stage == Stages.OfferWatcherReactions)
            {
                if (WatcherReactions != null)
                {
                    WatcherReactions.PlayStages();
                    if (!WatcherReactions.IsComplete)
                    {
                        return;
                    }

                    if (WatcherReactions.IsInterrupted)
                    {
                        IsStrikeLost = true;
                        IsComplete = true;
                        return;
                    }
                }

                Stage = Stages.OfferBeforeRollReactions;
            }

            if (Stage == Stages.OfferBeforeRollReactions)
            {
                BeforeRollReactionOffer.PlayStages();
                if (!BeforeRollReactionOffer.IsComplete)
                {
                    return;
                }

                // A reaction that swapped its user with another creature, as a transposition, has the Strike resolved against that creature.
                PlayerCharacter RedirectedTarget = Context.Reactions.GetRedirectedTarget();
                if (RedirectedTarget != null)
                {
                    Fight.Strikes.RedirectStrike(Context, RedirectedTarget);
                }

                Stage = Stages.RollAttack;
            }

            if (Stage == Stages.RollAttack)
            {
                Fight.Strikes.AddStatusPenalties(Context, StrikeAction);
                if (Fight.Strikes.RollStrikeAttack(Context))
                {
                    if (Context.Degree < StrikeDegree.Success && !Context.FailsCritically)
                    {
                        CheckEvent FailedAttack = new CheckEvent(Context.Attacker, CheckEvent.CheckKinds.Attack, "", Context.Degree);
                        OwnReroll = Fight.AskAttackReroll(FailedAttack, Context.Roll, Context.Target, Context.Natural, Context.UsesFortune);
                    }

                    Stage = Stages.OfferOwnReroll;
                }
                else
                {
                    IsStrikeLost = true;
                    IsComplete = true;
                    return;
                }
            }

            if (Stage == Stages.OfferOwnReroll)
            {
                if (OwnReroll != null)
                {
                    if (!OwnReroll.Completed)
                    {
                        return;
                    }

                    Context.KeepReroll(OwnReroll);
                }

                Stage = Stages.OfferDefensiveRoll;
            }

            if (Stage == Stages.OfferDefensiveRoll)
            {
                if (!OfferDefensiveRoll())
                {
                    return;
                }

                Fight.Strikes.NudgeAttack(Context);
                StartWouldHitReactions();
            }

            if (Stage == Stages.OfferWouldHitReactions)
            {
                WouldHitReactionOffer.PlayStages();
                if (!WouldHitReactionOffer.IsComplete)
                {
                    return;
                }

                // A reaction to the hit can raise the target's Armor Class against it, as a repelling field: the damage roll reads the degree again.
                Fight.Strikes.ApplyReactionArmor(Context);
                StartHitReactions();
            }

            if (Stage == Stages.OfferHitReactions)
            {
                HitReactionOffer.PlayStages();
                if (!HitReactionOffer.IsComplete)
                {
                    return;
                }

                // What the reactions to the hit do after it, as a Step away, comes once the Strike is resolved.
                Context.Reactions.ListFollowUpSequence.AddRange(HitReactionOffer.ListReactionSequence);
                Stage = Stages.RollDamage;
            }

            if (Stage == Stages.RollDamage)
            {
                Fight.Strikes.RollStrikeDamage(Context);
                // The creatures are asked about the attack roll once its degree is final, after the target's reroll and the reactions to its hit.
                FightRoll.OfferCheckResult(new CheckEvent(Context.Attacker, CheckEvent.CheckKinds.Attack, "", Context.Degree));
                // A reaction can make the attacker pay for a Strike that ends badly, as force that lashes out once it critically fails.
                Context.Reactions.ApplyBacklash(Fight, Context.Attacker, Context.Degree);
                StartAfterRollReactions();
            }

            if (Stage == Stages.OfferAfterRollReactions)
            {
                AfterRollReactionOffer.PlayStages();
                if (!AfterRollReactionOffer.IsComplete)
                {
                    return;
                }

                IsComplete = true;
            }
        }

        // Lets the target reroll the attack once its degree is known. An image takes the blow before any reroll. False while the target chooses.
        private bool OfferDefensiveRoll()
        {
            if (DefensiveRoll == null)
            {
                if (Context.Target.Combat.Images <= 0)
                {
                    DefensiveRoll = Fight.AskDefensiveRoll(Context.Attacker, Context.Target, Context.Degree, Context.Natural, Context.UsesFortune);
                }

                if (DefensiveRoll == null)
                {
                    return true;
                }
            }

            if (!DefensiveRoll.Completed)
            {
                return false;
            }

            Context.Natural = DefensiveRoll.SelectedNatural;
            return true;
        }

        // Asks the creatures of the fight about a Strike that would hit once the target kept its roll. A Strike an image takes, or one that misses, asks nothing.
        private void StartWouldHitReactions()
        {
            StrikeDegree Degree = Context.GetDegree();
            if (Context.Target.Combat.Images > 0 || (Degree != StrikeDegree.Success && Degree != StrikeDegree.CriticalSuccess))
            {
                Stage = Stages.RollDamage;
                return;
            }

            WouldHitReactionOffer = new EncounterAttackReactionOffer(Fight, Context.Attacker, Context.Target, true, Context.Ranged, Context.Roll, Context.Attack.Name,
                Degree, LifeSimRequirement.TargetedAttackWouldHitRequirementName, Context.Reactions, null, Fight.Strikes.GetArmorThatHelps(Context));
            Stage = Stages.OfferWouldHitReactions;
        }

        // Asks the creatures of the fight about a Strike that still hits once the reactions to a hit that would land are over, before its damage roll.
        private void StartHitReactions()
        {
            StrikeDegree Degree = Context.GetDegree();
            if (Degree != StrikeDegree.Success && Degree != StrikeDegree.CriticalSuccess)
            {
                Stage = Stages.RollDamage;
                return;
            }

            HitReactionOffer = new EncounterAttackReactionOffer(Fight, Context.Attacker, Context.Target, true, Context.Ranged, Context.Roll, Context.Attack.Name,
                Degree, LifeSimRequirement.TargetedAttackHitRequirementName, Context.Reactions);
            Stage = Stages.OfferHitReactions;
        }

        // Asks the creatures of the fight about the Strike once it is rolled, before its damage is applied.
        private void StartAfterRollReactions()
        {
            AfterRollReactionOffer = new EncounterAttackReactionOffer(Fight, Context.Attacker, Context.Target, true, Context.Ranged, Context.Roll, Context.Attack.Name,
                Context.Degree, LifeSimRequirement.AfterTargetedAttackRollRequirementName, Context.Reactions);
            Stage = Stages.OfferAfterRollReactions;
        }
    }
}
