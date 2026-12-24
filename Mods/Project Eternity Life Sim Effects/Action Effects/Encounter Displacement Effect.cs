using System;
using System.ComponentModel;
using System.IO;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class EncounterDisplacementEffect : ActionEffect
    {
        private bool _PushAway;
        private string _WeaponTraitPath = "";

        public EncounterDisplacementEffect()
            : base("Encounter Displacement")
        {
        }

        private EncounterManeuver CreateManeuver()
        {
            return new DisplacementManeuver(_PushAway, _WeaponTraitPath);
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
            BW.Write(_PushAway);
            BW.Write(_WeaponTraitPath);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new EncounterDisplacementEffect { _PushAway = BR.ReadBoolean(), _WeaponTraitPath = BR.ReadString() };
        }

        #region Properties

        [Category("Forced Movement")]
        [Description("Push the target directly away and offer a follow-up Stride. Clear this to let the chooser move the target within reach.")]
        [DefaultValue(false)]
        public bool PushAway
        {
            get
            {
                return _PushAway;
            }
            set
            {
                _PushAway = value;
            }
        }

        [Category("Forced Movement")]
        [Description("Trait asset path that lets a melee weapon perform this maneuver without a free hand.")]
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

        #endregion
    }
}
