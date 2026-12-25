using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The companion that lives by the user's life takes the hand on the user's turn. Either both act together, once a turn, and it gets actions of its own while the user acts,
    // or it acts with the actions the user has left, which are gone once it used them, and gives the others back.
    public sealed class EncounterShareActionsEffect : ActionEffect
    {
        private int _AddedActions = 0;

        public EncounterShareActionsEffect()
            : base("Encounter Share Actions")
        {
        }

        public override bool CanActivate(CharacterCapability Capability)
        {
            OverworldEncounter Encounter = Params.Owner.Combat.CombatEncounter;

            return Encounter != null && Encounter.CanShareActions(Params.Owner, _AddedActions);
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            ShareActions(Capability);
        }

        public override void ActivateAutomatedAction()
        {
            ShareActions(Params.ActivationContext.ActivatedAction);
        }

        public override bool PreviewForAI()
        {
            return CanActivate(Params.ActivationContext.ActivatedAction);
        }

        private void ShareActions(CharacterCapability Capability)
        {
            OverworldEncounter Encounter = Params.Owner.Combat.CombatEncounter;
            if (Encounter == null)
            {
                Params.Owner.Logs.AddLog("Actions are only shared in an encounter.");
                return;
            }

            Encounter.ShareActions(Params.Owner, Capability, _AddedActions);
        }

        public override void OnEquip()
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_AddedActions);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            EncounterShareActionsEffect NewEffect = new EncounterShareActionsEffect();
            NewEffect._AddedActions = BR.ReadInt32();
            return NewEffect;
        }

        #region Properties

        [Category("Shared Actions")]
        [Description("Actions the companion gets besides the user's, once a turn. 0 to have it act with those the user has left.")]
        [DefaultValue(0)]
        public int AddedActions
        {
            get
            {
                return _AddedActions;
            }

            set
            {
                _AddedActions = value;
            }
        }

        #endregion
    }
}
