using System;
using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class EncounterJumpEffect : ActionEffect
    {
        public enum Jumps
        {
            Leap, HighJump, LongJump, StandingHighJump, StandingLongJump,
            // Off a wall the jumper holds onto since its last jump.
            WallHighJump, WallLongJump
        }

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

            return Jumper.Combat.CombatEncounter != null && OverworldEncounter.CanStartJump(Jumper, Capability) && !Jumper.Combat.Prone
                && StartsFrom(Jumper.Combat.CombatEncounter.IsHoldingWall(Jumper));
        }

        // A wall gives no room for a run-up, and is needed for the jumps off one.
        private bool StartsFrom(bool IsHoldingWall)
        {
            switch (_Jump)
            {
                case Jumps.HighJump:
                case Jumps.LongJump:
                    return !IsHoldingWall;

                case Jumps.WallHighJump:
                case Jumps.WallLongJump:
                    return IsHoldingWall;

                default:
                    return true;
            }
        }

        // How many times the Speed of the jumper the jump can go: once more for each action beyond its usual cost.
        private int GetSpeedMultiplier(CharacterCapability Capability)
        {
            int UsualCost = 1;
            if (_Jump == Jumps.HighJump || _Jump == Jumps.LongJump)
            {
                UsualCost = 2;
            }

            return 1 + Math.Max(0, Capability.ActionCost - UsualCost);
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            OverworldEncounter Encounter = Params.Owner.Combat.CombatEncounter;
            if (Encounter != null)
            {
                Params.User.ActionHolder.AddToPanelListAndSelect(new ActionPanelOverworldEncounterJump(Params.User, Params.RootMapContainer,
                    Params.User.ActionHolder, Encounter, Params.Owner, Capability, new JumpRules(_Jump, false, GetSpeedMultiplier(Capability))));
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
        [Description("Encounter movement rules this capability uses. Each action a High Jump or a Long Jump costs beyond the usual ones lets it go the Speed of the jumper farther.")]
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
