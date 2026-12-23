using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the AI needs from an effect that acts on a weapon: the weapon it takes, and the step that uses the action on it as the menu would.
    public static class EncounterWeaponActionAI
    {
        public static void QueueAIWeaponAction(LifeSimCharacterParams Params, EncounterWeaponAction ActionRules)
        {
            PlayerCharacter WeaponUser = Params.Owner;
            OverworldEncounter Encounter = WeaponUser.Combat.CombatEncounter;
            CharacterCapability Capability = Params.ActivationContext.ActivatedAction;
            EncounterWeaponTarget Selection = GetAIWeaponTarget(Encounter, WeaponUser, Capability, ActionRules, Params.ActivationContext.Target);
            if (Selection != null)
            {
                WeaponUser.Orders.ListCurrentAIObjectiveStep.Add(new CombatWeaponActionStep(WeaponUser, Encounter, Capability, ActionRules, Selection));
            }
        }

        public static void QueueAILoading(LifeSimCharacterParams Params, EncounterWeaponAction ActionRules)
        {
            PlayerCharacter WeaponUser = Params.Owner;
            EncounterWeaponTarget Selection = GetAILoadingTarget(Params, ActionRules);
            if (Selection != null)
            {
                WeaponUser.Orders.ListCurrentAIObjectiveStep.Add(new CombatWeaponActionStep(WeaponUser, WeaponUser.Combat.CombatEncounter, Params.ActivationContext.ActivatedAction,
                    ActionRules, Selection));
            }
        }

        // The weapon the user would Strike the target with, when the action can load it. Null when it can't.
        public static EncounterWeaponTarget GetAILoadingTarget(LifeSimCharacterParams Params, EncounterWeaponAction ActionRules)
        {
            PlayerCharacter WeaponUser = Params.Owner;
            OverworldEncounter Encounter = WeaponUser.Combat.CombatEncounter;
            Weapon StrikeWeapon = Encounter.GetAIStrikeWeapon(WeaponUser, Params.ActivationContext.Target);
            foreach (EncounterWeaponTarget LoadableTarget in Encounter.GetWeaponActionTargets(WeaponUser, Params.ActivationContext.ActivatedAction, ActionRules))
            {
                if (LoadableTarget.Weapon == StrikeWeapon)
                {
                    return LoadableTarget;
                }
            }

            return null;
        }

        // The weapon the action would put in the hands of its user, to Strike the hostile target with. A stance keeps the attack it gives.
        public static void PreviewAIWeaponInHand(LifeSimCharacterParams Params, EncounterWeaponAction ActionRules)
        {
            PlayerCharacter WeaponUser = Params.Owner;
            PlayerCharacter Target = Params.ActivationContext.Target;
            OverworldEncounter Encounter = WeaponUser.Combat.CombatEncounter;
            if (WeaponUser.Combat.GetActiveStance() != null || !Encounter.Fight.Relations.IsHostile(WeaponUser, Target))
            {
                return;
            }

            EncounterWeaponTarget Selection = GetAIWeaponTarget(Encounter, WeaponUser, Params.ActivationContext.ActivatedAction, ActionRules, Target);
            if (Selection != null)
            {
                Params.AIActionPreview.ExpectedStrikeWeapon = Selection.Weapon;
            }
        }

        /// <summary>
        /// A weapon the target holds for an action on held weapons, the best weapon to Strike the target with for one that puts a weapon in hand, or else the first weapon
        /// the action can take. Null when there is none.
        /// </summary>
        public static EncounterWeaponTarget GetAIWeaponTarget(OverworldEncounter Encounter, PlayerCharacter WeaponUser, CharacterCapability Capability,
            EncounterWeaponAction ActionRules, PlayerCharacter Target)
        {
            List<EncounterWeaponTarget> ListWeaponTarget = Encounter.GetWeaponActionTargets(WeaponUser, Capability, ActionRules);
            switch (ActionRules.Target)
            {
                case EncounterWeaponAction.Targets.Held:
                    foreach (EncounterWeaponTarget HeldWeaponTarget in ListWeaponTarget)
                    {
                        if (HeldWeaponTarget.Holder == Target)
                        {
                            return HeldWeaponTarget;
                        }
                    }

                    return null;

                case EncounterWeaponAction.Targets.Own:
                    if (ListWeaponTarget.Count == 0)
                    {
                        return null;
                    }

                    return ListWeaponTarget[0];

                default:
                    return GetAIBestStrikeWeapon(WeaponUser, Target, ListWeaponTarget, WeaponUser.Combat.ActionsLeft - Capability.ActionCost);
            }
        }

        private static EncounterWeaponTarget GetAIBestStrikeWeapon(PlayerCharacter WeaponUser, PlayerCharacter Target, List<EncounterWeaponTarget> ListWeaponTarget, int ActionsAfter)
        {
            EncounterWeaponTarget BestWeaponTarget = null;
            int BestTurnDamage = 0;
            foreach (EncounterWeaponTarget UsableWeaponTarget in ListWeaponTarget)
            {
                int TurnDamage = StrikeValueAI.GetAITurnDamage(WeaponUser, Target, UsableWeaponTarget.Weapon, ActionsAfter);
                if (TurnDamage > BestTurnDamage)
                {
                    BestTurnDamage = TurnDamage;
                    BestWeaponTarget = UsableWeaponTarget;
                }
            }

            return BestWeaponTarget;
        }
    }
}
