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
            return new GrappleManeuver(_WeaponTraitPath, _SuccessDamageMode);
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
