using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How the turn menu uses a weapon action, as a Disarm or a parry: the player picks the weapon in a panel, or it applies at once to the only weapon of the
    // character that can take it.
    public static class EncounterWeaponMenu
    {
        public static bool HasChoice(LifeSimCharacterParams Params, CharacterCapability Capability, EncounterWeaponAction ActionRules)
        {
            OverworldEncounter Encounter = Params.Owner.Combat.CombatEncounter;
            return Encounter != null && Encounter.GetWeaponActionTargets(Params.Owner, Capability, ActionRules).Count > 0;
        }

        public static void Open(LifeSimCharacterParams Params, CharacterCapability Capability, EncounterWeaponAction ActionRules)
        {
            OverworldEncounter Encounter = Params.Owner.Combat.CombatEncounter;
            List<EncounterWeaponTarget> ListWeaponTarget = Encounter.GetWeaponActionTargets(Params.Owner, Capability, ActionRules);
            bool IsOwnWeapon = ActionRules.Target == EncounterWeaponAction.Targets.Own || ActionRules.Target == EncounterWeaponAction.Targets.Carried;
            if (IsOwnWeapon && ListWeaponTarget.Count == 1)
            {
                Encounter.UseWeaponAction(Params.Owner, Capability, ActionRules, ListWeaponTarget[0]);
                return;
            }

            Params.User.ActionHolder.AddToPanelListAndSelect(new ActionPanelOverworldEncounterWeapon(Params.User, Params.RootMapContainer, Params.User.ActionHolder,
                Encounter, Params.Owner, Capability, ActionRules));
        }
    }
}
