using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class ReturningThrowStanceEffect : ActionEffect
    {
        private string _RequiredWeaponTrait = "";
        private string _RequiredAttackTrait = "";
        private int _MinimumRangeFeet = 10;
        private ThrowRules Stance;

        public ReturningThrowStanceEffect()
            : base("Returning Throw Stance")
        {
        }

        private ThrowRules GetThrowRules()
        {
            if (Stance == null)
            {
                Stance = new ThrowRules(_RequiredWeaponTrait, _RequiredAttackTrait, _MinimumRangeFeet);
            }

            return Stance;
        }

        /// <summary>
        /// Outside the stance the capability enters it; inside the stance it throws a weapon.
        /// </summary>
        public override bool CanActivate(CharacterCapability Capability)
        {
            PlayerCharacter StanceUser = Params.Owner;
            OverworldEncounter Encounter = StanceUser.Combat.CombatEncounter;
            if (Encounter == null)
            {
                return false;
            }

            return OverworldEncounter.CanEnterStance(StanceUser, Capability) || Encounter.GetThrownStrikeWeapons(StanceUser, Capability, GetThrowRules()).Count > 0;
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            PlayerCharacter StanceUser = Params.Owner;
            OverworldEncounter Encounter = StanceUser.Combat.CombatEncounter;
            if (Encounter == null)
            {
                return;
            }

            ThrowRules ThrowStance = GetThrowRules();
            List<Weapon> ListThrownWeapon = Encounter.GetThrownStrikeWeapons(StanceUser, Capability, ThrowStance);
            if (ListThrownWeapon.Count == 0)
            {
                Encounter.UseStance(StanceUser, Capability);
                return;
            }

            List<ActionPanel> ListThrowChoice = new List<ActionPanel>();
            foreach (Weapon ThrownWeapon in ListThrownWeapon)
            {
                ListThrowChoice.Add(new ActionPanelOverworldEncounterThrownStrike(Params.User, Params.RootMapContainer, Params.User.ActionHolder, Encounter, StanceUser,
                    Capability, ThrowStance, ThrownWeapon));
            }

            Params.User.ActionHolder.AddToPanelListAndSelect(new ActionPanelOverworldEncounterChoice(Params.User, Params.RootMapContainer, Params.User.ActionHolder,
                Encounter, StanceUser, Capability.Name + "    Choose a weapon to throw", ListThrowChoice));
        }

        /// <summary>
        /// Expects the weapon the owner throws at the target of the activation context: in the stance a weapon it can throw now,
        /// outside the stance a weapon in hand it could throw once in the stance.
        /// </summary>
        public override bool PreviewForAI()
        {
            PlayerCharacter StanceUser = Params.Owner;
            OverworldEncounter Encounter = StanceUser.Combat.CombatEncounter;
            CharacterCapability Capability = Params.ActivationContext.ActivatedAction;
            PlayerCharacter Target = Params.ActivationContext.Target;
            if (!StanceUser.Combat.IsInStance(Capability.RelativePath))
            {
                Params.AIActionPreview.ExpectedThrownWeapon = GetAIThrowAfterStance(StanceUser, Target);
                return true;
            }

            ThrowRules ThrowStance = GetThrowRules();
            bool KeepsHeldWeapon = HasAIMeleeStrike(StanceUser);
            foreach (Weapon ThrownWeapon in Encounter.GetThrownStrikeWeapons(StanceUser, Capability, ThrowStance))
            {
                if (KeepsHeldWeapon && StanceUser.Combat.IsHoldingWeapon(ThrownWeapon))
                {
                    continue;
                }

                if (Encounter.GetThrownStrikeTargets(StanceUser, Capability, ThrowStance, ThrownWeapon).Contains(Target))
                {
                    Params.AIActionPreview.ExpectedThrownWeapon = ThrownWeapon;
                    return true;
                }
            }

            return true;
        }

        /// <summary>
        /// A weapon in hand stays there while the owner has a melee Strike on the nearest hostile.
        /// </summary>
        private static bool HasAIMeleeStrike(PlayerCharacter StanceUser)
        {
            OverworldEncounter Encounter = StanceUser.Combat.CombatEncounter;
            Weapon StrikeWeapon = OverworldEncounter.GetEncounterStrikeWeapon(StanceUser);

            return Encounter.IsStrikeTarget(StanceUser, Encounter.Fight.NearestHostile(StanceUser), StrikeWeapon) && StrikeWeapon.WeaponType == Weapon.WeaponTypes.Melee;
        }

        /// <summary>
        /// The weapon in hand the owner could throw at the target once in the stance, or null.
        /// </summary>
        private Weapon GetAIThrowAfterStance(PlayerCharacter StanceUser, PlayerCharacter Target)
        {
            if (StanceUser.Combat.IsRestrained())
            {
                return null;
            }

            if (CanAIThrowHeldWeapon(StanceUser, Target, StanceUser.Combat.Weapon))
            {
                return StanceUser.Combat.Weapon;
            }

            if (CanAIThrowHeldWeapon(StanceUser, Target, StanceUser.Combat.OtherWeapon))
            {
                return StanceUser.Combat.OtherWeapon;
            }

            return null;
        }

        private bool CanAIThrowHeldWeapon(PlayerCharacter StanceUser, PlayerCharacter Target, Weapon HeldWeapon)
        {
            if (!StanceUser.Combat.IsHoldingWeapon(HeldWeapon))
            {
                return false;
            }

            float RangeFeet = GetThrowRules().GetReturningThrowRangeFeet(HeldWeapon);

            return RangeFeet > 0f && StanceUser.Combat.CombatEncounter.CanTargetWithThrownStrike(new EncounterWeaponFlight(StanceUser, HeldWeapon, RangeFeet, true), Target);
        }

        /// <summary>
        /// With a weapon in the activation context the owner throws it at the target; without one the owner enters the stance.
        /// </summary>
        public override void ActivateAutomatedAction()
        {
            PlayerCharacter StanceUser = Params.Owner;
            OverworldEncounter Encounter = StanceUser.Combat.CombatEncounter;
            EffectActivationContext ActivationContext = Params.ActivationContext;
            if (ActivationContext.Weapon == null)
            {
                StanceUser.Orders.ListCurrentAIObjectiveStep.Add(new CombatStanceStep(StanceUser, Encounter, ActivationContext.ActivatedAction));
                return;
            }

            StanceUser.Orders.ListCurrentAIObjectiveStep.Add(new CombatThrownStrikeStep(StanceUser, Encounter, ActivationContext.ActivatedAction, GetThrowRules(),
                ActivationContext.Weapon, ActivationContext.Target));
        }

        /// <summary>
        /// The character knows the stance once it has the capability.
        /// </summary>
        public override void OnEquip()
        {
            Params.Owner.Combat.AddKnownStance(Params.ActivationContext.ActivatedAction, GetThrowRules());
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_RequiredWeaponTrait);
            BW.Write(_RequiredAttackTrait);
            BW.Write(_MinimumRangeFeet);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new ReturningThrowStanceEffect
            {
                _RequiredWeaponTrait = BR.ReadString(),
                _RequiredAttackTrait = BR.ReadString(),
                _MinimumRangeFeet = BR.ReadInt32()
            };
        }

        private sealed class ThrowRules : ReturningThrowStance
        {
            private readonly string RequiredWeaponTrait;
            private readonly string RequiredAttackTrait;
            private readonly int MinimumRangeFeet;

            public ThrowRules(string RequiredWeaponTrait, string RequiredAttackTrait, int MinimumRangeFeet)
            {
                this.RequiredWeaponTrait = RequiredWeaponTrait;
                this.RequiredAttackTrait = RequiredAttackTrait;
                this.MinimumRangeFeet = MinimumRangeFeet;
            }

            public override bool CanMaintain(PlayerCharacter Character)
            {
                return true;
            }

            public override float GetReturningThrowRangeFeet(Weapon ThrownWeapon)
            {
                if (ThrownWeapon.WeaponType != Weapon.WeaponTypes.Melee || ThrownWeapon.WeaponCategory == Weapon.WeaponCategories.Unarmed
                    || !ThrownWeapon.HasTraitAsset(RequiredWeaponTrait) || !ThrownWeapon.HasTraitAsset(RequiredAttackTrait))
                {
                    return 0f;
                }

                ThrownWeapon.EnsureTraits();
                return Math.Max(MinimumRangeFeet, ThrownWeapon.ThrownRangeFeet);
            }
        }

        #region Properties

        [Category("Throw")]
        [Description("First required weapon trait path relative to Life Sim/Traits, without the extension.")]
        [DefaultValue("")]
        public string RequiredWeaponTrait
        {
            get
            {
                return _RequiredWeaponTrait;
            }
            set
            {
                _RequiredWeaponTrait = value;
                Stance = null;
            }
        }

        [Category("Throw")]
        [Description("Second required weapon trait path relative to Life Sim/Traits, without the extension.")]
        [DefaultValue("")]
        public string RequiredAttackTrait
        {
            get
            {
                return _RequiredAttackTrait;
            }
            set
            {
                _RequiredAttackTrait = value;
                Stance = null;
            }
        }

        [Category("Throw")]
        [Description("Minimum thrown range increment granted by this stance, in feet.")]
        [DefaultValue(10)]
        public int MinimumRangeFeet
        {
            get
            {
                return _MinimumRangeFeet;
            }
            set
            {
                _MinimumRangeFeet = value;
                Stance = null;
            }
        }

        #endregion
    }
}
