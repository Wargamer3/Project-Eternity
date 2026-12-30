using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A spell attack against the Armor Class of one creature, played one stage at a time: the reactions to it before it is rolled, the attack roll, the attacker's
    /// reroll of one that fails, the reroll of the target, the reactions to an attack that would hit, then to one that hits, and to the attack
    /// once rolled, the reactions to the damage it would deal, the damage and conditions of the degree, then what the reactions do when the attack missed and after it.
    /// An attack a reaction delays waits for its spell to end, and one a block takes in the target's place deals only what the block can't hold.
    /// </summary>
    public sealed class EncounterSpellAttack : EncounterSequence
    {
        public enum Stages { OfferBeforeRollReactions, RollAttack, OfferOwnReroll, OfferDefensiveRoll, OfferWouldHitReactions, OfferHitReactions, OfferAfterRollReactions, StartDamage,
            OfferDamageReactions, ApplyAttack, PlayMissReaction, PlayFollowUps }

        private readonly Skirmish Fight;
        private readonly PlayerCharacter SpellUser;
        private readonly PlayerCharacter Target;
        private readonly StrikeRoll Roll;
        private readonly int SpellAttackBonus;
        // The reactions used against the attack, by its target and by the creatures around it.
        private readonly AttackReactions Reactions;
        // The reactions used against the attack's damage.
        private readonly DamageReactions DamageReactions;
        // The spell of the attack, which a reaction can counteract before it is rolled.
        private readonly TriggeringSpell AttackSpell;
        private EncounterAttackReactionOffer BeforeRollReactionOffer;
        private EncounterAttackReactionOffer WouldHitReactionOffer;
        private EncounterAttackReactionOffer HitReactionOffer;
        private EncounterAttackReactionOffer AfterRollReactionOffer;
        private EncounterDamageReactionOffer DamageReactionOffer;
        // At a space the spell user guessed for a creature it can't detect: a miss is told without its reason or the creature.
        private readonly bool AtGuessedSpace;
        private readonly string SpellName;
        private readonly bool IsRanged;
        // The barrier making the attack, as the limbs of a bulwark: the cover it gives doesn't count. Null for none.
        private readonly SpellBarrier AttackingBarrier;
        // The attack's damage and effects are applied now, as its delayed consequence once the spell that delayed it ended.
        private readonly bool IsDelayedConsequence;
        private Stages Stage;
        private int Natural;
        // The attack critically fails whatever its roll, as a lucky number that came up twice (SpellReroll).
        private bool FailsCritically;
        private int Bonus;
        // The part of the bonus that doesn't stack with the one of a reroll.
        private int CircumstanceBonus;
        private int MultipleAttackPenalty;
        private int Armor;
        // The circumstance bonus to its Armor Class the target has against the spell user alone. It counts for the whole attack, even when the attack roll used it.
        private int TargetArmorAgainstUser;
        // A fortune changed the attack roll.
        private bool UsesFortune;
        // Null when the attack doesn't fail, or when the spell user has no reaction for it.
        private DefensiveRollChoice OwnReroll;
        private DefensiveRollChoice DefensiveRoll;
        private Dictionary<string, int> DicDamageByType;
        private EncounterMissReaction MissReaction;
        private readonly List<EncounterSequence> ListFollowUpSequence;
        private int NextFollowUpIndex;

        public EncounterSpellAttack(Skirmish Fight, PlayerCharacter SpellUser, PlayerCharacter Target, StrikeRoll Roll, int SpellAttackBonus, int Natural, bool AtGuessedSpace,
            string SpellName, bool IsRanged, SpellBarrier AttackingBarrier)
        {
            this.Fight = Fight;
            this.AttackingBarrier = AttackingBarrier;
            this.AtGuessedSpace = AtGuessedSpace;
            this.SpellName = SpellName;
            this.IsRanged = IsRanged;
            this.SpellUser = SpellUser;
            this.Target = Target;
            this.Roll = Roll;
            this.SpellAttackBonus = SpellAttackBonus;
            this.Natural = Natural;
            Reactions = new AttackReactions();
            DamageReactions = new DamageReactions();
            ListFollowUpSequence = new List<EncounterSequence>();
            AttackSpell = Roll.SpellOutcome.CastingSpell;
            if (AttackSpell == null)
            {
                AttackSpell = new TriggeringSpell(SpellUser, SpellName, Roll.ListSpellTraitPath, Roll.SpellOutcome.CastRank, SpellAttackBonus + 10);
            }

            BeforeRollReactionOffer = new EncounterAttackReactionOffer(Fight, SpellUser, Target, false, IsRanged, Roll, SpellName, StrikeDegree.Failure,
                LifeSimRequirement.BeforeTargetedByAttackRequirementName, Reactions, AttackSpell);
            Stage = Stages.OfferBeforeRollReactions;
        }

        // The attack, rolled, whose damage and effects a reaction delayed: they are applied once played.
        private EncounterSpellAttack(EncounterSpellAttack DelayedAttack)
        {
            Fight = DelayedAttack.Fight;
            AtGuessedSpace = DelayedAttack.AtGuessedSpace;
            SpellName = DelayedAttack.SpellName;
            IsRanged = DelayedAttack.IsRanged;
            AttackingBarrier = DelayedAttack.AttackingBarrier;
            SpellUser = DelayedAttack.SpellUser;
            Target = DelayedAttack.Target;
            Roll = DelayedAttack.Roll;
            SpellAttackBonus = DelayedAttack.SpellAttackBonus;
            Natural = DelayedAttack.Natural;
            Bonus = DelayedAttack.Bonus;
            MultipleAttackPenalty = DelayedAttack.MultipleAttackPenalty;
            Armor = DelayedAttack.Armor;
            AttackSpell = DelayedAttack.AttackSpell;
            Reactions = new AttackReactions();
            DamageReactions = new DamageReactions();
            ListFollowUpSequence = new List<EncounterSequence>();
            IsDelayedConsequence = true;
            Stage = Stages.StartDamage;
        }

        public override void PlayStages()
        {
            if (Stage == Stages.OfferBeforeRollReactions)
            {
                BeforeRollReactionOffer.PlayStages();
                if (!BeforeRollReactionOffer.IsComplete)
                {
                    return;
                }

                // A spell counteracted before its attack is rolled does nothing.
                if (AttackSpell.Counteracted)
                {
                    IsComplete = true;
                    return;
                }

                Stage = Stages.RollAttack;
            }

            if (Stage == Stages.RollAttack)
            {
                if (!Reactions.IgnoresHindrances() && FightRoll.FailsAttackFlatCheck(Fight, SpellUser, Target, Roll, IsRanged))
                {
                    // A creature at a guessed space also asks the flat check, which a miss doesn't tell.
                    ConditionRules.EndOnHostileAction(Target);
                    NoteHostileAction();
                    if (AtGuessedSpace)
                    {
                        Fight.Report(EncounterGuessedSpace.CreateMissLine(SpellUser, SpellName));
                    }
                    else
                    {
                        Fight.Report(new CombatLogLine().AddCombatant(SpellUser).AddText(" used ").AddAction(SpellName).AddText(" on ").AddCombatant(Target).AddText(": ").AddCondition("flat check failed").AddText("."));
                    }

                    CountAttack();
                    ConditionRules.EndConditionsAfterAttackRoll(SpellUser);
                    ConditionRules.EndConditionsAfterAttackAgainst(SpellUser, Target);
                    IsComplete = true;
                    return;
                }

                RollAttack();
                StrikeDegree RolledDegree = GetDegree();
                if (RolledDegree < StrikeDegree.Success && !FailsCritically)
                {
                    OwnReroll = Fight.AskAttackReroll(new CheckEvent(SpellUser, CheckEvent.CheckKinds.Attack, "", RolledDegree), null, Target, Natural, UsesFortune);
                }

                Stage = Stages.OfferOwnReroll;
            }

            if (Stage == Stages.OfferOwnReroll)
            {
                if (OwnReroll != null)
                {
                    if (!OwnReroll.Completed)
                    {
                        return;
                    }

                    KeepReroll();
                }

                DefensiveRoll = Fight.AskDefensiveRoll(SpellUser, Target, GetDegree(), Natural, UsesFortune);
                Stage = Stages.OfferDefensiveRoll;
            }

            if (Stage == Stages.OfferDefensiveRoll)
            {
                if (DefensiveRoll != null)
                {
                    if (!DefensiveRoll.Completed)
                    {
                        return;
                    }

                    Natural = DefensiveRoll.SelectedNatural;
                }

                NudgeAttack();
                StartWouldHitReactions();
            }

            if (Stage == Stages.OfferWouldHitReactions)
            {
                WouldHitReactionOffer.PlayStages();
                if (!WouldHitReactionOffer.IsComplete)
                {
                    return;
                }

                // A reaction to the hit can raise the target's Armor Class against it: the degree is read again from it.
                Armor = GetArmor(Reactions.GetCircumstanceArmor());
                StartHitReactions();
            }

            if (Stage == Stages.OfferHitReactions)
            {
                HitReactionOffer.PlayStages();
                if (!HitReactionOffer.IsComplete)
                {
                    return;
                }

                ListFollowUpSequence.AddRange(HitReactionOffer.ListReactionSequence);
                StartAfterRollReactions();
            }

            if (Stage == Stages.OfferAfterRollReactions)
            {
                AfterRollReactionOffer.PlayStages();
                if (!AfterRollReactionOffer.IsComplete)
                {
                    return;
                }

                Stage = Stages.StartDamage;
            }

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

                Stage = Stages.ApplyAttack;
            }

            if (Stage == Stages.ApplyAttack)
            {
                ApplyAttack();
                Stage = Stages.PlayMissReaction;
            }

            if (Stage == Stages.PlayMissReaction)
            {
                if (!DamageReactions.AreHurtsTaken())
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
                }

                ListFollowUpSequence.AddRange(DamageReactions.ListFollowUpSequence);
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

        // The natural the spell user keeps for its failed attack, with the bonus of its reroll when it has no better circumstance bonus.
        private void KeepReroll()
        {
            Natural = OwnReroll.SelectedNatural;
            Bonus += Math.Max(0, OwnReroll.CircumstanceBonus - CircumstanceBonus);
            UsesFortune = UsesFortune || OwnReroll.IsRerolled;
        }

        // Works out the Armor Class and the bonus of the attack, then rolls it.
        private void RollAttack()
        {
            TargetArmorAgainstUser = Target.ActiveSpells.GetBonusAgainst("Circumstance", "AC", SpellUser);
            Armor = GetArmor(Reactions.GetCircumstanceArmor());

            string AttackSource = ReactionTrigger.GetAttackSource(SpellName, IsRanged);
            int StatusPenalty = Math.Max(Math.Max(SpellUser.Combat.StatusPenalty("Attack"), SpellUser.Combat.StatusPenalty("Spell")), ConditionRules.GetStatusPenaltyAgainst(SpellUser, Target, "Attack"));
            StatusPenalty = Math.Max(StatusPenalty, ConditionRules.GetSameAttackPenalty(SpellUser, AttackSource));
            int CircumstancePenalty = Math.Max(SpellUser.Combat.CircumstancePenalty("Attack"), ConditionRules.GetCircumstancePenaltyAgainst(SpellUser, Target, "Attack"));
            if (IsRanged)
            {
                CircumstancePenalty = Math.Max(CircumstancePenalty, Fight.GetRangedCover(Roll.SpellOutcome.GetOrigin(SpellUser), Target, AttackingBarrier).ShotPenalty);
            }

            if (SpellUser.ActiveSpells.IgnoresAttackHindrances() || Reactions.IgnoresHindrances())
            {
                CircumstancePenalty = 0;
            }

            int StatusBonus = Math.Max(SpellUser.ActiveSpells.GetAttackBonus("Status", AttackSource), SpellUser.ActiveSpells.GetBonus("Status", RollNames.SpellAttack));
            StatusBonus = Math.Max(StatusBonus, SpellUser.ActiveSpells.GetBonusAgainst("Status", RollNames.Attack, Target));
            StatusBonus = Math.Max(StatusBonus, SpellUser.ActiveSpells.GetBonusAgainst("Status", RollNames.SpellAttack, Target));
            CircumstanceBonus = Math.Max(SpellUser.ActiveSpells.GetBonus("Circumstance", "Attack"), SpellUser.ActiveSpells.GetBonusAgainst("Circumstance", "Attack", Target));
            int MythicBonus = SpellUser.ActiveSpells.GetMythicBonus(RollNames.SpellAttack, SpellUser.Combat.GetProficiencyBonus(RollNames.SpellAttack));
            Bonus = SpellAttackBonus + MythicBonus + StatusBonus + CircumstanceBonus - StatusPenalty - CircumstancePenalty;
            Roll.CircumstanceDamageBonus -= ConditionRules.GetCircumstancePenaltyAgainst(SpellUser, Target, "Damage");
            Roll.StatusDamageBonus = Math.Max(SpellUser.ActiveSpells.GetBonus("Status", "Damage"), SpellUser.ActiveSpells.GetBonusAgainst("Status", "Damage", Target))
                - ConditionRules.GetStatusPenaltyAgainst(SpellUser, Target, "Damage");
            MultipleAttackPenalty = 0;
            if (Roll.StrikesAlreadyMade > 0)
            {
                MultipleAttackPenalty = PracticeMath.MapPenalty(Roll.StrikesAlreadyMade);
            }

            bool HasMisfortune = FightRoll.EndMisfortuneConditions(SpellUser, CheckEvent.GetRollName(CheckEvent.CheckKinds.Attack, ""));
            if (Reactions.ImposesMisfortune())
            {
                HasMisfortune = true;
            }

            UsesFortune = Reactions.GivesFortune() || SpellUser.ActiveSpells.UseRollFortune(RollNames.SpellAttack, HasMisfortune) || SpellUser.ActiveSpells.UseTurnFate(Target);
            bool IsDisrupted = false;
            if (HasMisfortune != UsesFortune)
            {
                FateTwist Twist = FateTwist.Offer(SpellUser, HasMisfortune);
                Bonus += Math.Max(0, Twist.CircumstanceBonus - CircumstanceBonus);
                CircumstanceBonus = Math.Max(CircumstanceBonus, Twist.CircumstanceBonus);
                IsDisrupted = Twist.IsDisrupted;
            }

            if (IsDisrupted)
            {
                // The roll had its fortune: nothing else changes it.
                UsesFortune = true;
            }
            else if (HasMisfortune)
            {
                Natural = FightRoll.RollWithMisfortune(SpellUser, Natural, Natural, UsesFortune);
                UsesFortune = false;
            }
            else if (UsesFortune)
            {
                Natural = FightRoll.RollWithFortune(SpellUser, Natural);
            }
            else if (GetDegree() < StrikeDegree.Success)
            {
                SpellReroll Reroll = SpellUser.ActiveSpells.RerollNumber(RollNames.SpellAttack, Natural);
                if (Reroll != null)
                {
                    Natural = Reroll.Natural;
                    FailsCritically = Reroll.IsCriticalFailure;
                    UsesFortune = true;
                }
            }

            Natural = SpellUser.ActiveSpells.LimitNatural(RollNames.SpellAttack, Natural);

            ConditionRules.EndConditionsAfterAttackRoll(SpellUser);
            SpellUser.ActiveSpells.EndSpellsForAttack(AttackSource);
            SpellUser.ActiveSpells.EndSpellsForRoll(RollNames.SpellAttack);
            SpellUser.ActiveSpells.UseNextRollModifiers(RollNames.Attack, Target);
            Target.ActiveSpells.UseNextRollModifiers("AC", SpellUser);
        }

        // The target's Armor Class against the attack, with the highest circumstance bonus among its defenses, the reactions used against the attack and, for a ranged
        // attack, its cover, less what the spell takes from it.
        private int GetArmor(int ReactionArmor)
        {
            // A spell attack against a save DC, as a vine that crushes a creature against its Fortitude, ignores its AC and what adds to it.
            if (Roll.SpellOutcome.AttackAgainstSave.Length > 0)
            {
                return SaveDifficulty.GetDC(Target, Roll.SpellOutcome.AttackAgainstSave);
            }

            int ReplacementArmor = Reactions.GetReplacementArmor();
            if (ReplacementArmor > 0)
            {
                return ReplacementArmor;
            }

            int Defense = Math.Max(Fight.GetDefenseBonus(Target, true, false), ReactionArmor);
            int CoverBonus = TakenCover.GetArmorBonus(Fight, Target, IsRanged);
            if (IsRanged)
            {
                CoverBonus = Math.Max(CoverBonus, Fight.GetRangedCover(Roll.SpellOutcome.GetOrigin(SpellUser), Target, AttackingBarrier).ArmorBonus);
                CoverBonus = Math.Max(CoverBonus, Target.ActiveSpells.GetBonus("Circumstance", CharacterActiveSpells.RangedCoverRoll));
                if (BlockedHit.FromSpellRoll(Roll, true, false).IsPhysicalAttack())
                {
                    Defense = Math.Max(Defense, Target.ActiveSpells.GetBonus("Circumstance", CharacterActiveSpells.PhysicalRangedArmorRoll));
                }
            }

            CoverBonus = RangedCover.GetLoweredBonus(CoverBonus, Target.ActiveSpells.GetCoverDegreesRemoved());
            Defense = Math.Max(Defense, TakenCover.GetExposedBonus(Target, CoverBonus));
            Defense = Math.Max(Defense, Target.ActiveSpells.GetCircumstanceDefense(Roll.ListSpellTraitPath));
            Defense = Math.Max(Defense, TargetArmorAgainstUser);
            Defense = Math.Max(Defense, AttackSpell.GetRecognitionBonus(Target));

            Defense = Math.Max(0, Defense - Roll.SpellOutcome.CircumstanceArmorReduction);
            // A countermeasure against the cast gives its target a status bonus to its Armor Class against it, which doesn't stack with its own.
            int GivenStatusArmor = Math.Max(AttackSpell.DefenseStatusBonus, Reactions.GetStatusArmor());
            int ExtraStatusArmor = Math.Max(0, GivenStatusArmor - Target.ActiveSpells.GetBonus("Status", "AC"));
            ExtraStatusArmor = Math.Max(ExtraStatusArmor, Target.ActiveSpells.GetExtraBonusAgainst("Status", "AC", SpellUser));
            return Fight.ArmorOfStrike(Target, 0, Defense, Roll.SpellOutcome.TargetIsOffGuard) + ExtraStatusArmor;
        }

        // An attack that fails gains the bonus of a spell that nudges fate when it improves its degree, which ends the spell.
        private void NudgeAttack()
        {
            StrikeDegree RolledDegree = GetDegree();
            int Nudge = SpellUser.ActiveSpells.GetRollNudge(RollNames.SpellAttack);
            if (RolledDegree >= StrikeDegree.Success || Nudge <= 0)
            {
                return;
            }

            Bonus += Nudge;
            if (GetDegree() > RolledDegree)
            {
                SpellUser.ActiveSpells.SpendRollNudge(RollNames.SpellAttack);
            }
            else
            {
                Bonus -= Nudge;
            }
        }

        // Asks the creatures of the fight about an attack that would hit once the target kept its roll. One that misses asks nothing.
        private void StartWouldHitReactions()
        {
            StrikeDegree Degree = GetDegree();
            if (Degree != StrikeDegree.Success && Degree != StrikeDegree.CriticalSuccess)
            {
                StartAfterRollReactions();
                return;
            }

            WouldHitReactionOffer = new EncounterAttackReactionOffer(Fight, SpellUser, Target, false, IsRanged, Roll, SpellName, Degree,
                LifeSimRequirement.TargetedAttackWouldHitRequirementName, Reactions, AttackSpell, GetArmorThatHelps());
            Stage = Stages.OfferWouldHitReactions;
        }

        // The lowest circumstance bonus to Armor Class a reaction can give the target that would make the degree of the attack worse. 0 when none would.
        private int GetArmorThatHelps()
        {
            for (int A = 1; A <= AttackReactions.HighestCircumstanceArmor; A++)
            {
                if (GetDegreeAgainst(GetArmor(A)) < GetDegree())
                {
                    return A;
                }
            }

            return 0;
        }

        // Asks the creatures of the fight about an attack that still hits once the reactions to a hit that would land are over.
        private void StartHitReactions()
        {
            StrikeDegree Degree = GetDegree();
            if (Degree != StrikeDegree.Success && Degree != StrikeDegree.CriticalSuccess)
            {
                StartAfterRollReactions();
                return;
            }

            HitReactionOffer = new EncounterAttackReactionOffer(Fight, SpellUser, Target, false, IsRanged, Roll, SpellName, Degree, LifeSimRequirement.TargetedAttackHitRequirementName,
                Reactions, AttackSpell);
            Stage = Stages.OfferHitReactions;
        }

        // Asks the creatures of the fight about the attack once it is rolled, before its damage is applied. Its degree is final: they are asked about the attack roll's
        // result first.
        private void StartAfterRollReactions()
        {
            FightRoll.OfferCheckResult(new CheckEvent(SpellUser, CheckEvent.CheckKinds.Attack, "", GetDegree()));
            AfterRollReactionOffer = new EncounterAttackReactionOffer(Fight, SpellUser, Target, false, IsRanged, Roll, SpellName, GetDegree(),
                LifeSimRequirement.AfterTargetedAttackRollRequirementName, Reactions, AttackSpell);
            Stage = Stages.OfferAfterRollReactions;
        }

        private StrikeDegree GetDegree()
        {
            return GetDegreeAgainst(Armor);
        }

        // The degree the attack would have against another Armor Class.
        private StrikeDegree GetDegreeAgainst(int OtherArmor)
        {
            if (FailsCritically)
            {
                return StrikeDegree.CriticalFailure;
            }

            return Reactions.WorsenDegree(Roll.SpellOutcome.GetAttackDegree(Target, PracticeMath.Degree(Natural, Bonus, MultipleAttackPenalty, OtherArmor)));
        }

        // A hit a reaction delays waits for its spell to end. A hit a block takes in the target's place goes to the block. Otherwise, the creatures of the fight
        // are asked about the damage the attack would deal.
        private void StartDamage()
        {
            StrikeDegree Degree = GetDegree();
            bool Hit = Degree == StrikeDegree.Success || Degree == StrikeDegree.CriticalSuccess;
            ActiveSpell DelayingSpell = Reactions.GetDelayingSpell();
            if (!IsDelayedConsequence && Hit && DelayingSpell != null)
            {
                DelayingSpell.DelayedConsequence = new EncounterSpellAttack(this);
                Fight.ReportOutcome(new CombatLogLine().AddCombatant(SpellUser).AddText("'s spell on ").AddCombatant(Target).AddText(" waits for its consequence."));
                CountAttack();
                Stage = Stages.PlayMissReaction;
                return;
            }

            Roll.TargetIgnoresCriticalHits = Target.Combat.IsImmune(DamageTypeGroups.CriticalHits);
            DicDamageByType = FightRoll.GetSpellAttackDamageByType(Roll, Degree, 0);
            if (Hit && Reactions.GetAbsorber() != null)
            {
                Stage = Stages.ApplyAttack;
                return;
            }

            Reactions.AddDamageReduction(DamageReactions, Target);

            List<PlayerCharacter> ListTarget = new List<PlayerCharacter>();
            ListTarget.Add(Target);
            DamageEvent WouldTakeDamage = new DamageEvent(SpellUser, ListTarget, LifeSimDamageContext.DamageKinds.SpellAttack, DicDamageByType, Roll, SpellName, DamageReactions);
            DamageReactionOffer = new EncounterDamageReactionOffer(Fight, EncounterDamageReactionOffer.DamageMoments.WouldTakeDamage, WouldTakeDamage);
            Stage = Stages.OfferDamageReactions;
        }

        // It counts for the multiple attack penalty of its user, or for that of the spell that attacks by itself.
        private void CountAttack()
        {
            ActiveSpell AttackingSpell = Roll.SpellOutcome.SourceSpell;
            if (AttackingSpell != null && AttackingSpell.OwnAttacks != null)
            {
                AttackingSpell.OwnAttacks.Count(Fight);
                return;
            }

            SpellUser.Combat.CountAttack(Target);
        }

        // An attack a lasting spell makes by itself is no hostile action of its user.
        private void NoteHostileAction()
        {
            if (!Roll.SpellOutcome.ActsByItself)
            {
                SpellUser.ActiveSpells.NoteHostileAction();
            }
        }

        // The attack's outcome goes to the creature that takes the hit: the target, or one a reaction put in its place, which takes it without its own defenses.
        // The target keeps what being attacked does to it, as the immunity a spell grants.
        private void ApplyAttack()
        {
            ConditionRules.EndOnHostileAction(Target);
            NoteHostileAction();
            StrikeDegree Degree = GetDegree();
            // A reaction can make the attacker pay for an attack that ends badly.
            Reactions.ApplyBacklash(Fight, SpellUser, Degree);
            Fight.LastDegree = Degree;
            Roll.Critical = Degree == StrikeDegree.CriticalSuccess;
            if (Roll.Critical)
            {
                Target.Combat.Breath.NoteCriticalHit(Fight);
            }

            Roll.Hit = Degree == StrikeDegree.Success || Degree == StrikeDegree.CriticalSuccess;
            AttackAbsorber Absorber = Reactions.GetAbsorber();
            if (Roll.Hit && Absorber != null)
            {
                ApplyAbsorbedAttack(Absorber, Degree);
                return;
            }

            if (Roll.Hit && AttackSpell.ShownEffect != null)
            {
                AttackSpell.ShownEffect.LandOn(Target);
            }

            PlayerCharacter HitTaker = Target;
            if (Roll.Hit && Reactions.GetHitTaker() != null)
            {
                HitTaker = Reactions.GetHitTaker();
            }

            int HitPointsBefore = HitTaker.CurrentHP;
            int Damage = FightRoll.ApplyDamageDefenses(Target, DicDamageByType, Roll, DamageReactions, 0);
            Damage = DamageReactions.BlockDamage(Fight, Target, Damage, SpellUser, new BlockedHit(DicDamageByType, true, !IsRanged, Roll.ListSpellTraitPath));
            Damage = DamageReactions.ReduceDamage(Fight, Target, Damage);
            Damage = DamageReactions.RedirectDamage(Fight, Target, Damage);
            string DamageWhen = null;
            if (Degree == StrikeDegree.Failure)
            {
                DamageWhen = "Failure";
            }
            else if (Roll.Hit)
            {
                DamageWhen = "Hit";
            }

            string AdditionalDamageWhen = null;
            int DyingIncrease = 1;
            if (Degree == StrikeDegree.CriticalSuccess)
            {
                AdditionalDamageWhen = "Critical";
                DyingIncrease = 2;
            }

            bool Nonlethal = Damage > 0 && FightRoll.IsNonlethal(Roll, DamageWhen, AdditionalDamageWhen, 2);
            HurtEvent AttackHurt = new HurtEvent(HitTaker, SpellUser, Damage, Nonlethal, DyingIncrease, 1, true, Roll.SpellOutcome.KillsAtZeroHitPoints);
            AttackHurt.IgnoredHardness = Roll.SpellOutcome.IgnoredHardness;
            AttackHurt.SourceSpell = Roll.SpellOutcome.SourceSpell;
            Damage = DamageReactions.Hurt(Fight, AttackHurt);
            FightRoll.RememberSpellPersistent(HitTaker, Roll, Degree, "Critical");
            FightRoll.ApplyConditions(HitTaker, Roll, Degree, SpellUser);
            Roll.SpellOutcome.GrantImmunity(SpellUser, Target, Degree);
            Roll.SpellOutcome.RememberCreature(SpellUser, Target);
            if (Roll.SpellOutcome.SourceSpell != null)
            {
                Roll.SpellOutcome.SourceSpell.RememberSaveDegree(Target, Degree);
            }

            CountAttack();
            Fight.LastDamage = Damage;
            if (AtGuessedSpace && !Roll.Hit)
            {
                Fight.Report(EncounterGuessedSpace.CreateMissLine(SpellUser, SpellName));
            }
            else
            {
                Fight.Report(new CombatLogLine().AddCombatant(SpellUser).AddText(" used ").AddAction(SpellName).AddText(" on ").AddCombatant(Target).AddText(": ").AddDegree(Degree).AddText("."));
                if (AtGuessedSpace)
                {
                    Fight.Awareness.NoteFound(SpellUser, Target, EncounterAwareness.DetectionStates.Hidden);
                }
            }
            if (HitTaker != Target)
            {
                Fight.ReportOutcome(new CombatLogLine().AddCombatant(HitTaker).AddText(" takes the hit in ").AddCombatant(Target).AddText("'s place."));
            }

            if (Damage > 0)
            {
                Fight.ReportOutcome(new CombatLogLine().AddCombatant(HitTaker).AddText(" was hit for ").AddNumber(Damage).AddText(" damage, ").AddNumber(HitTaker.CurrentHP)
                    .AddText(" HP left."));
                ConditionRules.SickenOnDamagingSource(SpellUser, HitTaker);
                DamageEvent TakenDamage = new DamageEvent(SpellUser, HitTaker, LifeSimDamageContext.DamageKinds.SpellAttack, DicDamageByType, Roll, SpellName, DamageReactions,
                    DamageReactions.GetDamageTakenByType(Target), Damage, FightRoll.GetSpellPersistentTypes(Roll, Degree, "Critical"));
                ListFollowUpSequence.Add(new EncounterAfterDamage(Fight, TakenDamage));
            }

            DamageReactions.ReportDefenses(Fight, Target);
            Roll.SpellOutcome.GiveSpellUserHitPoints(SpellUser, HitTaker, Degree, HitPointsBefore - HitTaker.CurrentHP, DamageReactions.GetDamageTakenByType(Target), Fight);
            Roll.SpellOutcome.ApplyAttackDegree(SpellUser, HitTaker, Roll, Degree, Fight);
            SpellAttackAftermath.AddSequences(Fight, SpellUser, HitTaker, SpellName, Roll, Degree, ListFollowUpSequence);
            ConditionRules.EndConditionsAfterAttackAgainst(SpellUser, Target);
            if (!Roll.Hit)
            {
                MissReaction = new EncounterMissReaction(Fight, Reactions, Target, SpellUser, false, IsRanged, Roll, SpellName, Degree);
            }
            else if (!IsRanged && SpellUser != HitTaker)
            {
                Fight.OfferTouch(SpellUser, HitTaker);
            }
        }

        // A block takes the hit in the target's place: the target takes only the damage the block can't hold, without the hit's other effects.
        private void ApplyAbsorbedAttack(AttackAbsorber Absorber, StrikeDegree Degree)
        {
            int RolledDamage = 0;
            foreach (int TypeDamage in DicDamageByType.Values)
            {
                RolledDamage += TypeDamage;
            }

            int Damage = DamageReactions.Hurt(Fight, new HurtEvent(Target, SpellUser, Absorber.GetExcessDamage(RolledDamage), false, 1, 1, true, false));
            CountAttack();
            Fight.LastDegree = Degree;
            Fight.LastDamage = Damage;
            Fight.Report(new CombatLogLine().AddCombatant(SpellUser).AddText(" used ").AddAction(SpellName).AddText(" on ").AddCombatant(Target).AddText(": ").AddDegree(Degree).AddText("."));
            Fight.ReportOutcome(new CombatLogLine().AddText("The " + Absorber.Name + " takes the blow: ").AddNumber(RolledDamage - Damage).AddText(" held, ").AddCombatant(Target)
                .AddText(" takes ").AddNumber(Damage).AddText(", ").AddNumber(Target.CurrentHP).AddText(" HP left."));
            ConditionRules.EndConditionsAfterAttackAgainst(SpellUser, Target);
            if (Damage > 0)
            {
                DamageEvent TakenDamage = new DamageEvent(SpellUser, Target, LifeSimDamageContext.DamageKinds.SpellAttack, DicDamageByType, Roll, SpellName, DamageReactions, DicDamageByType, Damage,
                    new List<string>());
                ListFollowUpSequence.Add(new EncounterAfterDamage(Fight, TakenDamage));
            }
        }
    }
}
