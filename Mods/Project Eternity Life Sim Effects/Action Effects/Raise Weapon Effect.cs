using System;
using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The holder positions a weapon with the trait to defend itself, as a parry: a circumstance bonus to AC until the start of its next turn.
    public sealed class RaiseWeaponEffect : ActionEffect
    {
        public const string Name = "Raise Weapon";

        private string _WeaponTraitPath = "";
        private int _CircumstanceArmor = 1;

        public RaiseWeaponEffect()
            : base(Name)
        {
        }

        private RaiseWeaponRules CreateRules()
        {
            return new RaiseWeaponRules(_WeaponTraitPath, _CircumstanceArmor);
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

        public override bool PreviewForAI()
        {
            Params.AIActionPreview.ExpectedArmorBonus = Math.Max(Params.AIActionPreview.ExpectedArmorBonus, _CircumstanceArmor);
            return true;
        }

        public override void OnEquip()
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_WeaponTraitPath);
            BW.Write(_CircumstanceArmor);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new RaiseWeaponEffect { _WeaponTraitPath = BR.ReadString(), _CircumstanceArmor = BR.ReadInt32() };
        }

        private sealed class RaiseWeaponRules : EncounterWeaponAction
        {
            private readonly string WeaponTraitPath;
            private readonly int CircumstanceArmor;

            public RaiseWeaponRules(string WeaponTraitPath, int CircumstanceArmor)
                : base(Targets.Own)
            {
                this.WeaponTraitPath = WeaponTraitPath;
                this.CircumstanceArmor = CircumstanceArmor;
            }

            public override bool CanUse(Skirmish Fight, PlayerCharacter Character)
            {
                // Circumstance bonuses don't add up: a raised shield already gives as much.
                return !Character.Combat.IsRestrained() && Fight.AllowsOtherAction(Character) && Fight.GetDefenseBonus(Character, false, false) < CircumstanceArmor;
            }

            // The holder is trained with the weapon. The printed attacks of a bestiary creature always are.
            public override bool CanSelect(Skirmish Fight, PlayerCharacter Character, EncounterWeaponTarget Selection)
            {
                if (!Selection.Weapon.HasTraitAsset(WeaponTraitPath))
                {
                    return false;
                }

                return Selection.Weapon.HasPrintedAttackBonus || PracticeMath.GetWeaponProficiencyRank(Character, Selection.Weapon) >= Proficiency.ProficiencyRanks.Trained;
            }

            public override void Apply(OverworldEncounter Encounter, PlayerCharacter Character, EncounterWeaponTarget Selection)
            {
                Character.Combat.CircumstanceArmor = Math.Max(Character.Combat.CircumstanceArmor, CircumstanceArmor);
                Encounter.Fight.Report(new CombatLogLine().AddCombatant(Character).AddText(" parries with ").AddAction(Selection.Weapon.Name).AddText(": ")
                    .AddNumber("+" + CircumstanceArmor).AddText(" AC until their next turn."));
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
        [Description("Circumstance bonus to AC until the start of the next turn.")]
        [DefaultValue(1)]
        public int CircumstanceArmor
        {
            get
            {
                return _CircumstanceArmor;
            }
            set
            {
                _CircumstanceArmor = value;
            }
        }

        #endregion
    }
}
