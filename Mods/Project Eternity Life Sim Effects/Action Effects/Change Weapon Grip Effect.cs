using System;
using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character holds a weapon made for either grip in both hands, or lets go of it with one.
    public sealed class ChangeWeaponGripEffect : ActionEffect
    {
        public const string Name = "Change Weapon Grip";

        private Weapon.HandTypes _Grip = Weapon.HandTypes.TwoHands;

        public ChangeWeaponGripEffect()
            : base(Name)
        {
        }

        public override bool CanActivate(CharacterCapability Capability)
        {
            return EncounterWeaponMenu.HasChoice(Params, Capability, new GripRules(_Grip));
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            EncounterWeaponMenu.Open(Params, Capability, new GripRules(_Grip));
        }

        public override void ActivateAutomatedAction()
        {
            EncounterWeaponActionAI.QueueAIWeaponAction(Params, new GripRules(_Grip));
        }

        public override bool PreviewForAI()
        {
            PlayerCharacter WeaponUser = Params.Owner;
            PlayerCharacter Target = Params.ActivationContext.Target;
            OverworldEncounter Encounter = WeaponUser.Combat.CombatEncounter;
            if (!Encounter.Fight.Relations.IsHostile(WeaponUser, Target))
            {
                return true;
            }

            CharacterCapability Capability = Params.ActivationContext.ActivatedAction;
            EncounterWeaponTarget Selection = EncounterWeaponActionAI.GetAIWeaponTarget(Encounter, WeaponUser, Capability, new GripRules(_Grip), Target);
            if (Selection == null)
            {
                return true;
            }

            Weapon RegrippedWeapon = LifeSimCombatOperations.CopyWeapon(Selection.Weapon);
            RegrippedWeapon.HandType = _Grip;
            string StrikeType = StrikeChoiceAI.GetAIStrikeType(WeaponUser, Selection.Weapon, Target);
            int AddedDamage = StrikeValueAI.GetAIHitDamage(WeaponUser, Target, RegrippedWeapon, StrikeType) - StrikeValueAI.GetAIHitDamage(WeaponUser, Target, Selection.Weapon, StrikeType);
            int StrikesLeft = StrikeValueAI.CountAITurnStrikes(WeaponUser, Target, Selection.Weapon, WeaponUser.Combat.ActionsLeft - Capability.ActionCost);
            Params.AIActionPreview.ExpectedAddedStrikeDamage = Math.Max(Params.AIActionPreview.ExpectedAddedStrikeDamage, AddedDamage * StrikesLeft);
            return true;
        }

        public override void OnEquip()
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write((byte)_Grip);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new ChangeWeaponGripEffect { _Grip = (Weapon.HandTypes)BR.ReadByte() };
        }

        private sealed class GripRules : EncounterWeaponAction
        {
            private readonly Weapon.HandTypes Grip;

            public GripRules(Weapon.HandTypes Grip)
                : base(Targets.Own)
            {
                this.Grip = Grip;
            }

            public override bool CanUse(Skirmish Fight, PlayerCharacter Character)
            {
                return !Character.Combat.IsRestrained();
            }

            public override bool CanSelect(Skirmish Fight, PlayerCharacter Character, EncounterWeaponTarget Selection)
            {
                if (!Selection.Weapon.CanChangeGrip() || Selection.Weapon.HandType == Grip)
                {
                    return false;
                }

                return Grip == Weapon.HandTypes.OneHand || AthleticsManeuverRules.HasFreeHand(Fight, Character);
            }

            public override void Apply(OverworldEncounter Encounter, PlayerCharacter Character, EncounterWeaponTarget Selection)
            {
                WeaponGrip.ChangeGrip(Character, Selection.Weapon, Grip);
                CombatLogLine GripLine = new CombatLogLine().AddCombatant(Character);
                if (Grip == Weapon.HandTypes.TwoHands)
                {
                    GripLine.AddText(" holds ").AddAction(Selection.Weapon.Name).AddText(" in both hands.");
                }
                else
                {
                    GripLine.AddText(" lets go of ").AddAction(Selection.Weapon.Name).AddText(" with one hand.");
                }

                Encounter.Fight.Report(GripLine);
            }
        }

        #region Properties

        [Category("Weapon Action")]
        [Description("How the weapon is held once the action is taken.")]
        [DefaultValue(Weapon.HandTypes.TwoHands)]
        public Weapon.HandTypes Grip
        {
            get
            {
                return _Grip;
            }
            set
            {
                _Grip = value;
            }
        }

        #endregion
    }
}
