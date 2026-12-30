using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the opponent is larger than the character by a number of sizes between two others. A negative number is for one smaller than it.
    public sealed class OpponentSizeDifferenceRequirement : LifeSimRequirement
    {
        private int _SmallestDifference = 0;
        private int _LargestDifference = 0;

        public OpponentSizeDifferenceRequirement()
            : this(null)
        {
        }

        public OpponentSizeDifferenceRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Size Difference", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SmallestDifference = BR.ReadInt32();
            _LargestDifference = BR.ReadInt32();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_SmallestDifference);
            BW.Write(_LargestDifference);
        }

        public override bool CanActivatePassive()
        {
            // A cast is prepared without a target to know what it needs, before its user chooses one.
            if (Params.BattleContext.Opponent == null)
            {
                return false;
            }

            int Difference = Convert.ToInt32(Params.BattleContext.Opponent.CreatureSize.GetSize()) - Convert.ToInt32(Params.BattleContext.Self.CreatureSize.GetSize());
            return Difference >= _SmallestDifference && Difference <= _LargestDifference;
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentSizeDifferenceRequirement NewRequirement = new OpponentSizeDifferenceRequirement(Params);
            NewRequirement._SmallestDifference = _SmallestDifference;
            NewRequirement._LargestDifference = _LargestDifference;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentSizeDifferenceRequirement CopyRequirement = (OpponentSizeDifferenceRequirement)Copy;
            _SmallestDifference = CopyRequirement._SmallestDifference;
            _LargestDifference = CopyRequirement._LargestDifference;
        }

        #region Properties

        [Category("Opponent")]
        [Description("The least it can be.")]
        [DefaultValue(0)]
        public int SmallestDifference
        {
            get
            {
                return _SmallestDifference;
            }

            set
            {
                _SmallestDifference = value;
            }
        }

        [Category("Opponent")]
        [Description("The most it can be.")]
        [DefaultValue(0)]
        public int LargestDifference
        {
            get
            {
                return _LargestDifference;
            }

            set
            {
                _LargestDifference = value;
            }
        }

        #endregion
    }
}
