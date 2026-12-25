using System;
using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A stance built on a ranged or thrown weapon in hand, which then stands in for the unarmed attack the abilities of the character ask for, as a bow or a shuriken.
    public sealed class EquippedWeaponStanceEffect : ActionEffect
    {
        private string _WeaponTraitPaths = "";
        private string _BaseWeaponPaths = "";
        private string _WeaponGroup = "";
        private bool _RequiresUnarmored = false;
        private bool _RestrictsStrikes = false;
        private EquippedWeaponStance Stance;

        public EquippedWeaponStanceEffect()
            : base("Equipped Weapon Stance")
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
                Stance = new EquippedWeaponStance(_WeaponTraitPaths, _BaseWeaponPaths, _WeaponGroup, _RequiresUnarmored, _RestrictsStrikes);
            }

            Params.Owner.Combat.AddKnownStance(Params.ActivationContext.ActivatedAction, Stance);
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_WeaponTraitPaths);
            BW.Write(_BaseWeaponPaths);
            BW.Write(_WeaponGroup);
            BW.Write(_RequiresUnarmored);
            BW.Write(_RestrictsStrikes);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            EquippedWeaponStanceEffect LoadedEffect = new EquippedWeaponStanceEffect();
            LoadedEffect._WeaponTraitPaths = BR.ReadString();
            LoadedEffect._BaseWeaponPaths = BR.ReadString();
            LoadedEffect._WeaponGroup = BR.ReadString();
            LoadedEffect._RequiresUnarmored = BR.ReadBoolean();
            LoadedEffect._RestrictsStrikes = BR.ReadBoolean();
            return LoadedEffect;
        }

        private sealed class EquippedWeaponStance : CombatStance
        {
            private readonly string[] ArrayWeaponTraitPath;
            private readonly string[] ArrayBaseWeaponPath;
            private readonly string WeaponGroup;
            private readonly bool RequiresUnarmored;

            public EquippedWeaponStance(string WeaponTraitPaths, string BaseWeaponPaths, string WeaponGroup, bool RequiresUnarmored, bool RestrictsStrikes)
                : base(null, RestrictsStrikes, 0, null)
            {
                ArrayWeaponTraitPath = WeaponTraitPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
                ArrayBaseWeaponPath = BaseWeaponPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
                this.WeaponGroup = WeaponGroup;
                this.RequiresUnarmored = RequiresUnarmored;
            }

            public override bool CanMaintain(PlayerCharacter Character)
            {
                Armor WornArmor = Character.Combat.WornArmor;
                bool IsUnarmored = WornArmor == null || string.Equals(WornArmor.Category, "Unarmored", StringComparison.OrdinalIgnoreCase);
                return (!RequiresUnarmored || IsUnarmored) && (!RestrictsStrikes || GetStrikeWeapon(Character) != null);
            }

            public override Weapon GetStrikeWeapon(PlayerCharacter Character)
            {
                Weapon Equipped = Character.Combat.CurrentWeapon();
                if (Equipped != null && Equipped.WeaponType == Weapon.WeaponTypes.Range && IsOfStance(Equipped))
                {
                    return Equipped;
                }

                return null;
            }

            private bool IsOfStance(Weapon Equipped)
            {
                if (WeaponGroup.Length > 0 && Equipped.WeaponGroup.ToString() != WeaponGroup)
                {
                    return false;
                }

                foreach (string WeaponTraitPath in ArrayWeaponTraitPath)
                {
                    if (Equipped.HasTraitAsset(WeaponTraitPath))
                    {
                        return true;
                    }
                }

                foreach (string BaseWeaponPath in ArrayBaseWeaponPath)
                {
                    if (string.Equals(Equipped.GetBaseWeaponPath(), BaseWeaponPath, StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        #region Properties

        [Category("Weapon Stance")]
        [Description("Paths under Life Sim/Traits of the traits that make a weapon one of the stance, without the extension, separated by |. One of them is enough.")]
        [DefaultValue("")]
        public string WeaponTraitPaths
        {
            get
            {
                return _WeaponTraitPaths;
            }

            set
            {
                _WeaponTraitPaths = value;
                Stance = null;
            }
        }

        [Category("Weapon Stance")]
        [Description("Paths under Life Sim/Weapons of base weapons that are ones of the stance whatever their traits, separated by |.")]
        [DefaultValue("")]
        public string BaseWeaponPaths
        {
            get
            {
                return _BaseWeaponPaths;
            }

            set
            {
                _BaseWeaponPaths = value;
                Stance = null;
            }
        }

        [Category("Weapon Stance")]
        [Description("The only group the weapon can be from, such as Bow. Empty for any.")]
        [DefaultValue("")]
        public string WeaponGroup
        {
            get
            {
                return _WeaponGroup;
            }

            set
            {
                _WeaponGroup = value;
                Stance = null;
            }
        }

        [Category("Weapon Stance")]
        [Description("Require the character to remain unarmored while in this stance.")]
        [DefaultValue(false)]
        public bool RequiresUnarmored
        {
            get
            {
                return _RequiresUnarmored;
            }

            set
            {
                _RequiresUnarmored = value;
                Stance = null;
            }
        }

        [Category("Weapon Stance")]
        [Description("Allow only Strikes with such a weapon while the stance is active, which ends without one in hand.")]
        [DefaultValue(false)]
        public bool RestrictsStrikes
        {
            get
            {
                return _RestrictsStrikes;
            }

            set
            {
                _RestrictsStrikes = value;
                Stance = null;
            }
        }

        #endregion
    }
}
