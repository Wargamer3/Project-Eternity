using System.Collections.Generic;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A Strike against a section of a spell's barrier the owner reaches, as a section of the wall of stone in its way (BarrierStrike), with the weapon it Strikes with.
    public sealed class EncounterBarrierStrikeEffect : ActionEffect
    {
        public EncounterBarrierStrikeEffect()
            : base("Encounter Barrier Strike")
        {
        }

        public override bool CanActivate(CharacterCapability Capability)
        {
            PlayerCharacter Attacker = Params.Owner;
            OverworldEncounter Encounter = Attacker.Combat.CombatEncounter;
            Weapon StrikeWeapon = OverworldEncounter.GetEncounterStrikeWeapon(Attacker);
            return Encounter != null && StrikeWeapon != null && Attacker.Combat.ActionsLeft >= Encounter.GetActionCost(Attacker, Capability)
                && BarrierStrike.GetTargets(Encounter.Fight, Attacker, StrikeWeapon).Count > 0;
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            PlayerCharacter Attacker = Params.Owner;
            OverworldEncounter Encounter = Attacker.Combat.CombatEncounter;
            Params.User.ActionHolder.AddToPanelListAndSelect(new ActionPanelOverworldEncounterBarrierStrike(Params.User, Params.RootMapContainer, Params.User.ActionHolder,
                Encounter, Attacker, Capability, OverworldEncounter.GetEncounterStrikeWeapon(Attacker), Encounter.GetActionCost(Attacker, Capability)));
        }

        // The AI's behavior chooses the section to break when a barrier keeps it from its target (CombatStrikeBehavior).
        public override void ActivateAutomatedAction()
        {
        }

        public override bool PreviewForAI()
        {
            return false;
        }

        public override void OnEquip()
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new EncounterBarrierStrikeEffect();
        }
    }
}
