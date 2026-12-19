using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Commands a minion of the user, such as an animal companion with Command an Animal: the minion takes the hand on the user's turn with the actions the command grants,
    // then gives it back. A minion acts once per turn of its master.
    public sealed class EncounterCommandMinionEffect : ActionEffect
    {
        private byte _MinionActions = 2;

        public EncounterCommandMinionEffect()
            : base("Encounter Command Minion")
        {
        }

        public override bool CanActivate(CharacterCapability Capability)
        {
            PlayerCharacter CommandingMaster = Params.Owner;
            OverworldEncounter Encounter = CommandingMaster.Combat.CombatEncounter;

            return Encounter != null && CommandingMaster.Combat.ActionsLeft >= CommandingMaster.Combat.GetDiscountedActionCost(Capability) && Encounter.GetCommandableMinion(CommandingMaster) != null;
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            CommandMinion(Capability);
        }

        public override void ActivateAutomatedAction()
        {
            CommandMinion(Params.ActivationContext.ActivatedAction);
        }

        public override bool PreviewForAI()
        {
            OverworldEncounter Encounter = Params.Owner.Combat.CombatEncounter;

            return Encounter != null && Encounter.GetCommandableMinion(Params.Owner) != null;
        }

        private void CommandMinion(CharacterCapability Capability)
        {
            OverworldEncounter Encounter = Params.Owner.Combat.CombatEncounter;
            if (Encounter == null)
            {
                Params.Owner.Logs.AddLog("Cannot command a minion outside the active encounter.");
                return;
            }

            // A refused command writes why in the fight's logs.
            Encounter.CommandMinion(Params.Owner, Capability, _MinionActions);
        }

        public override void OnEquip()
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_MinionActions);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new EncounterCommandMinionEffect { _MinionActions = BR.ReadByte() };
        }

        #region Properties

        [Category("Command")]
        [Description("Actions the commanded minion gains to act at once on its master's turn. A minion gains 2; conditions such as slowed or quickened change them as it gains them.")]
        [DefaultValue((byte)2)]
        public byte MinionActions
        {
            get
            {
                return _MinionActions;
            }

            set
            {
                _MinionActions = value;
            }
        }

        #endregion
    }
}
