using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class EquippedBowStanceEffect : ActionEffect
    {
        private string _StandardBowTraitPath = "";
        private string _AdditionalBowTraitPath = "";
        private EquippedBowStance Stance;

        public EquippedBowStanceEffect()
            : base("Equipped Bow Stance")
        {
        }

        public override bool CanActivate(CharacterCapability Capability)
        {
            PlayerCharacter StanceUser = Params.Owner;

            return StanceUser.Combat.CombatEncounter != null && OverworldEncounter.CanEnterStance(StanceUser, Capability);
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            OverworldEncounter Encounter = Params.Owner.Combat.CombatEncounter;
            if (Encounter != null)
            {
                Encounter.UseStance(Params.Owner, Capability);
            }
        }

        public override void ActivateAutomatedAction()
        {
            Params.Owner.Orders.ListCurrentAIObjectiveStep.Add(new CombatStanceStep(Params.Owner, Params.Owner.Combat.CombatEncounter, Params.ActivationContext.ActivatedAction));
        }

        /// <summary>
        /// The character knows the stance once it has the capability.
        /// </summary>
        public override void OnEquip()
        {
            if (Stance == null)
            {
                Stance = new EquippedBowStance(_StandardBowTraitPath, _AdditionalBowTraitPath);
            }

            Params.Owner.Combat.AddKnownStance(Params.ActivationContext.ActivatedAction, Stance);
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_StandardBowTraitPath);
            BW.Write(_AdditionalBowTraitPath);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new EquippedBowStanceEffect { _StandardBowTraitPath = BR.ReadString(), _AdditionalBowTraitPath = BR.ReadString() };
        }

        private sealed class EquippedBowStance : CombatStance
        {
            private readonly string StandardBowTraitPath;
            private readonly string AdditionalBowTraitPath;

            public EquippedBowStance(string StandardBowTraitPath, string AdditionalBowTraitPath)
                : base(null, true, 0, null)
            {
                this.StandardBowTraitPath = StandardBowTraitPath;
                this.AdditionalBowTraitPath = AdditionalBowTraitPath;
            }

            public override bool CanMaintain(PlayerCharacter Character)
            {
                Armor WornArmor = Character.Combat.WornArmor;
                bool Unarmored = WornArmor == null || string.Equals(WornArmor.Category, "Unarmored", System.StringComparison.OrdinalIgnoreCase);
                return Unarmored && GetStrikeWeapon(Character) != null;
            }

            public override Weapon GetStrikeWeapon(PlayerCharacter Character)
            {
                Weapon Equipped = Character.Combat.CurrentWeapon();
                if (Equipped != null && Equipped.WeaponType == Weapon.WeaponTypes.Range && Equipped.WeaponGroup == Weapon.WeaponGroups.Bow
                    && (Equipped.HasTraitAsset(StandardBowTraitPath) || Equipped.HasTraitAsset(AdditionalBowTraitPath)))
                {
                    return Equipped;
                }

                return null;
            }
        }

        #region Properties

        [Category("Bow Stance")]
        [Description("Trait asset path identifying standard eligible bow families, relative to Life Sim/Traits and without the extension.")]
        [DefaultValue("")]
        public string StandardBowTraitPath
        {
            get
            {
                return _StandardBowTraitPath;
            }

            set
            {
                _StandardBowTraitPath = value;
                Stance = null;
            }
        }

        [Category("Bow Stance")]
        [Description("Trait asset path for additional eligible weapons in the Bow group, relative to Life Sim/Traits and without the extension.")]
        [DefaultValue("")]
        public string AdditionalBowTraitPath
        {
            get
            {
                return _AdditionalBowTraitPath;
            }

            set
            {
                _AdditionalBowTraitPath = value;
                Stance = null;
            }
        }

        #endregion
    }
}
