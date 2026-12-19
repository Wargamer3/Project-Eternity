using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class EncounterWallRunEffect : ActionEffect
    {
        private readonly WallRunRule WallRunRules;

        public EncounterWallRunEffect()
            : base("Encounter Wall Run")
        {
            WallRunRules = new WallRunRule();
        }

        public override bool CanActivate(CharacterCapability Capability)
        {
            PlayerCharacter Mover = Params.Owner;
            if (Mover.Combat.CombatEncounter == null)
            {
                return false;
            }

            return Mover.Combat.ActionsLeft >= Capability.ActionCost && !Mover.Combat.Prone;
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            OverworldEncounter Encounter = Params.Owner.Combat.CombatEncounter;
            if (Encounter != null)
            {
                Params.User.ActionHolder.AddToPanelListAndSelect(new ActionPanelOverworldEncounterStride(Params.User, Params.RootMapContainer,
                    Params.User.ActionHolder, Encounter, Params.Owner, Capability, false, WallRunRules));
            }
        }

        public override void ActivateAutomatedAction()
        {
        }

        public override void OnEquip()
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new EncounterWallRunEffect();
        }

        private sealed class WallRunRule : EncounterWallRun
        {
            public override bool HoldsEndpoint(int ActionsAtEndpoint, int ActionsLeft, bool UsedFreeAction, bool TurnEnded)
            {
                return !TurnEnded && !UsedFreeAction && ActionsLeft == ActionsAtEndpoint;
            }
        }
    }
}
