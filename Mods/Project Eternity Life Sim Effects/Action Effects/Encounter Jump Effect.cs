using System;
using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class EncounterJumpEffect : ActionEffect
    {
        public enum Jumps { Leap, HighJump, LongJump, StandingHighJump, StandingLongJump }

        private Jumps _Jump;

        public EncounterJumpEffect()
            : this(Jumps.Leap)
        {
        }

        private EncounterJumpEffect(Jumps Jump)
            : base("Encounter Jump")
        {
            _Jump = Jump;
        }

        public override bool CanActivate(CharacterCapability Capability)
        {
            PlayerCharacter Jumper = Params.Owner;

            return Jumper.Combat.CombatEncounter != null && OverworldEncounter.CanPayForJump(Jumper, Capability) && !Jumper.Combat.Prone;
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            OverworldEncounter Encounter = Params.Owner.Combat.CombatEncounter;
            if (Encounter != null)
            {
                Params.User.ActionHolder.AddToPanelListAndSelect(new ActionPanelOverworldEncounterJump(Params.User, Params.RootMapContainer,
                    Params.User.ActionHolder, Encounter, Params.Owner, Capability, new JumpRules(_Jump)));
            }
        }

        public override void ActivateAutomatedAction()
        {
        }

        public override void OnEquip()
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(Convert.ToByte(_Jump));
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new EncounterJumpEffect((Jumps)BR.ReadByte());
        }

        #region Properties

        [Category("Jump")]
        [Description("Encounter movement rules this capability uses.")]
        [DefaultValue(Jumps.Leap)]
        public Jumps Jump
        {
            get
            {
                return _Jump;
            }

            set
            {
                _Jump = value;
            }
        }

        #endregion
    }
}
