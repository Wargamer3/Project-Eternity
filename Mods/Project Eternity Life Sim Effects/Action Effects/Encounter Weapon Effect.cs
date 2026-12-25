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
                    return new DisarmManeuver(_AthleticsProficiency, _DisarmTraitPath);

                case WeaponActions.AdjustGrip:
                    return new AdjustGripRules();

                default:
                    return new PickUpRules();
            }
        }

        public override bool CanActivate(CharacterCapability Capability)
        {
            return EncounterWeaponMenu.HasChoice(Params, Capability, CreateWeaponActionRules());
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            EncounterWeaponMenu.Open(Params, Capability, CreateWeaponActionRules());
        }

        /// <summary>
        /// An action on the weapons other combatants hold counts the target of the activation context as a hostile target when it can take one of them.
        /// A weapon on the ground is one the owner could Strike the target with once it has it. The outcome stays unknown for an action on the owner's own weapons.
        /// </summary>
        public override bool PreviewForAI()
        {
            PlayerCharacter WeaponUser = Params.Owner;
            OverworldEncounter Encounter = WeaponUser.Combat.CombatEncounter;
            PlayerCharacter Target = Params.ActivationContext.Target;
            EncounterWeaponAction ActionRules = CreateWeaponActionRules();
            if (_WeaponAction == WeaponActions.PickUp)
            {
                EncounterWeaponActionAI.PreviewAIWeaponInHand(Params, ActionRules);
                return true;
            }

            if (ActionRules.Target != EncounterWeaponAction.Targets.Held || !Encounter.Fight.Relations.IsHostile(WeaponUser, Target))
            {
                return false;
            }

            EncounterWeaponTarget Selection = EncounterWeaponActionAI.GetAIWeaponTarget(Encounter, WeaponUser, Params.ActivationContext.ActivatedAction, ActionRules, Target);
            if (Selection != null)
            {
                Params.AIActionPreview.ExpectedHostileTargetCount = Math.Max(Params.AIActionPreview.ExpectedHostileTargetCount, 1);
                Params.AIActionPreview.ExpectedWeakening += ActionRules.GetAIWeakening(Encounter.Fight, WeaponUser, Selection);
            }

            return true;
        }

        public override void ActivateAutomatedAction()
        {
            EncounterWeaponActionAI.QueueAIWeaponAction(Params, CreateWeaponActionRules());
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
                return AthleticsManeuverRules.CountFreeHands(Fight, Character) >= Selection.Weapon.GetRequiredHandCount()
                    && Vector3.Distance(Character.Position, CombatFrame.PointForCreature(Character, Selection.Drop.Position, Selection.DropChunk)) <= PracticeMath.ToUnits(MeleeReach.GetFeet(Character, null));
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
