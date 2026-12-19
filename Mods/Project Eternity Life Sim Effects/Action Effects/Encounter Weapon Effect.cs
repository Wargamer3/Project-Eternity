using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class EncounterWeaponEffect : ActionEffect
    {
        public enum WeaponActions { Disarm, AdjustGrip, PickUp }

        private WeaponActions _WeaponAction;
        private string _AthleticsProficiency = "";
        private string _DisarmTraitPath = "";

        public EncounterWeaponEffect()
            : base("Encounter Weapon")
        {
        }

        private EncounterWeaponAction CreateWeaponActionRules()
        {
            switch (_WeaponAction)
            {
                case WeaponActions.Disarm:
                    return new DisarmRules(_AthleticsProficiency, _DisarmTraitPath);

                case WeaponActions.AdjustGrip:
                    return new AdjustGripRules();

                default:
                    return new PickUpRules();
            }
        }

        public override bool CanActivate(CharacterCapability Capability)
        {
            PlayerCharacter WeaponUser = Params.Owner;
            OverworldEncounter Encounter = WeaponUser.Combat.CombatEncounter;

            return Encounter != null && Encounter.GetWeaponActionTargets(WeaponUser, Capability, CreateWeaponActionRules()).Count > 0;
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            Params.User.ActionHolder.AddToPanelListAndSelect(new ActionPanelOverworldEncounterWeapon(Params.User, Params.RootMapContainer, Params.User.ActionHolder,
                Params.Owner.Combat.CombatEncounter, Params.Owner, Capability, CreateWeaponActionRules()));
        }

        /// <summary>
        /// An action on the weapons other combatants hold counts the target of the activation context as a hostile target when it can take one of them.
        /// The outcome stays unknown for an action on the owner's own weapons or on the ground: the target does not choose the weapon.
        /// </summary>
        public override bool PreviewForAI()
        {
            PlayerCharacter WeaponUser = Params.Owner;
            OverworldEncounter Encounter = WeaponUser.Combat.CombatEncounter;
            PlayerCharacter Target = Params.ActivationContext.Target;
            EncounterWeaponAction ActionRules = CreateWeaponActionRules();
            if (ActionRules.Target != EncounterWeaponAction.Targets.Held || !Encounter.Fight.Relations.IsHostile(WeaponUser, Target))
            {
                return false;
            }

            if (GetAIWeaponTarget(Encounter, WeaponUser, Params.ActivationContext.ActivatedAction, ActionRules, Target) != null && Params.AIActionPreview.ExpectedHostileTargetCount < 1)
            {
                Params.AIActionPreview.ExpectedHostileTargetCount = 1;
            }

            return true;
        }

        public override void ActivateAutomatedAction()
        {
            PlayerCharacter WeaponUser = Params.Owner;
            OverworldEncounter Encounter = WeaponUser.Combat.CombatEncounter;
            CharacterCapability Capability = Params.ActivationContext.ActivatedAction;
            EncounterWeaponAction ActionRules = CreateWeaponActionRules();
            EncounterWeaponTarget Selection = GetAIWeaponTarget(Encounter, WeaponUser, Capability, ActionRules, Params.ActivationContext.Target);
            if (Selection != null)
            {
                WeaponUser.Orders.ListCurrentAIObjectiveStep.Add(new CombatWeaponActionStep(WeaponUser, Encounter, Capability, ActionRules, Selection));
            }
        }

        /// <summary>
        /// A weapon the target holds for an action on held weapons, or else the first weapon the action can take, or null.
        /// </summary>
        private static EncounterWeaponTarget GetAIWeaponTarget(OverworldEncounter Encounter, PlayerCharacter WeaponUser, CharacterCapability Capability,
            EncounterWeaponAction ActionRules, PlayerCharacter Target)
        {
            List<EncounterWeaponTarget> ListWeaponTarget = Encounter.GetWeaponActionTargets(WeaponUser, Capability, ActionRules);
            if (ActionRules.Target != EncounterWeaponAction.Targets.Held)
            {
                if (ListWeaponTarget.Count == 0)
                {
                    return null;
                }

                return ListWeaponTarget[0];
            }

            foreach (EncounterWeaponTarget HeldWeaponTarget in ListWeaponTarget)
            {
                if (HeldWeaponTarget.Holder == Target)
                {
                    return HeldWeaponTarget;
                }
            }

            return null;
        }

        public override void OnEquip()
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(Convert.ToByte(_WeaponAction));
            BW.Write(_AthleticsProficiency);
            BW.Write(_DisarmTraitPath);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new EncounterWeaponEffect { _WeaponAction = (WeaponActions)BR.ReadByte(), _AthleticsProficiency = BR.ReadString(), _DisarmTraitPath = BR.ReadString() };
        }

        private sealed class DisarmRules : EncounterWeaponAction
        {
            private readonly string AthleticsProficiency;
            private readonly string DisarmTraitPath;

            public DisarmRules(string AthleticsProficiency, string DisarmTraitPath)
                : base(Targets.Held)
            {
                this.AthleticsProficiency = AthleticsProficiency;
                this.DisarmTraitPath = DisarmTraitPath;
            }

            public override bool CanUse(Skirmish Fight, PlayerCharacter Character)
            {
                return !Character.Combat.IsRestrained() && Character.DicProficiencyLevelByName.TryGetValue(AthleticsProficiency, out ProficiencyLink Training)
                    && Training.ProficiencyRank >= Proficiency.ProficiencyRanks.Trained;
            }

            public override bool CanSelect(Skirmish Fight, PlayerCharacter Character, EncounterWeaponTarget Selection)
            {
                PlayerCharacter Target = Selection.Holder;
                if (!AthleticsManeuverRules.IsWithinSizeLimit(Character, Target))
                {
                    return false;
                }
                return GetDisarmWeapon(Character, Target) != null || (AthleticsManeuverRules.HasFreeHand(Fight, Character)
                    && CombatFrame.Distance(Character, Target) <= PracticeMath.ToUnits(5f + Character.Combat.ReachBonusFeet));
            }

            public override void Apply(OverworldEncounter Encounter, PlayerCharacter Character, EncounterWeaponTarget Selection)
            {
                PlayerCharacter Target = Selection.Holder;
                Weapon DisarmWeapon = GetDisarmWeapon(Character, Target);
                int Bonus = AthleticsManeuverRules.GetAthleticsModifier(Character, DisarmWeapon) + Target.Combat.GetWeaponGripPenalty(Selection.Weapon);
                int Penalty = AthleticsManeuverRules.GetMultipleAttackPenalty(Character, DisarmWeapon);
                int DefensePenalty = Math.Max(Target.Combat.StatusPenalty("Reflex"), Target.Combat.StatusPenalty("Save"));
                DefensePenalty += Math.Max(Target.Combat.CircumstancePenalty("Reflex"), Target.Combat.CircumstancePenalty("Save"));
                StrikeDegree Degree = PracticeMath.Degree(RandomHelper.Next(20) + 1, Bonus, Penalty, 10 + Target.Combat.Reflex - DefensePenalty);
                Character.Combat.StrikesThisTurn++;
                Encounter.Fight.Report(new CombatLogLine().AddCombatant(Character).AddText(" used ").AddAction("Disarm").AddText(" on ").AddCombatant(Target).AddText("'s ").AddAction(Selection.Weapon.Name).AddText(": ").AddDegree(Degree).AddText("."));
                if (Degree == StrikeDegree.CriticalSuccess)
                {
                    if (Encounter.DropHeldWeapon(Target, Selection.Weapon))
                    {
                        Encounter.Fight.ReportOutcome(new CombatLogLine().AddCombatant(Target).AddText(" drops ").AddAction(Selection.Weapon.Name).AddText("."));
                    }
                }
                else if (Degree == StrikeDegree.Success)
                {
                    Target.Combat.RaiseWeaponGripPenalty(Selection.Weapon, 2);
                }
                else if (Degree == StrikeDegree.CriticalFailure)
                {
                    Character.Combat.TakeCondition(new RollCondition
                    {
                        Name = "Off-guard",
                        Flag = "Off-guard",
                        Circumstance = "AC",
                        CircumstanceValue = 2,
                        Clock = "Source",
                    }, Character);
                }
            }

            private Weapon GetDisarmWeapon(PlayerCharacter Character, PlayerCharacter Target)
            {
                Weapon Equipped = Character.Combat.Weapon;
                if (CanDisarmWith(Character, Target, Equipped))
                {
                    return Equipped;
                }
                Weapon Offhand = Character.Combat.OtherWeapon;
                if (CanDisarmWith(Character, Target, Offhand))
                {
                    return Offhand;
                }
                return null;
            }

            private bool CanDisarmWith(PlayerCharacter Character, PlayerCharacter Target, Weapon Attack)
            {
                return Attack != null && Attack.WeaponType == Weapon.WeaponTypes.Melee && Attack.HasTraitAsset(DisarmTraitPath)
                    && CombatFrame.Distance(Character, Target) <= PracticeMath.WeaponReach(Attack) + PracticeMath.ToUnits(Character.Combat.ReachBonusFeet);
            }
        }

        private sealed class AdjustGripRules : EncounterWeaponAction
        {
            public AdjustGripRules()
                : base(Targets.Own)
            {
            }

            public override bool CanUse(Skirmish Fight, PlayerCharacter Character)
            {
                return !Character.Combat.IsRestrained();
            }

            public override bool CanSelect(Skirmish Fight, PlayerCharacter Character, EncounterWeaponTarget Selection)
            {
                return Character.Combat.GetWeaponGripPenalty(Selection.Weapon) > 0;
            }

            public override void Apply(OverworldEncounter Encounter, PlayerCharacter Character, EncounterWeaponTarget Selection)
            {
                Character.Combat.ClearWeaponGripPenalty(Selection.Weapon);
                Encounter.Fight.Report(new CombatLogLine().AddCombatant(Character).AddText(" adjusts their grip on ").AddAction(Selection.Weapon.Name).AddText("."));
            }
        }

        private sealed class PickUpRules : EncounterWeaponAction
        {
            public PickUpRules()
                : base(Targets.Ground)
            {
            }

            public override bool CanUse(Skirmish Fight, PlayerCharacter Character)
            {
                return !Character.Combat.IsRestrained();
            }

            public override bool CanSelect(Skirmish Fight, PlayerCharacter Character, EncounterWeaponTarget Selection)
            {
                int Hands = 1;
                if (Selection.Weapon.HandType == Weapon.HandTypes.TwoHands)
                {
                    Hands = 2;
                }
                return AthleticsManeuverRules.CountFreeHands(Fight, Character) >= Hands
                    && Vector3.Distance(Character.Position, CombatFrame.PointForCreature(Character, Selection.Drop.Position, Selection.DropChunk)) <= PracticeMath.ToUnits(5f + Character.Combat.ReachBonusFeet);
            }

            public override void Apply(OverworldEncounter Encounter, PlayerCharacter Character, EncounterWeaponTarget Selection)
            {
                if (Encounter.PickUpDroppedWeapon(Character, Selection))
                {
                    Encounter.Fight.Report(new CombatLogLine().AddCombatant(Character).AddText(" picks up ").AddAction(Selection.Weapon.Name).AddText("."));
                }
            }
        }

        #region Properties

        [Category("Weapon Action")]
        [Description("Whether this capability Disarms, restores a weakened grip, or picks up a dropped weapon.")]
        [DefaultValue(WeaponActions.Disarm)]
        public WeaponActions WeaponAction
        {
            get
            {
                return _WeaponAction;
            }
            set
            {
                _WeaponAction = value;
            }
        }

        [Category("Weapon Action")]
        [Description("Name of the proficiency required at Trained rank to use Disarm.")]
        [DefaultValue("")]
        public string AthleticsProficiency
        {
            get
            {
                return _AthleticsProficiency;
            }
            set
            {
                _AthleticsProficiency = value;
            }
        }

        [Category("Weapon Action")]
        [Description("Trait path that allows a melee weapon to Disarm using its reach without a free hand.")]
        [DefaultValue("")]
        public string DisarmTraitPath
        {
            get
            {
                return _DisarmTraitPath;
            }
            set
            {
                _DisarmTraitPath = value;
            }
        }

        #endregion
    }
}
