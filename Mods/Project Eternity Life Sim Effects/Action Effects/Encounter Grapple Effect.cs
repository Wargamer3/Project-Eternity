using System;
using System.ComponentModel;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal static class AthleticsManeuverRules
    {
        internal static bool IsWithinSizeLimit(PlayerCharacter Character, PlayerCharacter Target)
        {
            return Convert.ToInt32(Target.CreatureSize.GetSize()) - Convert.ToInt32(Character.CreatureSize.GetSize()) <= Character.Combat.AthleticsManeuverSizeLimit;
        }

        internal static bool HasFreeHand(Skirmish Fight, PlayerCharacter Character)
        {
            return CountFreeHands(Fight, Character) > 0;
        }

        internal static int CountFreeHands(Skirmish Fight, PlayerCharacter Character)
        {
            int FreeHands = Character.Combat.GetFreeHandCount();
            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                if (Combatant.Combat.IsHeldByHand(Character))
                {
                    FreeHands--;
                }
            }
            return Math.Max(0, FreeHands);
        }

        internal static int GetAthleticsModifier(PlayerCharacter Character, Weapon ManeuverWeapon)
        {
            int Penalty = Math.Max(Character.Combat.CircumstancePenalty("Athletics"), Character.Combat.GetWeaponGripPenalty(ManeuverWeapon));
            return Character.Combat.GetAthleticsModifier() - Penalty;
        }

        internal static int GetMultipleAttackPenalty(PlayerCharacter Character, Weapon Weapon)
        {
            int Previous = Character.Combat.ManeuverAttackCount;
            int Penalty = PracticeMath.MapPenalty(Previous);
            if (Weapon == null || Weapon.ListTraits == null)
            {
                return Penalty;
            }
            StrikeRoll Roll = new StrikeRoll { Who = Character, Weapon = Weapon, StrikesAlreadyMade = Previous, UntypedPenalty = Penalty };
            LifeSimCombatOperations.RunTraits(Weapon.ListTraits, Roll);
            return Roll.UntypedPenalty;
        }

        internal static StrikeDegree GetGrappleDegree(PlayerCharacter Character, PlayerCharacter Target, Weapon GripWeapon, int Natural, int AttackPenalty)
        {
            int DefensePenalty = Math.Max(Target.Combat.StatusPenalty("Fortitude"), Target.Combat.StatusPenalty("Save"));
            DefensePenalty += Math.Max(Target.Combat.CircumstancePenalty("Fortitude"), Target.Combat.CircumstancePenalty("Save"));
            int DC = 10 + Target.Combat.Fortitude - DefensePenalty;
            return PracticeMath.Degree(Natural, GetAthleticsModifier(Character, GripWeapon) + Character.Combat.GetStanceGrappleBonus(), AttackPenalty, DC);
        }

        internal static void ApplyGrappleFailure(PlayerCharacter Character, PlayerCharacter Target, StrikeDegree Degree)
        {
            Target.Combat.ReleaseGrapple(Character);
            if (Degree == StrikeDegree.CriticalFailure)
            {
                Character.Combat.Prone = true;
            }
        }
    }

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
                : base(true)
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
                return AthleticsManeuverRules.HasFreeHand(Fight, Character) && CombatFrame.Distance(Character, Target) <= GetHandReach(Character);
            }

            public override void Apply(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target, int Natural)
            {
                Weapon GripWeapon = GetGrappleWeapon(Character, Target);
                int Penalty = AthleticsManeuverRules.GetMultipleAttackPenalty(Character, GripWeapon);
                StrikeDegree Degree = AthleticsManeuverRules.GetGrappleDegree(Character, Target, GripWeapon, Natural, Penalty);
                Character.Combat.StrikesThisTurn++;
                if (Degree == StrikeDegree.CriticalSuccess || Degree == StrikeDegree.Success)
                {
                    float Reach = GetHandReach(Character);
                    if (GripWeapon != null)
                    {
                        Reach = GetWeaponReach(Character, GripWeapon);
                    }
                    Target.Combat.HoldWithGrapple(Character, Degree == StrikeDegree.CriticalSuccess, Reach, GripWeapon == null);
                    if (SuccessDamageMode != SuccessDamageModes.None)
                    {
                        LifeSimCombatOperations.ApplyDamage(Target, "Bludgeoning", Math.Max(0, Character.STR), SuccessDamageMode == SuccessDamageModes.Nonlethal);
                    }
                }
                else
                {
                    AthleticsManeuverRules.ApplyGrappleFailure(Character, Target, Degree);
                }
                Fight.Report(new CombatLogLine().AddCombatant(Character).AddText(" used ").AddAction("Grapple").AddText(" on ").AddCombatant(Target).AddText(": ").AddDegree(Degree).AddText("."));
            }

            private Weapon GetGrappleWeapon(PlayerCharacter Character, PlayerCharacter Target)
            {
                foreach (Weapon StanceAttack in Character.Combat.GetStanceWeapons())
                {
                    if (CanGrappleUsing(Character, Target, StanceAttack))
                    {
                        return StanceAttack;
                    }
                }

                Weapon HeldWeapon = Character.Combat.CurrentWeapon();
                if (CanGrappleUsing(Character, Target, HeldWeapon))
                {
                    return HeldWeapon;
                }
                Weapon OtherWeapon = Character.Combat.OtherWeapon;
                if (CanGrappleUsing(Character, Target, OtherWeapon))
                {
                    return OtherWeapon;
                }
                return null;
            }

            private bool CanGrappleUsing(PlayerCharacter Character, PlayerCharacter Target, Weapon Weapon)
            {
                if (Weapon == null || Weapon.WeaponType != Weapon.WeaponTypes.Melee
                    || !Weapon.HasTraitAsset(WeaponTraitPath) || CombatFrame.Distance(Character, Target) > GetWeaponReach(Character, Weapon))
                {
                    return false;
                }
                Weapon.EnsureTraits();
                return true;
            }

            private static float GetHandReach(PlayerCharacter Character)
            {
                return PracticeMath.ToUnits(5f + Character.Combat.ReachBonusFeet);
            }

            private static float GetWeaponReach(PlayerCharacter Character, Weapon Weapon)
            {
                return PracticeMath.WeaponReach(Weapon) + PracticeMath.ToUnits(Character.Combat.ReachBonusFeet);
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
