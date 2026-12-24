using System.Collections.Generic;
using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A stance in which a part of the melee weapon held in both hands strikes as a second weapon, as the haft of a spear.
    public sealed class SecondWeaponStanceEffect : ActionEffect
    {
        private string _SecondWeaponPath = "";
        private string _WeaponGroups = "";
        private string _SharedTraitPaths = "";
        private SecondWeaponStance Stance;

        public SecondWeaponStanceEffect()
            : base("Second Weapon Stance")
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
            if (_SecondWeaponPath.Length == 0)
            {
                return;
            }

            if (Stance == null)
            {
                Stance = new SecondWeaponStance(_SecondWeaponPath, _WeaponGroups, _SharedTraitPaths);
            }

            Params.Owner.Combat.AddKnownStance(Params.ActivationContext.ActivatedAction, Stance);
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_SecondWeaponPath);
            BW.Write(_WeaponGroups);
            BW.Write(_SharedTraitPaths);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            SecondWeaponStanceEffect LoadedEffect = new SecondWeaponStanceEffect();
            LoadedEffect._SecondWeaponPath = BR.ReadString();
            LoadedEffect._WeaponGroups = BR.ReadString();
            LoadedEffect._SharedTraitPaths = BR.ReadString();
            return LoadedEffect;
        }

        private sealed class SecondWeaponStance : CombatStance
        {
            private readonly string SecondWeaponPath;
            private readonly List<string> ListWeaponGroup;
            private readonly List<string> ListSharedTraitPath;
            // The weapon the second one is a part of. Null before the stance is first used.
            private Weapon WholeWeapon;
            private Weapon SecondWeapon;

            public SecondWeaponStance(string SecondWeaponPath, string WeaponGroups, string SharedTraitPaths)
                : base(null, false, 0, null)
            {
                this.SecondWeaponPath = SecondWeaponPath;
                ListWeaponGroup = new List<string>(WeaponGroups.Split('|'));
                ListSharedTraitPath = new List<string>(SharedTraitPaths.Split('|'));
            }

            public override bool CanMaintain(PlayerCharacter Character)
            {
                return GetStrikeWeapon(Character) != null;
            }

            public override Weapon GetStrikeWeapon(PlayerCharacter Character)
            {
                foreach (Weapon HeldWeapon in Character.Combat.GetHeldWeapons())
                {
                    if (HeldWeapon.WeaponType == Weapon.WeaponTypes.Melee && Character.Combat.CountHandsOn(HeldWeapon) == 2 && ListWeaponGroup.Contains(HeldWeapon.WeaponGroup.ToString()))
                    {
                        return HeldWeapon;
                    }
                }

                return null;
            }

            public override Weapon GetSecondWeapon(PlayerCharacter Character)
            {
                Weapon HeldWeapon = GetStrikeWeapon(Character);
                if (HeldWeapon == null)
                {
                    return null;
                }

                if (HeldWeapon != WholeWeapon)
                {
                    WholeWeapon = HeldWeapon;
                    SecondWeapon = CreateSecondWeapon(HeldWeapon);
                }

                return SecondWeapon;
            }

            // It has the runes of the whole weapon that the stance shares.
            private Weapon CreateSecondWeapon(Weapon HeldWeapon)
            {
                Weapon CreatedWeapon = new Weapon(SecondWeaponPath, null);
                CreatedWeapon.EnsureTraits();
                foreach (string SharedTraitPath in ListSharedTraitPath)
                {
                    if (HeldWeapon.HasTraitAsset(SharedTraitPath))
                    {
                        CreatedWeapon.AddTrait(SharedTraitPath);
                    }
                }

                return CreatedWeapon;
            }
        }

        #region Properties

        [Category("Second Weapon Stance")]
        [Description("Path under Life Sim/Weapons, without the extension, of the weapon a part of the one held strikes as.")]
        [DefaultValue("")]
        public string SecondWeaponPath
        {
            get
            {
                return _SecondWeaponPath;
            }

            set
            {
                _SecondWeaponPath = value;
                Stance = null;
            }
        }

        [Category("Second Weapon Stance")]
        [Description("The groups of the weapons the stance is for, separated by |, as Hammer|Polearm|Spear.")]
        [DefaultValue("")]
        public string WeaponGroups
        {
            get
            {
                return _WeaponGroups;
            }

            set
            {
                _WeaponGroups = value;
                Stance = null;
            }
        }

        [Category("Second Weapon Stance")]
        [Description("Paths under Life Sim/Traits, separated by |, of the traits the second weapon has when the one held does, as its fundamental runes.")]
        [DefaultValue("")]
        public string SharedTraitPaths
        {
            get
            {
                return _SharedTraitPaths;
            }

            set
            {
                _SharedTraitPaths = value;
                Stance = null;
            }
        }

        #endregion
    }
}
