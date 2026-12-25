using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// An activity such as Winding Flow: two different movements among Stand, Step and Stride for the cost of this capability.
    /// </summary>
    public sealed class EncounterMovementSequenceEffect : ActionEffect
    {
        private string _StandPath = "";
        private string _StepPath = "";
        private bool _OncePerRound;

        public EncounterMovementSequenceEffect()
            : base("Encounter Movement Sequence")
        {
        }

        public override bool CanActivate(CharacterCapability Capability)
        {
            PlayerCharacter Mover = Params.Owner;
            OverworldEncounter Encounter = Mover.Combat.CombatEncounter;
            if (Encounter == null || !Encounter.CanStartActivity(Mover, Capability))
            {
                return false;
            }
            if (_OncePerRound && Mover.Combat.HasSpentOncePerRound(Capability.RelativePath, Encounter.Fight.Round))
            {
                return false;
            }

            return Mover.Movement.IsGroundedForCombat();
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            PlayerCharacter Mover = Params.Owner;
            OverworldEncounter Encounter = Mover.Combat.CombatEncounter;

            Params.User.ActionHolder.AddToPanelListAndSelect(new ActionPanelOverworldEncounterMovementSequence(Params.User, Params.RootMapContainer, Params.User.ActionHolder,
                Encounter, Mover, Capability, Encounter.GetSharedCapability(_StandPath), Encounter.GetSharedCapability(_StepPath), _OncePerRound));
        }

        public override void ActivateAutomatedAction()
        {
            CharacterCapability Capability = Params.ActivationContext.ActivatedAction;
            EncounterManeuverAI.QueueAIManeuver(Params, CreateAIManeuver(Capability), Capability.ActionCost);
        }

        // The AI stands up, then Strides. No preview value describes the other pairs of movements.
        public override bool PreviewForAI()
        {
            PlayerCharacter Mover = Params.Owner;
            if (CreateAIManeuver(Params.ActivationContext.ActivatedAction).CanUse(Mover))
            {
                Params.AIActionPreview.StandsUp = true;
                Params.AIActionPreview.ExpectedMoveUnits = PracticeMath.StrideUnits(Mover);
            }

            return true;
        }

        private StandAndStrideManeuver CreateAIManeuver(CharacterCapability Capability)
        {
            return new StandAndStrideManeuver(Capability.Name, Capability.RelativePath, _OncePerRound);
        }

        public override void OnEquip()
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_StandPath);
            BW.Write(_StepPath);
            BW.Write(_OncePerRound);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new EncounterMovementSequenceEffect { _StandPath = BR.ReadString(), _StepPath = BR.ReadString(), _OncePerRound = BR.ReadBoolean() };
        }

        #region Properties

        [Category("Rules")]
        [Description("Path to the shared Stand capability.")]
        [DefaultValue("")]
        public string StandPath
        {
            get
            {
                return _StandPath;
            }
            set
            {
                _StandPath = value;
            }
        }

        [Category("Rules")]
        [Description("Path to the shared Step capability.")]
        [DefaultValue("")]
        public string StepPath
        {
            get
            {
                return _StepPath;
            }
            set
            {
                _StepPath = value;
            }
        }

        [Category("Rules")]
        [Description("Allow this capability to begin only once per combat round.")]
        [DefaultValue(false)]
        public bool OncePerRound
        {
            get
            {
                return _OncePerRound;
            }
            set
            {
                _OncePerRound = value;
            }
        }

        #endregion
    }
}
