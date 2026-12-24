using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Spends an Interact action at ending a condition that ends that way, such as rubbing its eyes to end a spell's blindness, or a concentrate one, as warding off an omen.
    // The condition ends once its last action is spent.
    public sealed class EncounterEndConditionEffect : ActionEffect
    {
        public const string Name = "Encounter End Condition";

        private bool _Concentrates = false;

        public EncounterEndConditionEffect()
            : base(Name)
        {
        }

        // A basic action can be used as part of an activity, so the encounter says what it costs now.
        public override bool CanActivate(CharacterCapability Capability)
        {
            PlayerCharacter ManeuverUser = Params.Owner;
            OverworldEncounter Encounter = ManeuverUser.Combat.CombatEncounter;
            return Encounter != null && ManeuverUser.Combat.ActionsLeft >= Encounter.GetActionCost(ManeuverUser, Capability) && new EndConditionManeuver(_Concentrates).CanUse(ManeuverUser);
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            PlayerCharacter ManeuverUser = Params.Owner;
            OverworldEncounter Encounter = ManeuverUser.Combat.CombatEncounter;
            Params.User.ActionHolder.AddToPanelListAndSelect(new ActionPanelOverworldEncounterManeuver(Params.User, Params.RootMapContainer, Params.User.ActionHolder,
                Encounter, ManeuverUser, Capability, new EndConditionManeuver(_Concentrates), Encounter.GetActionCost(ManeuverUser, Capability)));
        }

        public override void ActivateAutomatedAction()
        {
            CharacterCapability Capability = Params.ActivationContext.ActivatedAction;
            EncounterManeuverAI.QueueAIManeuver(Params, new EndConditionManeuver(_Concentrates), Params.Owner.Combat.CombatEncounter.GetActionCost(Params.Owner, Capability));
        }

        public override bool PreviewForAI()
        {
            // The AI only works at its own conditions.
            return Params.ActivationContext.Target != Params.Owner || EncounterManeuverAI.PreviewAIManeuver(Params, new EndConditionManeuver(_Concentrates));
        }

        public override void OnEquip()
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_Concentrates);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            EncounterEndConditionEffect LoadedEffect = new EncounterEndConditionEffect();
            LoadedEffect._Concentrates = BR.ReadBoolean();

            return LoadedEffect;
        }

        #region Properties

        [Category("Condition")]
        [Description("The action concentrates, and works at the conditions that end that way, those with the EndsWithConcentration flag, instead of those an Interact action ends.")]
        [DefaultValue(false)]
        public bool Concentrates
        {
            get
            {
                return _Concentrates;
            }
            set
            {
                _Concentrates = value;
            }
        }

        #endregion
    }
}
