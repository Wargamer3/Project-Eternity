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
    /// It weakens its foes first, as by frightening them, when that is worth more than what the same actions would do.
    /// </summary>
    public sealed class CombatStrikeBehavior : CombatTurnBehavior
    {
        // The share of a hostile's attack rolls, in percent, that each +1 to AC turns into misses.
        private const int ArmorMissPercent = 5;
        // The actions of a full turn, of which about two are Strikes and the third a step or a guard.
        private const int ActionsPerTurn = 3;
        private const int StrikesPerTurn = 2;
        // The share of the damage of a turn, in percent, a hostile loses to follow an attacker that steps away from it.
        private const int StepAwayPercent = 100 / ActionsPerTurn;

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
            if (!IsInEncounter())
            {
                return new List<AutomatedAction>();
            }

            KeptHitRolls HitRolls = Params.Owner.Combat.CombatEncounter.Fight.AIHitRolls;
            StartKeepingPreviews();
            HitRolls.StartKeeping();
            List<AutomatedAction> ListSteps = PlanAITurn();
            HitRolls.StopKeeping();
            StopKeepingPreviews();
            return ListSteps;
        }

        private List<AutomatedAction> PlanAITurn()
        {
            List<AutomatedAction> ListSteps = new List<AutomatedAction>();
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
                if (InStrikeRange && StrikeWeapon.Load.IsReady())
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

            CombatCapabilityStep StrikeSpellStep = PlanAIStrikeSpell(AITarget, StrikeWeapon);
            if (StrikeSpellStep != null)
            {
                ListSteps.Add(GetAIFirstStep(StrikeSpellStep));
                return ListSteps;
            }

            if (IsLeftForNextFrame())
            {
                return ListSteps;
            }

            CombatCapabilityStep WeaponStep = PlanAIWeaponCapability(AITarget, StrikeWeapon);
            if (WeaponStep != null)
            {
                ListSteps.Add(WeaponStep);
                return ListSteps;
            }

            if (IsLeftForNextFrame())
            {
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

            CombatCapabilityStep WeakeningStep = PlanAIWeakeningCapability(AITarget, StrikeWeapon);
            if (WeakeningStep != null)
            {
                ListSteps.Add(GetAIFirstStep(WeakeningStep));
                return ListSteps;
            }

            if (IsLeftForNextFrame())
            {
                return ListSteps;
            }

            CombatCapabilityStep MultiTargetStep = PlanAIMultiTargetCapability();
            if (MultiTargetStep != null)
            {
                ListSteps.Add(GetAIFirstStep(MultiTargetStep));
                return ListSteps;
            }

            CombatCapabilityStep DamageStep = PlanAIDamageCapability(0);
            if (DamageStep != null)
            {
                ListSteps.Add(GetAIFirstStep(DamageStep));
                return ListSteps;
            }

            CombatCapabilityStep ThrownStrike = PlanAIThrownStrike();
            if (ThrownStrike != null)
            {
                ListSteps.Add(ThrownStrike);
                return ListSteps;
            }

            if (IsLeftForNextFrame())
            {
                return ListSteps;
            }

            // A Strike that a spell on the owner would answer with as much damage isn't worth it, nor a pair of them.
            bool AvoidsStrike = AITarget != null && StrikeWeapon != null && StrikeValueAI.AvoidsStrikeAI(Owner, AITarget, StrikeWeapon);
            CharacterCapability StrikePairCapability = null;
            if (!AvoidsStrike)
            {
                StrikePairCapability = ChooseAIStrikePair(AITarget);
            }

            if (!InStrikeRange && StrikePairCapability == null)
            {
                CombatStrikeStep HandThrow = PlanAIHandThrow(AITarget);
                if (HandThrow != null)
                {
                    ListSteps.Add(HandThrow);
                    return ListSteps;
                }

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
            if (AvoidsStrike || (Owner.Combat.StrikesThisTurn >= 2 && !StrikeValueAI.IsThirdStrikeWorthAI(Owner, StrikeWeapon, AITarget)))
            {
                CombatTurnStep LastStep = PlanAIStrikeFollowUp(AITarget);
                if (LastStep == null)
                {
                    LastStep = PlanAIAid(StrikeWeapon);
                }

                if (LastStep == null)
                {
                    LastStep = PlanAIDefensiveAction(StrikeWeapon);
                }

                if (LastStep == null && !StrikeWeapon.Load.IsReady())
                {
                    LastStep = PlanAILoading(AITarget, StrikeWeapon);
                }

                if (LastStep != null)
                {
                    ListSteps.Add(LastStep);
                }

                return ListSteps;
            }

            if (!StrikeWeapon.Load.IsReady())
            {
                CombatCapabilityStep LoadingStep = PlanAILoading(AITarget, StrikeWeapon);
                if (LoadingStep != null)
                {
                    ListSteps.Add(LoadingStep);
                }
                return ListSteps;
            }

            ListSteps.Add(new CombatStrikeStep(Owner, Encounter, AITarget, StrikeWeapon));
            return ListSteps;
        }

        // An action that goes on with the Strike the owner just made on the target, as a push behind the blow. Null when it has none.
        private CombatCapabilityStep PlanAIStrikeFollowUp(PlayerCharacter AITarget)
        {
            PlayerCharacter Owner = Params.Owner;
            foreach (CharacterCapability EncounterCapability in Owner.GetEncounterCapabilities())
            {
                if (Owner.Combat.ActionsLeft < Owner.Combat.GetDiscountedActionCost(EncounterCapability))
                {
                    continue;
                }

                EncounterCapability.Init(Params);
                if (GetAIPreview(EncounterCapability, AITarget).FollowsStrikeOnTarget)
                {
                    return new CombatCapabilityStep(Owner, Owner.Combat.CombatEncounter, EncounterCapability, AITarget, null);
                }
            }

            return null;
        }

        // The action that makes the weapon ready to fire the soonest: its next loaded barrel, or a reload. Null when the owner can't load it.
        private CombatCapabilityStep PlanAILoading(PlayerCharacter AITarget, Weapon StrikeWeapon)
        {
            PlayerCharacter Owner = Params.Owner;
            OverworldEncounter Encounter = Owner.Combat.CombatEncounter;
            CombatCapabilityStep LoadingStep = null;
            int FewestActions = int.MaxValue;
            foreach (CharacterCapability EncounterCapability in Encounter.GetCapabilitiesInEncounter(Owner))
            {
                if (Owner.Combat.ActionsLeft < EncounterCapability.ActionCost)
                {
                    continue;
                }

                EncounterCapability.Init(Params);
                AIActionPreview LoadingPreview = GetAIPreview(EncounterCapability, AITarget);
                if (LoadingPreview.ExpectedLoadedWeapon == StrikeWeapon && LoadingPreview.ExpectedLoadingActions < FewestActions)
                {
                    FewestActions = LoadingPreview.ExpectedLoadingActions;
                    LoadingStep = new CombatCapabilityStep(Owner, Encounter, EncounterCapability, AITarget, null);
                }
            }

            return LoadingStep;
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

        // Preparing to Aid an ally near, when the next Strike of that ally gains more from it than the owner does from its best defense. Null when not.
        private CombatCapabilityStep PlanAIAid(Weapon StrikeWeapon)
        {
            PlayerCharacter Owner = Params.Owner;
            OverworldEncounter Encounter = Owner.Combat.CombatEncounter;
            PlayerCharacter HelpedAlly = CombatAidAI.GetAIBestAlly(Encounter.Fight, Owner, out int AidWorth);
            if (HelpedAlly == null || AidWorth <= GetAIDefensiveWorth(StrikeWeapon))
            {
                return null;
            }

            foreach (CharacterCapability EncounterCapability in Encounter.GetCapabilitiesInEncounter(Owner))
            {
                if (EncounterCapability.RelativePath == CombatAidAI.AidPath)
                {
                    EncounterCapability.Init(Params);
                    if (CanUseNowAI(EncounterCapability))
                    {
                        return new CombatCapabilityStep(Owner, Encounter, EncounterCapability, HelpedAlly, null);
                    }
                }
            }

            return null;
        }

        /// <summary>
        /// The last action of a turn that has no worthwhile Strike left: a ranged attacker within a hostile's melee reach steps away from it; otherwise a Hide
        /// when it beats a raised shield, a parry or cover, otherwise the best of these. Null when none applies.
        /// Hidden, the owner makes the attacks of each hostile it hid from miss half the time on the DC 11 flat check: a Hide is worth half its chance to succeed.
        /// Each +1 to AC turns about 1 attack roll in 20 into a miss, and a raised shield gives +2.
        /// </summary>
        private CombatTurnStep PlanAIDefensiveAction(Weapon StrikeWeapon)
        {
            PlayerCharacter Owner = Params.Owner;
            OverworldEncounter Encounter = Owner.Combat.CombatEncounter;
            if (StepsAwayAI(StrikeWeapon))
            {
                return new CombatCapabilityStep(Owner, Encounter, GetAIStepCapability(), GetAIMeleeThreat(), null);
            }

            int ShieldMissPercent = GetAIShieldMissPercent();
            CharacterCapability GuardCapability = GetAIGuardCapability();
            int GuardMissPercent = GetAIGuardMissPercent(GuardCapability);
            int HideMissPercent = GetAIHideMissPercent();
            if (HideMissPercent > Math.Max(ShieldMissPercent, GuardMissPercent))
            {
                return new CombatCapabilityStep(Owner, Encounter, GetAICapability(EncounterHideEffect.Name), null, null);
            }

            if (CanRaiseShieldAI() && ShieldMissPercent >= GuardMissPercent)
            {
                return new CombatRaiseShieldStep(Owner, Encounter);
            }

            if (GuardCapability != null)
            {
                return new CombatCapabilityStep(Owner, Encounter, GuardCapability, Owner, null);
            }

            return null;
        }

        // The damage that last action would keep away from the owner until its next turn.
        private int GetAIDefensiveWorth(Weapon StrikeWeapon)
        {
            PlayerCharacter Owner = Params.Owner;
            OverworldEncounter Encounter = Owner.Combat.CombatEncounter;
            int IncomingDamage = 0;
            foreach (PlayerCharacter Combatant in Encounter.Fight.Bodies)
            {
                IncomingDamage += SpellSelfHelpAI.GetAIIncomingDamage(Encounter, Combatant, Owner);
            }

            if (IncomingDamage <= 0)
            {
                return 0;
            }

            if (StepsAwayAI(StrikeWeapon))
            {
                return IncomingDamage * StepAwayPercent / 100;
            }

            // An attack that no longer critically hits counts as much as one that misses.
            int ArmorPercent = Math.Max(GetAIShieldMissPercent(), GetAIGuardMissPercent(GetAIGuardCapability())) * 2;
            return IncomingDamage * Math.Max(ArmorPercent, GetAIHideMissPercent()) / 100;
        }

        private bool StepsAwayAI(Weapon StrikeWeapon)
        {
            return StrikeWeapon.WeaponType == Weapon.WeaponTypes.Range && GetAIMeleeThreat() != null && GetAIStepCapability() != null;
        }

        private bool CanRaiseShieldAI()
        {
            return Params.Owner.Combat.HasShield && !Params.Owner.Combat.RaisedShield;
        }

        private int GetAIShieldMissPercent()
        {
            if (!CanRaiseShieldAI())
            {
                return 0;
            }

            return Params.Owner.Combat.ShieldBonus * ArmorMissPercent;
        }

        private int GetAIGuardMissPercent(CharacterCapability GuardCapability)
        {
            if (GuardCapability == null)
            {
                return 0;
            }

            return GetAIPreview(GuardCapability, Params.Owner).ExpectedArmorBonus * ArmorMissPercent;
        }

        private int GetAIHideMissPercent()
        {
            if (GetAICapability(EncounterHideEffect.Name) == null)
            {
                return 0;
            }

            return GetAIHideChance() / 2;
        }

        // The capability that raises the Armor Class of the owner the most until its next turn, as a parry or cover, its own or one the encounter shares. Null for none.
        private CharacterCapability GetAIGuardCapability()
        {
            PlayerCharacter Owner = Params.Owner;
            CharacterCapability BestGuard = null;
            int BestBonus = 0;
            foreach (CharacterCapability EncounterCapability in Owner.Combat.CombatEncounter.GetCapabilitiesInEncounter(Owner))
            {
                EncounterCapability.Init(Params);
                if (!CanUseNowAI(EncounterCapability))
                {
                    continue;
                }

                int ArmorBonus = GetAIPreview(EncounterCapability, Owner).ExpectedArmorBonus;
                if (ArmorBonus > BestBonus)
                {
                    BestBonus = ArmorBonus;
                    BestGuard = EncounterCapability;
                }
            }

            return BestGuard;
        }

        /// <summary>
        /// The capability that weakens hostiles without damage, as one that frightens or slows them, its own or one the encounter shares, that is worth the most beyond what its
        /// actions would do otherwise. Null when none is worth more than that, or when a capability deals more damage. Used before the Strikes of the turn, it helps them too.
        /// One the encounter shares is only aimed at the target. StrikeWeapon is null when no Strike reaches the target this turn.
        /// </summary>
        private CombatCapabilityStep PlanAIWeakeningCapability(PlayerCharacter AITarget, Weapon StrikeWeapon)
        {
            PlayerCharacter Owner = Params.Owner;
            OverworldEncounter Encounter = Owner.Combat.CombatEncounter;
            CombatCapabilityStep BestWeakeningStep = null;
            Dictionary<int, int> DicWorthGivenUpByActionCost = new Dictionary<int, int>();
            Dictionary<int, int> DicWorthGivenUpByAttackCost = new Dictionary<int, int>();
            List<CharacterCapability> ListOwnCapability = new List<CharacterCapability>(Owner.GetEncounterCapabilities());
            int BestGain = 0;
            int BestWeakening = 0;
            foreach (CharacterCapability EncounterCapability in Encounter.GetCapabilitiesInEncounter(Owner))
            {
                EncounterCapability.Init(Params);
                if (!CanUseNowAI(EncounterCapability))
                {
                    continue;
                }

                bool IsShared = !ListOwnCapability.Contains(EncounterCapability);
                int AddedAttacks = 0;
                Dictionary<int, int> DicWorthGivenUp = DicWorthGivenUpByActionCost;
                if (SaveEffect.HasTraitName(EncounterCapability.ListTraitsRelativePath, RollNames.Attack))
                {
                    AddedAttacks = 1;
                    DicWorthGivenUp = DicWorthGivenUpByAttackCost;
                }

                foreach (PlayerCharacter AimTarget in Encounter.Fight.Bodies)
                {
                    if ((IsShared && AimTarget != AITarget) || !CanAimAt(AimTarget))
                    {
                        continue;
                    }

                    int Weakening = GetAIPreview(EncounterCapability, AimTarget).ExpectedWeakening;
                    if (Weakening <= BestGain)
                    {
                        continue;
                    }

                    int ActionCost = Owner.Combat.GetDiscountedActionCost(EncounterCapability);
                    if (!DicWorthGivenUp.ContainsKey(ActionCost))
                    {
                        DicWorthGivenUp[ActionCost] = GetAIWorthGivenUp(AITarget, StrikeWeapon, ActionCost, AddedAttacks);
                    }

                    int Gain = Weakening - DicWorthGivenUp[ActionCost];
                    if (Gain > BestGain)
                    {
                        BestGain = Gain;
                        BestWeakening = Weakening;
                        BestWeakeningStep = new CombatCapabilityStep(Owner, Encounter, EncounterCapability, AimTarget, null);
                    }
                }
            }

            if (BestWeakeningStep == null || PlanAIDamageCapability(BestWeakening) != null)
            {
                return null;
            }

            return BestWeakeningStep;
        }

        // A free action that makes the chosen capability cost fewer actions comes before it, as one that quickens the next spell.
        private CombatCapabilityStep GetAIFirstStep(CombatCapabilityStep ChosenStep)
        {
            PlayerCharacter Owner = Params.Owner;
            if (Owner.Combat.GetDiscountedActionCost(ChosenStep.ChosenCapability) <= 1)
            {
                return ChosenStep;
            }

            foreach (CharacterCapability FreeCapability in Owner.GetEncounterCapabilities())
            {
                if (FreeCapability.ActionCost > 0)
                {
                    continue;
                }

                FreeCapability.Init(Params);
                if (CanUseNowAI(FreeCapability) && GetAIPreview(FreeCapability, Owner).Discounts(ChosenStep.ChosenCapability))
                {
                    return new CombatCapabilityStep(Owner, Owner.Combat.CombatEncounter, FreeCapability, Owner, null);
                }
            }

            return ChosenStep;
        }

        // What the owner would do with the actions otherwise, in average damage: walking to its target to strike it, and the defensive action that ends its turn beside it.
        // AddedAttacks: 1 for an attack, as a Trip, which has the Strikes after it miss more often.
        private int GetAIWorthGivenUp(PlayerCharacter AITarget, Weapon StrikeWeapon, int ActionCost, int AddedAttacks)
        {
            PlayerCharacter Owner = Params.Owner;
            OverworldEncounter Encounter = Owner.Combat.CombatEncounter;
            Weapon TurnWeapon = StrikeWeapon;
            if (AITarget != null && TurnWeapon == null)
            {
                TurnWeapon = Encounter.GetAIApproachWeapon(Owner);
            }

            if (AITarget == null || TurnWeapon == null || ActionCost <= 0)
            {
                return 0;
            }

            int HitDamage = StrikeValueAI.GetAIHitDamage(Owner, AITarget, TurnWeapon, StrikeChoiceAI.GetAIStrikeType(Owner, TurnWeapon, AITarget));
            if (Encounter.RealTime && Owner.Combat.StrikesThisTurn < StrikesPerTurn)
            {
                // Without turns, no action is to spare: each one delays the next Strike by about as long as a Strike takes.
                return HitDamage * ActionCost;
            }

            int ActionsLeft = Owner.Combat.ActionsLeft;
            int ActionsAfter = ActionsLeft - ActionCost;
            int TurnWorth = StrikeValueAI.GetAIStrikesWorth(Owner, AITarget, TurnWeapon, ActionsLeft, 0);
            if (StrikeWeapon == null)
            {
                bool IsApproaching = Encounter.CanUseStride(Owner) && Owner.Combat.Tactics.Posture != CombatTactics.Postures.Defensive;
                if (TurnWorth <= 0 && IsApproaching)
                {
                    // Too far for this turn: the Strikes of a later one wait as much longer.
                    return HitDamage * StrikesPerTurn * ActionCost / ActionsPerTurn;
                }

                return TurnWorth - StrikeValueAI.GetAIStrikesWorth(Owner, AITarget, TurnWeapon, ActionsAfter, AddedAttacks);
            }

            int WorthGivenUp = TurnWorth - StrikeValueAI.GetAIStrikesWorth(Owner, AITarget, StrikeWeapon, ActionsAfter, AddedAttacks);
            bool HasDefensiveAction = ActionsLeft > StrikeValueAI.GetAIStrikeCount(Owner, StrikeWeapon, AITarget, ActionsLeft);
            bool KeepsDefensiveAction = ActionsAfter > StrikeValueAI.GetAIStrikeCount(Owner, StrikeWeapon, AITarget, ActionsAfter, AddedAttacks);
            if (HasDefensiveAction && (Encounter.RealTime || !KeepsDefensiveAction))
            {
                WorthGivenUp += GetAIDefensiveWorth(StrikeWeapon);
            }

            return WorthGivenUp;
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
        /// when its AI preview expects to throw a weapon at a target the current strike of the owner cannot reach,
        /// or when it expects to help the strike of the owner on a target within its range.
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
                AIActionPreview StancePreview = GetAIPreview(EncounterCapability, Target);
                bool IsTargetInRange = IsInStrikeRange(Target);
                if ((!IsTargetInRange && StancePreview.ExpectedThrownWeapon != null) || (IsTargetInRange && StancePreview.HelpsStrikes))
                {
                    return EncounterCapability;
                }
            }

            return null;
        }

        /// <summary>
        /// The capability whose AI preview hits the most hostile characters, or null. It must hit more than one, and do more than weaken them.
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

                    AIActionPreview MultiTargetPreview = GetAIPreview(EncounterCapability, AimTarget);
                    int ExpectedTargetCount = MultiTargetPreview.ExpectedHostileTargetCount;
                    if (ExpectedTargetCount > MostTargets && MultiTargetPreview.ExpectedWeakening <= 0)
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
        /// A creature that fell is one of them, for a capability that reaches it, and the actions every creature has, as first aid, count while one is dying.
        /// </summary>
        private CombatCapabilityStep PlanAIHealingCapability()
        {
            PlayerCharacter Owner = Params.Owner;
            OverworldEncounter Encounter = Owner.Combat.CombatEncounter;
            CombatCapabilityStep BestHealingStep = null;
            int MostHealing = 0;
            List<CharacterCapability> ListHealingCapability = new List<CharacterCapability>(Owner.GetEncounterCapabilities());
            if (HasDyingFriend(Owner, Encounter.Fight))
            {
                ListHealingCapability.AddRange(Encounter.ListSharedCapability);
            }

            foreach (CharacterCapability EncounterCapability in ListHealingCapability)
            {
                if (Owner.Combat.ActionsLeft < Owner.Combat.GetDiscountedActionCost(EncounterCapability))
                {
                    continue;
                }

                EncounterCapability.Init(Params);
                foreach (PlayerCharacter WoundedAlly in Encounter.Fight.Bodies)
                {
                    if (WoundedAlly.Combat.Dead || WoundedAlly.CurrentHP * 2 > WoundedAlly.MaxHP || Encounter.Fight.Relations.IsEnemy(Owner, WoundedAlly))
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

        private static bool HasDyingFriend(PlayerCharacter Owner, Skirmish Fight)
        {
            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                if (Combatant.CurrentHP <= 0 && Combatant.Combat.DyingValue > 0 && !Combatant.Combat.Dead && !Fight.Relations.IsEnemy(Owner, Combatant))
                {
                    return true;
                }
            }

            return false;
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
                    StrikesGivenUp = StrikeValueAI.GetAIStrikeCount(Owner, StrikeWeapon, AITarget, Owner.Combat.ActionsLeft);
                }
                else if (StrikeWeapon != null)
                {
                    StrikesGivenUp = StrikeValueAI.GetAIStrikeCount(Owner, StrikeWeapon, AITarget, Owner.Combat.ActionsLeft)
                        - StrikeValueAI.GetAIStrikeCount(Owner, StrikeWeapon, AITarget, Owner.Combat.ActionsLeft - ActionCost);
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
        /// A spell that adds damage to the Strikes of the owner or of an ally, such as one that puts a rune on a weapon, when what it adds, no more than the
        /// Hit Points the hostiles have left, or the target it marks, beats what its actions would do now: the Strikes they are given up for, or the best damage a
        /// capability deals. Null when it has none or the estimate doesn't favor it. StrikeWeapon is null when no Strike reaches the target this turn.
        /// </summary>
        private CombatCapabilityStep PlanAIStrikeSpell(PlayerCharacter AITarget, Weapon StrikeWeapon)
        {
            PlayerCharacter Owner = Params.Owner;
            OverworldEncounter Encounter = Owner.Combat.CombatEncounter;
            CombatCapabilityStep BestStrikeSpellStep = null;
            int BestGain = 0;
            int HostileHitPoints = GetHostileHitPoints();
            Dictionary<int, int> DicDamageGivenUpByActionCost = new Dictionary<int, int>();
            foreach (CharacterCapability EncounterCapability in Owner.GetEncounterCapabilities())
            {
                int ActionCost = Owner.Combat.GetDiscountedActionCost(EncounterCapability);
                if (Owner.Combat.ActionsLeft < ActionCost)
                {
                    continue;
                }

                EncounterCapability.Init(Params);
                if (!DicDamageGivenUpByActionCost.ContainsKey(ActionCost))
                {
                    DicDamageGivenUpByActionCost[ActionCost] = GetAIStrikeDamageGivenUp(AITarget, StrikeWeapon, ActionCost);
                }

                int DamageGivenUp = DicDamageGivenUpByActionCost[ActionCost];
                foreach (PlayerCharacter AimTarget in Encounter.Fight.Bodies)
                {
                    // A mark on another foe than the one the owner strikes would add nothing.
                    bool MarksFoe = Encounter.Fight.Relations.IsHostile(Owner, AimTarget);
                    if (AimTarget.CurrentHP <= 0 || (MarksFoe && AimTarget != AITarget))
                    {
                        continue;
                    }

                    int StruckHitPoints = HostileHitPoints;
                    if (MarksFoe)
                    {
                        StruckHitPoints = AimTarget.CurrentHP;
                    }

                    int AddedDamage = Math.Min(StruckHitPoints, GetAIPreview(EncounterCapability, AimTarget).ExpectedAddedStrikeDamage);
                    if (AddedDamage - DamageGivenUp > BestGain)
                    {
                        BestGain = AddedDamage - DamageGivenUp;
                        BestStrikeSpellStep = new CombatCapabilityStep(Owner, Encounter, EncounterCapability, AimTarget, null);
                    }
                }
            }

            // A capability that deals more is used instead.
            if (BestStrikeSpellStep == null || PlanAIDamageCapability(BestGain) != null)
            {
                return null;
            }

            return BestStrikeSpellStep;
        }

        /// <summary>
        /// An action any creature or the weapon itself gives that makes the owner's Strikes of this turn deal more, as one that sets a modular weapon to a type of damage
        /// the target doesn't resist, or that draws a bow against a target out of its reach. Null when there is none.
        /// </summary>
        private CombatCapabilityStep PlanAIWeaponCapability(PlayerCharacter AITarget, Weapon StrikeWeapon)
        {
            PlayerCharacter Owner = Params.Owner;
            OverworldEncounter Encounter = Owner.Combat.CombatEncounter;
            if (AITarget == null)
            {
                return null;
            }

            Weapon CurrentWeapon = StrikeWeapon;
            if (CurrentWeapon == null)
            {
                CurrentWeapon = Encounter.GetAIApproachWeapon(Owner);
            }

            CombatCapabilityStep BestWeaponStep = null;
            int BestTurnDamage = StrikeValueAI.GetAITurnDamage(Owner, AITarget, CurrentWeapon, Owner.Combat.ActionsLeft);
            List<CharacterCapability> ListOwnCapability = new List<CharacterCapability>(Owner.GetEncounterCapabilities());
            foreach (CharacterCapability EncounterCapability in Encounter.GetCapabilitiesInEncounter(Owner))
            {
                if (ListOwnCapability.Contains(EncounterCapability) || EncounterCapability.SourceItem != null || Owner.Combat.ActionsLeft < EncounterCapability.ActionCost)
                {
                    continue;
                }

                EncounterCapability.Init(Params);
                AIActionPreview WeaponPreview = GetAIPreview(EncounterCapability, AITarget);
                int ActionsAfter = Owner.Combat.ActionsLeft - EncounterCapability.ActionCost;
                int TurnDamage = 0;
                if (WeaponPreview.ExpectedStrikeWeapon != null)
                {
                    TurnDamage = StrikeValueAI.GetAITurnDamage(Owner, AITarget, WeaponPreview.ExpectedStrikeWeapon, ActionsAfter);
                }
                else if (WeaponPreview.ExpectedAddedStrikeDamage > 0)
                {
                    TurnDamage = StrikeValueAI.GetAITurnDamage(Owner, AITarget, CurrentWeapon, ActionsAfter) + WeaponPreview.ExpectedAddedStrikeDamage;
                }

                if (TurnDamage > BestTurnDamage)
                {
                    BestTurnDamage = TurnDamage;
                    BestWeaponStep = new CombatCapabilityStep(Owner, Encounter, EncounterCapability, AITarget, null);
                }
            }

            return BestWeaponStep;
        }

        /// <summary>
        /// Throws a melee weapon in hand at a target the owner can't walk to and Strike this turn, when it has another weapon left to fight with. Null when there is none.
        /// </summary>
        private CombatStrikeStep PlanAIHandThrow(PlayerCharacter AITarget)
        {
            PlayerCharacter Owner = Params.Owner;
            OverworldEncounter Encounter = Owner.Combat.CombatEncounter;
            if (AITarget == null || StrikeValueAI.GetAITurnDamage(Owner, AITarget, Encounter.GetAIApproachWeapon(Owner), Owner.Combat.ActionsLeft) > 0)
            {
                return null;
            }

            List<Weapon> ListHeldWeapon = Owner.Combat.GetHeldWeapons();
            if (ListHeldWeapon.Count + CarriedWeapons.GetPutAwayWeapons(Owner).Count < 2)
            {
                return null;
            }

            foreach (Weapon HeldWeapon in ListHeldWeapon)
            {
                if (HeldWeapon.WeaponType == Weapon.WeaponTypes.Melee && HeldWeapon.CanBeThrown()
                    && Encounter.IsStrikeTarget(Owner, AITarget, HeldWeapon, new StrikeChoice(false, string.Empty, true, false)))
                {
                    return new CombatStrikeStep(Owner, Encounter, AITarget, HeldWeapon, true);
                }
            }

            return null;
        }

        // The average damage of the Strikes the owner gives up this turn when it spends the actions on something else.
        private int GetAIStrikeDamageGivenUp(PlayerCharacter AITarget, Weapon StrikeWeapon, int ActionCost)
        {
            PlayerCharacter Owner = Params.Owner;
            if (StrikeWeapon == null)
            {
                return 0;
            }

            int StrikesGivenUp = StrikeValueAI.GetAIStrikeCount(Owner, StrikeWeapon, AITarget, Owner.Combat.ActionsLeft)
                - StrikeValueAI.GetAIStrikeCount(Owner, StrikeWeapon, AITarget, Owner.Combat.ActionsLeft - ActionCost);
            return StrikesGivenUp * StrikeValueAI.GetAIHitDamage(Owner, AITarget, StrikeWeapon, StrikeChoiceAI.GetAIStrikeType(Owner, StrikeWeapon, AITarget));
        }

        private int GetHostileHitPoints()
        {
            int HostileHitPoints = 0;
            foreach (PlayerCharacter Combatant in Params.Owner.Combat.CombatEncounter.Fight.Bodies)
            {
                if (Combatant.CurrentHP > 0 && Params.Owner.Combat.CombatEncounter.Fight.Relations.IsHostile(Params.Owner, Combatant))
                {
                    HostileHitPoints += Combatant.CurrentHP;
                }
            }

            return HostileHitPoints;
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

            int StrikesWithoutSeek = StrikeValueAI.GetAIStrikeCount(Owner, StrikeWeapon, AITarget, Owner.Combat.ActionsLeft);
            int StrikesAfterSeek = StrikeValueAI.GetAIStrikeCount(Owner, StrikeWeapon, AITarget, Owner.Combat.ActionsLeft - 1);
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
        /// The capability whose AI preview deals the most damage to a hostile, such as a spell, or null when none deals more than the damage given.
        /// </summary>
        private CombatCapabilityStep PlanAIDamageCapability(int DamageToBeat)
        {
            PlayerCharacter Owner = Params.Owner;
            OverworldEncounter Encounter = Owner.Combat.CombatEncounter;
            CombatCapabilityStep BestDamageStep = null;
            int MostDamage = DamageToBeat;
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
