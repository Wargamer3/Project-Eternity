using System;
using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The holder of a weapon with the trait turns it to another type of damage, as a modular weapon. The weapon keeps it until it is changed again.
    public sealed class ConfigureWeaponDamageEffect : ActionEffect
    {
        public const string Name = "Configure Weapon Damage";

        private string _WeaponTraitPath = "";
        private string _DamageType = "";

        public ConfigureWeaponDamageEffect()
            : base(Name)
        {
        }

        private ConfigureWeaponRules CreateRules()
        {
            return new ConfigureWeaponRules(_WeaponTraitPath, _DamageType);
        }

        public override bool CanActivate(CharacterCapability Capability)
        {
            return EncounterWeaponMenu.HasChoice(Params, Capability, CreateRules());
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            EncounterWeaponMenu.Open(Params, Capability, CreateRules());
        }

        public override void ActivateAutomatedAction()
        {
            EncounterWeaponActionAI.QueueAIWeaponAction(Params, CreateRules());
        }

        // What the other type of damage adds to the Strikes left this turn, against the defenses of the target.
        public override bool PreviewForAI()
        {
            PlayerCharacter WeaponUser = Params.Owner;
            PlayerCharacter Target = Params.ActivationContext.Target;
            CharacterCapability Capability = Params.ActivationContext.ActivatedAction;
            OverworldEncounter Encounter = WeaponUser.Combat.CombatEncounter;
            EncounterWeaponTarget Selection = EncounterWeaponActionAI.GetAIWeaponTarget(Encounter, WeaponUser, Capability, CreateRules(), Target);
            if (Selection == null || !Encounter.Fight.Relations.IsHostile(WeaponUser, Target))
            {
                return true;
            }

            int CurrentDamage = StrikeValueAI.GetAIHitDamage(WeaponUser, Target, Selection.Weapon, StrikeChoiceAI.GetAIStrikeType(WeaponUser, Selection.Weapon, Target));
            int AddedDamage = StrikeValueAI.GetAIHitDamage(WeaponUser, Target, Selection.Weapon, _DamageType) - CurrentDamage;
            int StrikesLeft = StrikeValueAI.CountAITurnStrikes(WeaponUser, Target, Selection.Weapon, WeaponUser.Combat.ActionsLeft - Capability.ActionCost);
            Params.AIActionPreview.ExpectedAddedStrikeDamage = Math.Max(Params.AIActionPreview.ExpectedAddedStrikeDamage, AddedDamage * StrikesLeft);
            return true;
        }

        public override void OnEquip()
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_WeaponTraitPath);
            BW.Write(_DamageType);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new ConfigureWeaponDamageEffect { _WeaponTraitPath = BR.ReadString(), _DamageType = BR.ReadString() };
        }

        private sealed class ConfigureWeaponRules : EncounterWeaponAction
        {
            private readonly string WeaponTraitPath;
            private readonly string DamageType;

            public ConfigureWeaponRules(string WeaponTraitPath, string DamageType)
                : base(Targets.Own)
            {
                this.WeaponTraitPath = WeaponTraitPath;
                this.DamageType = DamageType;
            }

            public override bool CanUse(Skirmish Fight, PlayerCharacter Character)
            {
                return !Character.Combat.IsRestrained();
            }

            public override bool CanSelect(Skirmish Fight, PlayerCharacter Character, EncounterWeaponTarget Selection)
            {
                Selection.Weapon.EnsureTraits();
                return Selection.Weapon.HasTraitAsset(WeaponTraitPath) && Selection.Weapon.DamageType != DamageType;
            }

            public override void Apply(OverworldEncounter Encounter, PlayerCharacter Character, EncounterWeaponTarget Selection)
            {
                Selection.Weapon.ConfigureDamageType(DamageType);
                Encounter.Fight.Report(new CombatLogLine().AddCombatant(Character).AddText(" sets ").AddAction(Selection.Weapon.Name).AddText(" to " + DamageType.ToLowerInvariant() + " damage."));
            }
        }

        #region Properties

        [Category("Weapon Action")]
        [Description("Path of the trait a held weapon needs, relative to Life Sim/Traits, without the file extension.")]
        [DefaultValue("")]
        public string WeaponTraitPath
        {
            get
            {
                return _WeaponTraitPath;
            }
            set
            {
                _WeaponTraitPath = value;
            }
        }

        [Category("Weapon Action")]
        [Description("The type of damage the weapon deals once it is set, such as Bludgeoning.")]
        [DefaultValue("")]
        public string DamageType
        {
            get
            {
                return _DamageType;
            }
            set
            {
                _DamageType = value;
            }
        }

        #endregion
    }
}
