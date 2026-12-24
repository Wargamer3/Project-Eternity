using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A stance that lasts while its user holds what it needs. What it gives comes from the skills of a feat, which act while the character is in it.
    public sealed class WeaponStanceEffect : ActionEffect
    {
        // The Strike the AI enters the stance before. A shot is a Strike with a ranged weapon, a throw one that throws the weapon in hand.
        public enum AIEntries : byte { Never, BeforeMeleeStrike, BeforeShot, BeforeThrow }

        private WeaponGrip.HeldWeapons _NeededWeapons = WeaponGrip.HeldWeapons.Any;
        private bool _EndsOnMove = false;
        private AIEntries _AIEntry = AIEntries.Never;
        private WeaponStance Stance;

        public WeaponStanceEffect()
            : base("Weapon Stance")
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

        /// <summary>
        /// The stance helps when the next Strike of the owner on the target is of the kind it is for.
        /// </summary>
        public override bool PreviewForAI()
        {
            PlayerCharacter StanceUser = Params.Owner;
            Weapon StrikeWeapon = OverworldEncounter.GetEncounterStrikeWeapon(StanceUser);
            if (StrikeWeapon == null || StanceUser.Combat.IsInStance(Params.ActivationContext.ActivatedAction.RelativePath))
            {
                return true;
            }

            bool IsThrow = WeaponThrow.IsThrow(StanceUser, StrikeWeapon, new StrikeChoice());
            switch (_AIEntry)
            {
                case AIEntries.BeforeMeleeStrike:
                    Params.AIActionPreview.HelpsStrikes = !IsThrow && StrikeWeapon.WeaponType == Weapon.WeaponTypes.Melee;
                    break;

                case AIEntries.BeforeShot:
                    Params.AIActionPreview.HelpsStrikes = !IsThrow && StrikeWeapon.WeaponType == Weapon.WeaponTypes.Range;
                    break;

                case AIEntries.BeforeThrow:
                    Params.AIActionPreview.HelpsStrikes = IsThrow;
                    break;
            }

            return true;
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
                Stance = new WeaponStance(_NeededWeapons, _EndsOnMove);
            }

            Params.Owner.Combat.AddKnownStance(Params.ActivationContext.ActivatedAction, Stance);
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write((byte)_NeededWeapons);
            BW.Write(_EndsOnMove);
            BW.Write((byte)_AIEntry);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            WeaponStanceEffect LoadedEffect = new WeaponStanceEffect();
            LoadedEffect._NeededWeapons = (WeaponGrip.HeldWeapons)BR.ReadByte();
            LoadedEffect._EndsOnMove = BR.ReadBoolean();
            LoadedEffect._AIEntry = (AIEntries)BR.ReadByte();
            return LoadedEffect;
        }

        private sealed class WeaponStance : CombatStance
        {
            private readonly WeaponGrip.HeldWeapons NeededWeapons;

            public WeaponStance(WeaponGrip.HeldWeapons NeededWeapons, bool EndsOnMove)
                : base(null, false, 0, null, null, EndsOnMove)
            {
                this.NeededWeapons = NeededWeapons;
            }

            public override bool CanMaintain(PlayerCharacter Character)
            {
                return WeaponGrip.HoldsForStance(Character, NeededWeapons);
            }
        }

        #region Properties

        [Category("Weapon Stance")]
        [Description("What the character must hold to enter the stance and to stay in it.")]
        [DefaultValue(WeaponGrip.HeldWeapons.Any)]
        public WeaponGrip.HeldWeapons NeededWeapons
        {
            get
            {
                return _NeededWeapons;
            }

            set
            {
                _NeededWeapons = value;
                Stance = null;
            }
        }

        [Category("Weapon Stance")]
        [Description("The stance ends as soon as the character is somewhere else.")]
        [DefaultValue(false)]
        public bool EndsOnMove
        {
            get
            {
                return _EndsOnMove;
            }

            set
            {
                _EndsOnMove = value;
                Stance = null;
            }
        }

        [Category("AI")]
        [Description("The Strike the AI enters the stance before, when an action is left for it.")]
        [DefaultValue(AIEntries.Never)]
        public AIEntries AIEntry
        {
            get
            {
                return _AIEntry;
            }

            set
            {
                _AIEntry = value;
            }
        }

        #endregion
    }
}
