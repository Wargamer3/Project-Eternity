using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the opponent is on the ground, or flies no higher above it than this.
    public sealed class OpponentHeightAtMostRequirement : LifeSimRequirement
    {
        private int _HeightFeet = 20;

        public OpponentHeightAtMostRequirement()
            : this(null)
        {
        }

        public OpponentHeightAtMostRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Height At Most", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _HeightFeet = BR.ReadInt32();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_HeightFeet);
        }

        public override bool CanActivatePassive()
        {
            PlayerCharacter Opponent = Params.BattleContext.Opponent;
            if (Opponent == null)
            {
                return false;
            }

            if (!OverworldEncounter.IsHoldingFlight(Opponent))
            {
                return true;
            }

            MapInfo Frame = CombatFrame.FrameOf(Opponent);
            return Opponent.Position.Z - HeightField.Stand(Frame, Opponent.Position.X, Opponent.Position.Y) <= PracticeMath.ToUnits(_HeightFeet + .5f);
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentHeightAtMostRequirement NewRequirement = new OpponentHeightAtMostRequirement(Params);

            NewRequirement._HeightFeet = _HeightFeet;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentHeightAtMostRequirement CopyRequirement = (OpponentHeightAtMostRequirement)Copy;

            _HeightFeet = CopyRequirement._HeightFeet;
        }

        #region Properties

        [Category("Opponent")]
        [Description("The highest it flies above the ground, in feet.")]
        [DefaultValue(20)]
        public int HeightFeet
        {
            get
            {
                return _HeightFeet;
            }
            set
            {
                _HeightFeet = value;
            }
        }

        #endregion
    }
}
