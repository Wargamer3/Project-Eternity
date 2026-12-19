using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Attacks the hostile its posture picks, the nearest one by default: enters a useful stance first, heals an ally at half its Hit Points or less, then prefers a capability that hits several hostiles,
    /// the capability that deals the most damage, a thrown weapon and a strike pair over a plain strike. A crossbow is reloaded before it shoots.
    /// A third plain Strike needs a weapon that lowers the multiple attack penalty or a target nearly down; otherwise the last action is defensive.
    /// </summary>
    public sealed class CombatStrikeBehavior : CombatTurnBehavior
    {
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
                return ListSteps;
            }

            if (StrikePairCapability != null)
            {
                ListSteps.Add(new CombatCapabilityStep(Owner, Encounter, StrikePairCapability, AITarget, null));
                return ListSteps;
            }

            // After two Strikes, another one takes the full multiple attack penalty and rarely hits. It is still worth it with a weapon that lowers that penalty,
            // such as an agile one, or against a target nearly down. Otherwise the last action steps a ranged attacker out of melee or raises a shield.
            if (Owner.Combat.StrikesThisTurn >= 2 && GetAIStrikePenalty(Owner, StrikeWeapon) >= PracticeMath.MapPenalty(2) && !IsNearlyDown(AITarget))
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
        /// The multiple attack penalty of the owner's next Strike with the weapon, after the weapon's traits, such as agile, lower it.
        /// </summary>
        private static int GetAIStrikePenalty(PlayerCharacter Owner, Weapon StrikeWeapon)
        {
            int Penalty = PracticeMath.MapPenalty(Owner.Combat.StrikesThisTurn);
            StrikeWeapon.EnsureTraits();
            if (StrikeWeapon.ListTraits == null)
            {
                return Penalty;
            }

            StrikeRoll Roll = new StrikeRoll { Who = Owner, Weapon = StrikeWeapon, StrikesAlreadyMade = Owner.Combat.StrikesThisTurn, UntypedPenalty = Penalty };
            LifeSimCombatOperations.RunTraits(StrikeWeapon.ListTraits, Roll);
            return Roll.UntypedPenalty;
        }

        // A quarter of its Hit Points or less.
        private static bool IsNearlyDown(PlayerCharacter Target)
        {
            return Target != null && Target.CurrentHP * 4 <= Target.MaxHP;
        }

        /// <summary>
        /// The last action of a turn that has no worthwhile Strike left: a ranged attacker within a hostile's melee reach steps away from it,
        /// otherwise a shield is raised. Null when neither applies.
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

            if (Owner.Combat.HasShield && !Owner.Combat.RaisedShield)
            {
                return new CombatRaiseShieldStep(Owner, Encounter);
            }

            return null;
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
