using System;
using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character Strikes with the melee weapon that gives it this action, which stretches far beyond its reach for this Strike.
    public sealed class ExtendedWeaponStrikeEffect : ActionEffect
    {
        public const string Name = "Extended Weapon Strike";

        private int _ReachFeet = 60;

        public ExtendedWeaponStrikeEffect()
            : base(Name)
        {
        }

        // The weapon in hand that gives the capability. Null when the character doesn't hold one.
        private static Weapon GetExtendedWeapon(PlayerCharacter Striker, CharacterCapability Capability)
        {
            foreach (Weapon HeldWeapon in Striker.Combat.GetHeldWeapons())
            {
                HeldWeapon.EnsureTraits();
                if (HeldWeapon.WeaponType == Weapon.WeaponTypes.Melee && HeldWeapon.GivesCapability(Capability))
                {
                    return HeldWeapon;
                }
            }

            return null;
        }

        private ExtendedStrikeRules CreateManeuver(CharacterCapability Capability)
        {
            return new ExtendedStrikeRules(GetExtendedWeapon(Params.Owner, Capability), _ReachFeet);
        }

        public override bool CanActivate(CharacterCapability Capability)
        {
            PlayerCharacter Striker = Params.Owner;
            return Striker.Combat.CombatEncounter != null && Striker.Combat.ActionsLeft >= Capability.ActionCost && CreateManeuver(Capability).CanUse(Striker);
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            Params.User.ActionHolder.AddToPanelListAndSelect(new ActionPanelOverworldEncounterManeuver(Params.User, Params.RootMapContainer, Params.User.ActionHolder,
                Params.Owner.Combat.CombatEncounter, Params.Owner, Capability, CreateManeuver(Capability), Capability.ActionCost));
        }

        public override void ActivateAutomatedAction()
        {
            CharacterCapability Capability = Params.ActivationContext.ActivatedAction;
            EncounterManeuverAI.QueueAIManeuver(Params, CreateManeuver(Capability), Capability.ActionCost);
        }

        // The Strike is worth what it deals beyond the Strikes its actions would make once the character has walked to the target.
        public override bool PreviewForAI()
        {
            PlayerCharacter Striker = Params.Owner;
            PlayerCharacter Target = Params.ActivationContext.Target;
            CharacterCapability Capability = Params.ActivationContext.ActivatedAction;
            if (!CanActivate(Capability) || !Striker.Combat.CombatEncounter.IsManeuverTarget(Striker, Target, CreateManeuver(Capability)))
            {
                return true;
            }

            Weapon ExtendedWeapon = GetExtendedWeapon(Striker, Capability);
            int ActionsLeft = Striker.Combat.ActionsLeft;
            int StrikesBefore = StrikeValueAI.CountAITurnStrikes(Striker, Target, ExtendedWeapon, ActionsLeft);
            int StrikesAfter = StrikeValueAI.CountAITurnStrikes(Striker, Target, ExtendedWeapon, ActionsLeft - Capability.ActionCost);
            int HitDamage = StrikeValueAI.GetAIHitDamage(Striker, Target, ExtendedWeapon, StrikeChoiceAI.GetAIStrikeType(Striker, ExtendedWeapon, Target));
            Params.AIActionPreview.ExpectedAddedStrikeDamage = Math.Max(0, (1 + StrikesAfter - StrikesBefore) * HitDamage);
            return true;
        }

        public override void OnEquip()
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_ReachFeet);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new ExtendedWeaponStrikeEffect { _ReachFeet = BR.ReadInt32() };
        }

        private sealed class ExtendedStrikeRules : EncounterManeuver
        {
            private readonly Weapon ExtendedWeapon;
            private readonly int ReachFeet;

            public ExtendedStrikeRules(Weapon ExtendedWeapon, int ReachFeet)
                : base(true)
            {
                this.ExtendedWeapon = ExtendedWeapon;
                this.ReachFeet = ReachFeet;
            }

            public override bool CanUse(PlayerCharacter Character)
            {
                return ExtendedWeapon != null && !Character.Combat.IsRestrained() && Character.Combat.AllowsStrike(ExtendedWeapon);
            }

            public override bool CanTarget(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target)
            {
                return CombatFrame.Distance(Character, Target) <= OverworldEncounter.GetReachUnits(Character, Target, ReachFeet) && !Target.ActiveSpells.BarsAttacksOf(Character)
                    && Fight.HasLineOfEffect(Character, Target);
            }

            public override void Apply(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target, int Natural)
            {
                Fight.Strikes.StartExtendedStrike(Character, Target, ExtendedWeapon, Natural, string.Empty, ReachFeet);
            }
        }

        #region Properties

        [Category("Strike")]
        [Description("The reach of the weapon for this Strike, in feet.")]
        [DefaultValue(60)]
        public int ReachFeet
        {
            get
            {
                return _ReachFeet;
            }
            set
            {
                _ReachFeet = value;
            }
        }

        #endregion
    }
}
