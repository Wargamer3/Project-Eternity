using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// An activity such as Mixed Maneuver: two different maneuvers among the listed basic actions for the cost of this capability.
    /// </summary>
    public sealed class EncounterManeuverSequenceEffect : ActionEffect
    {
        private string _ManeuverPaths = "";
        private bool _DefersAttackPenalty;

        public EncounterManeuverSequenceEffect()
            : base("Encounter Maneuver Sequence")
        {
        }

        public override bool CanActivate(CharacterCapability Capability)
        {
            PlayerCharacter ManeuverUser = Params.Owner;
            OverworldEncounter Encounter = ManeuverUser.Combat.CombatEncounter;

            return Encounter != null && Encounter.CanStartActivity(ManeuverUser, Capability);
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            PlayerCharacter ManeuverUser = Params.Owner;
            OverworldEncounter Encounter = ManeuverUser.Combat.CombatEncounter;

            Params.User.ActionHolder.AddToPanelListAndSelect(new ActionPanelOverworldEncounterManeuverSequence(Params.User, Params.RootMapContainer, Params.User.ActionHolder,
                Encounter, ManeuverUser, Capability, GetManeuverCapabilities(Encounter), _DefersAttackPenalty));
        }

        /// <summary>
        /// The basic actions every combatant has at the listed paths, in the order they are listed.
        /// </summary>
        private List<CharacterCapability> GetManeuverCapabilities(OverworldEncounter Encounter)
        {
            List<CharacterCapability> ListManeuverCapability = new List<CharacterCapability>();
            foreach (string ManeuverPath in _ManeuverPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                ListManeuverCapability.Add(Encounter.GetSharedCapability(ManeuverPath));
            }

            return ListManeuverCapability;
        }

        public override void ActivateAutomatedAction()
        {
        }

        public override void OnEquip()
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_ManeuverPaths);
            BW.Write(_DefersAttackPenalty);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new EncounterManeuverSequenceEffect { _ManeuverPaths = BR.ReadString(), _DefersAttackPenalty = BR.ReadBoolean() };
        }

        #region Properties

        [Category("Maneuver Sequence")]
        [Description("Shared encounter capability paths separated by |. These are the maneuvers offered for the sequence.")]
        [DefaultValue("")]
        public string ManeuverPaths
        {
            get
            {
                return _ManeuverPaths;
            }
            set
            {
                _ManeuverPaths = value;
            }
        }

        [Category("Maneuver Sequence")]
        [Description("Use the attack count from before the sequence for both rolls. Both attacks still count for subsequent actions.")]
        [DefaultValue(false)]
        public bool DefersAttackPenalty
        {
            get
            {
                return _DefersAttackPenalty;
            }
            set
            {
                _DefersAttackPenalty = value;
            }
        }

        #endregion
    }
}
