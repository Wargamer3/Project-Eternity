using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Attacks the hostile its posture picks, the nearest one by default: enters a useful stance first, heals an ally at half its Hit Points or less, then prefers a capability that hits several hostiles,
    /// the capability that deals the most damage, a thrown weapon and a strike pair over a plain strike. A crossbow is reloaded before it shoots.
    /// A third plain Strike needs a weapon that lowers the multiple attack penalty or a target nearly down; otherwise the last action is defensive: Hide when
    /// the owner has cover or concealment, a step away from melee for a ranged attacker, or a raised shield.
    /// It protects itself with a spell when its spells allow and the estimate favors it, as an invisibility, which it keeps until its next turn when a hostile
    /// action ends it, or a wall across the way of a hostile, and Seeks a hidden target first when that beats attacking through the flat check.
    /// </summary>
    public sealed class CombatStrikeBehavior : CombatTurnBehavior
    {
        // The share of a hostile's attack rolls, in percent, that a raised shield's +2 circumstance bonus to AC turns into misses.
        private const int RaisedShieldMissPercent = 10;

        public CombatStrikeBehavior()
            : base("Combat Strike", 40)
        {
        }

        public override AIBehavior Copy()
        {
            CombatStrikeBehavior Clone = new CombatStrikeBehavior();
            CopyTo(Clone);
            return Clone;
        }

        public override List<AutomatedAction> GetAIExecutionPlan(NavMapGameManager Map)
        {
            List<AutomatedAction> ListSteps = new List<AutomatedAction>();
            if (!IsInEncounter())
            {
                return ListSteps;
            }

            PlayerCharacter Owner = Params.Owner;
            OverworldEncounter Encounter = Owner.Combat.CombatEncounter;
            if (!Encounter.CanAct(Owner) || !Owner.Combat.HasStrikeAction() || Owner.Combat.Tactics.Posture == CombatTactics.Postures.Retreat)
            {
                return ListSteps;
            }

            PlayerCharacter AITarget = GetAITarget();
            Weapon StrikeWeapon = Encounter.GetAIStrikeWeapon(Owner, AITarget);
            bool InStrikeRange = StrikeWeapon != null;

            // Only the extra action of a quickened condition that allows Strikes is left: it Strikes a target in reach, or the turn ends.
            if (Owner.Combat.ActionsLeft <= 0)
            {
                if (InStrikeRange && !Encounter.NeedsReload(Owner, StrikeWeapon))
                {
                    ListSteps.Add(new CombatStrikeStep(Owner, Encounter, AITarget, StrikeWeapon));
                }

                return ListSteps;
            }

            CharacterCapability StanceCapability = ChooseAIStance(AITarget);
            if (StanceCapability != null)
            {
                ListSteps.Add(new CombatCapabilityStep(Owner, Encounter, StanceCapability, AITarget, null));
                return ListSteps;
            }

            CombatCapabilityStep HealingStep = PlanAIHealingCapability();
            if (HealingStep != null)
            {
                ListSteps.Add(HealingStep);
                return ListSteps;
            }

            CombatCapabilityStep ProtectionStep = PlanAIProtectionCapability(AITarget, StrikeWeapon);
            if (ProtectionStep != null)
            {
                ListSteps.Add(ProtectionStep);
                return ListSteps;
            }

            // An attack would end the invisibility cast this turn at once: it waits for the next turn, which opens with an attack on a target off-guard to it.
            if (Owner.ActiveSpells.HasOwnSpellCastThisTurnEndingOnHostileAction())
            {
                return ListSteps;
            }

            CombatCapabilityStep SeekStep = PlanAISeekHiddenTarget(AITarget, StrikeWeapon);
            if (SeekStep != null)
            {
                ListSteps.Add(SeekStep);
                return ListSteps;
            }

            CombatCapabilityStep MultiTargetStep = PlanAIMultiTargetCapability();
            if (MultiTargetStep != null)
            {
                ListSteps.Add(MultiTargetStep);
                return ListSteps;
            }

            CombatCapabilityStep DamageStep = PlanAIDamageCapability();
            if (DamageStep != null)
            {
                ListSteps.Add(DamageStep);
                return ListSteps;
            }

            CombatCapabilityStep ThrownStrike = PlanAIThrownStrike();
            if (ThrownStrike != null)
            {
                ListSteps.Add(ThrownStrike);
                return ListSteps;
            }

            CharacterCapability StrikePairCapability = ChooseAIStrikePair(AITarget);
            if (!InStrikeRange && StrikePairCapability == null)
            {
                CombatTurnStep BarrierStep = PlanAIBarrierStrike(AITarget);
                if (BarrierStep != null)
                {
                    ListSteps.Add(BarrierStep);
                }

                return ListSteps;
            }

            if (StrikePairCapability != null)
            {
                ListSteps.Add(new CombatCapabilityStep(Owner, Encounter, StrikePairCapability, AITarget, null));
                return ListSteps;
            }

            // After two Strikes, another one takes the full multiple attack penalty and rarely hits. It is still worth it with a weapon that lowers that penalty,
            // such as an agile one, or against a target nearly down. Otherwise the last action steps a ranged attacker out of melee or raises a shield.
            if (Owner.Combat.StrikesThisTurn >= 2 && !IsThirdStrikeWorthAI(Owner, StrikeWeapon, AITarget))
            {
                CombatTurnStep DefensiveStep = PlanAIDefensiveAction(StrikeWeapon);
                if (DefensiveStep != null)
                {
                    ListSteps.Add(DefensiveStep);
                }
                return ListSteps;
            }

            if (Encounter.NeedsReload(Owner, StrikeWeapon))
            {
                ListSteps.Add(new CombatReloadStep(Owner, Encounter));
                return ListSteps;
            }

            ListSteps.Add(new CombatStrikeStep(Owner, Encounter, AITarget, StrikeWeapon));
            return ListSteps;
        }

        /// <summary>
        /// A Strike against the section of a spell's barrier between the owner and its target, when no path leads around it, as a creature caged in a hedge; or,
        /// when its hits wouldn't get past the section's Hardness, a spell it casts at the section, as a wall of force it disintegrates. Null when no barrier the
        /// owner reaches stands in the way, a path leads to the target, or nothing the owner has hurts the section.
        /// </summary>
        private CombatTurnStep PlanAIBarrierStrike(PlayerCharacter AITarget)
        {
            PlayerCharacter Owner = Params.Owner;
            OverworldEncounter Encounter = Owner.Combat.CombatEncounter;
            Weapon StrikeWeapon = OverworldEncounter.GetEncounterStrikeWeapon(Owner);
            if (AITarget == null || StrikeWeapon == null)
            {
                return null;
            }

            CombatBarrierStrikeStep StrikeStep = PlanAISectionStrike(AITarget, StrikeWeapon);
            if (StrikeStep != null)
            {
                return StrikeStep;
            }

            return PlanAISectionSpell(AITarget, StrikeWeapon);
        }

        // A Strike against a section in the way that the owner's hits get past the Hardness of.
        private CombatBarrierStrikeStep PlanAISectionStrike(PlayerCharacter AITarget, Weapon StrikeWeapon)
        {
            PlayerCharacter Owner = Params.Owner;
            OverworldEncounter Encounter = Owner.Combat.CombatEncounter;

            foreach (BarrierSectionTarget SectionTarget in BarrierStrike.GetTargets(Encounter.Fight, Owner, StrikeWeapon))
            {
                SpellBarrier InTheWay = SectionTarget.Barrier;
                Vector3 From = InTheWay.ToBarrierFrame(Owner.Position, CombatFrame.FrameOf(Owner)) + SpellBarrier.LineRise;
                Vector3 To = InTheWay.ToBarrierFrame(AITarget.Position, CombatFrame.FrameOf(AITarget)) + SpellBarrier.LineRise;
                bool HurtsSection = WeaponStrikeEstimate.GetAverageHitDamage(Owner, StrikeWeapon, 0) > InTheWay.Form.Hardness;
                if (HurtsSection && SectionTarget.Section.IsCrossedBy(From, To) && !HasPathToAI(Owner, AITarget, StrikeWeapon))
                {
                    return new CombatBarrierStrikeStep(Owner, Encounter, SectionTarget, StrikeWeapon);
                }
            }

            return null;
        }

        // A spell the owner can cast at a section of a barrier between it and its target, with no path around it, that the section would take damage from.
        private CombatCapabilityStep PlanAISectionSpell(PlayerCharacter AITarget, Weapon StrikeWeapon)
        {
            PlayerCharacter Owner = Params.Owner;
            OverworldEncounter Encounter = Owner.Combat.CombatEncounter;
            List<BarrierSectionTarget> ListInTheWay = new List<BarrierSectionTarget>();
            foreach (SpellBarrier InTheWay in Encounter.Fight.GetSpellBarriers())
            {
                Vector3 From = InTheWay.ToBarrierFrame(Owner.Position, CombatFrame.FrameOf(Owner)) + SpellBarrier.LineRise;
                Vector3 To = InTheWay.ToBarrierFrame(AITarget.Position, CombatFrame.FrameOf(AITarget)) + SpellBarrier.LineRise;
                BarrierSection Crossed = InTheWay.GetCrossedSection(From, To);
                if (InTheWay.Form.HasHitPoints && Crossed != null)
                {
                    ListInTheWay.Add(new BarrierSectionTarget(InTheWay, Crossed));
                }
            }

            if (ListInTheWay.Count == 0 || HasPathToAI(Owner, AITarget, StrikeWeapon))
            {
                return null;
            }

            foreach (CharacterCapability EncounterCapability in Owner.GetEncounterCapabilities())
            {
                if (Owner.Combat.ActionsLeft < Owner.Combat.GetDiscountedActionCost(EncounterCapability) || !IsSpellCapabilityAI(EncounterCapability))
                {
                    continue;
                }

                EncounterCapability.Init(Params);
                foreach (BarrierSectionTarget Section in ListInTheWay)
                {
                    if (GetAIPreviewAtSection(EncounterCapability, Section).ExpectedDamage > 0)
                    {
                        return new CombatCapabilityStep(Owner, Encounter, EncounterCapability, Section);
                    }
                }
            }

            return null;
        }

        // True when the capability casts a spell, of its user or of an item, and it can be used now.
        private bool IsSpellCapabilityAI(CharacterCapability EncounterCapability)
        {
            EncounterCapability.Init(Params);
            foreach (ActionEffect ActiveEffect in EncounterCapability.ListActionEffect)
            {
                if ((ActiveEffect.EffectTypeName == "Cast Spell" || ActiveEffect.EffectTypeName == "Cast Item Spell") && ActiveEffect.CanActivate(EncounterCapability))
                {
                    return true;
                }
            }

            return false;
        }

        // True when a path leads the owner within its reach of the target without passing through a barrier that stops creatures.
        private static bool HasPathToAI(PlayerCharacter Owner, PlayerCharacter AITarget, Weapon StrikeWeapon)
        {
            FollowPath Path = Owner.Navigation.PlanPath(CombatFrame.FrameOf(Owner), CombatFrame.PositionSeenBy(Owner, AITarget), false);
            if (Path.Segments.Count == 0)
            {
                return false;
            }

            foreach (PathSegment Segment in Path.Segments)
            {
                for (int P = 1; P < Segment.Polyline.Count; P++)
                {
                    if (CrossesBlockingBarrierAI(Owner.Combat.CombatEncounter.Fight, Path.Frame, Segment.Polyline[P - 1], Segment.Polyline[P]))
                    {
                        return false;
                    }
                }
            }

            List<Vector3> ListLastPoint = Path.Segments[Path.Segments.Count - 1].Polyline;
            Vector3 PathEnd = ListLastPoint[ListLastPoint.Count - 1];
            Vector3 Offset = CombatFrame.PositionSeenBy(Owner, AITarget) - PathEnd;
            Offset.Z = 0f;
            return Offset.Length() <= OverworldEncounter.GetMeleeReachUnits(Owner, AITarget, StrikeWeapon);
        }

        // True when the step between the two points, in the frame given, passes through a standing barrier that stops creatures.
        private static bool CrossesBlockingBarrierAI(Skirmish Fight, MapInfo Frame, Vector3 From, Vector3 To)
        {
            foreach (SpellBarrier StandingBarrier in Fight.GetSpellBarriers())
            {
                if (StandingBarrier.Form.BlocksMovement && StandingBarrier.GetCrossedSection(StandingBarrier.ToBarrierFrame(From, Frame) + SpellBarrier.LineRise,
                    StandingBarrier.ToBarrierFrame(To, Frame) + SpellBarrier.LineRise) != null)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// The multiple attack penalty of the owner's next Strike with the weapon, after the weapon's traits, such as agile, lower it.
        /// </summary>
        private static int GetAIStrikePenalty(PlayerCharacter Owner, Weapon StrikeWeapon, int StrikesMade)
        {
            int Penalty = PracticeMath.MapPenalty(StrikesMade);
            StrikeWeapon.EnsureTraits();
            if (StrikeWeapon.ListTraits == null)
            {
                return Penalty;
            }

            StrikeRoll Roll = new StrikeRoll { Who = Owner, Weapon = StrikeWeapon, StrikesAlreadyMade = StrikesMade, UntypedPenalty = Penalty };
            LifeSimCombatOperations.RunTraits(StrikeWeapon.ListTraits, Roll);
            return Roll.UntypedPenalty;
        }

        // A Strike after the second of the turn is worth it with a weapon that lowers the multiple attack penalty, such as an agile one, or against a target nearly down.
        private static bool IsThirdStrikeWorthAI(PlayerCharacter Owner, Weapon StrikeWeapon, PlayerCharacter AITarget)
        {
            return GetAIStrikePenalty(Owner, StrikeWeapon, 2) < PracticeMath.MapPenalty(2) || IsNearlyDown(AITarget);
        }

        // How many of the actions given the owner spends on Strikes: up to the second Strike of the turn, or all of them when a third Strike is worth it.
        private static int GetAIStrikeCount(PlayerCharacter Owner, Weapon StrikeWeapon, PlayerCharacter AITarget, int Actions)
        {
            if (IsThirdStrikeWorthAI(Owner, StrikeWeapon, AITarget))
            {
                return Actions;
            }

            return Math.Max(0, Math.Min(Actions, 2 - Owner.Combat.StrikesThisTurn));
        }

        // A quarter of its Hit Points or less.
        private static bool IsNearlyDown(PlayerCharacter Target)
        {
            return Target != null && Target.CurrentHP * 4 <= Target.MaxHP;
        }

        /// <summary>
        /// The last action of a turn that has no worthwhile Strike left: a ranged attacker within a hostile's melee reach steps away from it; otherwise a Hide
        /// when it beats a raised shield, otherwise a raised shield. Null when none applies.
        /// Hidden, the owner makes the attacks of each hostile it hid from miss half the time on the DC 11 flat check: a Hide is worth half its chance to succeed.
        /// A raised shield's +2 to AC turns about 2 attack rolls in 20 into misses.
        /// </summary>
        private CombatTurnStep PlanAIDefensiveAction(Weapon StrikeWeapon)
        {
            PlayerCharacter Owner = Params.Owner;
            OverworldEncounter Encounter = Owner.Combat.CombatEncounter;
            if (StrikeWeapon.WeaponType == Weapon.WeaponTypes.Range)
            {
                PlayerCharacter Threat = GetAIMeleeThreat();
                CharacterCapability StepCapability = GetAIStepCapability();
                if (Threat != null && StepCapability != null)
                {
                    return new CombatCapabilityStep(Owner, Encounter, StepCapability, Threat, null);
                }
            }

            bool CanRaiseShield = Owner.Combat.HasShield && !Owner.Combat.RaisedShield;
            int ShieldMissPercent = 0;
            if (CanRaiseShield)
            {
                ShieldMissPercent = RaisedShieldMissPercent;
            }

            CharacterCapability HideCapability = GetAICapability(EncounterHideEffect.Name);
            int HideChance = GetAIHideChance();
            if (HideCapability != null && HideChance > 0 && HideChance / 2 > ShieldMissPercent)
            {
                return new CombatCapabilityStep(Owner, Encounter, HideCapability, null, null);
            }

            if (CanRaiseShield)
            {
                return new CombatRaiseShieldStep(Owner, Encounter);
            }

            return null;
        }

        /// <summary>
        /// The chance, in percent, that a Hide of the owner succeeds, on average over the hostiles it can hide from: those that observe it, which it has cover
        /// against or is concealed from. Its Stealth check, with the bonus of its cover, against the Perception DC of each; a natural 20 always succeeds and a natural 1 fails.
        /// 0 when it can hide from none.
        /// </summary>
        private int GetAIHideChance()
        {
            PlayerCharacter Owner = Params.Owner;
            Skirmish Fight = Owner.Combat.CombatEncounter.Fight;
            int ChanceTotal = 0;
            int HostileCount = 0;
            foreach (PlayerCharacter Hostile in Fight.Bodies)
            {
                if (!Fight.Relations.IsHostile(Owner, Hostile) || !EncounterHide.CanHideFrom(Fight, Hostile, Owner))
                {
                    continue;
                }

                int StealthModifier = Owner.Combat.GetStealthModifier() + StealthRules.GetCoverBonus(Fight, Hostile, Owner) - Owner.Combat.CircumstancePenalty("Stealth");
                int NaturalNeeded = Hostile.Combat.GetPerceptionDC() - StealthModifier;
                ChanceTotal += Math.Max(5, Math.Min(95, (21 - NaturalNeeded) * 5));
                HostileCount++;
            }

            if (HostileCount == 0)
            {
                return 0;
            }

            return ChanceTotal / HostileCount;
        }

        // The nearest hostile whose melee Strike reaches the owner now, or null.
        private PlayerCharacter GetAIMeleeThreat()
        {
            PlayerCharacter Owner = Params.Owner;
            OverworldEncounter Encounter = Owner.Combat.CombatEncounter;
            PlayerCharacter NearestThreat = null;
            float Nearest = float.MaxValue;
            foreach (PlayerCharacter Hostile in Encounter.Fight.Bodies)
            {
                if (Hostile.CurrentHP <= 0 || !Encounter.Fight.Relations.IsHostile(Owner, Hostile))
                {
                    continue;
                }

                Weapon HostileWeapon = OverworldEncounter.GetEncounterStrikeWeapon(Hostile);
                if (HostileWeapon == null || HostileWeapon.WeaponType == Weapon.WeaponTypes.Range || !Encounter.IsStrikeTarget(Hostile, Owner, HostileWeapon))
                {
                    continue;
                }

                float Distance = CombatFrame.Distance(Owner, Hostile);
                if (Distance < Nearest)
                {
                    Nearest = Distance;
                    NearestThreat = Hostile;
                }
            }

            return NearestThreat;
        }

        // The Step capability the owner can use now, its own or the basic action the encounter shares, or null.
        private CharacterCapability GetAIStepCapability()
        {
            PlayerCharacter Owner = Params.Owner;
            foreach (CharacterCapability EncounterCapability in Owner.Combat.CombatEncounter.GetCapabilitiesInEncounter(Owner))
            {
                EncounterCapability.Init(Params);
                foreach (ActionEffect ActiveEffect in EncounterCapability.ListActionEffect)
                {
                    if (ActiveEffect is EncounterStepEffect && ActiveEffect.CanActivate(EncounterCapability))
                    {
                        return EncounterCapability;
                    }
                }
            }

            return null;
        }

        /// <summary>
        /// The stance worth entering before striking, or null. A stance is worth it when its attack reaches the target,
        /// or when its AI preview expects to throw a weapon at a target the current strike of the owner cannot reach.
        /// </summary>
        private CharacterCapability ChooseAIStance(PlayerCharacter Target)
        {
            PlayerCharacter Owner = Params.Owner;
            OverworldEncounter Encounter = Owner.Combat.CombatEncounter;
            if (Target == null || Owner.Combat.GetActiveStance() != null)
            {
                return null;
            }

            foreach (CharacterCapability EncounterCapability in Owner.GetEncounterCapabilities())
            {
                if (!OverworldEncounter.CanEnterStance(Owner, EncounterCapability) || Owner.Combat.ActionsLeft <= EncounterCapability.ActionCost)
                {
                    continue;
                }

                if (Encounter.IsStrikeTarget(Owner, Target, Owner.Combat.GetKnownStance(EncounterCapability).GetStrikeWeapon(Owner)))
                {
                    return EncounterCapability;
                }

                EncounterCapability.Init(Params);
                if (!IsInStrikeRange(Target) && GetAIPreview(EncounterCapability, Target).ExpectedThrownWeapon != null)
                {
                    return EncounterCapability;
                }
            }

            return null;
        }

        /// <summary>
        /// The capability whose AI preview hits the most hostile characters, or null. It must hit more than one.
        /// The step carries the capability and the hostile it is aimed at.
        /// </summary>
        private CombatCapabilityStep PlanAIMultiTargetCapability()
        {
            PlayerCharacter Owner = Params.Owner;
            OverworldEncounter Encounter = Owner.Combat.CombatEncounter;
            CombatCapabilityStep BestMultiTargetStep = null;
            int MostTargets = 1;
            foreach (CharacterCapability EncounterCapability in Owner.GetEncounterCapabilities())
            {
                if (Owner.Combat.ActionsLeft < Owner.Combat.GetDiscountedActionCost(EncounterCapability))
                {
                    continue;
                }

                EncounterCapability.Init(Params);
                foreach (PlayerCharacter AimTarget in Encounter.Fight.Bodies)
                {
                    if (!CanAimAt(AimTarget))
                    {
                        continue;
                    }

                    int ExpectedTargetCount = GetAIPreview(EncounterCapability, AimTarget).ExpectedHostileTargetCount;
                    if (ExpectedTargetCount > MostTargets)
                    {
                        MostTargets = ExpectedTargetCount;
                        BestMultiTargetStep = new CombatCapabilityStep(Owner, Encounter, EncounterCapability, AimTarget, null);
                    }
                }
            }

            return BestMultiTargetStep;
        }

        /// <summary>
        /// The capability that restores the most Hit Points to a creature that is not hostile and is at half its Hit Points or less, the owner included, or null.
        /// </summary>
        private CombatCapabilityStep PlanAIHealingCapability()
        {
            PlayerCharacter Owner = Params.Owner;
            OverworldEncounter Encounter = Owner.Combat.CombatEncounter;
            CombatCapabilityStep BestHealingStep = null;
            int MostHealing = 0;
            foreach (CharacterCapability EncounterCapability in Owner.GetEncounterCapabilities())
            {
                if (Owner.Combat.ActionsLeft < Owner.Combat.GetDiscountedActionCost(EncounterCapability))
                {
                    continue;
                }

                EncounterCapability.Init(Params);
                foreach (PlayerCharacter WoundedAlly in Encounter.Fight.Bodies)
                {
                    if (WoundedAlly.CurrentHP <= 0 || WoundedAlly.CurrentHP * 2 > WoundedAlly.MaxHP || Encounter.Fight.Relations.IsHostile(Owner, WoundedAlly))
                    {
                        continue;
                    }

                    int ExpectedHealing = GetAIPreview(EncounterCapability, WoundedAlly).ExpectedHealing;
                    if (ExpectedHealing > MostHealing)
                    {
                        MostHealing = ExpectedHealing;
                        BestHealingStep = new CombatCapabilityStep(Owner, Encounter, EncounterCapability, WoundedAlly, null);
                    }
                }
            }

            return BestHealingStep;
        }

        /// <summary>
        /// A spell that keeps damage away from the owner this round, as one that makes it invisible or a wall across the way of a hostile, when the damage the hostiles
        /// would not deal it beats the damage of the Strikes it gives up: those of the actions the cast takes, or of the whole turn for an invisibility that a hostile
        /// action ends, since it then waits for its next turn. Null when it has none or the estimate doesn't favor it; an invisible owner gains nothing from another
        /// invisibility. StrikeWeapon is null when no Strike reaches the target this turn.
        /// </summary>
        private CombatCapabilityStep PlanAIProtectionCapability(PlayerCharacter AITarget, Weapon StrikeWeapon)
        {
            PlayerCharacter Owner = Params.Owner;
            OverworldEncounter Encounter = Owner.Combat.CombatEncounter;
            foreach (CharacterCapability EncounterCapability in Owner.GetEncounterCapabilities())
            {
                int ActionCost = Owner.Combat.GetDiscountedActionCost(EncounterCapability);
                if (Owner.Combat.ActionsLeft < ActionCost)
                {
                    continue;
                }

                EncounterCapability.Init(Params);
                AIActionPreview ProtectionPreview = GetAIPreview(EncounterCapability, Owner);
                if (ProtectionPreview.ExpectedDamageAvoided <= 0)
                {
                    continue;
                }

                int StrikesGivenUp = 0;
                if (StrikeWeapon != null && ProtectionPreview.EndsOnTargetHostileAction)
                {
                    StrikesGivenUp = GetAIStrikeCount(Owner, StrikeWeapon, AITarget, Owner.Combat.ActionsLeft);
                }
                else if (StrikeWeapon != null)
                {
                    StrikesGivenUp = GetAIStrikeCount(Owner, StrikeWeapon, AITarget, Owner.Combat.ActionsLeft) - GetAIStrikeCount(Owner, StrikeWeapon, AITarget, Owner.Combat.ActionsLeft - ActionCost);
                }

                int StrikeDamage = 0;
                if (StrikeWeapon != null)
                {
                    StrikeDamage = FlatCheckAI.ScaleAIEstimate(Encounter.Fight, Owner, AITarget, WeaponStrikeEstimate.GetAverageHitDamage(Owner, StrikeWeapon, 0));
                }

                if (ProtectionPreview.ExpectedDamageAvoided > StrikesGivenUp * StrikeDamage)
                {
                    return new CombatCapabilityStep(Owner, Encounter, EncounterCapability, Owner, null);
                }
            }

            return null;
        }

        /// <summary>
        /// A Seek on the space of a target hidden from the owner, so it is observed and its DC 11 flat check is gone, when the owner sees that space within 30 feet
        /// and the Seek beats attacking through the flat check: the Strikes left after it, each passing the flat check half the time or always once the Seek finds
        /// the target, against the Strikes its actions would make through the flat check. The behavior's own rule says how many of the actions are Strikes.
        /// Not for a target the owner can't see at all, as an invisible one: Seek leaves it hidden.
        /// </summary>
        private CombatCapabilityStep PlanAISeekHiddenTarget(PlayerCharacter AITarget, Weapon StrikeWeapon)
        {
            PlayerCharacter Owner = Params.Owner;
            OverworldEncounter Encounter = Owner.Combat.CombatEncounter;
            Skirmish Fight = Encounter.Fight;
            if (AITarget == null || StrikeWeapon == null || EncounterAwareness.GetDetectionState(Fight, Owner, AITarget) != EncounterAwareness.DetectionStates.Hidden
                || EncounterAwareness.IsUnseenBy(Owner, AITarget) || !Fight.Awareness.HasLastKnownPlace(Owner, AITarget))
            {
                return null;
            }

            CharacterCapability SeekCapability = GetAICapability(EncounterSeekEffect.Name);
            Vector3 GuessedSpace = EncounterGuessedSpace.GetAIGuessedSpace(Fight, Owner, AITarget);
            Vector3 Offset = GuessedSpace - Owner.Position;
            Offset.Z = 0f;
            if (SeekCapability == null || Offset.Length() > PracticeMath.ToUnits(30f) || !EncounterSeek.CanScan(Owner, EncounterSeek.Areas.Burst, GuessedSpace))
            {
                return null;
            }

            int StrikesWithoutSeek = GetAIStrikeCount(Owner, StrikeWeapon, AITarget, Owner.Combat.ActionsLeft);
            int StrikesAfterSeek = GetAIStrikeCount(Owner, StrikeWeapon, AITarget, Owner.Combat.ActionsLeft - 1);
            if (StrikesAfterSeek * (100 + GetAISeekChance(Owner, AITarget)) <= StrikesWithoutSeek * 100)
            {
                return null;
            }

            return new CombatCapabilityStep(Owner, Encounter, SeekCapability, AITarget, null);
        }

        // The chance, in percent, that a Seek of the owner finds the creature: its Perception check succeeds against the creature's Stealth DC.
        // A natural 20 always succeeds and a natural 1 fails.
        private static int GetAISeekChance(PlayerCharacter Owner, PlayerCharacter Creature)
        {
            int NaturalNeeded = StealthRules.GetStealthDC(Creature) - StealthRules.GetPerceptionModifier(Owner);
            return Math.Max(5, Math.Min(95, (21 - NaturalNeeded) * 5));
        }

        /// <summary>
        /// The capability whose AI preview deals the most damage to a hostile, such as a spell, or null when no capability previews damage.
        /// </summary>
        private CombatCapabilityStep PlanAIDamageCapability()
        {
            PlayerCharacter Owner = Params.Owner;
            OverworldEncounter Encounter = Owner.Combat.CombatEncounter;
            CombatCapabilityStep BestDamageStep = null;
            int MostDamage = 0;
            foreach (CharacterCapability EncounterCapability in Owner.GetEncounterCapabilities())
            {
                if (Owner.Combat.ActionsLeft < Owner.Combat.GetDiscountedActionCost(EncounterCapability))
                {
                    continue;
                }

                EncounterCapability.Init(Params);
                foreach (PlayerCharacter AimTarget in Encounter.Fight.Bodies)
                {
                    if (!CanAimAt(AimTarget))
                    {
                        continue;
                    }

                    int ExpectedDamage = GetAIPreview(EncounterCapability, AimTarget).ExpectedDamage;
                    if (ExpectedDamage > MostDamage)
                    {
                        MostDamage = ExpectedDamage;
                        BestDamageStep = new CombatCapabilityStep(Owner, Encounter, EncounterCapability, AimTarget, null);
                    }
                }
            }

            return BestDamageStep;
        }

        /// <summary>
        /// The first stance the owner is in whose AI preview expects to throw a weapon at a hostile, or null. The step carries the weapon and the hostile.
        /// </summary>
        private CombatCapabilityStep PlanAIThrownStrike()
        {
            PlayerCharacter Owner = Params.Owner;
            OverworldEncounter Encounter = Owner.Combat.CombatEncounter;
            foreach (CharacterCapability EncounterCapability in Owner.GetEncounterCapabilities())
            {
                if (!Owner.Combat.IsInStance(EncounterCapability.RelativePath) || Owner.Combat.ActionsLeft < Owner.Combat.GetDiscountedActionCost(EncounterCapability))
                {
                    continue;
                }

                EncounterCapability.Init(Params);
                foreach (PlayerCharacter AimTarget in Encounter.Fight.Bodies)
                {
                    if (!CanAimAt(AimTarget))
                    {
                        continue;
                    }

                    Weapon ThrownWeapon = GetAIPreview(EncounterCapability, AimTarget).ExpectedThrownWeapon;
                    if (ThrownWeapon != null)
                    {
                        return new CombatCapabilityStep(Owner, Encounter, EncounterCapability, AimTarget, ThrownWeapon);
                    }
                }
            }

            return null;
        }

        /// <summary>
        /// The capability whose AI preview expects more than one Strike on the target, or null when the owner strikes once.
        /// </summary>
        private CharacterCapability ChooseAIStrikePair(PlayerCharacter Target)
        {
            PlayerCharacter Owner = Params.Owner;
            if (Target == null || Owner.ArrayCapability == null)
            {
                return null;
            }

            foreach (CharacterCapability OwnedCapability in Owner.ArrayCapability)
            {
                if (OwnedCapability == null || Owner.Combat.ActionsLeft < Owner.Combat.GetDiscountedActionCost(OwnedCapability))
                {
                    continue;
                }

                OwnedCapability.Init(Params);
                if (GetAIPreview(OwnedCapability, Target).ExpectedStrikeCount > 1)
                {
                    return OwnedCapability;
                }
            }

            return null;
        }
    }
}
