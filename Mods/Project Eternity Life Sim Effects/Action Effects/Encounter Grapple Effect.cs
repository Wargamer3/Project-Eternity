using System;
using System.ComponentModel;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class EncounterGrappleEffect : ActionEffect
    {
        public enum SuccessDamageModes { None, Lethal, Nonlethal }

        private string _WeaponTraitPath = "";
        private SuccessDamageModes _SuccessDamageMode;

        public EncounterGrappleEffect()
            : base("Encounter Grapple")
        {
        }

        private EncounterManeuver CreateManeuver()
        {
            return new GrappleRules(_WeaponTraitPath, _SuccessDamageMode);
        }

        /// <summary>
        /// A basic action can be used as part of an activity, so the encounter says what it costs now.
        /// </summary>
        public override bool CanActivate(CharacterCapability Capability)
        {
            PlayerCharacter ManeuverUser = Params.Owner;
            OverworldEncounter Encounter = ManeuverUser.Combat.CombatEncounter;

            return Encounter != null && ManeuverUser.Combat.ActionsLeft >= Encounter.GetActionCost(ManeuverUser, Capability) && CreateManeuver().CanUse(ManeuverUser);
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            PlayerCharacter ManeuverUser = Params.Owner;
            OverworldEncounter Encounter = ManeuverUser.Combat.CombatEncounter;

            Params.User.ActionHolder.AddToPanelListAndSelect(new ActionPanelOverworldEncounterManeuver(Params.User, Params.RootMapContainer, Params.User.ActionHolder,
                Encounter, ManeuverUser, Capability, CreateManeuver(), Encounter.GetActionCost(ManeuverUser, Capability)));
        }

        public override void ActivateAutomatedAction()
        {
            CharacterCapability Capability = Params.ActivationContext.ActivatedAction;

            EncounterManeuverAI.QueueAIManeuver(Params, CreateManeuver(), Params.Owner.Combat.CombatEncounter.GetActionCost(Params.Owner, Capability));
        }

        public override bool PreviewForAI()
        {
            return EncounterManeuverAI.PreviewAIManeuver(Params, CreateManeuver());
        }

        public override void OnEquip()
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_WeaponTraitPath);
            BW.Write(Convert.ToByte(_SuccessDamageMode));
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new EncounterGrappleEffect { _WeaponTraitPath = BR.ReadString(), _SuccessDamageMode = (SuccessDamageModes)BR.ReadByte() };
        }

        private sealed class GrappleRules : EncounterManeuver
        {
            private readonly string WeaponTraitPath;
            private readonly SuccessDamageModes SuccessDamageMode;

            internal GrappleRules(string WeaponTraitPath, SuccessDamageModes SuccessDamageMode)
                : base(true, false, false, false, ManeuverMotion.Grapple)
            {
                this.WeaponTraitPath = WeaponTraitPath;
                this.SuccessDamageMode = SuccessDamageMode;
            }

            public override bool CanUse(PlayerCharacter Character)
            {
                return !Character.Combat.IsRestrained();
            }

            public override bool CanTarget(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target)
            {
                if (!AthleticsManeuverRules.IsWithinSizeLimit(Character, Target))
                {
                    return false;
                }
                if (Target.Combat.IsHeldBy(Character) || GetGrappleWeapon(Character, Target) != null)
                {
                    return true;
                }
                return AthleticsManeuverRules.HasFreeHand(Fight, Character) && CombatFrame.Distance(Character, Target) <= OverworldEncounter.GetMeleeReachUnits(Character, Target, null);
            }

            public override void Apply(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target, int Natural)
            {
                Weapon GripWeapon = GetGrappleWeapon(Character, Target);
                int Penalty = AthleticsManeuverRules.GetMultipleAttackPenalty(Character, GripWeapon);
                StrikeDegree Degree = AthleticsManeuverRules.Grapple(Character, Target, GripWeapon, Natural, Penalty);
                Character.Combat.StrikesThisTurn++;
                if ((Degree == StrikeDegree.CriticalSuccess || Degree == StrikeDegree.Success) && SuccessDamageMode != SuccessDamageModes.None)
                {
                    LifeSimCombatOperations.ApplyDamage(Target, "Bludgeoning", Math.Max(0, Character.STR), SuccessDamageMode == SuccessDamageModes.Nonlethal);
                }
                Fight.Report(new CombatLogLine().AddCombatant(Character).AddText(" used ").AddAction("Grapple").AddText(" on ").AddCombatant(Target).AddText(": ").AddDegree(Degree).AddText("."));
                AthleticsManeuverRules.OfferGrapple(Fight, Character, Target, GripWeapon, Degree);
            }

            private Weapon GetGrappleWeapon(PlayerCharacter Character, PlayerCharacter Target)
            {
                foreach (Weapon GrapplingAttack in AthleticsManeuverRules.GetManeuverWeapons(Character))
                {
                    if (CanGrappleUsing(Character, Target, GrapplingAttack))
                    {
                        return GrapplingAttack;
                    }
                }

                return null;
            }

            private bool CanGrappleUsing(PlayerCharacter Character, PlayerCharacter Target, Weapon Weapon)
            {
                if (Weapon.WeaponType != Weapon.WeaponTypes.Melee || !Weapon.HasTraitAsset(WeaponTraitPath)
                    || CombatFrame.Distance(Character, Target) > OverworldEncounter.GetMeleeReachUnits(Character, Target, Weapon))
                {
                    return false;
                }
                Weapon.EnsureTraits();
                return true;
            }
        }

        #region Properties

        [Category("Grapple")]
        [Description("Trait asset path that lets a melee weapon be used to Grapple.")]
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

        [Category("Grapple")]
        [Description("Whether a successful Grapple deals lethal or nonlethal Strength damage.")]
        [DefaultValue(SuccessDamageModes.None)]
        public SuccessDamageModes SuccessDamageMode
        {
            get
            {
                return _SuccessDamageMode;
            }
            set
            {
                _SuccessDamageMode = value;
            }
        }

        #endregion
    }
}
