using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character spends an action to reload a weapon it holds. One that takes several is loaded once all of them are spent, in this turn or the next ones.
    public sealed class ReloadWeaponEffect : ActionEffect
    {
        public const string Name = "Reload Weapon";

        public ReloadWeaponEffect()
            : base(Name)
        {
        }

        public override bool CanActivate(CharacterCapability Capability)
        {
            return EncounterWeaponMenu.HasChoice(Params, Capability, new ReloadRules());
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            EncounterWeaponMenu.Open(Params, Capability, new ReloadRules());
        }

        public override void ActivateAutomatedAction()
        {
            EncounterWeaponActionAI.QueueAILoading(Params, new ReloadRules());
        }

        public override bool PreviewForAI()
        {
            EncounterWeaponTarget Selection = EncounterWeaponActionAI.GetAILoadingTarget(Params, new ReloadRules());
            if (Selection != null)
            {
                Params.AIActionPreview.ExpectedLoadedWeapon = Selection.Weapon;
                Params.AIActionPreview.ExpectedLoadingActions = Selection.Weapon.Load.GetReloadActionsLeft();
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
            return new ReloadWeaponEffect();
        }

        private sealed class ReloadRules : EncounterWeaponAction
        {
            public ReloadRules()
                : base(Targets.Own)
            {
            }

            public override bool CanUse(Skirmish Fight, PlayerCharacter Character)
            {
                return !Character.Combat.IsRestrained() && !Character.BattleForm.HasForm();
            }

            public override bool CanSelect(Skirmish Fight, PlayerCharacter Character, EncounterWeaponTarget Selection)
            {
                return Selection.Weapon.Load.CanReload() && WeaponLoading.HasHandToReload(Fight, Character, Selection.Weapon);
            }

            public override void Apply(OverworldEncounter Encounter, PlayerCharacter Character, EncounterWeaponTarget Selection)
            {
                int ActionsAfter = Selection.Weapon.Load.GetReloadActionsLeft() - 1;
                Selection.Weapon.Load.Reload();
                Character.Animation.PlayReload(Selection.Weapon);
                CombatLogLine ReloadLine = new CombatLogLine().AddCombatant(Character).AddText(" reloads the ").AddAction(Selection.Weapon.Name);
                if (ActionsAfter > 0)
                {
                    ReloadLine.AddText(": ").AddNumber(ActionsAfter).AddText(" more to go");
                }

                Encounter.Fight.Report(ReloadLine.AddText("."));
            }
        }
    }
}
