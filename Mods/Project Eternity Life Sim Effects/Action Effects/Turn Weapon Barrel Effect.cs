using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character turns the next loaded barrel of a weapon it holds into place, which needs no other hand.
    public sealed class TurnWeaponBarrelEffect : ActionEffect
    {
        public const string Name = "Turn Weapon Barrel";

        public TurnWeaponBarrelEffect()
            : base(Name)
        {
        }

        public override bool CanActivate(CharacterCapability Capability)
        {
            return EncounterWeaponMenu.HasChoice(Params, Capability, new BarrelRules());
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            EncounterWeaponMenu.Open(Params, Capability, new BarrelRules());
        }

        public override void ActivateAutomatedAction()
        {
            EncounterWeaponActionAI.QueueAILoading(Params, new BarrelRules());
        }

        public override bool PreviewForAI()
        {
            EncounterWeaponTarget Selection = EncounterWeaponActionAI.GetAILoadingTarget(Params, new BarrelRules());
            if (Selection != null)
            {
                Params.AIActionPreview.ExpectedLoadedWeapon = Selection.Weapon;
                Params.AIActionPreview.ExpectedLoadingActions = 1;
            }

            return true;
        }

        public override void OnEquip()
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new TurnWeaponBarrelEffect();
        }

        private sealed class BarrelRules : EncounterWeaponAction
        {
            public BarrelRules()
                : base(Targets.Own)
            {
            }

            public override bool CanUse(Skirmish Fight, PlayerCharacter Character)
            {
                return !Character.Combat.IsRestrained() && !Character.BattleForm.HasForm();
            }

            public override bool CanSelect(Skirmish Fight, PlayerCharacter Character, EncounterWeaponTarget Selection)
            {
                return Selection.Weapon.Load.CanTurnBarrel();
            }

            public override void Apply(OverworldEncounter Encounter, PlayerCharacter Character, EncounterWeaponTarget Selection)
            {
                Selection.Weapon.Load.TurnBarrel();
                Encounter.Fight.Report(new CombatLogLine().AddCombatant(Character).AddText(" turns ").AddAction(Selection.Weapon.Name).AddText(" to its next loaded barrel."));
            }
        }
    }
}
