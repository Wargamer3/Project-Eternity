using System;
using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class EncounterStepEffect : ActionEffect
    {
        private int _MinimumSpeedFeet = 10;
        private int _DistanceFeet = 5;

        public EncounterStepEffect()
            : base("Encounter Step")
        {
        }

        /// <summary>
        /// A basic action can be used as part of an activity, so the encounter says what it costs now.
        /// </summary>
        public override bool CanActivate(CharacterCapability Capability)
        {
            PlayerCharacter Mover = Params.Owner;
            OverworldEncounter Encounter = Mover.Combat.CombatEncounter;

            return Encounter != null && Mover.Combat.ActionsLeft + Convert.ToInt32(Mover.Combat.CanSpendQuickenedCapability(Capability)) >= Encounter.GetActionCost(Mover, Capability)
                && !Mover.Combat.Prone
                && new StepDistance(_MinimumSpeedFeet, _DistanceFeet).GetDistance(Mover) > 0;
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            PlayerCharacter Mover = Params.Owner;
            OverworldEncounter Encounter = Mover.Combat.CombatEncounter;

            Params.User.ActionHolder.AddToPanelListAndSelect(new ActionPanelOverworldEncounterStep(Params.User, Params.RootMapContainer, Params.User.ActionHolder,
                Encounter, Mover, Capability, new StepDistance(_MinimumSpeedFeet, _DistanceFeet), Encounter.GetActionCost(Mover, Capability)));
        }

        // The AI steps away from the hostile it chose, kept in the activation context.
        public override void ActivateAutomatedAction()
        {
            PlayerCharacter Mover = Params.Owner;
            OverworldEncounter Encounter = Mover.Combat.CombatEncounter;
            CharacterCapability Capability = Params.ActivationContext.ActivatedAction;
            PlayerCharacter Threat = Params.ActivationContext.Target;
            if (Encounter == null || Threat == null)
            {
                return;
            }

            Mover.Orders.ListCurrentAIObjectiveStep.Add(new CombatStepAwayStep(Mover, Encounter, Capability, new StepDistance(_MinimumSpeedFeet, _DistanceFeet),
                Encounter.GetActionCost(Mover, Capability), Threat));
        }

        public override void OnEquip()
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_MinimumSpeedFeet);
            BW.Write(_DistanceFeet);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new EncounterStepEffect { _MinimumSpeedFeet = BR.ReadInt32(), _DistanceFeet = BR.ReadInt32() };
        }

        #region Properties

        [Category("Rules")]
        [Description("Minimum land Speed in feet needed for this Step distance.")]
        [DefaultValue(10)]
        public int MinimumSpeedFeet
        {
            get
            {
                return _MinimumSpeedFeet;
            }

            set
            {
                _MinimumSpeedFeet = value;
            }
        }

        [Category("Rules")]
        [Description("Maximum Step distance in feet.")]
        [DefaultValue(5)]
        public int DistanceFeet
        {
            get
            {
                return _DistanceFeet;
            }

            set
            {
                _DistanceFeet = value;
            }
        }

        #endregion
    }
}
