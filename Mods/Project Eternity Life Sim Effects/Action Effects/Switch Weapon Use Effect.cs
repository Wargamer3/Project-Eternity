using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character changes how it uses a combination weapon it holds, as from the axe to the musket of an axe musket.
    public sealed class SwitchWeaponUseEffect : ActionEffect
    {
        public const string Name = "Switch Weapon Use";

        private string _OtherUsePath = "";

        public SwitchWeaponUseEffect()
            : base(Name)
        {
        }

        private SwitchRules CreateRules(CharacterCapability Capability)
        {
            return new SwitchRules(Capability, _OtherUsePath);
        }

        public override bool CanActivate(CharacterCapability Capability)
        {
            return EncounterWeaponMenu.HasChoice(Params, Capability, CreateRules(Capability));
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            EncounterWeaponMenu.Open(Params, Capability, CreateRules(Capability));
        }

        public override void ActivateAutomatedAction()
        {
            EncounterWeaponActionAI.QueueAIWeaponAction(Params, CreateRules(Params.ActivationContext.ActivatedAction));
        }

        public override bool PreviewForAI()
        {
            EncounterWeaponActionAI.PreviewAIWeaponInHand(Params, CreateRules(Params.ActivationContext.ActivatedAction));
            if (Params.AIActionPreview.ExpectedStrikeWeapon != null)
            {
                Params.AIActionPreview.ExpectedStrikeWeapon = Params.AIActionPreview.ExpectedStrikeWeapon.GetOtherUse(_OtherUsePath);
            }

            return true;
        }

        public override void OnEquip()
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_OtherUsePath);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new SwitchWeaponUseEffect { _OtherUsePath = BR.ReadString() };
        }

        private sealed class SwitchRules : EncounterWeaponAction
        {
            private readonly CharacterCapability Capability;
            private readonly string OtherUsePath;

            public SwitchRules(CharacterCapability Capability, string OtherUsePath)
                : base(Targets.Own)
            {
                this.Capability = Capability;
                this.OtherUsePath = OtherUsePath;
            }

            public override bool CanUse(Skirmish Fight, PlayerCharacter Character)
            {
                return !Character.Combat.IsRestrained() && !Character.BattleForm.HasForm();
            }

            public override bool CanSelect(Skirmish Fight, PlayerCharacter Character, EncounterWeaponTarget Selection)
            {
                return Selection.Weapon.GivesCapability(Capability)
                    && CombinationWeapon.CanSwitch(Character, Selection.Weapon, Selection.Weapon.GetOtherUse(OtherUsePath), AthleticsManeuverRules.CountFreeHands(Fight, Character));
            }

            public override void Apply(OverworldEncounter Encounter, PlayerCharacter Character, EncounterWeaponTarget Selection)
            {
                Weapon OtherUse = Selection.Weapon.GetOtherUse(OtherUsePath);
                CombinationWeapon.Switch(Character, Selection.Weapon, OtherUse);
                Encounter.Fight.Report(new CombatLogLine().AddCombatant(Character).AddText(" switches to ").AddAction(OtherUse.Name).AddText("."));
            }
        }

        #region Properties

        [Category("Weapon Action")]
        [Description("Path of the other use of the combination weapon that gives this action, relative to the Weapons folder and without its extension.")]
        [DefaultValue("")]
        public string OtherUsePath
        {
            get
            {
                return _OtherUsePath;
            }
            set
            {
                _OtherUsePath = value;
            }
        }

        #endregion
    }
}
