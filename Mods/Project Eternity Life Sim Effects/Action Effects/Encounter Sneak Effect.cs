using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Sneak: a Stride up to half the user's Speed that keeps it unseen, with a secret Stealth check as it ends (OverworldEncounter.UseSneak).
    public sealed class EncounterSneakEffect : ActionEffect
    {
        public const string Name = "Encounter Sneak";

        public EncounterSneakEffect()
            : base(Name)
        {
        }

        public override bool CanActivate(CharacterCapability Capability)
        {
            PlayerCharacter Mover = Params.Owner;
            OverworldEncounter Encounter = Mover.Combat.CombatEncounter;

            return Encounter != null && !Encounter.RealTime && Mover.Combat.ActionsLeft >= Encounter.GetActionCost(Mover, Capability) && Encounter.CanUseStride(Mover);
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            PlayerCharacter Mover = Params.Owner;
            OverworldEncounter Encounter = Mover.Combat.CombatEncounter;

            Params.User.ActionHolder.AddToPanelListAndSelect(new ActionPanelOverworldEncounterSneak(Params.User, Params.RootMapContainer, Params.User.ActionHolder,
                Encounter, Mover, Capability, Encounter.GetActionCost(Mover, Capability)));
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
            return new EncounterSneakEffect();
        }
    }
}
